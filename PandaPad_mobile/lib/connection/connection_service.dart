import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:bonsoir/bonsoir.dart';
import 'package:flutter/foundation.dart';
import 'package:pandapad/connection/device_identity.dart';
import 'package:pandapad/layout/pad_layout.dart';
import 'package:pandapad/layout/pad_theme.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// A PC this phone is talking to.
class PcInfo {
  const PcInfo({required this.id, required this.name});

  final String id;
  final String name;
}

enum LinkStatus {
  /// Server and network announcement are starting.
  starting,

  /// Visible on the network, no PC connected.
  waiting,

  /// A PC is connected and approved.
  connected,

  /// The server could not start (e.g. no network permission).
  unavailable,
}

/// Announces the phone on the network and accepts one PC at a time.
/// See docs/protocol.md.
class ConnectionService extends ChangeNotifier {
  ConnectionService({required this.identity, required this.prefs, this.advertise = true});

  static const int protocolVersion = 1;
  static const String serviceType = '_pandapad._tcp';
  static const String _trustedKey = 'trusted_pcs';
  static const Duration helloTimeout = Duration(seconds: 10);

  final DeviceIdentity identity;
  final SharedPreferences prefs;

  /// Off in tests, where the network-announcement plugin isn't available.
  final bool advertise;

  /// Asks the user whether an unknown PC may connect. Set by the UI.
  Future<bool> Function(String pcName)? approver;

  HttpServer? _server;
  BonsoirBroadcast? _broadcast;
  WebSocket? _socket;

  bool _disposed = false;
  LinkStatus _status = LinkStatus.starting;
  PcInfo? _pc;
  PadLayout? _layout;
  PadTheme? _theme;
  int? _appLayer;

  /// How the phone is held, as last reported by the UI. Sent to the PC so its editor matches.
  bool _landscape = false;

  LinkStatus get status => _status;

  /// The connected PC, when [status] is [LinkStatus.connected].
  PcInfo? get pc => _pc;

  /// The key layout from the connected PC. Null until a PC sends one, so the phone
  /// shows no buttons of its own: layouts are only ever set up on the PC.
  PadLayout? get layout => _layout;

  /// The app layer to show because its app is in front on the PC (an index into [layout]'s
  /// layers), or null for the normal layers.
  int? get appLayer => _appLayer;

  /// The look chosen on the connected PC. Null (the phone's own light/dark) until a PC sends one.
  PadTheme? get theme => _theme;

  /// The port the server listens on, once started.
  int? get port => _server?.port;

  Future<void> start() async {
    try {
      final server = await HttpServer.bind(InternetAddress.anyIPv4, 0);
      _server = server;
      server.listen(_onRequest);

      if (advertise) {
        final broadcast = BonsoirBroadcast(
          service: BonsoirService(
            name: identity.name,
            type: serviceType,
            port: server.port,
            attributes: {'id': identity.id, 'name': identity.name, 'v': '$protocolVersion'},
          ),
        );
        _broadcast = broadcast;
        await broadcast.initialize();
        await broadcast.start();
      }
      _setStatus(LinkStatus.waiting);
    } catch (e) {
      debugPrint('[Connection] could not start: $e');
      _setStatus(LinkStatus.unavailable);
    }
  }

  /// Tells the PC a key was pressed. The PC decides what that key does (docs/protocol.md).
  /// Called by the UI when the phone turns. The PC shows its key grid the same way.
  void reportOrientation({required bool landscape}) {
    if (landscape == _landscape) return;
    _landscape = landscape;
    _sendOrientation();
  }

  void _sendOrientation() =>
      _socket?.add(jsonEncode({'type': 'orientation', 'value': _landscape ? 'landscape' : 'portrait'}));

  void sendTap(int layer, int button) {
    _socket?.add(jsonEncode({'type': 'tap', 'layer': layer, 'button': button}));
  }

  /// Ends the current connection; the phone stays visible for PCs.
  Future<void> disconnect() async {
    await _socket?.close(WebSocketStatus.normalClosure);
  }

