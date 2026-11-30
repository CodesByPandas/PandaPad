// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class AppLocalizationsEn extends AppLocalizations {
  AppLocalizationsEn([String locale = 'en']) : super(locale);

  @override
  String get appTitle => 'PandaPad';

  @override
  String layerTitle(int number) {
    return 'Layer $number';
  }

  @override
  String get previousLayer => 'Previous layer';

  @override
  String get nextLayer => 'Next layer';

  @override
  String get settings => 'Settings';

  @override
  String get emptyButton => 'Empty button';

  @override
  String get language => 'Language';

  @override
  String get systemDefault => 'System default';

  @override
  String connectedTo(String name) {
    return 'Connected to $name';
  }

  @override
  String get waitingForComputer => 'Waiting for a computer…';

  @override
  String get connectionUnavailable => 'Can\'t reach the network';

  @override
  String disconnectTitle(String name) {
    return 'Disconnect from $name?';
  }

  @override
  String get cancel => 'Cancel';

  @override
  String get disconnect => 'Disconnect';

  @override
  String allowPcTitle(String name) {
    return 'Allow $name to connect?';
  }

  @override
  String get allowPcBody =>
      'This computer will be able to change your buttons and receive your taps. You won\'t be asked again for it.';

  @override
  String get allow => 'Allow';

  @override
  String get deny => 'Deny';

  @override
  String get setUpOnDesktop =>
      'This layer is set up in PandaPad on your computer. Open it there to add buttons.';

  @override
  String get noLayoutTitle => 'No key layout yet';

  @override
  String get noLayoutBody =>
      'Open PandaPad on your computer to set up your key layouts. They appear here as soon as your computer sends them.';

  @override
  String get licenseNotice =>
      'PandaPad is free software under the GNU General Public License v3.0, and comes with no warranty. You may share and change it under that license.';

  @override
  String appVersion(String version) {
    return 'Version $version';
  }
}
