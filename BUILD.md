# Building Driver Focus

## Runtime

Driver Focus targets story mode build `1794606036` on Windows x64 with keyboard driving. Use a working ViceHook setup for the active host. We checked [LarpCity 1.3.1](https://github.com/larpcity/larp/releases/tag/v1.3.1) with [ViceHook for LARP](https://github.com/ACDevkit/vicehook/tree/larp-support) 0.3.3 and [VODKA 0.7.4](https://github.com/skuza-oss/vodka/releases/tag/v0.7.4) with ViceHook 0.3.5. The LARP package of [Kerosene 0.11.0-alpha](https://github.com/ACDevkit/Kerosene/releases/tag/v0.11.0-alpha) is the reference for the SDK and vehicle list. Keep your existing compatible loader. Only one copy of ViceHook should be active.

Driver Focus uses the game's vehicle and camera state to decide when to send F23 for D-pad Up and F24 for Cancel. Larp maps those keys through `dpad_up` and `cancel`. VODKA uses `DpadUp` and `B`. Its [key parser accepts hex codes](https://github.com/skuza-oss/vodka/blob/v0.7.5/crates/larp-hle/src/modules/gameinput/mnk.rs#L710-L717) and its [driving filter](https://github.com/skuza-oss/vodka/blob/v0.7.5/crates/larp-hle/src/modules/gameinput/mnk.rs#L2229-L2246) can consume Ctrl for leaning. The plugin also uses the game's per-frame input API for context-sensitive right-click. It does not edit your configuration. The game, loader and other mods are separate.

## Build and test on Windows x64

Use 64-bit Python 3.10+ and Zig 0.13.0. In PowerShell at the repository root, create an isolated build environment.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install ziglang==0.13.0
.\.venv\Scripts\python.exe build.py --zig .\.venv\Lib\site-packages\ziglang\zig.exe
```

If Zig 0.13.0 is already on PATH, run `python build.py` instead. Add `--vicehook "C:\path\to\mods\ViceHook.dll"` to check its exported function names without loading that DLL.

The build produces `build\DriverKeys.asi`. Only this file goes into `mods`. The script regenerates the model table, checks the x64 import list and runs simulated input against `build\Simulation.dll`. The simulator replaces OS input and ViceHook calls with test doubles. It requires no game files and sends no real keystrokes.

## Build the optional Windows installer

Run `python setup/build.py` after the plugin build. This uses the Windows .NET Framework 4.x x64 C# compiler, tests installation and rollback on temporary profiles under `build/fixtures`, and packs `build/Driver-Focus-Setup-win64.zip`. Version 1.4.0 keeps the 1.3 ASI and its log prefix. Players need no Python, Zig or compiler.

The build downloads two pinned upstream archives into `build/upstream` if missing. See [NOTICE.md](NOTICE.md) for sources. It checks both archive and DLL digests plus the license files before embedding each ViceHook. No upstream installer runs. The GUI works offline and uses the built-in [LarpCity loader](https://github.com/larpcity/larp/blob/v1.3.1/apps/larp/src/mods.rs) or [VODKA loader](https://github.com/skuza-oss/vodka/blob/v0.7.4/apps/larp/src/mods.rs).

Setup writes after confirmation. It preserves a backup beside the active INI, refuses conflicting keys and leaves other plugin versions untouched. It adds a missing ViceHook next to the ASI. Undo checks for later edits, keeps pre-existing plugins and retains a shared or updated DLL. Existing third-party builds of ViceHook are preserved without ABI verification. Use the export tests below for that check.

## Check a change

- After building with one ViceHook, use `python -I tests/verify.py "path to the other ViceHook.dll"` to check both export lists against the same binary. The simulator runs independently of the real DLLs.
- Run `python build.py` with the same toolchain. The 1.3 suite checks 6,737 simulated frames, including focus loss, vehicle changes, both Ctrl keys, parked menus and unload.
- In a compatible game, check phone back, hold and release focus, then switch seats or exit. Confirm that on-foot input stays unchanged. Try a stopped mod shop menu separately.
- For a bug report, include the build, vehicle, seat, exact keys and relevant `[DriverKeys]` lines. Remove names, private paths and other personal information. Please keep game files and full logs out of issues.
