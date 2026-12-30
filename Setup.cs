using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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
[assembly: AssemblyVersion("1.2.0.0")]

internal static class Setup {
    internal const string Game = "deadrising3.exe", Plugin = "DR3View.addon64";
    const string V110 = "67bfb4d055ca6a95fe20e4cfb3a5d884f699a4a0a05cb1a0ddd62ef2fc032816";
    const string Old = "ee5139f20d873e2fe81c440b80bd12bd917da8d0409669d3ba7673fa5a37ab04";
    const string SetupHash = "afe4c8f13048306307983b8b3d41d5bf00a86820440b0e57dea10950e1176445";
    const string DllHash = "0cee63f9c9f13f3ac909c5b4903f4dbb4b719a7ab3b4f13b0deaf83c814b94f7";
    const string Url = "https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe";
    static string T(Msg key) { return I18n.T(key); }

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
        if (Hash(setup) != SetupHash) throw new InvalidDataException(T(Msg.Checksum));
        // Only this exact official 6.8.0 installer has this verified ZIP offset.
        using (var stream = new MemoryStream(setup, 153088, setup.Length - 153088, false))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        using (var input = zip.GetEntry("ReShade64.dll").Open())
        using (var output = new MemoryStream()) {
            input.CopyTo(output);
            byte[] data = output.ToArray();
            if (Hash(data) != DllHash) throw new InvalidDataException(T(Msg.Verify));
            return data;
        }
    }
    static byte[] Download() {
        try {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(Url);
            request.Timeout = request.ReadWriteTimeout = 30000;
            request.UserAgent = "DR3-FirstPerson-Setup/1.2.0";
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
            throw new IOException(T(Msg.Download) + "\n" + e.Message);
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
            throw new IOException(T(Msg.Link) + "\n" + file);
    }
    static bool NeedsRuntime(string dir) {
        string ini = Path.Combine(dir, "ReShade.ini");
        if (File.Exists(ini)) {
            foreach (string line in File.ReadLines(ini)) {
                Match match = Regex.Match(line, @"^\s*AddonPath\s*=\s*(.*)$", RegexOptions.IgnoreCase);
                if (match.Success && match.Groups[1].Value.Trim().TrimEnd('\\','/') != "." && match.Groups[1].Value.Trim() != "")
                    throw new IOException(T(Msg.Custom));
                if (Regex.IsMatch(line, @"^\s*DisabledAddons\s*=.*DR3( First Person|View)", RegexOptions.IgnoreCase))
                    throw new IOException(T(Msg.Disabled));
            }
        }
        int found = 0;
        foreach (string name in new []{"dxgi.dll","d3d11.dll"}) {
            string file = Path.Combine(dir, name);
            Regular(file);
            if (!File.Exists(file)) continue;
            if (++found > 1 || new FileInfo(file).Length > 32*1024*1024 || !FullRuntime(file))
                throw new IOException(T(Msg.Conflict) + "\n" + file);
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
            if (Hash(File.ReadAllBytes(temp)) != Hash(data)) throw new IOException(T(Msg.Verify));
            if (expected == null) File.Move(temp, file);
            else {
                Regular(file);
                if (Hash(File.ReadAllBytes(file)) != expected) throw new IOException(T(Msg.Verify));
                File.Replace(temp, file, null);
            }
        } finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    internal static Msg Apply(string dir, bool uninstall) {
        if (!Valid(dir)) throw new IOException(T(Msg.Version));
        if (Process.GetProcessesByName("deadrising3").Length != 0)
            throw new IOException(T(Msg.Close));
        string file = Path.Combine(dir, Plugin);
        Regular(file);
        byte[] plugin = Resource(Plugin);
        if (File.Exists(file) && new FileInfo(file).Length > 1048576) throw new IOException(T(Msg.Unknown) + "\n" + file);
        string prior = File.Exists(file) ? Hash(File.ReadAllBytes(file)) : null;
        if (prior != null && prior != Hash(plugin) && prior != Old && prior != V110)
            throw new IOException(T(Msg.Unknown) + "\n" + file);
        if (uninstall) {
            if (prior != null) File.Delete(file);
            return Msg.Removed;
        }
        bool add = NeedsRuntime(dir);
        string dxgi = Path.Combine(dir, "dxgi.dll");
        if (add) {
            var runtime = Download();
            if (Process.GetProcessesByName("deadrising3").Length != 0 || !NeedsRuntime(dir))
                throw new IOException(T(Msg.Changed));
            Save(dxgi, runtime, null);
        }
        try {
            if (prior != Hash(plugin)) Save(file, plugin, prior);
        } catch {
            if (add && File.Exists(dxgi) && Hash(File.ReadAllBytes(dxgi)) == DllHash) File.Delete(dxgi);
            throw;
        }
        return Msg.Installed;
    }
}

internal sealed class SetupForm : Form {
    readonly TextBox path = new TextBox();
    readonly ToolTip directoryHint = new ToolTip();
    readonly Button install = new Button(), remove = new Button(), browse = new Button();
    readonly Label status = new Label(), heading = new Label(), folder = new Label();
    readonly LinkLabel license = new LinkLabel();
    readonly ComboBox languages = new ComboBox {
        DropDownStyle = ComboBoxStyle.DropDownList, MaxDropDownItems = 10, IntegralHeight = true
    };
    static string T(Msg key) { return I18n.T(key); }
    bool busy;
    bool valid, installed;
    Msg? result;

    void Add(Control control, int x, int y, int width, int height) {
        control.SetBounds(x,y,width,height);
        Controls.Add(control);
    }

    internal SetupForm() {
        Text = "DR3 First Person · Setup 1.2.0";
        AutoScaleMode = AutoScaleMode.None;
        Font = LocalFont(14, FontStyle.Regular);
        ClientSize = new Size(628, 254);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Add(heading, 22, 20, 397, 38);
        languages.Items.AddRange(I18n.Names);
        languages.SelectedIndex = I18n.Language;
        Add(languages, 430, 23, 172, 30);
        Add(folder, 24, 66, 562, 23);
        path.ReadOnly = true;
        path.TabStop = false;
        // Preserve the Windows path separator when switching to Japanese or Korean.
        path.Font = LocalFont(14, FontStyle.Regular, "Segoe UI");
        path.TextChanged += delegate {
            path.Select(0, 0);
            path.ScrollToCaret();
            directoryHint.SetToolTip(path, path.Text);
        };
        SetDirectory(Setup.FindGame());
        Add(path, 26, 92, 445, 28);
        Add(browse, 480, 89, 122, 31);
        Add(status, 23, 132, 581, 54);
        Add(license, 23, 203, 214, 28);
        Add(remove, 252, 193, 170, 38);
        Add(install, 432, 193, 170, 38);
        foreach (Button button in new[] { browse, remove, install })
            button.UseVisualStyleBackColor = true;
        languages.SelectedIndexChanged += delegate {
            if (languages.SelectedIndex < 0) return;
            I18n.Language = languages.SelectedIndex;
            Translate();
        };
        browse.Click += delegate {
            using (var dialog = new OpenFileDialog { Filter="Dead Rising 3|deadrising3.exe",
                    Title=T(Msg.Select), CheckFileExists=true, RestoreDirectory=true }) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    if (!String.Equals(Path.GetFileName(dialog.FileName),Setup.Game,StringComparison.OrdinalIgnoreCase)) {
                        MessageBox.Show(this,T(Msg.Version),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                        return;
                    }
                    SetDirectory(Path.GetDirectoryName(dialog.FileName));
                    RefreshState(null);
                }
            }
        };
        license.LinkClicked += delegate {
            using (var f = LicenseForm()) f.ShowDialog(this);
        };
        install.Click += delegate { Run(false); };
        remove.Click += delegate { Run(true); };
        FormClosing += delegate(object sender, FormClosingEventArgs args) { args.Cancel = busy; };
        RefreshState(null);
    }

    void SetDirectory(string directory) {
        path.Text = String.IsNullOrEmpty(directory) ? "" : Path.GetFullPath(directory);
    }

    Form LicenseForm() {
        var f = new Form { Text=license.Text, ClientSize=new Size(680,430), StartPosition=FormStartPosition.CenterParent };
        f.Controls.Add(new TextBox { ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical,
            Font=new Font("Consolas", 9.5f), Dock=DockStyle.Fill, Text=Setup.Notices().Replace("\r","").Replace("\n","\r\n") });
        return f;
    }

    // Reuse the fonts across language changes. The language picker always uses native names.
    readonly Dictionary<string,Font> fonts = new Dictionary<string,Font>();
    Font LocalFont(int size, FontStyle style, string family = null) {
        if (family == null) family = I18n.FontName();
        string key = family + size + style;
        if (!fonts.ContainsKey(key)) fonts[key] = new Font(family, size, style, GraphicsUnit.Pixel);
        return fonts[key];
    }
    protected override void Dispose(bool disposing) {
        base.Dispose(disposing);
        if (disposing) {
            directoryHint.Dispose();
            foreach (Font f in fonts.Values) f.Dispose();
            fonts.Clear();
        }
    }
    void Translate() {
        SuspendLayout();
        Font = LocalFont(14, FontStyle.Regular);
        heading.Font = LocalFont(21, FontStyle.Bold);
        heading.Text = T(Msg.Title);
        for (int px=20; px>=15 && TextRenderer.MeasureText(heading.Text, heading.Font).Width > heading.Width; --px)
            heading.Font = LocalFont(px, FontStyle.Bold);
        languages.AccessibleName = T(Msg.Language);
        folder.Text = path.AccessibleName = T(Msg.Folder);
        browse.Text = T(Msg.Browse);
        license.Text = T(Msg.Licenses);
        remove.Text = T(Msg.Uninstall);
        install.Text = T(installed ? Msg.Update : Msg.Install);
        status.Text = T(result ?? (valid ? Msg.Ready : String.IsNullOrEmpty(path.Text) ? Msg.Select : Msg.Version));
        ResumeLayout();
    }

    void RefreshState(Msg? message) {
        valid = Setup.Valid(path.Text);
        installed = valid && File.Exists(Path.Combine(path.Text,Setup.Plugin));
        busy = message == Msg.Removing || message == Msg.Installing;
        languages.Enabled = browse.Enabled = !busy;
        install.Enabled = valid && !busy;
        remove.Enabled = installed && !busy;
        result = message;
        AcceptButton = valid ? install : browse;
        Translate();
    }
    async void Run(bool uninstall) {
        if (busy) return;
        string target = path.Text;
        RefreshState(uninstall ? Msg.Removing : Msg.Installing);
        try {
            var message = await Task.Run(() => Setup.Apply(target,uninstall));
            RefreshState(message);
        } catch (Exception e) {
            RefreshState(null);
            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupForm());
    }
}
