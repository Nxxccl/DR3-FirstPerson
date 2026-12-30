using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("DR3 First Person Setup")]
[assembly: AssemblyCompany("Nxxccl")]
[assembly: AssemblyVersion("1.1.0.0")]

internal static class Setup {
    internal const string Game = "deadrising3.exe", Plugin = "DR3View.addon64";
    const string Old = "ee5139f20d873e2fe81c440b80bd12bd917da8d0409669d3ba7673fa5a37ab04";
    const string SetupHash = "afe4c8f13048306307983b8b3d41d5bf00a86820440b0e57dea10950e1176445";
    const string DllHash = "0cee63f9c9f13f3ac909c5b4903f4dbb4b719a7ab3b4f13b0deaf83c814b94f7";
    const string Url = "https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe";
    internal static bool Chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
    internal static string T(string cn, string en) { return Chinese ? cn : en; }

    static string Hash(byte[] data) {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }
    static byte[] Resource(string name) {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var output = new MemoryStream()) {
            stream.CopyTo(output);
            return output.ToArray();
        }
    }
    internal static string Notices() {
        return Encoding.UTF8.GetString(Resource("LICENSE")) + "\n\n" +
               Encoding.UTF8.GetString(Resource("THIRD-PARTY-NOTICES.txt"));
    }
    internal static byte[] Extract(byte[] setup) {
        if (Hash(setup) != SetupHash) throw new InvalidDataException(T("ReShade 下载校验失败。", "ReShade download failed verification."));
        // Only this exact official 6.8.0 installer has this verified ZIP offset.
        using (var stream = new MemoryStream(setup, 153088, setup.Length - 153088, false))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        using (var input = zip.GetEntry("ReShade64.dll").Open())
        using (var output = new MemoryStream()) {
            input.CopyTo(output);
            byte[] data = output.ToArray();
            if (Hash(data) != DllHash) throw new InvalidDataException("ReShade64.dll SHA-256");
            return data;
        }
    }
    static byte[] Download() {
        try {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(Url);
            request.Timeout = request.ReadWriteTimeout = 30000;
            request.UserAgent = "DR3-FirstPerson-Setup/1.1.0";
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream()) {
                var buffer = new byte[4318424];
                int pos = 0, count;
                while (pos < buffer.Length && (count = stream.Read(buffer, pos, buffer.Length-pos)) > 0)
                    pos += count;
                if (pos != buffer.Length || stream.ReadByte() != -1) throw new InvalidDataException();
                return Extract(buffer);
            }
        } catch (Exception e) {
            throw new IOException(T("无法下载或校验 ReShade。请从 reshade.me 手动安装完整插件版后重试。", "Download or verification failed. Install ReShade with full add-on support from reshade.me and retry.") + "\n" + e.Message);
        }
    }

    internal static bool Valid(string dir) {
        if (String.IsNullOrWhiteSpace(dir)) return false;
        try {
            string exe = Path.Combine(dir, Game);
            if (!File.Exists(exe)) return false;
            var info = FileVersionInfo.GetVersionInfo(exe);
            return info.ProductName == "Dead Rising 3" && info.FileVersion == "1.0.0.6";
        } catch { return false; }
    }
    internal static string FindGame() {
        string local = AppDomain.CurrentDomain.BaseDirectory;
        if (Valid(local)) return local;
        var roots = new List<string>();
        try {
            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!String.IsNullOrEmpty(steam)) roots.Add(steam);
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            foreach (string root in roots.ToArray()) {
                string vdf = Path.Combine(root, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        roots.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
        } catch (Exception) { /* Manual selection remains available. */ }
        foreach (string root in roots) {
            try {
                string apps = Path.Combine(root, "steamapps");
                string manifest = Path.Combine(apps, "appmanifest_265550.acf");
                if (File.Exists(manifest)) {
                    var m = Regex.Match(File.ReadAllText(manifest), "\"installdir\"\\s+\"([^\"]+)\"");
                    if (m.Success && m.Groups[1].Value == Path.GetFileName(m.Groups[1].Value)) {
                        string path = Path.Combine(apps, "common", m.Groups[1].Value);
                        if (Valid(path)) return Path.GetFullPath(path);
                    }
                }
                foreach (string name in new []{"Dead Rising 3", "Dead Rising 3 - Apocalypse Edition"}) {
                    string path = Path.Combine(apps, "common", name);
                    if (Valid(path)) return Path.GetFullPath(path);
                }
            } catch (Exception) { continue; }
        }
        return "";
    }
    static void Regular(string file) {
        if (Directory.Exists(file) || (File.Exists(file) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0))
            throw new IOException(T("请检查重名目录或链接 ", "Check for a directory or link at ") + file);
    }
    static bool NeedsRuntime(string dir) {
        string ini = Path.Combine(dir, "ReShade.ini");
        if (File.Exists(ini)) {
            foreach (string line in File.ReadLines(ini)) {
                Match match = Regex.Match(line, @"^\s*AddonPath\s*=\s*(.*)$", RegexOptions.IgnoreCase);
                if (match.Success && match.Groups[1].Value.Trim().TrimEnd('\\','/') != "." && match.Groups[1].Value.Trim() != "")
                    throw new IOException(T("检测到自定义插件目录，请用 ZIP 手动安装。", "Custom add-on directory detected. Use the manual ZIP."));
                if (Regex.IsMatch(line, @"^\s*DisabledAddons\s*=.*DR3( First Person|View)", RegexOptions.IgnoreCase))
                    throw new IOException(T("请先在 ReShade 中启用 DR3 First Person。", "Enable DR3 First Person in ReShade first."));
            }
        }
        int found = 0;
        foreach (string name in new []{"dxgi.dll","d3d11.dll"}) {
            string file = Path.Combine(dir, name);
            Regular(file);
            if (!File.Exists(file)) continue;
            if (++found > 1 || new FileInfo(file).Length > 32*1024*1024 || !FullRuntime(file))
                throw new IOException(T("无法确认已有图形组件，已保留原文件。请检查完整插件版 ReShade 或使用 ZIP。", "Existing graphics files preserved. Check ReShade full add-on support or use the ZIP.") + "\n" + file);
        }
        return found == 0;
    }
    static bool FullRuntime(string file) {
        byte[] data = File.ReadAllBytes(file);
        if (Hash(data) == DllHash) return true;
        var info = FileVersionInfo.GetVersionInfo(file);
        if (info.ProductName != "ReShade" || info.FileMajorPart < 6 || data.Length < 64) return false;
        int pe = BitConverter.ToInt32(data,60);
        if (pe < 0 || pe > data.Length-6 || BitConverter.ToUInt16(data,pe+4) != 0x8664) return false;
        string ascii = Encoding.ASCII.GetString(data);
        return ascii.Contains("ReShadeRegisterAddon") && ascii.Contains("Loading add-on");
    }

    static void Save(string file, byte[] data, string expected) {
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) {
            try { fs.Write(data, 0, data.Length); fs.Flush(true); }
            catch { fs.Close(); File.Delete(temp); throw; }
        }
        try {
            if (Hash(File.ReadAllBytes(temp)) != Hash(data)) throw new IOException("Write verification failed.");
            if (expected == null) File.Move(temp, file);
            else {
                Regular(file);
                if (Hash(File.ReadAllBytes(file)) != expected) throw new IOException("File changed. Retry.");
                File.Replace(temp, file, null);
            }
        } finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    internal static string Apply(string dir, bool uninstall) {
        if (!Valid(dir)) throw new IOException(T("请选择 1.0.0.6 版 deadrising3.exe。", "Select deadrising3.exe version 1.0.0.6."));
        if (Process.GetProcessesByName("deadrising3").Length != 0)
            throw new IOException(T("请先退出游戏。", "Close Dead Rising 3 first."));
        string file = Path.Combine(dir, Plugin);
        Regular(file);
        byte[] plugin = Resource(Plugin);
        if (File.Exists(file) && new FileInfo(file).Length > 1048576) throw new IOException("Unexpected file: " + file);
        string prior = File.Exists(file) ? Hash(File.ReadAllBytes(file)) : null;
        if (prior != null && prior != Hash(plugin) && prior != Old)
            throw new IOException(T("已有其他版本的插件，为避免覆盖已停止。", "Unknown add-on version preserved.") + "\n" + file);
        if (uninstall) {
            if (prior != null) File.Delete(file);
            return T("插件已移除。已保留 ReShade 和其他模组。", "Add-on removed. ReShade and other mods were kept.");
        }
        bool add = NeedsRuntime(dir);
        string dxgi = Path.Combine(dir, "dxgi.dll");
        if (add) {
            var runtime = Download();
            if (Process.GetProcessesByName("deadrising3").Length != 0 || !NeedsRuntime(dir))
                throw new IOException(T("游戏或目录状态有变化，请退出游戏后重试。","Close the game and retry."));
            Save(dxgi, runtime, null);
        }
        try {
            if (prior != Hash(plugin)) Save(file, plugin, prior);
        } catch {
            if (add && File.Exists(dxgi) && Hash(File.ReadAllBytes(dxgi)) == DllHash) File.Delete(dxgi);
            throw;
        }
        return T("安装完成。进入单人游戏，步行时按 P 切换视角。", "Installed. Press P on foot in single player to switch views.");
    }
}

