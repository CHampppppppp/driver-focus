"""Build and test the Windows setup application after running ../build.py."""
from pathlib import Path
import hashlib
import os
import subprocess
import urllib.request
import zipfile

root = Path(__file__).resolve().parents[1]
out = root / "build"
csc = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
flags = [str(csc), "/nologo", "/codepage:65001", "/platform:x64", "/optimize+",
         "/warnaserror+", r"/resource:build\DriverKeys.asi,DriverKeys.asi"]
sources = [r"setup\Bindings.cs", r"setup\Install.cs"]
hooks = {
    "Larp": ("0.11.0", "62445e2197a55662655d963144290cd380a122e01d7e3689a072107523ceb257",
             "da1bb82bd28f41f60917cdf51f425bad1bbf75f88911474b2432b2610f53cb57"),
    "Vodka": ("0.12.0", "cae30419f28cccc600ffda81b626aa2141324d5e43047840299684163c37ce50",
              "f9925ee7590e8d06f4d4e8a0e1ea7922a268b86b993008e852df206a63cd406b"),
}


def prepare_hook(host, version, archive_sha, dll_sha):
    """Extract only ViceHook from an upstream release, never a local mods folder."""
    cache = out / "upstream"
    cache.mkdir(exist_ok=True)
    archive = cache / f"Kerosene-{version}-alpha-larp.zip"
    if not archive.exists():
        url = f"https://github.com/ACDevkit/Kerosene/releases/download/v{version}-alpha/{archive.name}"
        with urllib.request.urlopen(url, timeout=90) as response:
            data = response.read()
        if hashlib.sha256(data).hexdigest() != archive_sha:
            raise ValueError(f"Unexpected download for {host}")
        archive.write_bytes(data)
    if hashlib.sha256(archive.read_bytes()).hexdigest() != archive_sha:
        raise ValueError(f"Archive checksum failed for {archive}")
    with zipfile.ZipFile(archive) as z:
        dll = z.read("mods/ViceHook.dll")
        for notice in ("ViceHook-LICENSE", "ViceHook-NOTICE.md"):
            name = notice + (".txt" if notice.endswith("LICENSE") else "")
            expected = (root / "third_party" / notice).read_text(encoding="utf-8").splitlines()
            if z.read("licenses/" + name).decode("utf-8").splitlines() != expected:
                raise ValueError(f"Review upstream {name} for {host}")
    if hashlib.sha256(dll).hexdigest() != dll_sha:
        raise ValueError(f"ViceHook checksum failed for {host}")
    hook = out / (host + ".ViceHook.dll")
    hook.write_bytes(dll)
    flags.append(f"/resource:{hook},{hook.name}")
    print(f"{host} ViceHook verified: {dll_sha}")


def run(*args):
    subprocess.run(args, cwd=root, check=True)


if __name__ == "__main__":
    for host, spec in hooks.items():
        prepare_hook(host, *spec)
    run(*flags, r"/out:build\SetupTests.exe", *sources, r"tests\SetupTests.cs")
    run(out / "SetupTests.exe")
    run(*flags, "/target:winexe", r"/out:build\DriverFocus.exe",
        "/reference:System.Windows.Forms.dll", "/reference:System.Drawing.dll", *sources, r"setup\Setup.cs")
    with zipfile.ZipFile(out / "Driver-Focus-Setup-win64.zip", "w", zipfile.ZIP_DEFLATED) as z:
        z.write(out / "DriverFocus.exe", "DriverFocus.exe")
        for name in ["LICENSE", "NOTICE.md", "third_party/ViceHook-LICENSE",
                     "third_party/ViceHook-NOTICE.md", "third_party/Kerosene-LICENSE",
                     "third_party/NativeDB-LICENSE.txt", "third_party/MinHook-LICENSE.txt"]:
            z.write(root / name, "licenses/" + name)
    package = out / "Driver-Focus-Setup-win64.zip"
    digest = hashlib.sha256(package.read_bytes()).hexdigest()
    package.with_suffix(".zip.sha256").write_text(f"{digest}  {package.name}\n", encoding="ascii")
    print("Built build/Driver-Focus-Setup-win64.zip")
