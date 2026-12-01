// Store screenshots: renders the real phone app with the demo layout at the sizes Google Play
// and the App Store ask for, and saves them as PNGs.
//
//   cd PandaPad_mobile
//   flutter test tool/store_screenshots_test.dart
//
// Output: ../docs/store-screenshots/<store>/<nn>-<screen>.png (not committed; see .gitignore).
// The layout comes from ../docs/demo/PandaPad demo 5x8.pandapad, exactly as the PC would send
// it: this test plays the PC over a real local WebSocket, like the app's own connection.
//
// It lives in tool/, not test/, so normal `flutter test` runs don't make screenshots; it still uses
// the test helpers (mock settings and app info), which is fine here.
// ignore_for_file: invalid_use_of_visible_for_testing_member
import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/rendering.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:package_info_plus/package_info_plus.dart';
import 'package:pandapad/connection/connection_service.dart';
import 'package:pandapad/connection/device_identity.dart';
import 'package:pandapad/core/locale_controller.dart';
import 'package:pandapad/main.dart';
import 'package:shared_preferences/shared_preferences.dart';

const demoLayout = '../docs/demo/PandaPad demo 5x8.pandapad';
const outputFolder = '../docs/store-screenshots';

/// A device size a store asks for: pixels (portrait) and the pixel ratio that gives a realistic
/// layout size in logical pixels.
class Device {
  const Device(this.folder, this.width, this.height, this.pixelRatio);
  final String folder;
  final double width;
  final double height;
  final double pixelRatio;
}

const devices = [
  // Google Play phone: 9:16, a common 411 dp wide Android phone.
  Device('google-play-phone', 1080, 1920, 2.625),
  // App Store iPhone 6.9" (the size App Store Connect requires).
  Device('app-store-iphone-6.9', 1320, 2868, 3),
  // App Store iPhone 6.3" (App Store Connect also accepts 1179x2556 for 6.1").
  Device('app-store-iphone-6.3', 1206, 2622, 3),
  // App Store iPad 13" (required because the app also runs on iPad).
  Device('app-store-ipad-13', 2064, 2752, 2),
];

/// One screenshot: which layer, light or dark (or a custom background), held which way.
class Shot {
  const Shot(
    this.name, {
    this.dark = true,
    this.background,
    this.landscape = false,
    this.nextLayer = false,
    this.appLayer = false,
  });
  final String name;
  final bool dark;
  final String? background;
  final bool landscape;
  final bool nextLayer;
  final bool appLayer;
}

const shots = [
  Shot('01-keys-dark'),
  Shot('02-keys-light', dark: false),
  Shot('03-meetings-layer', nextLayer: true),
  Shot('04-app-layer-custom-color', appLayer: true, background: '#1F3A2B'),
  Shot('05-keys-landscape', landscape: true),
];

/// The "layout" message the PC sends for a layout file (docs/protocol.md): the normal layers,
/// then the app layers, with keys on every layer in their spots and no actions.
Map<String, dynamic> layoutMessage(Map<String, dynamic> layout) {
  final pinned = (layout['pinned'] as List?) ?? const [];
  List<dynamic> shown(List<dynamic> buttons) => [
    for (var i = 0; i < buttons.length; i++)
      if ((i < pinned.length ? pinned[i] : null) ?? buttons[i] case final Map<String, dynamic> b)
        {'label': b['label'], 'icon': b['icon'], 'color': b['color'], if (b['image'] != null) 'image': b['image']}
      else
        null,
  ];
  final grid = layout['grid'] as Map<String, dynamic>;
  return {
    'type': 'layout',
    'columns': grid['columns'],
    'rows': grid['rows'],
    'layers': [
      for (final l in layout['layers'] as List) {'name': '', 'buttons': shown(l['buttons'] as List)},
      for (final l in (layout['appLayers'] as List? ?? const []))
        {'name': l['app']['name'], 'app': true, 'buttons': shown(l['buttons'] as List)},
    ],
  };
}

