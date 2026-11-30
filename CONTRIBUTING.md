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

A build from source has **all Pro features on**. Only the official release asks for a supporter key (see below).

### Project layout

| Folder | What's in it |
| --- | --- |
| `src/PandaPad.Engine/` | Everything that isn't UI (no WPF): finding and connecting to phones (`Connection/`), key layouts and import/export (`Layout/`), what keys do (`Actions/`, `Commands/`, `Macros/`), supporter keys (`Licensing/`) |
| `src/PandaPad/` | The WPF app: pages, dialogs, services, translations (`Resources/Strings*.resx`) |
| `tools/PandaPad.KeyGen/` | The maintainer's tool for supporter keys |

### Making a release

One self-contained `PandaPad.exe` that runs on any 64-bit Windows 10/11 PC, with nothing to install. There are two: one for Intel/AMD PCs (x64) and one for Windows on ARM (native ARM64). From the `PandaPad_windows` folder:

```powershell
dotnet publish src/PandaPad/PandaPad.csproj -p:PublishProfile=Release-win-x64
dotnet publish src/PandaPad/PandaPad.csproj -p:PublishProfile=Release-win-arm64
```

The files land in `PandaPad_windows\publish\win-x64\` and `publish\win-arm64\` (not committed). In Visual Studio: right-click **PandaPad** → **Publish** → **Release-win-x64** or **Release-win-arm64**. The ARM64 build is made on any PC; running it needs an ARM PC. The version is `<Version>` in `src/PandaPad/PandaPad.csproj`.

Both profiles build the **official release**: it sets `OfficialBuild=true`, so Pro asks for a supporter key.

### Pro and supporter keys

PandaPad is free and open source. People who [buy a beer on Ko-fi](https://ko-fi.com/codesbypandas) get a supporter key that unlocks Pro in the official release. Anyone who builds from source gets Pro for free, on purpose.

- A key looks like `PP1-<data>.<signature>`: a name and a date, signed with the maintainer's private key (ECDSA P-256). The app checks it offline with the public key in `src/PandaPad/Services/ProLicense.cs`.
- Only the holder of the private key can make keys that the official release accepts. The private key is never in this repository.
- The maintainer makes keys with `dotnet run --project tools/PandaPad.KeyGen -- issue "Name"` (from the `PandaPad_windows` folder). The tool finds the private key file, or asks for it with a file picker.
- If you publish your own fork, make your own key pair (`init --new`) and put your public key in `ProLicense.cs`.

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

### Making a release APK

From the `PandaPad_mobile` folder:

```powershell
flutter build apk --release
```

The APK lands in `build\app\outputs\flutter-apk\app-release.apk`. For a release it's named `PandaPad.apk`. The version is `version:` in `pubspec.yaml` (`1.0.0+1`: the name, then the build number, which must go up with every release).

Android only installs an update over an older version when both are signed with the same key. Release builds must therefore always be signed with the same release key (kept outside the repository, never committed).

## Making a GitHub release

Both apps are released together, with the same version number. From the repository root:

```powershell
.\release.ps1
```

It shows both apps' current versions, asks for the new one (for example `1.0.1`; or pass it: `.\release.ps1 1.0.1`), writes it into `PandaPad.csproj` and `pubspec.yaml` (raising the phone's build number by one), cleans the previous release builds and builds both apps from scratch (the PC app twice: x64 and ARM64), and puts `PandaPad.exe`, `PandaPad-arm64.exe` and `PandaPad.apk` in `release\<version>\` (not committed), each with an MD5 checksum file next to it (`PandaPad.exe.md5` and so on, in the usual `<hash>  <name>` form, so `md5sum -c PandaPad.exe.md5` checks a download). Then:

1. Commit the version change.
2. On GitHub: **Releases → Draft a new release**, tag `v1.0.1`, attach all six files (`PandaPad.exe`, `PandaPad-arm64.exe`, `PandaPad.apk` and their `.md5` files), **Publish release**.

Always name the files `PandaPad.exe`, `PandaPad-arm64.exe` and `PandaPad.apk`, without the version (`release.ps1` does this): the version is the release's tag. Because the PC app updates itself in place, a version in the file name would soon be wrong, and renaming the file would break shortcuts, taskbar pins and "Start with the computer". The README's download link points to the latest release, where users pick them.

**The PC app updates itself from these releases.** The official `PandaPad.exe` checks the latest release on GitHub about 30 seconds after it starts, and when asked in Settings → Updates. If the release's tag (`v1.0.2`) is newer and it has a `PandaPad.exe`, PandaPad asks the user, downloads it, checks the size and the SHA-256 GitHub lists for it, swaps it in and restarts. So:

- The tag must be `v` + the version (`v1.0.2`), and the `.exe` must be named exactly `PandaPad.exe` (older releases' `PandaPad-<version>.exe` is accepted too). Otherwise nobody is offered the update.
- ARM PCs get `PandaPad-arm64.exe`, or `PandaPad.exe` (run emulated) when a release has no ARM file. The updater goes by the PC's processor, so someone who downloaded the x64 file on an ARM laptop moves to the native one with the next update. Intel/AMD PCs never get the ARM file.
- Drafts and pre-releases are skipped: publish as a pre-release to test without offering it to everyone.
- Builds from source never update themselves. The code is in `PandaPad.Engine/Updates/Updater.cs` (GitHub, download, swap) and `src/PandaPad/Services/AppUpdates.cs` (when to check, the questions, restart).

## Pull requests

- Keep changes small and focused, and describe what they're for.
- Commit messages: `area: Summary`, for example `buttons: Support drag-n-drop` or `dashboard: Support apps buttons`.
- By contributing, you agree that your contribution is licensed under the [GPL-3.0](LICENSE), like the rest of PandaPad.
