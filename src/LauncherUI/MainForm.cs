using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BlackBeaconLauncher;

public sealed class MainForm : Form
{
    private readonly TextBox _apkBox = new();
    private readonly TextBox _cdnBox = new();
    private readonly TextBox _criBox = new();
    private readonly TextBox _outBox = new();
    private readonly Label _criStatus = new();
    private readonly Button _installBtn = new();
    private readonly Button _launchBtn = new();
    private readonly Button _launchDebugBtn = new();
    private readonly Button _depsBtn = new();
    private readonly Button _exportLogBtn = new();
    private readonly ProgressBar _progress = new();
    private readonly TextBox _logBox = new();
    private readonly Button[] _browseBtns = new Button[4];

    private bool _isRunning;
    private readonly string _rootDir;
    private readonly string _configPath;

    private static readonly Color BgDark = Color.FromArgb(20, 22, 29);
    private static readonly Color BgCard = Color.FromArgb(30, 34, 45);
    private static readonly Color FgText = Color.FromArgb(236, 240, 248);
    private static readonly Color FgMuted = Color.FromArgb(156, 166, 184);
    private static readonly Color AccentBlue = Color.FromArgb(74, 140, 255);
    private static readonly Color GreenOk = Color.FromArgb(76, 217, 123);
    private static readonly Color RedWarn = Color.FromArgb(255, 92, 108);

    private sealed class LauncherConfig
    {
        public string ApkPath { get; set; } = "";
        public string CdnPath { get; set; } = "";
        public string CriwarePath { get; set; } = "";
        public string OutPath { get; set; } = "";
    }

    public MainForm()
    {
        _rootDir = ResolveRepoRoot();
        _configPath = Path.Combine(_rootDir, "launcher_config.json");

        Text = "Monolith — Installer & Launcher";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        ClientSize = new Size(780, 590);
        MinimumSize = new Size(720, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgDark;
        ForeColor = FgText;
        Font = new Font("Segoe UI", 9.5f);

        BuildUi();
        LoadConfig();
        UpdateCriwareStatus();
        UpdateLaunchButtons();

        Shown += (_, _) => CheckDependencies(showPopupAlways: false);
        FormClosing += (_, _) => SaveConfig();
    }

    private static string ResolveRepoRoot()
    {
        string baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        if (File.Exists(Path.Combine(baseDir, "scripts", "install.py")))
            return baseDir;
        DirectoryInfo? cur = new DirectoryInfo(baseDir);
        for (int i = 0; i < 5 && cur != null; i++, cur = cur.Parent)
        {
            if (File.Exists(Path.Combine(cur.FullName, "scripts", "install.py")))
                return cur.FullName;
        }
        return baseDir;
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Text = "Black Beacon — Native Windows Host",
            Font = new Font("Segoe UI Semibold", 14f),
            ForeColor = FgText,
            Location = new Point(22, 16),
            AutoSize = true
        };
        var subtitle = new Label
        {
            Text = "Configure Cerulean Eternity files, run the Win64 patcher, or launch the installed client.",
            ForeColor = FgMuted,
            Location = new Point(24, 44),
            AutoSize = true
        };
        Controls.Add(title);
        Controls.Add(subtitle);

        int y = 78;
        AddPathRow(0, "Patched .apk File", _apkBox, y, isFile: true);
        y += 56;
        AddPathRow(1, "Patched Game Data / CDN Folder", _cdnBox, y, isFile: false);
        y += 56;
        AddPathRow(2, "CRIWARE Win64 Folder (cri_ware_unity.dll & cri_mana_vpx.dll)", _criBox, y, isFile: false);
        _criStatus.Location = new Point(24, y + 48);
        _criStatus.AutoSize = true;
        _criStatus.Font = new Font("Segoe UI", 8.5f);
        Controls.Add(_criStatus);
        y += 72;
        AddPathRow(3, "Target Install Directory", _outBox, y, isFile: false);
        _outBox.TextChanged += (_, _) => UpdateLaunchButtons();
        _criBox.TextChanged += (_, _) => UpdateCriwareStatus();

        y += 64;
        ConfigureButton(_installBtn, "Install / Update", AccentBlue, new Point(24, y), 145);
        _installBtn.Click += async (_, _) => await RunInstallAsync();

        ConfigureButton(_launchBtn, "Launch Game", Color.FromArgb(46, 160, 95), new Point(179, y), 130);
        _launchBtn.Click += (_, _) => LaunchGame(debug: false);

        ConfigureButton(_launchDebugBtn, "Launch Debug (FPS)", Color.FromArgb(58, 66, 86), new Point(319, y), 150);
        _launchDebugBtn.Click += (_, _) => LaunchGame(debug: true);

        ConfigureButton(_depsBtn, "Check Deps", Color.FromArgb(58, 66, 86), new Point(479, y), 115);
        _depsBtn.Click += (_, _) => CheckDependencies(showPopupAlways: true);

        ConfigureButton(_exportLogBtn, "Export Log", Color.FromArgb(58, 66, 86), new Point(604, y), 115);
        _exportLogBtn.Click += (_, _) => ExportLog();

        Controls.Add(_installBtn);
        Controls.Add(_launchBtn);
        Controls.Add(_launchDebugBtn);
        Controls.Add(_depsBtn);
        Controls.Add(_exportLogBtn);

        y += 46;
        _progress.Location = new Point(24, y);
        _progress.Size = new Size(732, 14);
        _progress.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _progress.Style = ProgressBarStyle.Continuous;
        Controls.Add(_progress);

        y += 24;
        _logBox.Location = new Point(24, y);
        _logBox.Size = new Size(732, ClientSize.Height - y - 18);
        _logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BackColor = Color.FromArgb(14, 16, 21);
        _logBox.ForeColor = Color.FromArgb(214, 222, 235);
        _logBox.BorderStyle = BorderStyle.FixedSingle;
        _logBox.Font = new Font("Consolas", 9f);
        Controls.Add(_logBox);
    }

