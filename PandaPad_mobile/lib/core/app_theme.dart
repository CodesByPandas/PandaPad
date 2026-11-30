import 'package:material_ui/material_ui.dart';
import 'package:pandapad/core/app_colors.dart';

/// PandaPad light and dark themes, built from the brand palette.
///
/// The keys follow the logo: white keys with black outlines on a gray
/// (light) or black (dark) background, and green for primary actions.
class AppTheme {
  /// Ubuntu, because it covers Greek (Fredoka has no Greek letters).
  static const String fontFamily = 'Ubuntu';

  static ThemeData get light {
    final scheme = ColorScheme.fromSeed(seedColor: AppColors.bambooGreen).copyWith(
      primary: AppColors.bambooGreen,
      onPrimary: AppColors.pandaWhite,
      primaryContainer: AppColors.bambooGreen,
      onPrimaryContainer: AppColors.pandaWhite,
      secondary: AppColors.pandaBlack,
      onSecondary: AppColors.pandaWhite,
      tertiary: AppColors.sweatDropBlue,
      onTertiary: AppColors.pandaBlack,
      surface: AppColors.mistGray,
      onSurface: AppColors.pandaBlack,
      onSurfaceVariant: AppColors.pandaBlack,
      surfaceContainerHighest: AppColors.pandaWhite,
      outline: AppColors.pandaBlack,
    );
    return _build(scheme);
  }

  static ThemeData get dark {
    final scheme = ColorScheme.fromSeed(
      seedColor: AppColors.bambooGreen,
      brightness: Brightness.dark,
    ).copyWith(
      primary: AppColors.bambooGreen,
      onPrimary: AppColors.pandaWhite,
      primaryContainer: AppColors.bambooGreen,
      onPrimaryContainer: AppColors.pandaWhite,
      secondary: AppColors.mistGray,
      onSecondary: AppColors.pandaBlack,
      tertiary: AppColors.sweatDropBlue,
      onTertiary: AppColors.pandaBlack,
      surface: AppColors.pandaBlack,
      onSurface: AppColors.pandaWhite,
      onSurfaceVariant: AppColors.mistGray,
      surfaceContainerHighest: const Color(0xFF2C2C2C),
      outline: AppColors.mistGray,
    );
    return _build(scheme);
  }

  /// [base] with the PC's chosen background (Mobile theme page on the desktop).
  static ThemeData withBackground(ThemeData base, Color background) => base.copyWith(
        scaffoldBackgroundColor: background,
        colorScheme: base.colorScheme.copyWith(surface: background),
        appBarTheme: base.appBarTheme.copyWith(backgroundColor: background),
      );

  static ThemeData _build(ColorScheme scheme) {
    return ThemeData(
      colorScheme: scheme,
      fontFamily: fontFamily,
      scaffoldBackgroundColor: scheme.surface,
      appBarTheme: AppBarTheme(
        backgroundColor: scheme.surface,
        foregroundColor: scheme.onSurface,
        surfaceTintColor: Colors.transparent,
        titleTextStyle: TextStyle(
          fontFamily: fontFamily,
          fontSize: 22,
          fontWeight: FontWeight.w500,
          color: scheme.onSurface,
        ),
      ),
    );
  }
}
