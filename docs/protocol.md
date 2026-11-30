# PandaPad phone ↔ PC protocol

How the phone app (`PandaPad_mobile/`) and the PC app (`PandaPad_windows/`) talk to each other. A change here usually means changing both apps.

## Roles

- **Phone** (PandaPad mobile): while the app is open it runs a small WebSocket server and announces itself on the local network.
- **PC** (PandaPad for Windows): lists the phones it can see, and connects to the one the user picks.

The PC starts every connection, and the phone approves it. So a phone only ever talks to a computer its owner said yes to, and a stranger's phone can never make your PC do anything: your PC never accepts incoming connections.

## 1. Discovery (mDNS / DNS-SD, "Bonjour")

The phone registers a service while the app is running:

| Field | Value |
|---|---|
| Type | `_pandapad._tcp` |
| Name | the phone's name, e.g. `Pixel 8` |
| Port | the WebSocket server's port (picked by the OS) |
| TXT `id` | the phone's PandaPad id (random, created on first run, stored) |
| TXT `name` | the phone's name |
| TXT `v` | protocol version, currently `1` |

When the app is closed the service disappears, so the PC only lists phones that are running PandaPad. On iPhone the system pauses apps in the background, so the phone disappears from the list shortly after PandaPad leaves the screen.

The PC browses for `_pandapad._tcp` every few seconds and shows what it finds.

## 2. Connection (WebSocket, JSON text messages)

The PC opens `ws://<phone address>:<port>/` and the two exchange JSON messages. Every message has a `type`.

```
PC                                   Phone
 │ ── hello {id, name, v} ─────────▶ │  known PC id → accept at once
 │                                   │  unknown → ask the user "Allow <PC name> to connect?"
 │ ◀────────── welcome {id, name, v} │  accepted (the PC id is remembered)
 │ ◀──────── rejected {reason}       │  "denied" (user said no), "busy" (already connected to another PC)
 │                                   │  or "version" (incompatible versions); the phone then closes the socket
```

| Message | From | Fields |
|---|---|---|
| `hello` | PC | `id` (the PC's PandaPad id), `name` (computer name), `v` (protocol version) |
| `welcome` | phone | `id`, `name`, `v` |
| `rejected` | phone | `reason`: `denied`, `busy` or `version` |

After `welcome`, both sides show the other device as connected. Either side ends the connection by closing the WebSocket; the other side then shows "not connected" again. Both sides send WebSocket pings, so a phone that leaves the Wi-Fi is noticed within about 10 seconds.

A phone is connected to at most one PC at a time, and a PC to one phone.

## 3. Key layout (PC → phone)

The PC owns the key layout; the phone only draws it. Right after `welcome`, and again after every change saved in the desktop app's Buttons page, the PC sends the whole layout:

```json
{
  "type": "layout",
  "columns": 3,
  "rows": 4,
  "layers": [
    {
      "name": "Stream",
      "buttons": [
        { "label": "Go live", "icon": "live", "color": "#4F8F32" },
        { "label": "Mic", "icon": "mic", "color": null },
        { "label": "Spotify", "icon": "lightning", "color": null, "image": "iVBORw0KGgo…" },
        null,
        "… exactly 12 entries per layer …"
      ]
    }
  ]
}
```

| Field | Meaning |
|---|---|
| `columns`, `rows` | The size of the key grid as the phone is held **upright**: columns across the short side (2–5), rows along the long side (2–8). Held sideways, the phone swaps them. The standard is 3×4; other sizes are a Pro choice (Grid size page). Missing means 3×4; values out of the limits are brought within them. Phone apps older than this field always show 3×4. |
| `layers` | One or more layers, in order: the normal layers first, then any app layers. The phone's arrows switch between the normal layers. |
| `name` | Shown on the phone's top bar. Empty means "Layer N" (N counts the normal layers only). For an app layer, the app's name. |
| `app` | Optional, `true` for an **app layer** (Pro): the phone doesn't show it with the arrows, only when the PC says its app is in front (see "App layer" below). |
| `buttons` | Exactly `columns` × `rows` slots, row by row as the phone is held upright (3×4 = 12 for the standard grid). Held sideways, the same list fills the swapped grid row by row (4×3). `null` is an empty slot. |
| `label` | Text on the key; may be empty. |
| `icon` | An icon key from the shared list (`KeyCatalog.cs` on the PC, `key_icons.dart` on the phone). Unknown or empty means no icon. |
| `color` | `#RRGGBB`, or `null` for the phone's default key color. The phone picks black or white text, whichever reads better. |
| `image` | Optional. A base64 PNG (96×96) shown instead of `icon`, e.g. the icon of the app the key opens. |

What a key *does* (e.g. which app it opens) is never sent: it stays on the PC.

Keys on every layer (Pro) are set up on the PC once, but the PC sends them already in their spot on each layer, so the phone needs nothing special for them.

The phone keeps the layout only while connected. When the connection ends, it goes back to "No key layout yet".

### App layer (PC → phone)

With Pro, a layer can belong to an app on the PC. Whenever a different app comes to the front on the PC, and right after every `layout`, the PC says which layer the phone should show:

```json
{ "type": "appLayer", "layer": 3 }
```

| Field | Meaning |
|---|---|
| `layer` | The index of an app layer in the last `layout` (one with `app: true`): show it. `null`: the app in front has no layer, so go back to the normal layer that was showing before. Anything else is treated as `null`. |

PandaPad's own window, the taskbar, Start and dialogs don't count as "an app in front", so they don't change the layer. While an app layer shows, the phone's arrows lead back to the normal layers; the app layer comes back when the PC sends another app layer.

## 4. Key presses (phone → PC)

When a key with something on it is pressed, the phone sends which one, nothing more:

```json
{ "type": "tap", "layer": 0, "button": 4 }
```

`layer` and `button` are indexes into the layout the PC sent, app layers included (`button` 0 to `columns` × `rows` − 1, row by row). The PC looks up that key's action in its own copy of the layout and runs it, e.g. opens the app. Indexes that don't exist in the PC's layout are ignored. Empty slots send nothing; the phone says to set them up on the computer instead.

## 5. Theme (PC → phone)

Each phone's look is chosen on the PC (Mobile theme page) and saved with that phone's layout. Right after the layout on connect, after every change, and whenever Windows switches between light and dark while the phone follows the PC, the PC sends:

```json
{ "type": "theme", "brightness": "dark", "background": "#1A2238" }
```

| Field | Meaning |
|---|---|
| `brightness` | `light` or `dark`: the style of text, keys and bars. For "follow this PC" it's the PC's current mode; for a custom color, whichever reads better on it. |
| `background` | `#RRGGBB`, or `null` for the normal background of that brightness. |

The PC sends the look already worked out, so the phone never needs to know the PC's settings. Until a theme arrives, and again after the connection ends, the phone follows its own light/dark setting.

## 6. Orientation (phone → PC)

The phone turns with its sensor: keys are `columns` × `rows` upright and swapped sideways, e.g. 3×4 and 4×3 (still row by row). So the PC's editor can show the grid the same way, the phone sends how it's held right after `welcome` and again whenever it turns:

```json
{ "type": "orientation", "value": "landscape" }
```

`value` is `portrait` or `landscape`. Anything else is ignored.
