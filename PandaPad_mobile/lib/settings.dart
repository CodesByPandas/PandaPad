import 'package:material_ui/material_ui.dart';
import 'package:pandapad/core/app_version.dart';
import 'package:pandapad/core/locale_controller.dart';
import 'package:pandapad/l10n/app_localizations.dart';

class Settings extends StatelessWidget {
  const Settings({super.key, required this.localeController});

  final LocaleController localeController;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(listenable: localeController, builder: _build);
  }

  Widget _build(BuildContext context, Widget? _) {
    final l10n = AppLocalizations.of(context);
    final locale = localeController.locale;

    return Scaffold(
      appBar: AppBar(title: Text(l10n.settings)),
      body: SafeArea(
        child: ListView(
          children: [
            ListTile(
              leading: const Icon(Icons.language),
              title: Text(l10n.language),
              subtitle: Text(locale == null ? l10n.systemDefault : LocaleController.languages[locale.languageCode]!),
              onTap: () => _pickLanguage(context),
            ),
            const _AboutTile(),
          ],
        ),
      ),
    );
  }

  Future<void> _pickLanguage(BuildContext context) async {
    final l10n = AppLocalizations.of(context);
    final current = localeController.locale?.languageCode;

    // Each option returns its language code; '' stands for "system default".
    final picked = await showDialog<String>(
      context: context,
      builder: (context) => SimpleDialog(
        title: Text(l10n.language),
        children: [
          _LanguageOption(code: '', label: l10n.systemDefault, selected: current == null),
          for (final MapEntry(key: code, value: name) in LocaleController.languages.entries)
            _LanguageOption(code: code, label: name, selected: current == code),
        ],
      ),
    );

    if (picked == null) return; // dialog dismissed
    await localeController.setLocale(picked.isEmpty ? null : Locale(picked));
  }
}

/// "About PandaPad" with the app's version (from `version:` in pubspec.yaml) underneath. Tapping
/// it shows the version, the GPL notice, and Flutter's list of the licenses of every package the
/// app bundles.
class _AboutTile extends StatelessWidget {
  const _AboutTile();

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return FutureBuilder<String>(
      future: appVersion,
      builder: (context, snapshot) {
        final version = snapshot.data;
        return ListTile(
          leading: const Icon(Icons.info_outline),
          title: Text(MaterialLocalizations.of(context).aboutListTileTitle('PandaPad')),
          subtitle: version == null ? null : Text(l10n.appVersion(version)),
          onTap: () => showAboutDialog(
            context: context,
            applicationName: 'PandaPad',
            applicationVersion: version,
            applicationLegalese: l10n.licenseNotice,
          ),
        );
      },
    );
  }
}

class _LanguageOption extends StatelessWidget {
  const _LanguageOption({required this.code, required this.label, required this.selected});

  final String code;
  final String label;
  final bool selected;

  @override
  Widget build(BuildContext context) {
    return ListTile(
      title: Text(label),
      trailing: selected ? Icon(Icons.check, color: Theme.of(context).colorScheme.primary) : null,
      onTap: () => Navigator.pop(context, code),
    );
  }
}