  @override
  void dispose() {
    // Closing the socket below fires its onDone later; that must not notify anyone.
    _disposed = true;
    unawaited(_broadcast?.stop());
    unawaited(_socket?.close(WebSocketStatus.goingAway));
    unawaited(_server?.close(force: true));
    super.dispose();
  }

  Set<String> get _trusted => (prefs.getStringList(_trustedKey) ?? const []).toSet();

  Future<void> _trust(String pcId) => prefs.setStringList(_trustedKey, {..._trusted, pcId}.toList());

  Future<void> _onRequest(HttpRequest request) async {
    if (!WebSocketTransformer.isUpgradeRequest(request)) {
      request.response.statusCode = HttpStatus.upgradeRequired;
      await request.response.close();
      return;
    }
    final socket = await WebSocketTransformer.upgrade(request);
    socket.pingInterval = const Duration(seconds: 5);
    await _handshake(socket);
  }

  Future<void> _handshake(WebSocket socket) async {
    final messages = socket.map((data) => data is String ? jsonDecode(data) : null).asBroadcastStream();

    Map<String, dynamic>? hello;
    try {
      final first = await messages.first.timeout(helloTimeout);
      if (first is Map<String, dynamic> && first['type'] == 'hello') hello = first;
    } catch (_) {
      // Timed out, closed or not JSON: treated as no hello.
    }
    if (hello == null) {
      await socket.close(WebSocketStatus.protocolError);
      return;
    }

    final pc = PcInfo(id: '${hello['id'] ?? ''}', name: '${hello['name'] ?? 'PC'}');
    if (hello['v'] != protocolVersion) return _reject(socket, 'version');
    if (_socket != null) return _reject(socket, 'busy');

    if (!_trusted.contains(pc.id)) {
      final allowed = await (approver?.call(pc.name) ?? Future.value(false));
      if (!allowed) return _reject(socket, 'denied');
      // The user may have taken a while; the PC might have connected elsewhere or gone.
      if (_socket != null) return _reject(socket, 'busy');
      if (socket.readyState != WebSocket.open) return;
      await _trust(pc.id);
    }

    socket.add(jsonEncode({'type': 'welcome', 'id': identity.id, 'name': identity.name, 'v': protocolVersion}));
    _socket = socket;
    // The PC's editor starts out the way the phone is held right now.
    _sendOrientation();
    _pc = pc;
    _setStatus(LinkStatus.connected);

    messages.listen(
      _onMessage,
      onDone: () => _onClosed(socket),
      onError: (_) => _onClosed(socket),
      cancelOnError: true,
    );
  }

  /// Messages from the connected PC after the handshake.
  void _onMessage(dynamic message) {
    if (message is! Map<String, dynamic>) return;
    switch (message['type']) {
      case 'layout':
        final layout = PadLayout.fromJson(message);
        if (layout == null) return;
        _layout = layout;
        // The PC follows a new layout with an "appLayer" message; until then keep what still fits.
        if (_appLayer != null && !layout.isAppLayer(_appLayer!)) _appLayer = null;
        if (!_disposed) notifyListeners();
      case 'appLayer':
        final layer = message['layer'];
        final next = layer is int && (_layout?.isAppLayer(layer) ?? false) ? layer : null;
        if (next == _appLayer) return;
        _appLayer = next;
        if (!_disposed) notifyListeners();
      case 'theme':
        final theme = PadTheme.fromJson(message);
        if (theme == null) return;
        _theme = theme;
        if (!_disposed) notifyListeners();
    }
  }

  Future<void> _reject(WebSocket socket, String reason) async {
    socket.add(jsonEncode({'type': 'rejected', 'reason': reason}));
    await socket.close(WebSocketStatus.policyViolation);
  }

  void _onClosed(WebSocket socket) {
    if (!identical(socket, _socket)) return;
    _socket = null;
    _pc = null;
    // The layout and theme belong to the PC that sent them.
    _layout = null;
    _theme = null;
    _appLayer = null;
    _setStatus(LinkStatus.waiting);
  }

  void _setStatus(LinkStatus status) {
    if (_disposed) return;
    _status = status;
    notifyListeners();
  }
}
