import 'dart:convert';
import 'dart:typed_data';
import 'dart:ui' show Color;

/// The key layout the PC sends (docs/protocol.md, "Key layout"). The phone only draws it.
class PadLayout {
  const PadLayout({required this.layers});

  /// Keys per layer: 3×4 upright, 4×3 sideways, row by row.
  static const int slotsPerLayer = 12;

  /// Never empty. The normal layers first, then the app layers (see [PadLayer.isApp]).
  final List<PadLayer> layers;

  int get layerCount => layers.length;

  /// The indexes of the normal layers: the ones the arrows switch between. App layers only
  /// show when the PC says their app is in front. Never empty.
  List<int> get normalLayers {
    final normal = [for (var i = 0; i < layers.length; i++) if (!layers[i].isApp) i];
    // A layout of only app layers isn't something the PC sends; show them all rather than nothing.
    return normal.isEmpty ? [for (var i = 0; i < layers.length; i++) i] : normal;
  }

  /// Whether [index] is an app layer of this layout.
  bool isAppLayer(int index) => index >= 0 && index < layers.length && layers[index].isApp;

  /// Reads a `layout` message. Returns null if it has no usable layers.
  static PadLayout? fromJson(Map<String, dynamic> json) {
    final layers = json['layers'];
    if (layers is! List) return null;
    final parsed = [for (final layer in layers) if (layer is Map<String, dynamic>) PadLayer.fromJson(layer)];
    return parsed.isEmpty ? null : PadLayout(layers: parsed);
  }
}

class PadLayer {
  const PadLayer({required this.name, required this.buttons, this.isApp = false});

  /// Empty means "Layer N". For an app layer, the app's name.
  final String name;

  /// An app layer: shown by itself while its app is in front on the PC, not with the arrows.
  final bool isApp;

  /// Exactly [PadLayout.slotsPerLayer] slots; null is an empty slot.
  final List<PadButton?> buttons;

  factory PadLayer.fromJson(Map<String, dynamic> json) {
    final raw = json['buttons'] is List ? json['buttons'] as List : const [];
    return PadLayer(
      name: json['name'] is String ? json['name'] as String : '',
      isApp: json['app'] == true,
      // Pad or cut to 12, so a malformed message can't break the grid.
      buttons: List.generate(PadLayout.slotsPerLayer, (i) {
        final button = i < raw.length ? raw[i] : null;
        return button is Map<String, dynamic> ? PadButton.fromJson(button) : null;
      }),
    );
  }
}

class PadButton {
  const PadButton({required this.label, required this.icon, this.color, this.image});

  final String label;

  /// Icon key from the shared list (key_icons.dart); unknown or empty shows no icon.
  final String icon;

  /// Null means the theme's default key color.
  final Color? color;

  /// A picture shown instead of [icon], e.g. the icon of the app the key opens (PNG bytes).
  final Uint8List? image;

  factory PadButton.fromJson(Map<String, dynamic> json) => PadButton(
        label: json['label'] is String ? json['label'] as String : '',
        icon: json['icon'] is String ? json['icon'] as String : '',
        color: _parseColor(json['color']),
        image: _decodeImage(json['image']),
      );

  /// Decoded once here, not on every rebuild of the key.
  static Uint8List? _decodeImage(Object? value) {
    if (value is! String || value.isEmpty) return null;
    try {
      return base64Decode(value);
    } on FormatException {
      return null;
    }
  }

  static Color? _parseColor(Object? value) {
    if (value is! String) return null;
    final hex = value.startsWith('#') ? value.substring(1) : value;
    final rgb = hex.length == 6 ? int.tryParse(hex, radix: 16) : null;
    return rgb == null ? null : Color(0xFF000000 | rgb);
  }
}