    private void AddPathRow(int idx, string labelText, TextBox box, int y, bool isFile)
    {
        var lbl = new Label
        {
            Text = labelText,
            ForeColor = FgMuted,
            Location = new Point(24, y),
            AutoSize = true
        };
        box.Location = new Point(24, y + 20);
        box.Size = new Size(636, 25);
        box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        box.BackColor = BgCard;
        box.ForeColor = FgText;
        box.BorderStyle = BorderStyle.FixedSingle;

        var btn = new Button
        {
            Text = "Browse...",
            Location = new Point(668, y + 19),
            Size = new Size(88, 26),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = BgCard,
            ForeColor = FgText,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(56, 64, 84);
        btn.Click += (_, _) =>
        {
            if (isFile)
            {
                using var dlg = new OpenFileDialog
                {
                    Title = labelText,
                    Filter = "APK Files (*.apk)|*.apk|All Files (*.*)|*.*"
                };
                if (!string.IsNullOrWhiteSpace(box.Text) && File.Exists(box.Text))
                    dlg.InitialDirectory = Path.GetDirectoryName(box.Text);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    box.Text = dlg.FileName;
            }
            else
            {
                using var dlg = new FolderBrowserDialog { Description = labelText };
                if (!string.IsNullOrWhiteSpace(box.Text) && Directory.Exists(box.Text))
                    dlg.SelectedPath = box.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    box.Text = dlg.SelectedPath;
            }
        };

        _browseBtns[idx] = btn;
        Controls.Add(lbl);
        Controls.Add(box);
        Controls.Add(btn);
    }

    private static void ConfigureButton(Button b, string text, Color bg, Point loc, int width)
    {
        b.Text = text;
        b.Location = loc;
        b.Size = new Size(width, 34);
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = bg;
        b.ForeColor = Color.White;
        b.Font = new Font("Segoe UI Semibold", 9.5f);
        b.FlatAppearance.BorderSize = 0;
        b.Cursor = Cursors.Hand;
    }

    private void UpdateCriwareStatus()
    {
        string dir = _criBox.Text.Trim();
        if (string.IsNullOrEmpty(dir))
        {
            _criStatus.ForeColor = RedWarn;
            _criStatus.Text = "No CRIWARE folder selected (optional: audio & .usm video will be disabled).";
            return;
        }
        bool hasUnity = File.Exists(Path.Combine(dir, "cri_ware_unity.dll"));
        bool hasVpx = File.Exists(Path.Combine(dir, "cri_mana_vpx.dll"));
        if (hasUnity && hasVpx)
        {
            _criStatus.ForeColor = GreenOk;
            _criStatus.Text = "OK: Found cri_ware_unity.dll and cri_mana_vpx.dll.";
        }
        else
        {
            _criStatus.ForeColor = RedWarn;
            _criStatus.Text = $"Missing in folder: {(hasUnity ? "" : "cri_ware_unity.dll ")}{(hasVpx ? "" : "cri_mana_vpx.dll")}";
        }
    }

    private void UpdateLaunchButtons()
    {
        string exe = Path.Combine(_outBox.Text.Trim(), "BBWinHost.exe");
        bool ready = !_isRunning && !string.IsNullOrWhiteSpace(_outBox.Text) && File.Exists(exe);
        _launchBtn.Enabled = ready;
        _launchDebugBtn.Enabled = ready;
    }

    private void SetRunning(bool running)
    {
        _isRunning = running;
        _apkBox.Enabled = !running;
        _cdnBox.Enabled = !running;
        _criBox.Enabled = !running;
        _outBox.Enabled = !running;
        foreach (var b in _browseBtns) b.Enabled = !running;
        _installBtn.Enabled = !running;
        _depsBtn.Enabled = !running;
        UpdateLaunchButtons();
    }

    private void AppendLog(string line)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLog(line));
            return;
        }
        _logBox.AppendText(line + Environment.NewLine);
        var m = Regex.Match(line, @"\[(\d+)/(\d+)\]");
        if (m.Success && int.TryParse(m.Groups[1].Value, out int done) && int.TryParse(m.Groups[2].Value, out int total) && total > 0)
        {
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = Math.Clamp(10 + (int)(done * 75.0 / total), 10, 85);
        }
        else if (line.Contains("Running Il2CppDumper")) _progress.Value = 5;
        else if (line.Contains("Injecting and patching")) _progress.Value = 88;
        else if (line.Contains("Migrating Unity TagManager")) _progress.Value = 95;
        else if (line.Contains("Installation complete!")) _progress.Value = 100;
    }

    private static (int exitCode, string output) RunQuickCommand(string exe, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(exe, args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (p == null) return (-1, "");
            string stdout = p.StandardOutput.ReadToEnd();
            string stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(4000);
            return (p.ExitCode, (stdout + "\n" + stderr).Trim());
        }
        catch
        {
            return (-1, "");
        }
    }

    private void CheckDependencies(bool showPopupAlways)
    {
        var lines = new System.Text.StringBuilder();
        bool missingRequired = false;

        // 1. Python 3.10+
        var (pyExe, pyPrefix) = ResolvePython();
        if (!string.IsNullOrEmpty(pyExe))
        {
            var (_, pyVer) = RunQuickCommand(pyExe, $"{pyPrefix}--version");
            lines.AppendLine($"[OK]   Python: {pyVer}");

            // 2. Python packages
            var (pkgRc, _) = RunQuickCommand(pyExe, $"{pyPrefix}-c \"import UnityPy, lz4, Crypto\"");
            lines.AppendLine(pkgRc == 0
                ? "[OK]   Python packages: UnityPy, lz4, pycryptodome"
                : "[INFO] Python packages: UnityPy / lz4 / pycryptodome will auto-install via pip during Install");
        }
        else
        {
            missingRequired = true;
            lines.AppendLine("[MISS] Python 3.10+ not found (install from https://www.python.org/downloads/)");
        }

        // 3. .NET 9 Runtime (skip requirement if self-contained)
        string winPatcherExe = Path.Combine(_rootDir, "tools", "WinPatcher", "WinPatcher.exe");
        bool isSelfContained = File.Exists(winPatcherExe) && new FileInfo(winPatcherExe).Length > 10 * 1024 * 1024;
        if (isSelfContained)
        {
            lines.AppendLine("[OK]   .NET 9 Runtime: Self-contained (bundled)");
        }
        else
        {
            var (dnRc, dnOut) = RunQuickCommand("dotnet", "--list-runtimes");
            if (dnRc == 0 && dnOut.Contains("Microsoft.NETCore.App 9."))
            {
                lines.AppendLine("[OK]   .NET 9 Runtime: Installed");
            }
            else
            {
                missingRequired = true;
                lines.AppendLine("[MISS] .NET 9 Runtime not found (install .NET 9 Desktop Runtime from https://dotnet.microsoft.com/download/dotnet/9.0)");
            }
        }

        // 4. Patcher tools
        bool hasWinPatcher = File.Exists(Path.Combine(_rootDir, "tools", "WinPatcher", "WinPatcher.exe"));
        bool hasCriPatcher = File.Exists(Path.Combine(_rootDir, "tools", "CriWarePatcher", "CriWarePatcher.exe"));
        if (hasWinPatcher && hasCriPatcher)
            lines.AppendLine("[OK]   Patchers: WinPatcher.exe & CriWarePatcher.exe");
        else
        {
            missingRequired = true;
            lines.AppendLine("[MISS] Patchers missing in tools\\ (WinPatcher.exe / CriWarePatcher.exe)");
        }

        // 5. Il2CppDumper
        bool hasDumper = File.Exists(Path.Combine(_rootDir, "tools", "Il2CppDumper", "Il2CppDumper.exe"));
        lines.AppendLine(hasDumper
            ? "[OK]   Il2CppDumper: Present in tools\\Il2CppDumper\\"
            : "[INFO] Il2CppDumper: Will auto-download from GitHub during Install");

        string report = lines.ToString().TrimEnd();
        _logBox.AppendText("=== Dependency Check ===" + Environment.NewLine + report + Environment.NewLine + Environment.NewLine);

        if (missingRequired || showPopupAlways)
        {
            string header = missingRequired
                ? "Some required dependencies are missing:\n\n"
                : "All required dependencies are installed!\n\n";
            MessageBox.Show(
                this,
                header + report,
                missingRequired ? "Missing Dependencies" : "Dependency Check",
                MessageBoxButtons.OK,
                missingRequired ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
    }

    private (string exe, string prefixArgs) ResolvePython()
    {
        string embedPy = Path.Combine(_rootDir, "python_embed", "python.exe");
        if (File.Exists(embedPy))
            return (embedPy, "");

        foreach (var cand in new[] { ("py", "-3 "), ("python", "") })
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo(cand.Item1, $"{cand.Item2}--version")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });
                p?.WaitForExit(3000);
                if (p?.ExitCode == 0) return cand;
            }
            catch { }
        }
        return ("", "");
    }

    private async Task RunInstallAsync()
    {
        string apk = _apkBox.Text.Trim();
        string cdn = _cdnBox.Text.Trim();
        string cri = _criBox.Text.Trim();
        string outDir = _outBox.Text.Trim();

        if (!File.Exists(apk))
        {
            MessageBox.Show(this, "Please select a valid patched .apk file.", "Missing APK", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(outDir))
        {
            MessageBox.Show(this, "Please select a target install directory.", "Missing Install Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var (pyExe, pyPrefix) = ResolvePython();
        if (string.IsNullOrEmpty(pyExe))
        {
            MessageBox.Show(this, "Python 3.10+ is required on PATH (or via 'py -3').", "Python Not Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string installPy = Path.Combine(_rootDir, "scripts", "install.py");
        if (!File.Exists(installPy))
        {
            MessageBox.Show(this, $"Installer script not found:\n{installPy}", "Missing Script", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        SaveConfig();
        _logBox.Clear();
        _progress.Value = 2;
        SetRunning(true);

        bool hasCri = !string.IsNullOrEmpty(cri) &&
                      File.Exists(Path.Combine(cri, "cri_ware_unity.dll")) &&
                      File.Exists(Path.Combine(cri, "cri_mana_vpx.dll"));
        string args = $"{pyPrefix}\"{installPy}\" --apk \"{apk}\" --out \"{outDir}\"";
        if (!string.IsNullOrEmpty(cdn)) args += $" --cdn \"{cdn}\"";
        args += hasCri ? $" --criware \"{cri}\"" : " --skip-criware";

        AppendLog($"> {pyExe} {args}");

        int exitCode = await Task.Run(() =>
        {
            var psi = new ProcessStartInfo(pyExe, args)
            {
                WorkingDirectory = _rootDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += (_, e) => { if (e.Data != null) AppendLog(e.Data); };
            proc.ErrorDataReceived += (_, e) => { if (e.Data != null) AppendLog("[ERR] " + e.Data); };
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
            return proc.ExitCode;
        });

        SetRunning(false);
        if (exitCode == 0)
        {
            _progress.Value = 100;
            AppendLog("[Launcher] Install finished successfully.");
        }
        else
        {
            var (errCode, errTitle, errExplain) = DiagnoseInstallError(_logBox.Text, exitCode);
            AppendLog("");
            AppendLog($"[Launcher] Install FAILED ({errCode}: {errTitle})");
            AppendLog($"[Launcher] {errExplain}");
            MessageBox.Show(
                this,
                $"Install failed ({errCode}: {errTitle})\n\n{errExplain}\n\nTip: Click 'Export Log' to save the full log.",
                $"Install Failed - {errCode}",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static (string code, string title, string explanation) DiagnoseInstallError(string log, int exitCode)
    {
        string low = (log ?? "").ToLowerInvariant();
        if (low.Contains("not found") && low.Contains("apk"))
            return ("ERR_NO_APK", "APK File Not Found", "The selected .apk file could not be opened. Verify the path exists and is readable.");
        if (low.Contains("2147516566") || (low.Contains("il2cppdumper") && low.Contains("dotnet")))
            return ("ERR_IL2CPP_DOTNET", "Il2CppDumper Runtime Error", "Il2CppDumper could not start due to a missing runtime. Delete tools\\Il2CppDumper\\ and re-run Install so the Windows .NET Framework release is downloaded.");
        if (low.Contains("il2cppdumper") && (low.Contains("timed out") || low.Contains("urlopen") || low.Contains("github")))
            return ("ERR_IL2CPP_DOWNLOAD", "Il2CppDumper Download Failed", "Could not download Il2CppDumper from GitHub. Check your internet connection or manually extract Il2CppDumper.exe into tools\\Il2CppDumper\\.");
        if (low.Contains("did not produce dummydll") || (low.Contains("il2cppdumper") && low.Contains("error")))
            return ("ERR_IL2CPP_FAILED", "Il2CppDumper Failed", "Il2CppDumper failed to extract DummyDll from libil2cpp.so + global-metadata.dat. Confirm you selected the valid Black Beacon Global APK.");
        if (low.Contains("modulenotfounderror") || low.Contains("pip"))
            return ("ERR_PIP_FAILED", "Python Dependency Install Failed", "A required Python package (UnityPy, lz4, or pycryptodome) failed to import or install. Run: py -3 -m pip install UnityPy lz4 pycryptodome");
        if (low.Contains("microsoft.netcore.app") || low.Contains("you must install .net") || low.Contains("-2147450730"))
            return ("ERR_DOTNET9_MISSING", ".NET 9 Runtime Missing", "WinPatcher / CriWarePatcher require .NET 9 Desktop Runtime (x64). Install it from https://dotnet.microsoft.com/download/dotnet/9.0 and retry.");
        if (low.Contains("winpatcher stderr") || low.Contains("criwarepatcher stderr"))
            return ("ERR_PATCHER_FAILED", "Managed Assembly Patcher Failed", "WinPatcher or CriWarePatcher failed while patching extracted DLLs. Check the log above for the exact assembly error.");
        if (low.Contains("failed to extract any hot-update dlls"))
            return ("ERR_HOTUPDATE_EXTRACT", "Hot-Update DLL Extraction Failed", "Could not find hot-update DLLs in the APK/CDN bundles. Ensure the APK is the patched Cerulean Eternity APK.");
        if (low.Contains("permissionerror") || low.Contains("access is denied") || low.Contains("being used by another process"))
            return ("ERR_ACCESS_DENIED", "File Locked / Permission Denied", "A target file is locked (is BBWinHost.exe still running?) or folder permissions are restricted. Close the game and retry.");
        if (low.Contains("no space left") || low.Contains("there is not enough space"))
            return ("ERR_DISK_FULL", "Insufficient Disk Space", "Repacking AssetBundles requires ~10 GB of free space on the target drive. Free up space or choose another Target Install Directory.");
        if (low.Contains("bulk_repack_win64") || low.Contains("failed="))
            return ("ERR_BUNDLE_REPACK", "AssetBundle Repack Failed", "One or more AssetBundles failed to decrypt/repack. Verify the APK and CDN folder are complete and not corrupted.");
        return ("ERR_UNKNOWN", $"Installer Exited With Code {exitCode}", "An unexpected error occurred during installation. Inspect the log box or click 'Export Log' for details.");
    }

    private void ExportLog()
    {
        try
        {
            using var dlg = new SaveFileDialog
            {
                Title = "Export Installer & Game Log",
                Filter = "Text Files (*.txt)|*.txt|Log Files (*.log)|*.log|All Files (*.*)|*.*",
                FileName = $"BlackBeacon_Log_{DateTime.Now:yyyyMMdd_HHmmss}.txt",
                InitialDirectory = Directory.Exists(_outBox.Text.Trim()) ? _outBox.Text.Trim() : _rootDir
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== BlackBeaconLauncher Log ===");
            sb.AppendLine($"Exported: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"APK: {_apkBox.Text.Trim()}");
            sb.AppendLine($"CDN: {_cdnBox.Text.Trim()}");
            sb.AppendLine($"CRIWARE: {_criBox.Text.Trim()}");
            sb.AppendLine($"Target: {_outBox.Text.Trim()}");
            sb.AppendLine();
            sb.AppendLine(_logBox.Text);

            string playerLog = Path.Combine(_outBox.Text.Trim(), "player.log");
            if (File.Exists(playerLog))
            {
                var allLines = File.ReadAllLines(playerLog);
                int skip = Math.Max(0, allLines.Length - 200);
                sb.AppendLine();
                sb.AppendLine($"=== Game player.log (last {allLines.Length - skip} of {allLines.Length} lines) ===");
                for (int i = skip; i < allLines.Length; i++)
                    sb.AppendLine(allLines[i]);
            }

            File.WriteAllText(dlg.FileName, sb.ToString());
            MessageBox.Show(this, $"Log exported to:\n{dlg.FileName}", "Export Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Failed to export log:\n{ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LaunchGame(bool debug)
    {
        SaveConfig();
        string outDir = _outBox.Text.Trim();
        string exe = Path.Combine(outDir, "BBWinHost.exe");
        if (!File.Exists(exe)) return;

        string logPath = Path.Combine(outDir, "player.log");
        string args = debug
            ? $"-force-gles -bb-debug -logFile \"{logPath}\""
            : $"-force-gles -logFile \"{logPath}\"";

        Process.Start(new ProcessStartInfo(exe, args)
        {
            WorkingDirectory = outDir,
            UseShellExecute = true
        });
    }

    private void LoadConfig()
    {
        _outBox.Text = Path.Combine(_rootDir, "Game");
        if (!File.Exists(_configPath)) return;
        try
        {
            var cfg = JsonSerializer.Deserialize<LauncherConfig>(File.ReadAllText(_configPath));
            if (cfg == null) return;
            if (!string.IsNullOrWhiteSpace(cfg.ApkPath)) _apkBox.Text = cfg.ApkPath;
            if (!string.IsNullOrWhiteSpace(cfg.CdnPath)) _cdnBox.Text = cfg.CdnPath;
            if (!string.IsNullOrWhiteSpace(cfg.CriwarePath)) _criBox.Text = cfg.CriwarePath;
            if (!string.IsNullOrWhiteSpace(cfg.OutPath)) _outBox.Text = cfg.OutPath;
        }
        catch { }
    }

    private void SaveConfig()
    {
        try
        {
            var cfg = new LauncherConfig
            {
                ApkPath = _apkBox.Text.Trim(),
                CdnPath = _cdnBox.Text.Trim(),
                CriwarePath = _criBox.Text.Trim(),
                OutPath = _outBox.Text.Trim()
            };
            File.WriteAllText(_configPath, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
