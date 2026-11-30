import 'package:material_ui/material_ui.dart';
import 'package:pandapad/connection/connection_service.dart';
import 'package:pandapad/l10n/app_localizations.dart';

/// The connection status for the top bar. Connected: just a pulsing green dot (the PC's name is
/// in the tooltip, and tapping offers to disconnect). Otherwise: a dot and a short text.
class ConnectionIndicator extends StatelessWidget {
  const ConnectionIndicator({super.key, required this.connection, required this.maxWidth});

  final ConnectionService connection;

  /// Room the text may take; the PC's name is cut with "…" beyond it.
  final double maxWidth;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: connection,
      builder: (context, _) {
        final l10n = AppLocalizations.of(context);
        final colors = Theme.of(context).colorScheme;
        final pcName = connection.pc?.name ?? '';
        final (dot, text, tooltip) = switch (connection.status) {
          LinkStatus.connected => (colors.primary, pcName, l10n.connectedTo(pcName)),
          LinkStatus.waiting ||
          LinkStatus.starting => (colors.outline, l10n.waitingForComputer, l10n.waitingForComputer),
          LinkStatus.unavailable => (colors.error, l10n.connectionUnavailable, l10n.connectionUnavailable),
        };

        if (connection.status == LinkStatus.connected) {
          return Tooltip(
            message: tooltip,
            child: InkResponse(
              radius: 22,
              onTap: () => _confirmDisconnect(context),
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: _PulsingDot(color: dot),
              ),
            ),
          );
        }

        return Tooltip(
          message: tooltip,
          child: InkWell(
            borderRadius: BorderRadius.circular(8),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
              child: ConstrainedBox(
                constraints: BoxConstraints(maxWidth: maxWidth),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(Icons.circle, size: 10, color: dot),
                    const SizedBox(width: 6),
                    Flexible(
                      child: Text(
                        text,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ),
        );
      },
    );
  }

  Future<void> _confirmDisconnect(BuildContext context) async {
    final l10n = AppLocalizations.of(context);
    final yes = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.disconnectTitle(connection.pc?.name ?? '')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: Text(l10n.disconnect)),
        ],
      ),
    );
    if (yes == true) await connection.disconnect();
  }
}

/// A "live" dot: a solid dot with a ring that grows and fades, over and over.
/// Holds still when the system asks for reduced motion.
class _PulsingDot extends StatefulWidget {
  const _PulsingDot({required this.color});

  final Color color;

  static const double size = 14;

  @override
  State<_PulsingDot> createState() => _PulsingDotState();
}

class _PulsingDotState extends State<_PulsingDot> with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 1400),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _pulse.stop();
    } else if (!_pulse.isAnimating) {
      _pulse.repeat();
    }
  }

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    const size = _PulsingDot.size;
    return SizedBox.square(
      dimension: size,
      child: AnimatedBuilder(
        animation: _pulse,
        builder: (context, child) {
          final t = Curves.easeOut.transform(_pulse.value);
          return Stack(
            clipBehavior: Clip.none,
            alignment: Alignment.center,
            children: [
              // The ring: from the dot's size to about twice it, fading out.
              Transform.scale(
                scale: 1 + t * 1.2,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    color: widget.color.withValues(alpha: 0.45 * (1 - t)),
                  ),
                  child: const SizedBox.square(dimension: size),
                ),
              ),
              child!,
            ],
          );
        },
        child: DecoratedBox(
          decoration: BoxDecoration(shape: BoxShape.circle, color: widget.color),
          child: const SizedBox.square(dimension: size),
        ),
      ),
    );
  }
}

/// Asks whether a PC this phone has never seen may connect.
Future<bool> askToAllowPc(BuildContext context, String pcName) async {
  final l10n = AppLocalizations.of(context);
  final allowed = await showDialog<bool>(
    context: context,
    barrierDismissible: false,
    builder: (context) => AlertDialog(
      icon: const Icon(Icons.computer),
      title: Text(l10n.allowPcTitle(pcName)),
      content: Text(l10n.allowPcBody),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: Text(l10n.deny)),
        FilledButton(onPressed: () => Navigator.pop(context, true), child: Text(l10n.allow)),
      ],
    ),
  );
  return allowed ?? false;
}
