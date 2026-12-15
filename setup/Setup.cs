using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyTitle("Driver Focus")]
[assembly: System.Reflection.AssemblyProduct("Driver Focus")]

internal sealed class Setup : Form
{
    readonly TextBox folder = new TextBox();
    readonly Label host = new Label(), detail = new Label();
    readonly Button action = new Button();
    Install plan;
    readonly Color ink = Color.FromArgb(25, 34, 56);
    readonly Color accent = Color.FromArgb(30, 84, 199);

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Setup());
    }

    void Place(Control control, string text, int left, int top, int width, int height)
    {
        control.Text = text;
        control.SetBounds(left, top, width, height);
        Controls.Add(control);
    }

    internal Setup()
    {
        Text = L.Text("Driver Focus 安装助手", "Driver Focus Setup");
        Font = new Font(L.Chinese ? "Microsoft YaHei UI" : "Segoe UI", 10);
        BackColor = Color.White;
        ForeColor = ink;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(554, 342);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ShowIcon = false;
        AllowDrop = true;

        Place(new Label { Font = new Font("Segoe UI", 19, FontStyle.Bold) },
            "Driver Focus", 24, 15, 325, 43);
        Place(new Label { ForeColor = Color.SlateGray, TextAlign = ContentAlignment.MiddleRight },
            "1.4.0   /   Windows x64", 325, 22, 201, 30);
        Place(new Label(), L.Text("驾驶位长按右键聚焦，点按 Ctrl 返回。", "Hold right-click to focus in the driver's seat. Tap Ctrl to go back."),
            26, 63, 504, 28);

        Place(new Label { Font = new Font(Font, FontStyle.Bold) },
            L.Text("Larp 或 VODKA 所在文件夹", "Larp or VODKA folder"), 26, 102, 502, 24);
        Place(folder, "", 29, 131, 388, 30);
        var browse = new Button { FlatStyle = FlatStyle.System };
        Place(browse, L.Text("选择目录…", "Browse…"), 426, 128, 100, 32);
        Place(host, "", 26, 180, 500, 26);
        Place(detail, "", 26, 208, 506, 64);
        Place(new Label { ForeColor = Color.SlateGray },
            L.Text("内含 ViceHook · 已有版本会保留", "ViceHook included. Existing copies stay in place."),
            26, 294, 355, 42);
        action.FlatStyle = FlatStyle.Flat;
        action.FlatAppearance.BorderSize = 0;
        action.ForeColor = Color.White;
        Place(action, "", 390, 284, 136, 39);

        browse.Click += delegate {
            using (var pick = new FolderBrowserDialog()) {
                pick.Description = L.Text("选择含有 mods 和按键配置的文件夹", "Select the folder containing mods and the keyboard settings");
                pick.ShowNewFolderButton = false;
                if (pick.ShowDialog() == DialogResult.OK) folder.Text = pick.SelectedPath;
            }
        };
        DragEnter += (s, e) => {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (s, e) => {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null && paths.Length == 1 && Directory.Exists(paths[0])) folder.Text = paths[0];
        };
        folder.TextChanged += delegate { Preview(); };
        action.Click += delegate { Run(); };
        string here = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(here, "controls.ini")) || File.Exists(Path.Combine(here, "bindings.ini")))
            folder.Text = here;
        else Preview();
    }

    void Preview()
    {
        action.Enabled = false;
        action.Text = L.Text("安装", "Install");
        action.BackColor = Color.FromArgb(231, 236, 245);
        host.ForeColor = accent;
        plan = null;
        string path = folder.Text.Trim().Trim('"');
        if (!Directory.Exists(path)) {
            host.Text = L.Text("选择、粘贴或拖入游戏目录", "Choose, paste or drop the game folder here");
            detail.Text = L.Text("先正常退出游戏。安装前会自动备份原按键，可在这里撤销。",
                "Close the game first. Setup backs up your bindings and lets you undo the installation here.");
            return;
        }
        try {
            plan = new Install(path);
            bool undo = plan.Mode == Install.Action.Restore;
            bool done = plan.Mode == Install.Action.AlreadyInstalled;
            host.Text = (plan.Vodka ? "VODKA" : "LarpCity") + "   /   " + Path.GetFileName(plan.Ini);
            if (!undo && !done)
                host.Text += plan.AddHook ? L.Text("   ·   将安装 ViceHook ", "   ·   Add ViceHook ") +
                    (plan.Vodka ? "0.3.5" : "0.3.3") : L.Text("   ·   沿用已有 ViceHook", "   ·   Keep existing ViceHook");
            detail.Text = done ? L.Text("已安装，按键已就绪。无需重复操作。", "Already installed. Your bindings are ready.")
                : undo ? L.Text("已安装。撤销会恢复本次安装前的配置，并保留原先已有的插件。",
                    "Installed. Undo restores your original settings and keeps any pre-existing plugin.")
                : plan.ChangesAim ? L.Text("将备份按键并添加聚焦和返回。为避免右键冲突，会取消所有载具的原生右键瞄准绑定，包括插件未覆盖的车型。",
                    "Setup saves your keys and adds focus and back. To prevent conflicts, it removes the native right-click aim shortcut for all vehicles, even those outside Driver Focus.")
                : L.Text("将备份按键并添加聚焦和返回。现有自定义按键会保留。",
                    "Setup backs up the profile and adds focus and back. Existing custom bindings are preserved.");
            action.Enabled = !done;
            if (!done) action.BackColor = undo ? ink : accent;
            if (undo) action.Text = L.Text("撤销安装", "Undo setup");
            if (done) action.Text = L.Text("已安装", "Installed");
        } catch (Exception e) {
            host.ForeColor = Color.Firebrick;
            host.Text = L.Text("暂时无法安装", "Setup unavailable");
            detail.Text = e.Message;
        }
    }

    void Run()
    {
        if (plan == null) return;
        bool undo = plan.Mode == Install.Action.Restore;
        if (undo && MessageBox.Show(this, L.Text("确定还原安装前的状态？", "Restore the original setup?"),
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
        try {
            plan.Apply();
            MessageBox.Show(this, undo ? L.Text("已撤销安装。", "Setup undone.") :
                L.Text("安装完成。启动游戏，空手坐在驾驶位，对可互动目标按住右键。",
                    "Installed. Start the game, sit in the driver's seat with empty hands and hold right-click near an interactive target."),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        } catch (Exception e) {
            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Preview();
        }
    }
}
