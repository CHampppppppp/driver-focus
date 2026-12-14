# Driver Focus for GTA VI

**Hold right-click to focus from the driver's seat. Tap Ctrl to go back on the phone or in a mod shop.** A keyboard and mouse plugin for LarpCity (LARP) on Windows x64.

**[Download Driver Focus 1.3 for Windows](https://github.com/CHampppppppp/driver-focus/releases/download/v1.3.0/Driver-Focus-1.3.0-win64.zip)** · [简体中文安装指南](README.zh-CN.md) · [Releases and checksums](https://github.com/CHampppppppp/driver-focus/releases)

| In the driver's seat | What to do |
| --- | --- |
| Focus on a person or object | With empty hands, hold <kbd>Right Mouse</kbd> for at least 0.1 seconds. Release to stop. |
| Back out of the phone | Tap <kbd>↑</kbd> to open it. Tap either <kbd>Ctrl</kbd> once per level. |
| Leave a mod shop menu | Stop, release WASD and Space, then tap <kbd>Ctrl</kbd>. If needed, tap <kbd>↓</kbd> to select a menu item first. |

## Install

Already using DriverKeys 1.3? You have the same plugin. Keep your existing file and bindings. The filename and log prefix still use `DriverKeys`.

Designed for **LarpCity 1.3.1**, **ViceHook 0.3.3** with LARP support, **GTA VI story mode 1.0.2.1** (build `1794606036`). Use keyboard driving. Check for `mods\ViceHook.dll` and `controls.ini` in your active Larp folder. [Dependency details](BUILD.md#runtime) · No numpad or Kerosene menu required.

1. Exit the game. Back up `controls.ini`. Extract the release ZIP and copy `DriverKeys.asi` into `mods` beside `ViceHook.dll`.
2. Edit the two existing entries in `controls.ini`. Append `0x86` to `dpad_up` and `0x87` to `cancel`. Keep your current keys. With Classic PC bindings the result looks like this.

   ```ini
   dpad_up = UP, T, 0x86
   cancel = BACKSPACE, 0x87
   ```

   If `cancel = none`, use `cancel = 0x87`. Keep one line per action. Reserve F23 and F24 for Driver Focus. You never need to press them.
3. Restart in keyboard and mouse mode. Look for `[DriverKeys] 1.3 ready` in `mods\ViceHook.log`. Try the phone in the driver's seat of a Banshee.

**Uninstall** · Exit the game, remove `mods\DriverKeys.asi` and undo the two additions. Restore `none` if that was the previous value.

## If a key doesn't respond

- **No log entry?** Check the active Larp folder, ViceHook's LARP support and the game build. A different build disables the plugin.
- **Focus stopped after menu navigation?** Resume driving or wait 15 seconds. Release and hold right-click again. Phone screens, scripted cameras and switching away from the game interrupt focus. The game decides which targets are interactive.
- **The log says “sent” but nothing happens?** Recheck both bindings after changing profiles or saving with F10. Driver Focus uses Windows `SendInput` for F23 and F24. Other global shortcuts on those keys can conflict.
- **Ctrl went back somewhere else?** Shop detection uses a stopped vehicle plus an interior, camera state or recent menu input. It can also match other parking areas. The phone fallback lasts up to 8 seconds after a tap of ↑ or 1. Existing Ctrl bindings still apply.

Driver Focus checks the foreground window and driver seat. It skips passengers, walking, aircraft and unknown models. The [model filter](tools/models.py) enables 270 IDs from the [vehicle list](data/vehicles.txt). The simulator checks these IDs. In-game behavior can vary by vehicle and camera.

[Build and run the tests](BUILD.md) · [Report a problem](https://github.com/CHampppppppp/driver-focus/issues/new) · [MIT license](LICENSE) · [Third-party credits](NOTICE.md)

Independent community project. No affiliation with Rockstar Games, Take-Two Interactive, LarpCity or ViceHook.
