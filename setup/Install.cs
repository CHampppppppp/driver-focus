using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

internal static class L
{
    public static bool Chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
    public static string Text(string zh, string en) { return Chinese ? zh : en; }
}

internal sealed class Install
{
    public enum Action { Add, Restore, AlreadyInstalled }
    public readonly Action Mode;
    public readonly bool Vodka, ChangesAim, AddHook;
    public readonly string Ini, Plugin, Backup, Hook;
    readonly bool keepPlugin;
    readonly byte[] before, after;
    static readonly byte[] Payload = ReadPayload("DriverKeys.asi");
    byte[] HookBytes() { return ReadPayload(Vodka ? "Vodka.ViceHook.dll" : "Larp.ViceHook.dll"); }

    static byte[] ReadPayload(string name)
    {
        using (var data = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var bytes = new MemoryStream()) {
            data.CopyTo(bytes);
            return bytes.ToArray();
        }
    }

    static void Require(bool condition, string zh, string en)
    {
        if (!condition) throw new InvalidOperationException(L.Text(zh, en));
    }

    void CheckHost(string root, string mods)
    {
        string host = Vodka ? "vodka.exe" : @"bin\larp.exe";
        Require(File.Exists(Path.Combine(root, host)),
            "请选中包含 " + host + " 的游戏目录。", "Choose the game folder containing " + host + ".");
        string launcher = Path.Combine(root, "launcher-config.json");
        string settings = Vodka && File.Exists(launcher) ? File.ReadAllText(launcher) : "";
        Require(Environment.GetEnvironmentVariable("LARP_NO_MODS") != "1" &&
            !Regex.IsMatch(settings, @"""disableNativeMods""\s*:\s*true"),
            "请在启动器启用原生 MOD 后重试。", "Enable native mods in the launcher first.");
        Require(!Directory.Exists(mods) || !Directory.EnumerateFiles(mods, "ViceHook.dll.*").Any(),
            "发现已禁用或备份的 ViceHook，请先核对。", "Check the disabled or backed-up ViceHook in mods first.");
        var extra = Regex.Match(settings, @"""modsDir""\s*:\s*""((?:\\.|[^""\\])*)""");
        var dirs = Vodka
            ? new[] { Environment.GetEnvironmentVariable("LARP_MODS_DIR"),
                      extra.Success ? Regex.Unescape(extra.Groups[1].Value) : "" }
            : new[] { Path.Combine(root, "bin", "mods"),
                      Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "larp", "mods") };
        foreach (string dir in dirs) {
            if (String.IsNullOrWhiteSpace(dir) || !Path.IsPathRooted(dir) ||
                String.Equals(Path.GetFullPath(dir).TrimEnd('\\'), mods, StringComparison.OrdinalIgnoreCase)) continue;
            Require(!File.Exists(Path.Combine(dir, "ViceHook.dll")) && !File.Exists(Path.Combine(dir, "DriverKeys.asi")),
                "发现另一套插件，请先核对目录，避免重复加载。", "Another mod folder has ViceHook or DriverKeys. Check it to avoid double loading.");
        }
    }

    public Install(string folder)
    {
        string root = Path.GetFullPath(folder);
        string larp = Path.Combine(root, "controls.ini");
        string vodka = Path.Combine(root, "bindings.ini");
        Vodka = File.Exists(vodka);
        Require(Vodka || File.Exists(larp), "找不到配置。请先启动一次游戏，选择含有 controls.ini 或 bindings.ini 的目录。",
            "Start the game once, then choose the folder with controls.ini or bindings.ini.");
        Require(!Vodka || !File.Exists(larp), "同时发现两份配置，为避免改错已停止。请参考手动安装说明。",
            "Both profiles found. Use the manual guide to avoid changing the wrong file.");
        Ini = Vodka ? vodka : larp;
        string mods = Path.Combine(root, "mods");
        Plugin = Path.Combine(mods, "DriverKeys.asi");
        Hook = Path.Combine(mods, "ViceHook.dll");
        bool exists = File.Exists(Plugin);
        Require(!exists || File.ReadAllBytes(Plugin).SequenceEqual(Payload),
            "已有其他版本的 DriverKeys.asi。请先手动备份并移走。", "Back up and move the existing, different DriverKeys.asi first.");
        // The suffix records ownership so Undo never removes a pre-existing file.
        string prefix = Ini + ".DriverFocus";
        string[] backups = new[] { ".bak", ".keys.bak", ".bundle.bak", ".hook.bak" }
            .Select(suffix => prefix + suffix).Where(File.Exists).ToArray();
        Require(backups.Length <= 1, "发现多份备份。请先核对。", "Multiple backups found. Check them first.");
        before = File.ReadAllBytes(Ini);
        if (backups.Length == 1) {
            Mode = Action.Restore;
            Backup = backups[0];
            keepPlugin = Backup.EndsWith(".keys.bak") || Backup.EndsWith(".hook.bak");
            AddHook = Backup.EndsWith(".bundle.bak") || Backup.EndsWith(".hook.bak");
            after = File.ReadAllBytes(Backup);
            Require(new Bindings(after, Vodka).Patch().SequenceEqual(before),
                "安装后配置有变化。为保留你的修改，请按手动指南卸载。", "Settings changed since setup. Use manual removal to preserve later edits.");
            return;
        }
        AddHook = !File.Exists(Hook);
        if (AddHook) CheckHost(root, mods);
        var profile = new Bindings(before, Vodka);
        after = profile.Patch();
        ChangesAim = profile.ChangesAim;
        keepPlugin = exists;
        Backup = prefix + (AddHook ? (exists ? ".hook.bak" : ".bundle.bak") : (exists ? ".keys.bak" : ".bak"));
        Mode = exists && !AddHook && before.SequenceEqual(after) ? Action.AlreadyInstalled : Action.Add;
    }

    public void Apply()
    {
        string name = Vodka ? "vodka" : "larp";
        Require(Process.GetProcessesByName(name).Length == 0,
            "请先正常退出游戏，再重试。", "Close the game first and try again.");
        ApplyFiles();
    }

    // Keep a byte-for-byte backup, including when only the plugin needs adding.
    // Recheck the preview before writing. The old plugin is never overwritten.
    internal void ApplyFiles()
    {
        if (Mode == Action.AlreadyInstalled) return;
        var fresh = new Install(Path.GetDirectoryName(Ini));
        Require(fresh.Mode == Mode && fresh.Backup == Backup && before.SequenceEqual(fresh.before)
            && after.SequenceEqual(fresh.after), "文件已更改，请重新选择目录。", "Files changed. Select the folder again.");
        bool adding = Mode == Action.Add;
        bool edit = !before.SequenceEqual(after);
        if (adding) {
            Directory.CreateDirectory(Path.GetDirectoryName(Plugin));
            Write(Backup, before, false);
        }
        bool wroteHook = false, removedPlugin = false;
        try {
            if (edit) Write(Ini, after, true);
            try {
                if (adding && AddHook) {
                    Write(Hook, HookBytes(), false);
                    wroteHook = true;
                }
                if (!keepPlugin) {
                    if (adding) Write(Plugin, Payload, false);
                    else if (File.Exists(Plugin)) {
                        Require(File.ReadAllBytes(Plugin).SequenceEqual(Payload),
                            "插件文件已更改。", "Plugin file changed.");
                        File.Delete(Plugin);
                        removedPlugin = true;
                    }
                }
                // Other ASIs may now rely on our copy. Also keep any later upgrade.
                if (!adding && AddHook && File.Exists(Hook) &&
                    !Directory.EnumerateFiles(Path.GetDirectoryName(Hook), "*.asi*").Any() &&
                    File.ReadAllBytes(Hook).SequenceEqual(HookBytes())) File.Delete(Hook);
            } catch {
                if (wroteHook && File.Exists(Hook) && File.ReadAllBytes(Hook).SequenceEqual(HookBytes()))
                    File.Delete(Hook);
                if (removedPlugin) Write(Plugin, Payload, false);
                if (edit) Write(Ini, before, true);
                throw;
            }
        } catch {
            if (adding && File.ReadAllBytes(Ini).SequenceEqual(before)) File.Delete(Backup);
            throw;
        }
        if (!adding) File.Delete(Backup);
    }

    static void Write(string path, byte[] bytes, bool replace)
    {
        string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            using (var f = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
                f.Write(bytes, 0, bytes.Length);
            if (replace) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        } finally {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
