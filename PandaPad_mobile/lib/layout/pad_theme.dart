import 'dart:ui' show Brightness, Color;

/// How the phone looks, as chosen on the PC (docs/protocol.md, "theme").
/// The PC sends it already resolved: light or dark, plus an optional background color.
class PadTheme {
  const PadTheme({required this.brightness, this.background});

  final Brightness brightness;

  /// Null means the theme's own background for [brightness].
  final Color? background;

  static PadTheme? fromJson(Map<String, dynamic> json) {
    final brightness = switch (json['brightness']) {
      'dark' => Brightness.dark,
      'light' => Brightness.light,
      _ => null,
    };
    if (brightness == null) return null;
    return PadTheme(brightness: brightness, background: _parseColor(json['background']));
  }

  static Color? _parseColor(Object? value) {
    if (value is! String) return null;
    final hex = value.startsWith('#') ? value.substring(1) : value;
    final rgb = hex.length == 6 ? int.tryParse(hex, radix: 16) : null;
    return rgb == null ? null : Color(0xFF000000 | rgb);
  }
}
