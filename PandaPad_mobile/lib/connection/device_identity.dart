import 'dart:io';
import 'dart:math';

import 'package:device_info_plus/device_info_plus.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// How this phone introduces itself to PCs: a stable random id and a readable name.
class DeviceIdentity {
  const DeviceIdentity({required this.id, required this.name});

  static const String _idKey = 'device_id';

  final String id;
  final String name;

  static Future<DeviceIdentity> load(SharedPreferences prefs) async {
    var id = prefs.getString(_idKey);
    if (id == null) {
      final random = Random.secure();
      id = List.generate(16, (_) => random.nextInt(256).toRadixString(16).padLeft(2, '0')).join();
      await prefs.setString(_idKey, id);
    }
    return DeviceIdentity(id: id, name: await _deviceName());
  }

  static Future<String> _deviceName() async {
    try {
      final info = DeviceInfoPlugin();
      if (Platform.isAndroid) {
        final android = await info.androidInfo;
        final brand = android.brand.isEmpty ? '' : '${android.brand[0].toUpperCase()}${android.brand.substring(1)} ';
        return android.model.toLowerCase().startsWith(android.brand.toLowerCase()) ? android.model : '$brand${android.model}';
      }
      if (Platform.isIOS) return (await info.iosInfo).name;
    } catch (_) {
      // Fall through to a generic name; the id still tells phones apart.
    }
    return 'PandaPad phone';
  }
}
