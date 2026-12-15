using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Only edit values in existing profiles. Preserve comments, the BOM and line endings.
internal sealed class Bindings
{
    static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    static readonly Regex Entry = new Regex(@"^(\uFEFF?[ \t]*)([\w]+)([ \t]*=[ \t]*)([^#;\r\n]*?)([ \t]*)(?=[#;\r\n]|$)");
    readonly string[] lines;
    readonly Dictionary<string, List<int>> index = new Dictionary<string, List<int>>();
    readonly bool vodka;
    public bool ChangesAim { get; private set; }

    public Bindings(byte[] original, bool isVodka)
    {
        vodka = isVodka;
        string text = Utf8.GetString(original);
        if (text.Contains('\0')) throw new InvalidDataException("Expected UTF-8 INI.");
        lines = Regex.Split(text, @"(\r\n|\n|\r)");
        for (int i = 0; i < lines.Length; i += 2) {
            Match m = Entry.Match(lines[i]);
            if (!m.Success) continue;
            string key = m.Groups[2].Value.ToLowerInvariant();
            if (vodka && new[] {"vehicle_aim", "native_actions", "keyboard_driving"}.Contains(key))
                key = key.Replace("_", "");
            if (!index.ContainsKey(key)) index[key] = new List<int>();
            index[key].Add(i);
        }
    }

    static string Value(string line) { return Entry.Match(line).Groups[4].Value; }
    string Read(string key, string fallback = null)
    {
        if (!index.ContainsKey(key) && fallback != null) return fallback;
        if (!index.ContainsKey(key) || index[key].Count != 1)
            throw new InvalidDataException(L.Text("配置中需要且只能有一行 ", "Expected exactly one entry for ") + key);
        return Value(lines[index[key][0]]);
    }

    void Set(string key, string value)
    {
        int i = index[key].Single();
        Group old = Entry.Match(lines[i]).Groups[4];
        lines[i] = lines[i].Remove(old.Index, old.Length).Insert(old.Index, value);
    }

    static bool Off(string value)
    {
        return new[] {"none", "off", "unbound", ""}.Contains(value.Trim().ToLowerInvariant());
    }
    bool Enabled(string name)
    {
        string v = Read(name, "1").ToLowerInvariant();
        return !Off(v) && v != "0" && v != "false" && v != "no";
    }
    static string Key(string value)
    {
        string k = value.Trim().ToLowerInvariant();
        int n;
        if (k.StartsWith("0x") && int.TryParse(k.Substring(2), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out n)) return "0x" + n.ToString("x");
        return k;
    }

    void Reserve(string action, string code, string named)
    {
        string original = Read(action);
        bool present = false;
        foreach (var row in index)
            foreach (int i in row.Value)
                foreach (string key in Value(lines[i]).Split(',').Select(Key)) {
                    if (key != code && key != named) continue;
                    if (present || row.Key != action || key != code)
                        throw new InvalidDataException(named.ToUpperInvariant() +
                            L.Text(" 绑定冲突，请先检查 ", " conflicts with ") + row.Key);
                    present = true;
                }
        if (!present) Set(action, Off(original) ? code : original + ", " + code);
    }

    public byte[] Patch()
    {
        if ((vodka && !Enabled("enabled")) || !Enabled(vodka ? "keyboarddriving" : "keyboard_driving"))
            throw new InvalidDataException(L.Text("请先开启键鼠和键盘驾驶。", "Enable keyboard input and keyboard driving first."));
        Reserve(vodka ? "dpadup" : "dpad_up", "0x86", "f23");
        Reserve(vodka ? "b" : "cancel", "0x87", "f24");
        if (vodka && Enabled("nativeactions") && Read("vehicleaim", "Mouse2").Split(',').Select(Key)
            .Any(k => new[] {"mouse2", "rmb", "rightmouse", "0x2"}.Contains(k))) {
            ChangesAim = true;
            if (index.ContainsKey("vehicleaim")) Set("vehicleaim", "none");
            else {
                string eol = lines.Length > 1 ? lines[1] : Environment.NewLine;
                int last = lines.Length - 1;
                lines[last] += (lines[last].Length > 0 ? eol : "") + "VehicleAim = none" + eol;
            }
        }
        return Utf8.GetBytes(string.Concat(lines));
    }
}
