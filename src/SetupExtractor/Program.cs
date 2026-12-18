using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BlackBeaconSetup;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new SetupForm());
    }
}

public sealed class SetupForm : Form
{
    private readonly TextBox _dirBox = new();
    private readonly Button _browseBtn = new();
    private readonly Button _installBtn = new();
    private readonly CheckBox _shortcutChk = new();
    private readonly ProgressBar _progress = new();
    private readonly Label _status = new();

    public SetupForm()
    {
        Text = "Monolith — Installer & Updater";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        ClientSize = new Size(560, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(20, 22, 29);
        ForeColor = Color.FromArgb(236, 240, 248);
        Font = new Font("Segoe UI", 9.5f);

        Controls.Add(new Label
        {
            Text = "Monolith — Installer & Updater",
            Font = new Font("Segoe UI Semibold", 13f),
            Location = new Point(20, 16),
            AutoSize = true
        });
        Controls.Add(new Label
        {
            Text = "Installs or updates launcher & tools (preserves existing Game\\ & config).",
            ForeColor = Color.FromArgb(156, 166, 184),
            Location = new Point(22, 44),
            AutoSize = true
        });
        Controls.Add(new Label
        {
            Text = "Install Folder",
            ForeColor = Color.FromArgb(156, 166, 184),
            Location = new Point(22, 78),
            AutoSize = true
        });

        _dirBox.Location = new Point(22, 100);
        _dirBox.Size = new Size(422, 25);
        _dirBox.BackColor = Color.FromArgb(30, 34, 45);
        _dirBox.ForeColor = ForeColor;
        _dirBox.BorderStyle = BorderStyle.FixedSingle;
        _dirBox.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BlackBeaconPC");
        _dirBox.TextChanged += (_, _) => UpdateInstallModeUi();

        _browseBtn.Text = "Browse...";
        _browseBtn.Location = new Point(452, 99);
        _browseBtn.Size = new Size(86, 26);
        _browseBtn.FlatStyle = FlatStyle.Flat;
        _browseBtn.BackColor = Color.FromArgb(30, 34, 45);
        _browseBtn.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog { SelectedPath = _dirBox.Text };
            if (dlg.ShowDialog(this) == DialogResult.OK) _dirBox.Text = dlg.SelectedPath;
        };

        _shortcutChk.Text = "Create Desktop Shortcut";
        _shortcutChk.Checked = true;
        _shortcutChk.Location = new Point(22, 136);
        _shortcutChk.AutoSize = true;

        _progress.Location = new Point(22, 168);
        _progress.Size = new Size(516, 14);
        _progress.Style = ProgressBarStyle.Continuous;

        _status.Text = "Ready to install.";
        _status.ForeColor = Color.FromArgb(156, 166, 184);
        _status.Location = new Point(22, 190);
        _status.Size = new Size(370, 22);

        _installBtn.Text = "Install & Launch";
        _installBtn.Location = new Point(400, 194);
        _installBtn.Size = new Size(138, 34);
        _installBtn.FlatStyle = FlatStyle.Flat;
        _installBtn.FlatAppearance.BorderSize = 0;
        _installBtn.BackColor = Color.FromArgb(74, 140, 255);
        _installBtn.ForeColor = Color.White;
        _installBtn.Font = new Font("Segoe UI Semibold", 9.5f);
        _installBtn.Click += async (_, _) => await ExtractAndLaunchAsync();

        Controls.Add(_dirBox);
        Controls.Add(_browseBtn);
        Controls.Add(_shortcutChk);
        Controls.Add(_progress);
        Controls.Add(_status);
        Controls.Add(_installBtn);

        UpdateInstallModeUi();
    }

    private void UpdateInstallModeUi()
    {
        string dir = _dirBox.Text.Trim();
        bool isUpdate = !string.IsNullOrWhiteSpace(dir) &&
            (File.Exists(Path.Combine(dir, "BlackBeaconLauncher.exe")) ||
             Directory.Exists(Path.Combine(dir, "scripts")));

        _installBtn.Text = isUpdate ? "Update & Launch" : "Install & Launch";
        _status.Text = isUpdate
            ? "Existing install detected (Game\\ & config preserved)."
            : "Ready to install.";
    }

