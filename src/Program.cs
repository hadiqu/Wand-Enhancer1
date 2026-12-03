using System.Diagnostics;
using System.Text;

namespace WandDiagnostics;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            var result = Detector.Scan(Array.Empty<string>());
            return result.Count == 0 ? 0 : 1;
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new MainWindow());
        return 0;
    }
}

internal static class Detector
{
    internal static string[] Defaults()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programs = Path.Combine(root, "Programs");
        return new[] { Path.Combine(root, "Wand"), Path.Combine(root, "WeMod"),
            Path.Combine(programs, "Wand"), Path.Combine(programs, "WeMod"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Wand"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WeMod") };
    }

    internal static List<string> Scan(IEnumerable<string> roots)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(root)) continue;
            var dirs = new List<string> { root };
            try { dirs.AddRange(Directory.EnumerateDirectories(root, "app-*", SearchOption.TopDirectoryOnly)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { result.Add("Directory access: " + root + " — " + ex.Message); }
            foreach (var dir in dirs)
            foreach (var name in new[] {"Wand.exe", "WeMod.exe"})
            {
                var file = Path.Combine(dir, name);
                if (!File.Exists(file) || !seen.Add(file)) continue;
                try
                {
                    var v = FileVersionInfo.GetVersionInfo(file);
                    var info = new FileInfo(file);
                    result.Add($"{name}\r\nVersion: {v.ProductVersion ?? v.FileVersion ?? "Unknown"}\r\nPath: {file}\r\nSize: {info.Length:N0} bytes\r\nModified UTC: {info.LastWriteTimeUtc:u}");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { result.Add("Unable to read " + file + ": " + ex.Message); }
            }
        }
        return result;
    }
}

internal sealed class MainWindow : Form
{
    private readonly TextBox report = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, WordWrap = false, Font = new Font("Consolas", 10) };
    private string? selected;

    public MainWindow()
    {
        Text = "Wand Diagnostics 1.0 — Read only";
        Width = 900; Height = 600; MinimumSize = new Size(620, 400);
        StartPosition = FormStartPosition.CenterScreen;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(8), AutoScroll = true };
        AddButton(bar, "Scan", RefreshReport);
        AddButton(bar, "Choose folder", ChooseFolder);
        AddButton(bar, "Copy report", () => { try { Clipboard.SetText(report.Text); } catch (Exception ex) { ShowError(ex); } });
        AddButton(bar, "Save report", SaveReport);
        var note = new Label { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(8), Text = "Read-only diagnostics. No patching, injection, network access or licensing changes." };
        Controls.Add(report); Controls.Add(note); Controls.Add(bar);
        Shown += (_, _) => RefreshReport();
    }

    private static void AddButton(FlowLayoutPanel bar, string text, Action action)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 32 };
        b.Click += (_, _) => action(); bar.Controls.Add(b);
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Select the Wand installation folder" };
        if (dialog.ShowDialog(this) == DialogResult.OK) { selected = dialog.SelectedPath; RefreshReport(); }
    }

    private void RefreshReport()
    {
        var roots = Detector.Defaults().ToList();
        if (selected != null) roots.Insert(0, selected);
        var lines = Detector.Scan(roots);
        report.Text = "WAND DIAGNOSTICS 1.0\r\nGenerated UTC: " + DateTime.UtcNow.ToString("u") +
            "\r\nWindows: " + Environment.OSVersion.VersionString +
            "\r\n\r\n" + (lines.Count == 0 ? "No installation found. Choose the installation folder manually." : string.Join("\r\n\r\n", lines));
    }

    private void SaveReport()
    {
        using var dialog = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt", FileName = "wand-diagnostics.txt" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { File.WriteAllText(dialog.FileName, report.Text, Encoding.UTF8); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void ShowError(Exception ex) => MessageBox.Show(this, ex.Message, "Diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
