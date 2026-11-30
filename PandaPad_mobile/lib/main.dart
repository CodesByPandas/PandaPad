import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';
import 'package:pandapad/connection/connection_service.dart';
import 'package:pandapad/connection/connection_widgets.dart';
import 'package:pandapad/connection/device_identity.dart';
import 'package:pandapad/core/app_theme.dart';
import 'package:pandapad/core/locale_controller.dart';
import 'package:pandapad/dashboard.dart';
import 'package:pandapad/l10n/app_localizations.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:wakelock_plus/wakelock_plus.dart';

/// Lets the connection service show the "Allow this PC?" dialog from anywhere.
final GlobalKey<NavigatorState> navigatorKey = GlobalKey<NavigatorState>();

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  // Turn with the phone. Clears any lock left from earlier (an orientation lock lives in the OS,
  // so it survives a hot reload); on Android the manifest's fullSensor follows the sensor itself.
  await SystemChrome.setPreferredOrientations(DeviceOrientation.values);
  // A macro pad has to stay lit while it sits on the desk. The lock only holds while the app is
  // in front; the OS drops it on its own when the app goes to the background.
  await WakelockPlus.enable();
  final prefs = await SharedPreferences.getInstance();
  final localeController = await LocaleController.load();

  final connection = ConnectionService(identity: await DeviceIdentity.load(prefs), prefs: prefs)
    ..approver = (pcName) async {
      final context = navigatorKey.currentContext;
      return context != null && context.mounted && await askToAllowPc(context, pcName);
    };
  await connection.start();

  runApp(MyApp(localeController: localeController, connection: connection));
}

class MyApp extends StatelessWidget {
  const MyApp({super.key, required this.localeController, required this.connection});

  final LocaleController localeController;
  final ConnectionService connection;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      // The connected PC can change the phone's look, so rebuild on its changes too.
      listenable: Listenable.merge([localeController, connection]),
      builder: (context, _) {
        final (light, dark, mode) = _themes();
        return MaterialApp(
          navigatorKey: navigatorKey,
          // The debug ribbon would sit on the settings gear in the top-right corner.
          debugShowCheckedModeBanner: false,
          onGenerateTitle: (context) => AppLocalizations.of(context).appTitle,
          locale: localeController.locale,
          localizationsDelegates: const [
            AppLocalizations.delegate,
            // material_ui's own delegates (Material, Cupertino and Widgets strings).
            ...GlobalMaterialLocalizations.delegates,
          ],
          supportedLocales: AppLocalizations.supportedLocales,
          theme: light,
          darkTheme: dark,
          themeMode: mode,
          // Above every screen, so the PC hears about turns on any of them.
          builder: (context, child) => _OrientationReporter(connection: connection, child: child!),
          home: Dashboard(localeController: localeController, connection: connection),
        );
      },
    );
  }

  /// The phone's own light/dark until a PC sends a theme; then exactly what the PC chose.
  (ThemeData, ThemeData, ThemeMode) _themes() {
    final pc = connection.theme;
    if (pc == null) return (AppTheme.light, AppTheme.dark, ThemeMode.system);
    var theme = pc.brightness == Brightness.dark ? AppTheme.dark : AppTheme.light;
    if (pc.background case final background?) theme = AppTheme.withBackground(theme, background);
    return (theme, theme, pc.brightness == Brightness.dark ? ThemeMode.dark : ThemeMode.light);
  }
}

/// Tells the connection how the phone is held whenever that changes (the phone turns with its sensor).
class _OrientationReporter extends StatefulWidget {
  const _OrientationReporter({required this.connection, required this.child});

  final ConnectionService connection;
  final Widget child;

  @override
  State<_OrientationReporter> createState() => _OrientationReporterState();
}

class _OrientationReporterState extends State<_OrientationReporter> {
  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    widget.connection.reportOrientation(landscape: MediaQuery.orientationOf(context) == Orientation.landscape);
  }

  @override
  Widget build(BuildContext context) => widget.child;
}
