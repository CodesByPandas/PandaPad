import 'package:material_ui/material_ui.dart';
import 'package:package_info_plus/package_info_plus.dart';

/// The app's version, from `version:` in pubspec.yaml ("1.0.0" of "1.0.0+1"). Read once: it
/// doesn't change while the app runs.
final Future<String> appVersion = PackageInfo.fromPlatform().then((info) => info.version);

/// The version in small, quiet text ("v1.0.0"), shown next to the connection dot.
class AppVersionLabel extends StatelessWidget {
  const AppVersionLabel({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return FutureBuilder<String>(
      future: appVersion,
      builder: (context, snapshot) => Text(
        snapshot.hasData ? 'v${snapshot.data}' : '',
        maxLines: 1,
        style: theme.textTheme.labelSmall?.copyWith(color: theme.colorScheme.onSurfaceVariant),
      ),
    );
  }
}
