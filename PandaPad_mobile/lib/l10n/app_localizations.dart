import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart' as intl;

import 'app_localizations_de.dart';
import 'app_localizations_el.dart';
import 'app_localizations_en.dart';
import 'app_localizations_es.dart';
import 'app_localizations_it.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppLocalizations
/// returned by `AppLocalizations.of(context)`.
///
/// Applications need to include `AppLocalizations.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'l10n/app_localizations.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppLocalizations.localizationsDelegates,
///   supportedLocales: AppLocalizations.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppLocalizations.supportedLocales
/// property.
abstract class AppLocalizations {
  AppLocalizations(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppLocalizations of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations)!;
  }

  static const LocalizationsDelegate<AppLocalizations> delegate =
      _AppLocalizationsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegate, GlobalCupertinoLocalizations.delegate,
  /// and GlobalWidgetsLocalizations.delegate.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('de'),
    Locale('el'),
    Locale('en'),
    Locale('es'),
    Locale('it'),
  ];

  /// App name. Do not translate.
  ///
  /// In en, this message translates to:
  /// **'PandaPad'**
  String get appTitle;

  /// Top bar title showing which button layer (page) is visible.
  ///
  /// In en, this message translates to:
  /// **'Layer {number}'**
  String layerTitle(int number);

  /// Tooltip for the left arrow in the top bar.
  ///
  /// In en, this message translates to:
  /// **'Previous layer'**
  String get previousLayer;

  /// Tooltip for the right arrow in the top bar.
  ///
  /// In en, this message translates to:
  /// **'Next layer'**
  String get nextLayer;

  /// Tooltip for the settings (gear) button.
  ///
  /// In en, this message translates to:
  /// **'Settings'**
  String get settings;

  /// Tooltip and screen-reader label for a button slot with nothing assigned yet.
  ///
  /// In en, this message translates to:
  /// **'Empty button'**
  String get emptyButton;

  /// Settings item and dialog title for choosing the app language.
  ///
  /// In en, this message translates to:
  /// **'Language'**
  String get language;

  /// Language option that follows the phone's language.
  ///
  /// In en, this message translates to:
  /// **'System default'**
  String get systemDefault;

  /// Status line: this phone is connected to the named computer.
  ///
  /// In en, this message translates to:
  /// **'Connected to {name}'**
  String connectedTo(String name);

  /// Status line: no computer connected yet; the phone is visible on the network.
  ///
  /// In en, this message translates to:
  /// **'Waiting for a computer…'**
  String get waitingForComputer;

  /// Status line: the phone could not start listening on the network.
  ///
  /// In en, this message translates to:
  /// **'Can\'t reach the network'**
  String get connectionUnavailable;

  /// Dialog title when tapping the status line while connected.
  ///
  /// In en, this message translates to:
  /// **'Disconnect from {name}?'**
  String disconnectTitle(String name);

  /// Dialog button.
  ///
  /// In en, this message translates to:
  /// **'Cancel'**
  String get cancel;

  /// Dialog button that ends the connection.
  ///
  /// In en, this message translates to:
  /// **'Disconnect'**
  String get disconnect;

  /// Dialog title when an unknown computer wants to connect.
  ///
  /// In en, this message translates to:
  /// **'Allow {name} to connect?'**
  String allowPcTitle(String name);

  /// Dialog text explaining what allowing a computer means.
  ///
  /// In en, this message translates to:
  /// **'This computer will be able to change your buttons and receive your taps. You won\'t be asked again for it.'**
  String get allowPcBody;

  /// Dialog button: let the computer connect.
  ///
  /// In en, this message translates to:
  /// **'Allow'**
  String get allow;

  /// Dialog button: refuse the computer.
  ///
  /// In en, this message translates to:
  /// **'Deny'**
  String get deny;

  /// Shown when tapping an empty button: buttons are configured in the desktop app.
  ///
  /// In en, this message translates to:
  /// **'This layer is set up in PandaPad on your computer. Open it there to add buttons.'**
  String get setUpOnDesktop;

  /// Main screen heading before the computer has sent any key layout.
  ///
  /// In en, this message translates to:
  /// **'No key layout yet'**
  String get noLayoutTitle;

  /// Main screen text before the computer has sent any key layout: layouts are set up in the desktop app.
  ///
  /// In en, this message translates to:
  /// **'Open PandaPad on your computer to set up your key layouts. They appear here as soon as your computer sends them.'**
  String get noLayoutBody;

  /// License notice in About (the GPL asks apps to show it)
  ///
  /// In en, this message translates to:
  /// **'PandaPad is free software under the GNU General Public License v3.0, and comes with no warranty. You may share and change it under that license.'**
  String get licenseNotice;

  /// Under About in Settings: the app version, e.g. Version 1.0.0
  ///
  /// In en, this message translates to:
  /// **'Version {version}'**
  String appVersion(String version);
}

class _AppLocalizationsDelegate
    extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['de', 'el', 'en', 'es', 'it'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'de':
      return AppLocalizationsDe();
    case 'el':
      return AppLocalizationsEl();
    case 'en':
      return AppLocalizationsEn();
    case 'es':
      return AppLocalizationsEs();
    case 'it':
      return AppLocalizationsIt();
  }

  throw FlutterError(
    'AppLocalizations.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}
