# Building and contributing

PandaPad has two apps that work together. For what PandaPad does, see the [README](README.md).

| Folder | What it is |
| --- | --- |
| `PandaPad_windows/` | The PC app: Windows, C# with WPF and [WPF-UI](https://github.com/lepoco/wpfui). Sets up the keys and runs what they do. |
| `PandaPad_mobile/` | The phone app: Flutter, Android and iOS. Shows the keys and tells the PC which one was tapped. |

## How it works, briefly

- The phone runs a small WebSocket server and announces itself on the local network (mDNS, `_pandapad._tcp`) while the app is open. The PC lists the phones it finds, the user picks one, and the PC connects. The phone asks once whether to allow that PC.
- The PC owns everything: layers, keys, icons, the phone's theme. Each phone has its own layout in `%AppData%\PandaPad\layouts\` on the PC.
- The phone keeps nothing of its own: it draws what the PC sends. When a key is tapped, the phone sends `tap {layer, button}`, and the PC looks up and runs what that key does.
- How the two talk is described in [docs/protocol.md](docs/protocol.md). A change there usually means changing both apps.

## Translations

Both apps are in five languages: English, Greek, Italian, Spanish and German. When you add a text, add it in all five:

- PC: the `PandaPad_windows/src/PandaPad/Resources/Strings*.resx` files.
- Phone: the `PandaPad_mobile/lib/l10n/app_*.arb` files. The `app_localizations*.dart` files are generated; don't edit them by hand.

## The Windows app (`PandaPad_windows/`)

### What you need

