// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Modern Greek (`el`).
class AppLocalizationsEl extends AppLocalizations {
  AppLocalizationsEl([String locale = 'el']) : super(locale);

  @override
  String get appTitle => 'PandaPad';

  @override
  String layerTitle(int number) {
    return 'Επίπεδο $number';
  }

  @override
  String get previousLayer => 'Προηγούμενο επίπεδο';

  @override
  String get nextLayer => 'Επόμενο επίπεδο';

  @override
  String get settings => 'Ρυθμίσεις';

  @override
  String get emptyButton => 'Κενό κουμπί';

  @override
  String get language => 'Γλώσσα';

  @override
  String get systemDefault => 'Προεπιλογή συστήματος';

  @override
  String connectedTo(String name) {
    return 'Συνδεδεμένο με $name';
  }

  @override
  String get waitingForComputer => 'Αναμονή για υπολογιστή…';

  @override
  String get connectionUnavailable => 'Δεν υπάρχει πρόσβαση στο δίκτυο';

  @override
  String disconnectTitle(String name) {
    return 'Αποσύνδεση από $name;';
  }

  @override
  String get cancel => 'Άκυρο';

  @override
  String get disconnect => 'Αποσύνδεση';

  @override
  String allowPcTitle(String name) {
    return 'Να επιτραπεί η σύνδεση του $name;';
  }

  @override
  String get allowPcBody =>
      'Αυτός ο υπολογιστής θα μπορεί να αλλάζει τα κουμπιά σας και να λαμβάνει τα πατήματά σας. Δεν θα σας ξαναρωτήσουμε γι\' αυτόν.';

  @override
  String get allow => 'Να επιτραπεί';

  @override
  String get deny => 'Απόρριψη';

  @override
  String get setUpOnDesktop =>
      'Αυτό το επίπεδο ρυθμίζεται από το PandaPad στον υπολογιστή σας. Ανοίξτε το εκεί για να προσθέσετε κουμπιά.';

  @override
  String get noLayoutTitle => 'Δεν υπάρχει ακόμα διάταξη πλήκτρων';

  @override
  String get noLayoutBody =>
      'Ανοίξτε το PandaPad στον υπολογιστή σας για να ρυθμίσετε τις διατάξεις πλήκτρων. Θα εμφανιστούν εδώ μόλις τις στείλει ο υπολογιστής.';

  @override
  String get licenseNotice =>
      'Το PandaPad είναι ελεύθερο λογισμικό με την άδεια GNU General Public License v3.0 και παρέχεται χωρίς καμία εγγύηση. Μπορείτε να το μοιράζεστε και να το αλλάζετε σύμφωνα με αυτή την άδεια.';

  @override
  String appVersion(String version) {
    return 'Έκδοση $version';
  }
}
