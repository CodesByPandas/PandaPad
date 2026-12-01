import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';
import 'package:pandapad/connection/connection_service.dart';
import 'package:pandapad/connection/connection_widgets.dart';
import 'package:pandapad/core/app_numbers.dart';
import 'package:pandapad/core/app_version.dart';
import 'package:pandapad/core/locale_controller.dart';
import 'package:pandapad/l10n/app_localizations.dart';
import 'package:pandapad/layout/key_icons.dart';
import 'package:pandapad/layout/pad_layout.dart';
import 'package:pandapad/settings.dart';

class Dashboard extends StatefulWidget {
  const Dashboard({super.key, required this.localeController, required this.connection});

  final LocaleController localeController;
  final ConnectionService connection;

  @override
  State<Dashboard> createState() => _DashboardState();
}

class _DashboardState extends State<Dashboard> {
  /// Which normal layer is shown: a position among the layout's normal layers.
  int _layer = 0;

  /// The app layer the PC last asked for, and the one the user left with the arrows: an app
  /// layer stays away until the PC asks for another one (another app came to the front).
  int? _seenAppLayer;
  int? _dismissedAppLayer;

  /// On an app layer, either arrow goes back to the normal layer the user was on.
  void _leaveAppLayer() => setState(() => _dismissedAppLayer = _seenAppLayer);

  void _previousLayer() {
    if (_layer > 0) setState(() => _layer--);
  }

  void _nextLayer(int layerCount) {
    if (_layer < layerCount - 1) setState(() => _layer++);
  }

  void _openSettings() {
    Navigator.push(
      context,
      MaterialPageRoute<void>(builder: (_) => Settings(localeController: widget.localeController)),
    );
  }

  /// Buttons are set up in the desktop app; an empty one can only point there.
  void _onButtonTap(int index) {
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(content: Text(AppLocalizations.of(context).setUpOnDesktop), behavior: SnackBarBehavior.floating),
      );
  }

  @override
  Widget build(BuildContext context) {
    // The phone has no layout of its own: until the PC sends one, it only says where to set it up.
    return ListenableBuilder(
      listenable: widget.connection,
      builder: (context, _) => switch (widget.connection.layout) {
        null => _NoLayout(connection: widget.connection, onOpenSettings: _openSettings),
        final layout => _buildPad(context, layout),
      },
    );
  }

  Widget _buildPad(BuildContext context, PadLayout layout) {
    // A new layout may have fewer layers than the one shown before.
    final normal = layout.normalLayers;
    final position = _layer = _layer.clamp(0, normal.length - 1);
    // The PC says which app layer to show while its app is in front (docs/protocol.md).
    final appLayer = widget.connection.appLayer;
    if (appLayer != _seenAppLayer) {
      _seenAppLayer = appLayer;
      _dismissedAppLayer = null;
    }
    final onAppLayer = appLayer != null && appLayer != _dismissedAppLayer;
    final layer = onAppLayer ? appLayer : normal[position];
    final isPortrait = MediaQuery.orientationOf(context) == Orientation.portrait;
    // The PC sets the grid as the phone is held upright; sideways swaps it (3×4 becomes 4×3).
    final rows = isPortrait ? layout.rows : layout.columns;
    final columns = isPortrait ? layout.columns : layout.rows;
    final l10n = AppLocalizations.of(context);

    final current = layout.layers[layer];
    final grid = _ButtonGrid(
      rows: rows,
      columns: columns,
      buttons: current.buttons,
      onEmptyTap: _onButtonTap,
      onKeyTap: (index) {
        HapticFeedback.lightImpact();
        widget.connection.sendTap(layer, index);
      },
    );

    // One row: connection on the left, layers in the middle, settings on the right.
    // The phone turns with its sensor; the grid follows (3×4 upright, 4×3 sideways).
    return Scaffold(
      appBar: AppBar(
        centerTitle: true,
        // This screen only shows while connected, so the indicator is just the green dot,
        // with the app's version next to it.
        leadingWidth: 96,
        leading: Row(
          children: [
            ConnectionIndicator(connection: widget.connection, maxWidth: 0),
            const Flexible(child: AppVersionLabel()),
          ],
        ),
        actions: [_SettingsButton(onPressed: _openSettings)],
        titleSpacing: 0,
        // Compact arrows, and a title that can shrink with "…": the bar also holds the
        // connection indicator and settings, and must fit a 360 px wide phone held upright.
        // With a single layer there is nothing to switch to, so no title or arrows. An app
        // layer shows its app's name, and the arrows lead back to the normal layers.
        title: normal.length <= 1 && !onAppLayer
            ? null
            : Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  IconButton(
                    visualDensity: VisualDensity.compact,
                    icon: const Icon(Icons.chevron_left),
                    tooltip: l10n.previousLayer,
                    onPressed: onAppLayer ? _leaveAppLayer : (position > 0 ? _previousLayer : null),
                  ),
                  Flexible(
                    child: Text(
                      current.name.isNotEmpty ? current.name : l10n.layerTitle(position + 1),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  IconButton(
                    visualDensity: VisualDensity.compact,
                    icon: const Icon(Icons.chevron_right),
                    tooltip: l10n.nextLayer,
                    onPressed: onAppLayer
                        ? _leaveAppLayer
                        : (position < normal.length - 1 ? () => _nextLayer(normal.length) : null),
                  ),
                ],
              ),
      ),
      body: SafeArea(
        child: Padding(padding: const EdgeInsets.all(AppNumbers.padding / 2), child: grid),
      ),
    );
  }
}

