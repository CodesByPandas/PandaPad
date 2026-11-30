import 'dart:convert';
import 'dart:typed_data';
import 'dart:ui' show Color;

/// The key layout the PC sends (docs/protocol.md, "Key layout"). The phone only draws it.
class PadLayout {
  const PadLayout({required this.layers, this.columns = defaultColumns, this.rows = defaultRows});

  /// The standard grid, 3×4 upright, for a PC that doesn't send a size.
  static const int defaultColumns = 3;
  static const int defaultRows = 4;

  /// The grid sizes the PC may choose (Pro): 2–5 columns, 2–8 rows, upright.
  static const int minColumns = 2;
  static const int maxColumns = 5;
  static const int minRows = 2;
  static const int maxRows = 8;

  /// The key grid as the phone is held upright: [columns] across, [rows] down. Held sideways,
  /// the phone swaps them (3×4 becomes 4×3).
  final int columns;
  final int rows;

  /// Keys per layer, row by row.
  int get slotCount => columns * rows;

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
    // A size out of the limits is brought within them, so a malformed message can't break the grid.
    final columns = _size(json['columns'], defaultColumns, minColumns, maxColumns);
    final rows = _size(json['rows'], defaultRows, minRows, maxRows);
    final parsed = [
      for (final layer in layers)
        if (layer is Map<String, dynamic>) PadLayer.fromJson(layer, columns * rows),
    ];
    return parsed.isEmpty ? null : PadLayout(layers: parsed, columns: columns, rows: rows);
  }

  static int _size(Object? value, int fallback, int min, int max) => value is int ? value.clamp(min, max) : fallback;
}

class PadLayer {
  const PadLayer({required this.name, required this.buttons, this.isApp = false});

  /// Empty means "Layer N". For an app layer, the app's name.
  final String name;

  /// An app layer: shown by itself while its app is in front on the PC, not with the arrows.
  final bool isApp;

  /// Exactly [PadLayout.slotCount] slots, row by row; null is an empty slot.
  final List<PadButton?> buttons;

  factory PadLayer.fromJson(Map<String, dynamic> json, int slotCount) {
    final raw = json['buttons'] is List ? json['buttons'] as List : const [];
    return PadLayer(
      name: json['name'] is String ? json['name'] as String : '',
      isApp: json['app'] == true,
      // Pad or cut to the grid's size, so a malformed message can't break the grid.
      buttons: List.generate(slotCount, (i) {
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
