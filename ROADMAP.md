# PandaPad roadmap

What's planned after the first release. Nothing here has a date yet; the order is roughly the order of importance.

## More platforms

### iPhone app

The phone app is written in Flutter, which also builds for iOS. The code already supports it: rotation, the local network permission and the announcement PandaPad uses to be found (`NSLocalNetworkUsageDescription`, `NSBonjourServices` in `Info.plist`).

What's still needed:

- Building it: iPhone apps can only be built on a **Mac with Xcode**.
- Testing on real iPhones: finding the phone on the network, the "allow this PC" question, rotation, the connection staying alive when the screen turns off.
- Releasing it: iPhones can't install apps from a downloaded file like Android's APK. It needs an **Apple Developer account** (yearly fee), then **TestFlight** for testing and the **App Store** for everyone.

### Desktop app for macOS and Linux

Today's PC app is Windows only (C# with WPF). Plan:

- **The engine is reused.** `PandaPad.Engine` (connecting to phones, layouts, import/export, supporter keys) is plain .NET and runs on macOS and Linux as well.
- **A new cross-platform UI.** WPF only exists on Windows. The likely choice is [Avalonia UI](https://avaloniaui.net/): C#, XAML much like WPF's, and it runs on Windows, macOS and Linux. Once it does everything the WPF app does, one app could serve all three systems.
- **Each system does keys its own way.** What a key does (pressing shortcuts, typing text, media keys, switching to an app, listing installed apps and their icons, starting with the computer, the tray icon) has to be written for each system:
  - **macOS:** keyboard events through Quartz (needs the user's *Accessibility* permission), apps through `NSWorkspace`, start at login, menu bar icon.
  - **Linux:** X11 tools for pressing keys and switching windows. On **Wayland** (the default on many newer systems) programs may not send keys or switch windows the same way, so some keys may be limited there. Apps from `.desktop` files, autostart, tray icon.
- **Releases:** a `.dmg` for macOS (signing and notarization need an Apple Developer account, otherwise macOS warns), and an AppImage or Flatpak for Linux.

## New features

- **Tap feedback:** the PC answers each tap, and the key briefly flashes green (done) or red (didn't work, e.g. the app isn't open) on the phone.
- **Sequential macros (Pro):** several commands in a row on one key, with waits in between ("switch to Outlook → new email → type my signature"). Later also *If/Else* and *Repeat*.
- **Scripts (Pro):** short JavaScript scripts on a key, for power users. They run safely inside PandaPad (sandboxed) and can do everything the other keys can.
- **More layers and keys (Pro).**
- **Live keys:** keys that show a state, like whether the sound is muted.
- **Folders:** a key that opens a group of more keys.
- **Connecting without the automatic search:** a QR code or typing the PC's address, for networks where phones can't be found automatically.
- **Managing trusted computers** on the phone: see and remove the PCs it allowed.

## Releases

- **Google Play** for Android, and the **App Store** for iPhone.
- **An installer and a signed app for Windows,** so Windows no longer shows the "Windows protected your PC" warning.
