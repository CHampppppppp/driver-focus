# Driver Focus

![Release](https://img.shields.io/github/v/release/CHampppppppp/gta6-driver-focus?style=for-the-badge&color=green)
![Downloads](https://img.shields.io/github/downloads/CHampppppppp/gta6-driver-focus/total?style=for-the-badge&color=blue)
![License](https://img.shields.io/github/license/CHampppppppp/gta6-driver-focus?style=for-the-badge&color=orange)
![Stars](https://img.shields.io/github/stars/CHampppppppp/gta6-driver-focus?style=for-the-badge&color=yellow)

**Hold right-click with empty hands to focus from the driver's seat. Tap Ctrl to go back on the phone or in a mod shop.**

**[Download Driver Focus 1.4.0 for Windows x64](https://github.com/CHampppppppp/driver-focus/releases/download/v1.4.0/Driver-Focus-Setup-win64.zip)** · [简体中文](README.zh-CN.md) · [Release notes](https://github.com/CHampppppppp/driver-focus/releases/latest)

One offline installer for LarpCity and VODKA. **ViceHook is included.** Setup keeps your existing copy.

## Quick start

1. Close the game. Extract the ZIP and open **DriverFocus.exe**.
2. Drop your Larp or VODKA folder into the window. Review the changes and click **Install**.
3. Start the game. With empty hands in the driver's seat, hold right-click near a target that responds to holding ↑.

**Go back** · Tap ↑ to open the phone, then Ctrl to go back one level. In a mod shop, stop and release WASD and Space first.

**Undo** · Exit the game, reopen the installer, choose the same folder and click **Undo setup**.

<details>
<summary>Already installed, missing the installer or having input trouble?</summary>

- Keep DriverKeys 1.3 if it already works. Older archives have only the plugin. See [manual setup](INSTALL.txt).
- Start the game once to create the keyboard profile. Enable native mods and keyboard driving. Choose the folder with `controls.ini` (Larp) or `bindings.ini` (VODKA).
- Setup backs up the profile. It adds ViceHook only if missing. Undo keeps pre-existing files and leaves a shared or updated ViceHook in place.
- If VODKA reports a right-click conflict, setup unbinds native right-click aim for all vehicles. To retain a separate native shortcut, assign another key to `VehicleAim` first.
- Focus skips passengers, pedestrians, aircraft and unknown models. After using a menu, resume driving or wait 15 seconds before trying again.
- Checked with LarpCity 1.3.1 and VODKA 0.7.4, story build `1794606036`. VODKA initialized successfully. In-car behavior still needs confirmation. Only the input source was checked for 0.7.5.

</details>

[Manual setup and compatibility](INSTALL.txt) · [Report an issue](https://github.com/CHampppppppp/driver-focus/issues/new) · [Development](BUILD.md) · [License](LICENSE) · [Credits](NOTICE.md)
