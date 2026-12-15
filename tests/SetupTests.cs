using System;
using System.IO;
using System.Linq;
using System.Text;

internal static class SetupTests
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
    static void Reject(Action call)
    {
        try { call(); }
        catch (InvalidOperationException) { return; }
        catch (InvalidDataException) { return; }
        throw new Exception("Expected setup refusal");
    }

    // All writes are confined to new fixtures under the build directory.
    static string Fixture(string ini, string data)
    {
        string root = Path.Combine("build", "fixtures", Guid.NewGuid().ToString("N"), "测试");
        Directory.CreateDirectory(Path.Combine(root, "mods"));
        File.WriteAllBytes(Path.Combine(root, "mods", "ViceHook.dll"), new byte[] { 1 });
        File.WriteAllText(Path.Combine(root, ini), data, new UTF8Encoding(true));
        return root;
    }
    static void Cycle(string ini, string data, string expected, bool aim)
    {
        string root = Fixture(ini, data);
        Install a = new Install(root);
        byte[] original = File.ReadAllBytes(a.Ini);
        Check(a.Mode == Install.Action.Add && a.ChangesAim == aim, "preview");
        a.ApplyFiles();
        Check(File.ReadAllBytes(a.Plugin).SequenceEqual(File.ReadAllBytes("build/DriverKeys.asi")), "plugin");
        Check(File.ReadAllBytes(a.Backup).SequenceEqual(original), "backup");
        Check(File.ReadAllText(a.Ini) == expected && File.ReadAllBytes(a.Ini)[0] == 0xef, "bindings");
        Check(new Bindings(File.ReadAllBytes(a.Ini), a.Vodka).Patch().SequenceEqual(File.ReadAllBytes(a.Ini)), "repeat");
        Reject(() => a.ApplyFiles());
        var b = new Install(root);
        Check(b.Mode == Install.Action.Restore, "restore option");
        b.ApplyFiles();
        Check(!File.Exists(a.Plugin) && !File.Exists(a.Backup), "removed");
        Check(File.ReadAllBytes(a.Ini).SequenceEqual(original), "restored exact bytes");
    }

    static void Bundle(bool vodka, string changes)
    {
        var root = Fixture(vodka ? "bindings.ini" : "controls.ini",
            vodka ? "DpadUp=Up\nB=R\nVehicleAim=G" : "dpad_up=UP\ncancel=none");
        var mods = Path.Combine(root, "mods");
        var hook = Path.Combine(mods, "ViceHook.dll");
        File.Delete(hook);
        Directory.Delete(mods);
        Directory.CreateDirectory(Path.Combine(root, "bin"));
        File.WriteAllText(Path.Combine(root, vodka ? "vodka.exe" : @"bin\larp.exe"), "fixture");
        if (changes == "duplicate") {
            Directory.CreateDirectory(Path.Combine(root, "bin", "mods"));
            File.WriteAllText(Path.Combine(root, "bin", "mods", "ViceHook.dll"), "existing");
            Reject(() => new Install(root));
            return;
        }
        if (changes == "disabled") {
            File.WriteAllText(Path.Combine(root, "launcher-config.json"), @"{""disableNativeMods"":true}");
            Reject(() => new Install(root));
            return;
        }
        var plan = new Install(root);
        var original = File.ReadAllBytes(plan.Ini);
        Check(plan.AddHook, "missing hook detected");
        if (changes == "blocked") {
            Directory.CreateDirectory(plan.Plugin);
            try { plan.ApplyFiles(); throw new Exception("Expected blocked destination"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Check(!File.Exists(hook) && !File.Exists(plan.Backup) &&
                File.ReadAllBytes(plan.Ini).SequenceEqual(original), "bundle rollback");
            return;
        }
        plan.ApplyFiles();
        Check(File.ReadAllBytes(hook).SequenceEqual(File.ReadAllBytes(vodka ?
            "build/Vodka.ViceHook.dll" : "build/Larp.ViceHook.dll")), "host DLL");
        if (changes == "shared") File.WriteAllText(Path.Combine(mods, "other.asi"), "another plugin");
        if (changes == "upgraded") File.WriteAllText(hook, "new version");
        new Install(root).ApplyFiles();
        Check(File.Exists(hook) == (changes != "") && !File.Exists(plan.Plugin), "hook ownership");
        Check(File.ReadAllBytes(plan.Ini).SequenceEqual(original), "bundle settings");
    }

    public static void Main()
    {
        const string l = "controls.ini", v = "bindings.ini";
        string larp = "dpad_up = UP, T\r\ncancel = none ; keep\r\nwalk = G";
        string vodka = "DpadUp=Up\nB=R, Backspace # custom\nLT=Mouse2\n";
        string updated = "DpadUp=Up, 0x86\nB=R, Backspace, 0x87 # custom\nLT=Mouse2\n";
        Cycle(l, larp, "dpad_up = UP, T, 0x86\r\ncancel = 0x87 ; keep\r\nwalk = G", false);
        Cycle(v, vodka, updated + "VehicleAim = none\n", true);
        Cycle(v, vodka + "vehicle_aim=RMB", updated + "vehicle_aim=none", true);
        Cycle(v, vodka + "NativeActions=0", updated + "NativeActions=0", false);
        Cycle(v, vodka + "VehicleAim=G", updated + "VehicleAim=G", false);
        Cycle(v, "DpadUp=Up, 0x86, 1\nB=Ctrl, 0X87\nNativeActions=off",
                 "DpadUp=Up, 0x86, 1\nB=Ctrl, 0X87\nNativeActions=off", false);
        foreach (string extra in new[] {"DpadUp=1", "X=0x86", "Horn=0X087", "X=F23", "keyboard_driving=off",
                "Enabled=0", "vehicle_aim=A\nVehicleAim=B", "B=0x87,0x87"}) {
            string invalid = Fixture(v, vodka + extra);
            Reject(() => new Install(invalid));
        }
        Reject(() => new Install(Fixture(l, "cancel=none")));
        string root = Fixture(l, larp);
        var install = new Install(root);
        File.WriteAllText(install.Plugin, "unrelated");
        Reject(() => new Install(root));
        File.Delete(install.Plugin);
        File.Copy("build/DriverKeys.asi", install.Plugin);
        Reject(() => install.ApplyFiles());
        new Install(root).ApplyFiles();
        new Install(root).ApplyFiles();
        Check(File.Exists(install.Plugin) && File.ReadAllText(install.Ini) == larp, "keep previous plugin");
        File.WriteAllText(Path.Combine(root, v), vodka);
        Reject(() => new Install(root));
        File.Delete(Path.Combine(root, v));
        File.Delete(Path.Combine(root, "mods", "ViceHook.dll"));
        Reject(() => new Install(root));
        root = Fixture(l, larp);
        install = new Install(root);
        install.ApplyFiles();
        File.AppendAllText(install.Ini, "\r\nsprint=SPACE");
        Reject(() => new Install(root));
        Check(File.Exists(install.Plugin) && File.Exists(install.Backup), "protect later edits");
        root = Fixture(v, vodka);
        install = new Install(root);
        Directory.CreateDirectory(install.Plugin);
        try { install.ApplyFiles(); throw new Exception("Expected blocked destination"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Check(File.ReadAllText(install.Ini) == vodka && !File.Exists(install.Backup), "rollback");
        foreach (bool vodkaHost in new[] {true, false}) {
            foreach (string change in new[] {"", "shared", "upgraded", "blocked"})
                Bundle(vodkaHost, change);
            Bundle(vodkaHost, vodkaHost ? "disabled" : "duplicate");
        }
        Console.WriteLine("Setup passed: both hosts, existing and clean installs, shared hooks, conflicts, changes and rollback.");
    }
}