Future<void> loadFonts() async {
  Future<ByteData> bytes(String path) async => ByteData.sublistView(await File(path).readAsBytes());
  final ubuntu = FontLoader('Ubuntu');
  for (final weight in ['Light', 'Regular', 'Medium', 'Bold']) {
    ubuntu.addFont(bytes('assets/fonts/Ubuntu-$weight.ttf'));
  }
  await ubuntu.load();
  // Material icons come with the Flutter SDK.
  final flutterRoot = Platform.environment['FLUTTER_ROOT']!;
  final icons = FontLoader('MaterialIcons')
    ..addFont(bytes('$flutterRoot/bin/cache/artifacts/material_fonts/materialicons-regular.otf'));
  await icons.load();
}

void main() {
  testWidgets('store screenshots', (tester) async {
    await tester.runAsync(loadFonts);
    PackageInfo.setMockInitialValues(
      appName: 'PandaPad',
      packageName: 'com.codesbypandas.pandapad',
      version: '1.0.5',
      buildNumber: '1',
      buildSignature: '',
    );
    final file =
        jsonDecode(await tester.runAsync(() => File(demoLayout).readAsString()) as String) as Map<String, dynamic>;
    final layout = layoutMessage(file['layout'] as Map<String, dynamic>);
    final appLayerIndex = (file['layout']['layers'] as List).length; // the first app layer

    for (final device in devices) {
      for (final shot in shots) {
        await tester.runAsync(() => Directory('$outputFolder/${device.folder}').create(recursive: true));

        // A fresh phone app for each shot, connected to a fake PC.
        SharedPreferences.setMockInitialValues({});
        final prefs = await tester.runAsync(SharedPreferences.getInstance) as SharedPreferences;
        final connection = ConnectionService(
          identity: const DeviceIdentity(id: 'phone', name: 'Phone'),
          prefs: prefs,
          advertise: false,
        )..approver = (_) async => true;
        final locale = LocaleController(prefs);

        late WebSocket pc;
        await tester.runAsync(() async {
          await connection.start();
          pc = await WebSocket.connect('ws://127.0.0.1:${connection.port}/');
          final welcome = Completer<void>();
          pc.listen((data) {
            if ((jsonDecode(data as String) as Map)['type'] == 'welcome' && !welcome.isCompleted) welcome.complete();
          });
          pc.add(jsonEncode({'type': 'hello', 'id': 'pc', 'name': 'PC', 'v': 1}));
          await welcome.future;
          pc.add(jsonEncode(layout));
          pc.add(
            jsonEncode({'type': 'theme', 'brightness': shot.dark ? 'dark' : 'light', 'background': shot.background}),
          );
          pc.add(jsonEncode({'type': 'appLayer', 'layer': shot.appLayer ? appLayerIndex : null}));
          await Future<void>.delayed(const Duration(milliseconds: 300));
        });

        final width = shot.landscape ? device.height : device.width;
        final height = shot.landscape ? device.width : device.height;
        tester.view.devicePixelRatio = device.pixelRatio;
        tester.view.physicalSize = Size(width, height);

        final key = GlobalKey();
        await tester.pumpWidget(
          RepaintBoundary(
            key: key,
            child: MyApp(localeController: locale, connection: connection),
          ),
        );
        await tester.pump();
        if (shot.nextLayer) {
          await tester.tap(find.byIcon(Icons.chevron_right));
          await tester.pump();
        }
        // Let the app icons (PNG pictures) decode before taking the picture.
        for (var i = 0; i < 5; i++) {
          await tester.runAsync(() => Future<void>.delayed(const Duration(milliseconds: 100)));
          await tester.pump(const Duration(milliseconds: 100));
        }
        expect(tester.takeException(), isNull, reason: '${device.folder} ${shot.name}: no layout errors');

        final boundary = key.currentContext!.findRenderObject()! as RenderRepaintBoundary;
        final png = await tester.runAsync(() async {
          final image = await boundary.toImage(pixelRatio: device.pixelRatio);
          final data = await image.toByteData(format: ui.ImageByteFormat.png);
          image.dispose();
          return data!.buffer.asUint8List();
        });
        await tester.runAsync(() => File('$outputFolder/${device.folder}/${shot.name}.png').writeAsBytes(png!));

        // Close this phone before the next shot.
        await tester.pumpWidget(const SizedBox());
        await tester.runAsync(() async {
          await pc.close();
          connection.dispose();
        });
      }
    }
    tester.view.reset();
  });
}
