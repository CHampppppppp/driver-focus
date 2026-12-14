# Building Driver Focus

## Runtime

Driver Focus targets [LarpCity 1.3.1](https://github.com/larpcity/larp/releases/tag/v1.3.1) with keyboard driving, [ViceHook with LARP support](https://github.com/ACDevkit/vicehook/tree/larp-support) 0.3.3 and story mode build `1794606036` on Windows x64. Start with a working ViceHook setup. The LARP package of [Kerosene 0.11.0-alpha](https://github.com/ACDevkit/Kerosene/releases/tag/v0.11.0-alpha) is the reference for the SDK and vehicle list. Keep your existing compatible loader. Only one copy of ViceHook should be active.

Driver Focus uses the game's vehicle and camera state to decide when to send F23 for D-pad Up and F24 for Cancel. It also uses the game's per-frame input API for context-sensitive right-click. It does not edit your configuration. The game, loader and other mods are separate.

## Build and test on Windows x64

Use 64-bit Python 3.10+ and Zig 0.13.0. In PowerShell at the repository root, create an isolated build environment.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install ziglang==0.13.0
.\.venv\Scripts\python.exe build.py --zig .\.venv\Lib\site-packages\ziglang\zig.exe
```

If Zig 0.13.0 is already on PATH, run `python build.py` instead. Add `--vicehook "C:\path\to\mods\ViceHook.dll"` to check its exported function names without loading that DLL.

The build produces `build\DriverKeys.asi`. Only this file goes into `mods`. The script regenerates the model table, checks the x64 import list and runs simulated input against `build\Simulation.dll`. The simulator replaces OS input and ViceHook calls with test doubles. It requires no game files and sends no real keystrokes.

## Check a change

- Run `python build.py` with the same toolchain. The 1.3 suite checks 6,737 simulated frames, including focus loss, vehicle changes, both Ctrl keys, parked menus and unload.
- In a compatible game, check phone back, hold and release focus, then switch seats or exit. Confirm that on-foot input stays unchanged. Try a stopped mod shop menu separately.
- For a bug report, include the build, vehicle, seat, exact keys and relevant `[DriverKeys]` lines. Remove names, private paths and other personal information. Please keep game files and full logs out of issues.