- Windows 10 or 11
- The [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer
- Optional: Visual Studio with the **.NET desktop development** workload

### Build and run

From the `PandaPad_windows` folder:

```powershell
dotnet build PandaPad.sln
dotnet run --project src/PandaPad
```

Or open `PandaPad.sln` in Visual Studio and press F5.

### Project layout

| Folder | What's in it |
| --- | --- |
| `src/PandaPad.Engine/` | Everything that isn't UI (no WPF): finding and connecting to phones (`Connection/`), key layouts and import/export (`Layout/`), what keys do (`Actions/`, `Commands/`, `Macros/`), updates from GitHub (`Updates/`) |
| `src/PandaPad/` | The WPF app: pages, dialogs, services, translations (`Resources/Strings*.resx`) |

### Making a release

One self-contained `PandaPad.exe` that runs on any 64-bit Windows 10/11 PC, with nothing to install. There are two: one for Intel/AMD PCs (x64) and one for Windows on ARM (native ARM64). From the `PandaPad_windows` folder:

```powershell
dotnet publish src/PandaPad/PandaPad.csproj -p:PublishProfile=Release-win-x64
dotnet publish src/PandaPad/PandaPad.csproj -p:PublishProfile=Release-win-arm64
```

The files land in `PandaPad_windows\publish\win-x64\` and `publish\win-arm64\` (not committed). In Visual Studio: right-click **PandaPad** → **Publish** → **Release-win-x64** or **Release-win-arm64**. The ARM64 build is made on any PC; running it needs an ARM PC. The version is `<Version>` in `src/PandaPad/PandaPad.csproj`.

Both profiles build the **official release**: they set `OfficialBuild=true`, so the app updates itself from the GitHub releases (see below). A build from source, or from Visual Studio, doesn't.

Every feature is free for everyone. Donations on [Ko-fi](https://ko-fi.com/codesbypandas) are welcome but unlock nothing.

## The phone app (`PandaPad_mobile/`)

### What you need

- The [Flutter SDK](https://docs.flutter.dev/get-started/install) (Dart 3.14 or newer)
- Android Studio for Android, Xcode on a Mac for iOS
- A PC running PandaPad for Windows to connect to

### Build and run

From the `PandaPad_mobile` folder:

```powershell
flutter pub get
flutter run
```

Changes to the Android manifest, iOS `Info.plist` or new plugins need a full `flutter run`, not a hot reload.

Before sending changes:

```powershell
flutter analyze
dart format --line-length 120 lib
```

`flutter analyze` must report no issues.

### Project layout

| Path | What's in it |
| --- | --- |
| `lib/main.dart` | Startup, theme, language, rotation |
| `lib/dashboard.dart` | The main screen: top bar (connection, version, layers, settings) and the key grid |
| `lib/settings.dart` | Language, and About (version, license) |
| `lib/connection/` | The WebSocket server, the mDNS announcement, allowing a PC |
| `lib/layout/` | The layout and theme the PC sends, and the key icons (they must match the PC's `KeyCatalog.cs`) |
| `lib/core/` | Colors, theme, sizes, language, app version |
| `lib/l10n/` | Translations (ARB files) |

### Code rules

- Import `package:material_ui/material_ui.dart`, not `package:flutter/material.dart`.
- Every text goes through `AppLocalizations`.
- Sizes and spacing go in `AppNumbers`, colors come from the brand palette in `AppColors`.

### Making a release APK and App Bundle

From the `PandaPad_mobile` folder:

```powershell
flutter build apk --release
flutter build appbundle --release
```

The APK (for the GitHub release, installed directly) lands in `build\app\outputs\flutter-apk\app-release.apk`; for a release it's named `PandaPad-Signed-PlayStore.apk`. The App Bundle (for Google Play, which makes the APKs for each phone from it) lands in `build\app\outputs\bundle\release\app-release.aab`; for a release it's named `PandaPad-Signed-PlayStore.aab`. The version is `version:` in `pubspec.yaml` (`1.0.0+1`: the name, then the build number, which must go up with every release).

#### Release signing

Android only installs an update over an older version when both are signed with the same key. So every official APK is signed with one release key, which the maintainer keeps outside the repository (never committed). Without it, release builds fall back to Flutter's debug key: fine for trying things out, never for a release (`release.ps1` refuses).

One-time setup (the maintainer):

1. Make the keystore in the repository's `keys/` folder, which `.gitignore` keeps out of git entirely. `keytool` asks for the passwords and your name; choose strong passwords and keep them in a password manager. From the repository root:

   ```powershell
   keytool -genkeypair -v -keystore keys\pandapad-release.jks -storetype JKS -keyalg RSA -keysize 2048 -validity 10000 -alias pandapad
   ```

   (`keytool` comes with Android Studio: `C:\Program Files\Android\Android Studio\jbr\bin\keytool.exe`.)
2. Copy `PandaPad_mobile/android/key.properties.example` to `key.properties` in the same folder and fill in the passwords. Its `storeFile` already points to `keys/pandapad-release.jks` (as `../../../keys/…`, relative to `android/app/`).
3. **Back up the keystore and the passwords** somewhere safe and separate (e.g. an encrypted USB stick). If they're lost, no future APK can update the installed app.

From then on `flutter build apk --release` and `release.ps1` sign with it. For Google Play, upload with **Play App Signing** (the default): this key becomes your upload key and Google signs what it delivers. Note that Play-installed and GitHub-downloaded copies are then signed differently, so a user can't switch between the two without uninstalling first.

### Making a release for iPhone and iPad (on a Mac)

iOS apps can only be built on a Mac with Xcode. After `release.ps1` has set the new version (on Windows), on the Mac, from the repository root:

```bash
./release-ios.sh
```

It runs `flutter clean` and `flutter build ios --release` in `PandaPad_mobile`, and shows the version it built. (The first time: `chmod +x release-ios.sh`, or run it as `bash release-ios.sh`.) Then upload to App Store Connect from Xcode (**Product → Archive**). Nothing Apple-related goes on the GitHub releases: iPhones only install apps from the App Store or TestFlight.
 

### Store screenshots

From the `PandaPad_mobile` folder:

```powershell
flutter test tool/store_screenshots_test.dart
```

It runs the real phone app off-screen with the demo layout (`docs/demo/PandaPad demo 5x8.pandapad`) and saves screenshots at the sizes the stores ask for, in `docs/store-screenshots/` (not committed): Google Play phone (1080×1920), App Store iPhone 6.9" (1320×2868), iPhone 6.3" (1206×2622) and iPad 13" (2064×2752), each upright and sideways, light, dark and with a custom background. To change what's shown, edit the demo layout (import it on the PC, change it, export it again) or the list of shots at the top of the tool.

## Making a GitHub release

Both apps are released together, with the same version number. From the repository root:

```powershell
.\release.ps1
```

It shows both apps' current versions, asks for the new one (for example `1.0.1`; or pass it: `.\release.ps1 1.0.1`), writes it into `PandaPad.csproj` and `pubspec.yaml` (raising the phone's build number by one), cleans the previous release builds and builds both apps from scratch (the PC app twice: x64 and ARM64), and puts `PandaPad.exe`, `PandaPad-arm64.exe`, `PandaPad-Signed-PlayStore.apk` and `PandaPad-Signed-PlayStore.aab` in `release\<version>\` (not committed). Each file for GitHub gets an MD5 checksum file next to it (`PandaPad.exe.md5` and so on, in the usual `<hash>  <name>` form, so `md5sum -c PandaPad.exe.md5` checks a download). Then:

1. Commit the version change.
2. On GitHub: **Releases → Draft a new release**, tag `v1.0.1`, attach the six GitHub files (`PandaPad.exe`, `PandaPad-arm64.exe`, `PandaPad-Signed-PlayStore.apk` and their `.md5` files), **Publish release**.
3. On Google Play: upload `PandaPad-Signed-PlayStore.aab` in the Play Console, as a new release in the testing or production track. Not on GitHub: phones can't install an `.aab` directly.

Always name the files `PandaPad.exe`, `PandaPad-arm64.exe` and `PandaPad-Signed-PlayStore.apk`, without the version (`release.ps1` does this): the version is the release's tag. Because the PC app updates itself in place, a version in the file name would soon be wrong, and renaming the file would break shortcuts, taskbar pins and "Start with the computer". The README's download link points to the latest release, where users pick them.

**The PC app updates itself from these releases.** The official `PandaPad.exe` checks the latest release on GitHub about 30 seconds after it starts, and when asked in Settings → Updates. If the release's tag (`v1.0.2`) is newer and it has a `PandaPad.exe`, PandaPad asks the user, downloads it, checks the size and the SHA-256 GitHub lists for it, swaps it in and restarts. So:

- The tag must be `v` + the version (`v1.0.2`), and the `.exe` must be named exactly `PandaPad.exe` (older releases' `PandaPad-<version>.exe` is accepted too). Otherwise nobody is offered the update.
- ARM PCs get `PandaPad-arm64.exe`, or `PandaPad.exe` (run emulated) when a release has no ARM file. The updater goes by the PC's processor, so someone who downloaded the x64 file on an ARM laptop moves to the native one with the next update. Intel/AMD PCs never get the ARM file.
- Drafts and pre-releases are skipped: publish as a pre-release to test without offering it to everyone.
- Builds from source never update themselves. The code is in `PandaPad.Engine/Updates/Updater.cs` (GitHub, download, swap) and `src/PandaPad/Services/AppUpdates.cs` (when to check, the questions, restart).

## Pull requests

- Keep changes small and focused, and describe what they're for.
- Commit messages: `area: Summary`, for example `buttons: Support drag-n-drop` or `dashboard: Support apps buttons`.
- By contributing, you agree that your contribution is licensed under the [GPL-3.0](LICENSE), like the rest of PandaPad.