    private static bool EnsureTargetProcessesClosed(string targetDir, IWin32Window owner)
    {
        string fullTarget = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string[] names = { "BlackBeaconLauncher", "BBWinHost" };
        var running = new System.Collections.Generic.List<Process>();

        foreach (string name in names)
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    string? exePath = p.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(exePath) &&
                        exePath.StartsWith(fullTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        running.Add(p);
                    }
                    else
                    {
                        p.Dispose();
                    }
                }
                catch
                {
                    p.Dispose();
                }
            }
        }

        if (running.Count == 0) return true;

        var res = MessageBox.Show(
            owner,
            "BlackBeaconLauncher.exe or BBWinHost.exe is currently running from the target folder.\n\nClose them automatically to continue updating?",
            "Close Running Apps",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (res != DialogResult.Yes)
        {
            foreach (var p in running) p.Dispose();
            return false;
        }

        foreach (var p in running)
        {
            try
            {
                if (!p.HasExited)
                {
                    p.CloseMainWindow();
                    if (!p.WaitForExit(2000))
                        p.Kill();
                }
            }
            catch { }
            finally { p.Dispose(); }
        }
        return true;
    }

    private async Task ExtractAndLaunchAsync()
    {
        string targetDir = _dirBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(targetDir)) return;

        bool isUpdate = File.Exists(Path.Combine(targetDir, "BlackBeaconLauncher.exe")) ||
                        Directory.Exists(Path.Combine(targetDir, "scripts"));

        if (isUpdate && !EnsureTargetProcessesClosed(targetDir, this))
            return;

        _dirBox.Enabled = false;
        _browseBtn.Enabled = false;
        _shortcutChk.Enabled = false;
        _installBtn.Enabled = false;
        _status.Text = isUpdate ? "Updating launcher & tools..." : "Installing files...";

        try
        {
            await Task.Run(() =>
            {
                Directory.CreateDirectory(targetDir);

                if (isUpdate)
                {
                    // Clean setup-owned directories to prevent stale/locked-attribute conflicts;
                    // Game\, launcher_config.json, and _work\ are preserved.
                    foreach (string sub in new[] { "python_embed", "tools", "scripts", "runtime" })
                    {
                        string subPath = Path.Combine(targetDir, sub);
                        if (Directory.Exists(subPath))
                            Directory.Delete(subPath, recursive: true);
                    }
                }

                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")
                    ?? throw new InvalidOperationException("Embedded payload.zip not found.");
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                int total = Math.Max(1, archive.Entries.Count);
                int done = 0;

                string fullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                foreach (var entry in archive.Entries)
                {
                    string destPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                    if (!destPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(destPath.TrimEnd(Path.DirectorySeparatorChar), fullRoot.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(destPath);
                    }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
                        if (File.Exists(destPath))
                            File.SetAttributes(destPath, FileAttributes.Normal);
                        entry.ExtractToFile(destPath, overwrite: true);
                    }
                    done++;
                    if (done % 10 == 0 || done == total)
                    {
                        int pct = Math.Clamp((int)(done * 100.0 / total), 0, 100);
                        BeginInvoke(() =>
                        {
                            _progress.Value = pct;
                            _status.Text = isUpdate ? $"Updating ({done}/{total})..." : $"Installing ({done}/{total})...";
                        });
                    }
                }
            });

            string launcherExe = Path.Combine(targetDir, "BlackBeaconLauncher.exe");
            if (_shortcutChk.Checked && File.Exists(launcherExe))
                CreateDesktopShortcut(launcherExe, targetDir);

            if (File.Exists(launcherExe))
            {
                Process.Start(new ProcessStartInfo(launcherExe)
                {
                    WorkingDirectory = targetDir,
                    UseShellExecute = true
                });
            }
            Close();
        }
        catch (Exception ex)
        {
            _dirBox.Enabled = true;
            _browseBtn.Enabled = true;
            _shortcutChk.Enabled = true;
            _installBtn.Enabled = true;
            _status.Text = "Extraction failed.";
            MessageBox.Show(this, ex.Message, "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void CreateDesktopShortcut(string targetExe, string workDir)
    {
        try
        {
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Monolith.lnk");
            string ps = $"$s=(New-Object -COM WScript.Shell).CreateShortcut('{lnk.Replace("'", "''")}');$s.TargetPath='{targetExe.Replace("'", "''")}';$s.WorkingDirectory='{workDir.Replace("'", "''")}';$s.Save()";
            Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -WindowStyle Hidden -Command \"{ps}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            })?.WaitForExit(3000);
        }
        catch { }
    }
}