internal sealed class SetupForm : Form {
    readonly TextBox path = new TextBox();
    readonly Button install = new Button(), remove = new Button(), browse = new Button();
    readonly Label status = new Label();
    bool busy;
    static string T(string cn, string en) { return Setup.T(cn, en); }
    void Add(Control control, string text, int x, int y, int width, int height) {
        control.Text = text;
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
    }
    internal SetupForm() {
        Text = "DR3 First Person  1.1.0";
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font(T("Microsoft YaHei UI", "Segoe UI"), 9.5f);
        BackColor = Color.White;
        ForeColor = Color.FromArgb(33, 40, 48);
        ClientSize = new Size(542, 246);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        var title = new Label { Font = new Font(Font.FontFamily, 15, FontStyle.Bold) };
        Add(title, T("丧尸围城 3  ·  第一人称", "Dead Rising 3  ·  First Person"), 22, 18, 495, 36);
        Add(new Label(), T("游戏目录", "Game folder"), 24, 66, 482, 23);
        path.ReadOnly = true;
        path.BackColor = Color.White;
        Add(path, Setup.FindGame(), 26, 92, 394, 28);
        Add(browse, T("浏览…", "Browse…"), 428, 89, 88, 30);
        Add(status, "", 23, 133, 495, 45);
        status.ForeColor = Color.FromArgb(62,77,89);
        var license = new LinkLabel {LinkColor = Color.FromArgb(28,85,146)};
        Add(license,T("开源许可", "Licenses"), 23, 197, 106, 26);
        Add(remove, T("卸载插件", "Uninstall"), 252, 186, 112, 38);
        Add(install, T("一键安装", "Install"), 374, 186, 142, 38);
        install.FlatStyle = FlatStyle.Flat;
        install.FlatAppearance.BorderSize = 0;
        install.BackColor = Color.FromArgb(19,88,161);
        install.ForeColor = Color.White;
        install.Font = new Font(Font, FontStyle.Bold);
        browse.Click += delegate {
            using (var dialog = new OpenFileDialog { Filter="Dead Rising 3|deadrising3.exe", CheckFileExists=true }) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    path.Text = Path.GetDirectoryName(dialog.FileName);
                    RefreshState();
                }
            }
        };
        license.LinkClicked += delegate {
            using (var f = new Form {Text=license.Text, ClientSize=new Size(620,430), StartPosition=FormStartPosition.CenterParent}) {
                f.Controls.Add(new TextBox {ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical,
                    Dock=DockStyle.Fill, Text=Setup.Notices().Replace("\r","").Replace("\n","\r\n")});
                f.ShowDialog(this);
            }
        };
        install.Click += delegate { Run(false); };
        remove.Click += delegate { Run(true); };
        FormClosing += delegate(object sender, FormClosingEventArgs args) { args.Cancel = busy; };
        RefreshState();
    }
    void RefreshState() {
        install.Enabled = Setup.Valid(path.Text);
        remove.Enabled = install.Enabled && File.Exists(Path.Combine(path.Text,Setup.Plugin));
        install.Text = remove.Enabled ? T("更新 / 修复","Update / Repair") : T("一键安装","Install");
        status.Text = !install.Enabled ? T("请选择游戏目录中的 deadrising3.exe（1.0.0.6）。","Browse to deadrising3.exe (1.0.0.6).") :
            T("请先退出游戏。若缺少 ReShade，将从官网下载完整插件版。","Close the game. Missing ReShade will be downloaded from reshade.me with full add-on support.");
        AcceptButton = install.Enabled ? install : browse;
    }
    async void Run(bool uninstall) {
        string target = path.Text;
        busy = true;
        browse.Enabled = remove.Enabled = install.Enabled = false;
        status.Text = uninstall ? T("正在卸载…", "Removing…") : T("正在检查依赖并安装插件…", "Checking dependencies and installing…");
        try {
            string result = await Task.Run(() => Setup.Apply(target,uninstall));
            RefreshState();
            status.Text = result;
        } catch (Exception e) {
            RefreshState();
            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        } finally { busy = false; browse.Enabled = true; }
    }
    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupForm());
    }
}