/// Shown until the PC sends a layout: what to do instead of an empty grid.
class _NoLayout extends StatelessWidget {
  const _NoLayout({required this.connection, required this.onOpenSettings});

  final ConnectionService connection;
  final VoidCallback onOpenSettings;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final colors = Theme.of(context).colorScheme;
    final text = Theme.of(context).textTheme;

    return Scaffold(
      appBar: AppBar(
        centerTitle: false,
        titleSpacing: 8,
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            ConnectionIndicator(connection: connection, maxWidth: 240),
            const AppVersionLabel(),
          ],
        ),
        actions: [_SettingsButton(onPressed: onOpenSettings)],
      ),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(AppNumbers.padding),
          child: Column(
            children: [
              Expanded(
                child: Center(
                  child: SingleChildScrollView(
                    child: ConstrainedBox(
                      constraints: const BoxConstraints(maxWidth: 360),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.desktop_windows_outlined, size: 72, color: colors.primary),
                          const SizedBox(height: 16),
                          Text(l10n.noLayoutTitle, style: text.titleLarge, textAlign: TextAlign.center),
                          const SizedBox(height: 8),
                          Text(
                            l10n.noLayoutBody,
                            style: text.bodyMedium?.copyWith(color: colors.onSurfaceVariant),
                            textAlign: TextAlign.center,
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// The gear at the right end of the top bar.
class _SettingsButton extends StatelessWidget {
  const _SettingsButton({required this.onPressed});

  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) => IconButton(
    icon: const Icon(Icons.settings),
    tooltip: AppLocalizations.of(context).settings,
    onPressed: onPressed,
  );
}

class _ButtonGrid extends StatelessWidget {
  const _ButtonGrid({
    required this.rows,
    required this.columns,
    required this.buttons,
    required this.onEmptyTap,
    required this.onKeyTap,
  });

  final int rows;
  final int columns;

  /// The layer's slots, row by row in the current orientation (docs/protocol.md).
  final List<PadButton?> buttons;
  final ValueChanged<int> onEmptyTap;
  final ValueChanged<int> onKeyTap;

  @override
  Widget build(BuildContext context) {
    // Less space between keys when there are many of them (up to 5×8).
    final gap = rows > 4 || columns > 4 ? 8.0 : 12.0;
    return Column(
      children: [
        for (var r = 0; r < rows; r++) ...[
          if (r > 0) SizedBox(height: gap),
          Expanded(
            child: Row(
              children: [
                for (var c = 0; c < columns; c++) ...[
                  if (c > 0) SizedBox(width: gap),
                  Expanded(
                    child: switch (buttons[r * columns + c]) {
                      null => _EmptyButton(onTap: () => onEmptyTap(r * columns + c)),
                      final button => _PadKey(button: button, onTap: () => onKeyTap(r * columns + c)),
                    },
                  ),
                ],
              ],
            ),
          ),
        ],
      ],
    );
  }
}

class _EmptyButton extends StatelessWidget {
  const _EmptyButton({required this.onTap});

  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final colors = Theme.of(context).colorScheme;
    final shape = RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(20),
      side: BorderSide(color: colors.outline, width: 2),
    );

    return Material(
      color: colors.surfaceContainerHighest,
      shape: shape,
      clipBehavior: Clip.antiAlias,
      child: Tooltip(
        message: AppLocalizations.of(context).emptyButton,
        child: InkWell(
          onTap: onTap,
          child: Center(
            // Faded monitor: "nothing here yet, set it up on the computer".
            child: Icon(
              Icons.desktop_windows_outlined,
              size: AppNumbers.buttonIconSize,
              color: colors.onSurfaceVariant.withValues(alpha: 0.35),
            ),
          ),
        ),
      ),
    );
  }
}

/// A key set up on the PC: its color, icon and label.
class _PadKey extends StatelessWidget {
  const _PadKey({required this.button, required this.onTap});

  final PadButton button;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final colors = Theme.of(context).colorScheme;
    final background = button.color ?? colors.surfaceContainerHighest;
    // Black or white text, whichever reads better on the key's color.
    final foreground = button.color == null
        ? colors.onSurface
        : (background.computeLuminance() > 0.45 ? Colors.black : Colors.white);
    final icon = keyIcons[button.icon];

    return Material(
      color: background,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(20),
        side: BorderSide(color: colors.outline, width: 2),
      ),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(6),
          // In a big grid keys are small: the icon and label shrink to fit instead of overflowing.
          child: LayoutBuilder(
            builder: (context, constraints) => Center(
              child: FittedBox(
                fit: BoxFit.scaleDown,
                child: SizedBox(
                  width: constraints.maxWidth,
                  child: _content(foreground, icon, _labelStyle(context, foreground, constraints.maxWidth)),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }

  /// The label's style. In a narrow key a long word ("PowerPoint") would otherwise be broken in
  /// the middle; instead the font gets just small enough for the longest word to fit, so lines
  /// only ever break between words.
  TextStyle _labelStyle(BuildContext context, Color foreground, double width) {
    final style = DefaultTextStyle.of(context).style.merge(TextStyle(color: foreground, fontWeight: FontWeight.w500));
    final size = style.fontSize ?? 14;
    var longest = 0.0;
    for (final word in button.label.split(RegExp(r'\s+'))) {
      if (word.isEmpty) continue;
      final painter = TextPainter(
        text: TextSpan(text: word, style: style),
        textDirection: Directionality.of(context),
        textScaler: MediaQuery.textScalerOf(context),
        maxLines: 1,
      )..layout();
      if (painter.width > longest) longest = painter.width;
      painter.dispose();
    }
    if (longest <= width || longest == 0) return style;
    // A hair smaller than exact, so rounding can't push the word back over the edge.
    return style.copyWith(fontSize: size * width / longest * 0.97);
  }

  Widget _content(Color foreground, IconData? icon, TextStyle labelStyle) => Column(
    mainAxisSize: MainAxisSize.min,
    children: [
      if (button.image case final image?)
        Image.memory(
          image,
          width: AppNumbers.keyImageSize,
          height: AppNumbers.keyImageSize,
          filterQuality: FilterQuality.medium,
          gaplessPlayback: true,
        )
      else if (icon != null)
        Icon(icon, size: AppNumbers.buttonIconSize, color: foreground),
      if ((button.image != null || icon != null) && button.label.isNotEmpty) const SizedBox(height: 4),
      if (button.label.isNotEmpty)
        Text(
          button.label,
          maxLines: 2,
          overflow: TextOverflow.ellipsis,
          textAlign: TextAlign.center,
          style: labelStyle,
        ),
    ],
  );
}
