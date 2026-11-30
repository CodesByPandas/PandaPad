// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Italian (`it`).
class AppLocalizationsIt extends AppLocalizations {
  AppLocalizationsIt([String locale = 'it']) : super(locale);

  @override
  String get appTitle => 'PandaPad';

  @override
  String layerTitle(int number) {
    return 'Livello $number';
  }

  @override
  String get previousLayer => 'Livello precedente';

  @override
  String get nextLayer => 'Livello successivo';

  @override
  String get settings => 'Impostazioni';

  @override
  String get emptyButton => 'Pulsante vuoto';

  @override
  String get language => 'Lingua';

  @override
  String get systemDefault => 'Predefinita di sistema';

  @override
  String connectedTo(String name) {
    return 'Connesso a $name';
  }

  @override
  String get waitingForComputer => 'In attesa di un computer…';

  @override
  String get connectionUnavailable => 'Rete non raggiungibile';

  @override
  String disconnectTitle(String name) {
    return 'Disconnettere da $name?';
  }

  @override
  String get cancel => 'Annulla';

  @override
  String get disconnect => 'Disconnetti';

  @override
  String allowPcTitle(String name) {
    return 'Consentire a $name di connettersi?';
  }

  @override
  String get allowPcBody =>
      'Questo computer potrà modificare i tuoi pulsanti e ricevere i tuoi tocchi. Non te lo chiederemo più per questo computer.';

  @override
  String get allow => 'Consenti';

  @override
  String get deny => 'Rifiuta';

  @override
  String get setUpOnDesktop =>
      'Questo livello si configura in PandaPad sul computer. Aprilo lì per aggiungere pulsanti.';

  @override
  String get noLayoutTitle => 'Ancora nessun layout dei tasti';

  @override
  String get noLayoutBody =>
      'Apri PandaPad sul computer per configurare i layout dei tasti. Compariranno qui non appena il computer li invia.';

  @override
  String get licenseNotice =>
      'PandaPad è software libero sotto la GNU General Public License v3.0 ed è fornito senza alcuna garanzia. Puoi condividerlo e modificarlo secondo quella licenza.';

  @override
  String appVersion(String version) {
    return 'Versione $version';
  }
}
