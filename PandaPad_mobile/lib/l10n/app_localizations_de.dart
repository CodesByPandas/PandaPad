// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for German (`de`).
class AppLocalizationsDe extends AppLocalizations {
  AppLocalizationsDe([String locale = 'de']) : super(locale);

  @override
  String get appTitle => 'PandaPad';

  @override
  String layerTitle(int number) {
    return 'Ebene $number';
  }

  @override
  String get previousLayer => 'Vorherige Ebene';

  @override
  String get nextLayer => 'Nächste Ebene';

  @override
  String get settings => 'Einstellungen';

  @override
  String get emptyButton => 'Leere Taste';

  @override
  String get language => 'Sprache';

  @override
  String get systemDefault => 'Systemstandard';

  @override
  String connectedTo(String name) {
    return 'Verbunden mit $name';
  }

  @override
  String get waitingForComputer => 'Warte auf einen Computer…';

  @override
  String get connectionUnavailable => 'Netzwerk nicht erreichbar';

  @override
  String disconnectTitle(String name) {
    return 'Von $name trennen?';
  }

  @override
  String get cancel => 'Abbrechen';

  @override
  String get disconnect => 'Trennen';

  @override
  String allowPcTitle(String name) {
    return '$name die Verbindung erlauben?';
  }

  @override
  String get allowPcBody =>
      'Dieser Computer kann deine Tasten ändern und deine Eingaben empfangen. Du wirst für ihn nicht noch einmal gefragt.';

  @override
  String get allow => 'Erlauben';

  @override
  String get deny => 'Ablehnen';

  @override
  String get setUpOnDesktop =>
      'Diese Ebene wird in PandaPad auf deinem Computer eingerichtet. Öffne es dort, um Tasten hinzuzufügen.';

  @override
  String get noLayoutTitle => 'Noch kein Tastenlayout';

  @override
  String get noLayoutBody =>
      'Öffne PandaPad auf deinem Computer, um deine Tastenlayouts einzurichten. Sie erscheinen hier, sobald dein Computer sie sendet.';

  @override
  String get licenseNotice =>
      'PandaPad ist freie Software unter der GNU General Public License v3.0 und wird ohne jede Gewährleistung bereitgestellt. Du darfst es nach dieser Lizenz weitergeben und verändern.';

  @override
  String appVersion(String version) {
    return 'Version $version';
  }
}
