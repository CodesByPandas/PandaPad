[![Buy me a beer on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/codesbypandas) [![Donate with PayPal](https://img.shields.io/badge/Donate-PayPal-00457C?style=for-the-badge&logo=paypal&logoColor=white)](https://paypal.me/CodesBypandas)

# 🐼 PandaPad

**Turn your phone into a control panel for your PC.**

PandaPad puts a grid of big buttons on your phone. Tap one, and your PC does the job: opens an app or a website, brings up the window you need, presses a shortcut, types a text you use all the time, or controls your music.

No extra hardware to buy. Your phone is the controller.

![PandaPad: set up the buttons on your PC, tap them on your phone](docs/screenshots/buttons.png)

PandaPad has two parts that work together:

- **PandaPad for Windows**, on your PC. Here you set up the buttons, and it carries them out when you tap them.
- **PandaPad for your phone.** That's where the buttons show up.

## What you need

- A PC with **Windows 10 or 11** (64-bit, Intel/AMD or ARM)
- An **Android** phone (iPhone: coming soon)
- Both on the **same Wi-Fi**

## Get it

Both apps are free. Download them from the [latest release](https://github.com/CodesByPandas/pandapad/releases/latest):

- **PC: `PandaPad.exe`.** (On a Windows on ARM laptop, like a Snapdragon one, take **`PandaPad-arm64.exe`** instead.) There's nothing to install: it's a single file that runs on its own. The first time, Windows may show *"Windows protected your PC"*. That's because PandaPad is a small free app without a paid certificate. Click **More info → Run anyway**. From then on PandaPad starts with Windows and waits quietly in the tray (you can turn that off in Settings). When a new version comes out, PandaPad asks whether to update, then downloads it and restarts by itself (or check any time in **Settings → Updates**).
- **Android phone: `PandaPad-Signed-PlayStore.apk`.** Open it on your phone. Android asks whether your browser (or file manager) may install apps: allow it, then install.
- **Google Play and the App Store:** coming soon.

## Set it up

1. **Run PandaPad on your PC** and **open PandaPad on your phone.**
2. On the PC, go to **Devices** and pick your phone. **Allow** it on the phone (only the first time).
3. Go to **Buttons**, pick a key and choose **Add macro…**. It shows up on your phone right away. Start tapping.

Turn the phone sideways for a wider grid (4×3 instead of 3×4), and use the arrows at the top to switch between layers. The button editor on your PC turns with your phone in real time, so what you set up always looks exactly like what you see on the phone.

## What can a button do?

Each button does one thing. On the PC, pick a key and choose **Add macro…** to pick what it does:

| Macro | What it does | For example |
| --- | --- | --- |
| 🚀 **Open an app** | Starts any app from your Start menu, or a program you browse for | Outlook, Teams, Excel, Spotify |
| 🌐 **Open a website** | Opens a web page in your browser | Your calendar, your company's intranet |
| 🪟 **Switch to an app** | Brings an app that's already open to the front (and restores it if it's minimized) | Jump back to Outlook from anywhere |
| ⌨️ **Press a shortcut** | Presses any key combination for you, including ones with the Windows key | Ctrl+N (new email), Win+Shift+S (screenshot), Win+L (lock the PC), Win+D (show the desktop) |
| ✍️ **Type text** | Types a text into the app in front, in any language, even several lines | Your email signature, your address, a reply you send every day |
| 🎵 **Media and sound** | Play / pause, next track, previous track, volume up, volume down, mute / unmute | Pause the music when the phone rings |
| 📄 **Open a file** | Opens a file with its usual app | Your weekly report, a price list |
| 📁 **Open a folder** | Opens a folder in File Explorer | Documents, Downloads, a project folder |

Every button gets its own label, icon and color. Buttons that open or switch to an app show that app's own icon. You can export a phone's setup to a file and import it on another phone.

## More ways to set it up

- **App layers.** Give an app its own layer of buttons, for example Excel or Outlook. While that app is in front on your PC, your phone switches to its buttons by itself. Switch to another app, and your phone goes back to your other layers.
- **Buttons on every layer.** Turn on **Show on every layer** for a button you always want at hand, like mute or lock the PC. It stays in the same spot on all your layers, app layers too.
- **Grid size.** Choose how many buttons your phone shows: from 2 to 5 across and 2 to 8 down (3×4 as standard). Fewer, bigger buttons, or up to 40 on one layer.

**Coming soon:** several actions in a row on one button, for example *"switch to Outlook → new email → type my signature"*, and scripts for power users. See the [roadmap](ROADMAP.md).

## Screenshots

**More layers.** Each phone gets up to 3 layers of 12 buttons. Switch between them with the arrows at the top of the phone.

![Layer 2 with media keys and apps](docs/screenshots/buttons-layer-2.png)

**Your phone, your colors.** Follow the light or dark mode of Windows, or pick any background color.

![Mobile theme with a custom background color](docs/screenshots/mobile-theme.png)

**Connecting is easy.** Pick your phone on the PC, allow it once on the phone, done.

![The Devices page with a connected phone](docs/screenshots/devices.png)

## Who is it for?

- **Office and remote workers** who jump between email, chat, calendar and documents all day
- **Anyone who types the same things** over and over
- **People who can never remember shortcuts** (or just don't like them)
- **Anyone** who wants their PC to do things with one tap

## Why PandaPad?

- **Free and open source.** No ads, no account, no subscription.
- **Easy.** If you can arrange apps on your phone, you can set up PandaPad.
- **Private.** Your phone talks directly to your PC on your home network, and nothing goes through the internet.
- **Speaks your language:** English, Greek, Italian, Spanish and German.

## What's next

An iPhone app, PandaPad for macOS and Linux, buttons that flash to show they worked, and more. See the [roadmap](ROADMAP.md).

## Support PandaPad

PandaPad is free and open source, with every feature for everyone. If it saves you time, [buy us a beer on Ko-fi](https://ko-fi.com/codesbypandas) 🍺 or [donate with PayPal](https://paypal.me/CodesBypandas). It's a thank-you that helps keep PandaPad going; it doesn't unlock anything, because everything is already yours.

## License

PandaPad is free software under the [GNU General Public License v3.0](LICENSE). Want to build it yourself or help out? See [CONTRIBUTING.md](CONTRIBUTING.md).

See also the [privacy policy](PRIVACY.md) (in short: no accounts, no ads, no tracking, and your buttons stay on your own devices) and the [terms and conditions](TERMS.md).

---

*Your phone. Your buttons. Your PC does the rest.*
