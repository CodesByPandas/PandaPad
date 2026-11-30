// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Spanish Castilian (`es`).
class AppLocalizationsEs extends AppLocalizations {
  AppLocalizationsEs([String locale = 'es']) : super(locale);

  @override
  String get appTitle => 'PandaPad';

  @override
  String layerTitle(int number) {
    return 'Capa $number';
  }

  @override
  String get previousLayer => 'Capa anterior';

  @override
  String get nextLayer => 'Capa siguiente';

  @override
  String get settings => 'Ajustes';

  @override
  String get emptyButton => 'Botón vacío';

  @override
  String get language => 'Idioma';

  @override
  String get systemDefault => 'Predeterminado del sistema';

  @override
  String connectedTo(String name) {
    return 'Conectado a $name';
  }

  @override
  String get waitingForComputer => 'Esperando un ordenador…';

  @override
  String get connectionUnavailable => 'No se puede acceder a la red';

  @override
  String disconnectTitle(String name) {
    return '¿Desconectar de $name?';
  }

  @override
  String get cancel => 'Cancelar';

  @override
  String get disconnect => 'Desconectar';

  @override
  String allowPcTitle(String name) {
    return '¿Permitir que $name se conecte?';
  }

  @override
  String get allowPcBody =>
      'Este ordenador podrá cambiar tus botones y recibir tus toques. No te lo volveremos a preguntar para este ordenador.';

  @override
  String get allow => 'Permitir';

  @override
  String get deny => 'Denegar';

  @override
  String get setUpOnDesktop =>
      'Esta capa se configura en PandaPad en tu ordenador. Ábrelo allí para añadir botones.';

  @override
  String get noLayoutTitle => 'Aún no hay distribución de teclas';

  @override
  String get noLayoutBody =>
      'Abre PandaPad en tu ordenador para configurar tus distribuciones de teclas. Aparecerán aquí en cuanto tu ordenador las envíe.';

  @override
  String get licenseNotice =>
      'PandaPad es software libre bajo la GNU General Public License v3.0 y se ofrece sin ninguna garantía. Puedes compartirlo y modificarlo según esa licencia.';

  @override
  String appVersion(String version) {
    return 'Versión $version';
  }
}
