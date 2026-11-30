import 'package:flutter/widgets.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// `null` means "follow the phone's language".
class LocaleController extends ChangeNotifier {
  LocaleController(this._prefs) : _locale = _read(_prefs);

  static const String _key = 'locale';

  static const Map<String, String> languages = {
    'en': 'English',
    'el': 'Ελληνικά',
    'it': 'Italiano',
    'es': 'Español',
    'de': 'Deutsch',
  };

  final SharedPreferences _prefs;
  Locale? _locale;

  Locale? get locale => _locale;

  static Future<LocaleController> load() async =>
      LocaleController(await SharedPreferences.getInstance());

  static Locale? _read(SharedPreferences prefs) {
    final code = prefs.getString(_key);
    return code != null && languages.containsKey(code) ? Locale(code) : null;
  }

  Future<void> setLocale(Locale? locale) async {
    if (locale == _locale) return;
    _locale = locale;
    notifyListeners();
    if (locale == null) {
      await _prefs.remove(_key);
    } else {
      await _prefs.setString(_key, locale.languageCode);
    }
  }
}
