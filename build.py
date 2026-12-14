"""Build and test Driver Focus in ./build on 64-bit Windows."""
from pathlib import Path
import argparse
import hashlib
import os
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "build"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--zig", type=Path, help="Zig 0.13.0 executable")
    parser.add_argument("--vicehook", type=Path, help="optionally check a local ViceHook.dll export list")
    args = parser.parse_args()
    if sys.platform != "win32" or sys.maxsize <= 2**32 or sys.version_info < (3, 10):
        parser.error("Use 64-bit Python 3.10 or newer on Windows x64")
    if not __debug__:
        parser.error("Tests need assertions enabled")
    if args.zig:
        zig = args.zig.resolve(strict=True)
    elif shutil.which("zig"):
        zig = Path(shutil.which("zig")).resolve()
    else:
        try:
            import ziglang
        except ImportError:
            parser.error("Install ziglang==0.13.0 or pass --zig PATH")
        zig = Path(ziglang.__file__).parent / "zig.exe"
    if subprocess.check_output([zig, "version"], text=True).strip() != "0.13.0":
        parser.error("Use Zig 0.13.0")
    OUT.mkdir(exist_ok=True)
    env = dict(os.environ, ZIG_GLOBAL_CACHE_DIR=str(OUT / "zig-global"),
               ZIG_LOCAL_CACHE_DIR=str(OUT / "zig-local"))

    def run(*cmd):
        subprocess.run(cmd, cwd=OUT, env=env, check=True)

    run(sys.executable, "-I", ROOT / "tools/models.py")
    libs = []
    for name in ("ViceHook", "kernel32", "user32"):
        libs.append(name + ".lib")
        run(zig, "dlltool", "-m", "i386:x86-64", "-d", ROOT / "src" / (name + ".def"), "-l", libs[-1])
    cc = [zig, "cc", "-c", "-target", "x86_64-windows-gnu", "-Os", "-g0", "-std=c11",
          "-fno-stack-protector", "-ffreestanding", "-Wall", "-Wextra", "-Werror",
          "-I.", "-I../src", "-I../tests"]
    link = [zig, "lld-link", "/dll", "/machine:x64", "/nodefaultlib", "/entry:DllMain"]
    run(*cc, "-o", "DriverKeys.obj", "../src/DriverKeys.c")
    run(*link, "/dynamicbase", "/nxcompat", "/highentropyva", "/opt:ref", "/opt:icf",
        "/Brepro", "/out:DriverKeys.asi", "DriverKeys.obj", *libs)
    run(*cc, "-o", "sim.obj", "../tests/test_driver.c")
    run(*link, "/out:Simulation.dll", "sim.obj")
    extra = [args.vicehook.resolve(strict=True)] if args.vicehook else []
    run(sys.executable, "-I", ROOT / "tests/verify.py", *extra)
    print(hashlib.sha256((OUT / "DriverKeys.asi").read_bytes()).hexdigest(), " build/DriverKeys.asi")


if __name__ == "__main__":
    main()
