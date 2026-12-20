using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace BlackBeaconLauncher;

internal static class UpdateService
{
    public const string RepoSlug = "Arke12917/Monolith-WinHost";
    public const string RepoUrl = "https://github.com/Arke12917/Monolith-WinHost";
    public const string ReleasesUrl = "https://github.com/Arke12917/Monolith-WinHost/releases/latest";
    public const string ManifestUrl = "https://github.com/Arke12917/Monolith-WinHost/releases/latest/download/manifest.json";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        };
        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromMinutes(15)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"MonolithWinHostLauncher/{GetCurrentLauncherVersion()}");
        client.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        return client;
    }

    public static bool WasJustUpdatedLauncher { get; } = Array.Exists(
        Environment.GetCommandLineArgs(),
        a => string.Equals(a, "--updated-launcher", StringComparison.OrdinalIgnoreCase));

    public static string GetCurrentLauncherVersion()
    {
        var ver = typeof(UpdateService).Assembly.GetName().Version;
        if (ver == null) return "1.1.0";
        return $"{ver.Major}.{ver.Minor}.{Math.Max(0, ver.Build)}";
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(
        string currentGameVersion,
        string currentLauncherVersion,
        CancellationToken ct = default)
    {
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(8));

            string url = $"{ManifestUrl}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseContentRead, timeoutCts.Token).ConfigureAwait(false);

            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(false, null, false, false, $"HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase})");
            }

            string json = await resp.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
            var manifest = JsonSerializer.Deserialize<RemoteManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (manifest == null)
                return new UpdateCheckResult(false, null, false, false, "Invalid manifest JSON");

            bool launcherOutdated = manifest.Launcher != null &&
                                    !string.IsNullOrWhiteSpace(manifest.Launcher.ExeUrl) &&
                                    VersionComparer.IsNewer(manifest.Launcher.Version, currentLauncherVersion);

            bool gameOutdated = manifest.Game != null &&
                                !string.IsNullOrWhiteSpace(manifest.Game.PatchUrl) &&
                                VersionComparer.IsNewer(manifest.Game.Version, currentGameVersion);

            return new UpdateCheckResult(true, manifest, launcherOutdated, gameOutdated, "");
        }
        catch (OperationCanceledException)
        {
            return new UpdateCheckResult(false, null, false, false, "Update check timed out");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(false, null, false, false, ex.Message);
        }
    }

    public static async Task DownloadAndVerifyAsync(
        string url,
        string expectedSha256,
        string destinationPath,
        IProgress<DownloadProgress>? progress,
        CancellationToken ct)
    {
        string? dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        string tempPath = destinationPath + ".part";
        TryDelete(tempPath);

        try
        {
            using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            long totalBytes = resp.Content.Headers.ContentLength ?? -1;
            long received = 0;

            var sw = Stopwatch.StartNew();
            long lastReportMs = 0;
            long lastReportBytes = 0;
            double speed = 0;

            await using (var netStream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
            {
                byte[] buffer = new byte[81920];
                int read;
                while ((read = await netStream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    received += read;

                    long nowMs = sw.ElapsedMilliseconds;
                    if (nowMs - lastReportMs >= 65 || (totalBytes > 0 && received >= totalBytes))
                    {
                        double dt = Math.Max(0.001, (nowMs - lastReportMs) / 1000.0);
                        double instSpeed = (received - lastReportBytes) / dt;
                        speed = speed <= 0 ? instSpeed : (speed * 0.65 + instSpeed * 0.35);
                        lastReportMs = nowMs;
                        lastReportBytes = received;

                        progress?.Report(new DownloadProgress(received, totalBytes, speed));
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(expectedSha256))
            {
                string actual = await ComputeSha256Async(tempPath, ct).ConfigureAwait(false);
                if (!string.Equals(actual, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    TryDelete(tempPath);
                    throw new InvalidDataException($"SHA-256 mismatch. Expected {expectedSha256}, got {actual}.");
                }
            }

            if (File.Exists(destinationPath))
                File.Delete(destinationPath);
            File.Move(tempPath, destinationPath);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    public static bool IsGameRunning()
    {
        try
        {
            return Process.GetProcessesByName("BBWinHost").Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static Task ApplyGamePatchAsync(
        string zipPath,
        string gameDir,
        string hostRootDir,
        string newVersion,
        Action<string>? statusCallback,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            if (IsGameRunning())
                throw new IOException("BBWinHost.exe is currently running. Please close the game and retry.");

            if (!Directory.Exists(gameDir))
                Directory.CreateDirectory(gameDir);

            string runtimeDir = Path.Combine(hostRootDir, "runtime");
            bool updateRuntimeToo = Directory.Exists(runtimeDir) &&
                                    !PathsEqual(runtimeDir, gameDir);

            statusCallback?.Invoke("Applying runtime patch...");

            string gameDirFull = Path.GetFullPath(gameDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string runtimeDirFull = Path.GetFullPath(runtimeDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            using var archive = ZipFile.OpenRead(zipPath);
            int applied = 0;

            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                if (string.IsNullOrEmpty(entry.Name))
                    continue; // directory entry

                string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);

                // Strip optional leading "runtime\" prefix inside patch zip
                if (rel.StartsWith("runtime" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    rel = rel.Substring("runtime".Length + 1);

                // Never overwrite user game data, logs, or launcher configs
                if (IsProtectedPath(rel))
                    continue;

                string destGame = Path.GetFullPath(Path.Combine(gameDir, rel));
                if (!destGame.StartsWith(gameDirFull, StringComparison.OrdinalIgnoreCase))
                    continue; // Zip Slip guard

                if (!(IsGamePatchedMetadata(rel) && File.Exists(destGame)))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destGame)!);
                    entry.ExtractToFile(destGame, overwrite: true);
                }

                if (updateRuntimeToo)
                {
                    string destRuntime = Path.GetFullPath(Path.Combine(runtimeDir, rel));
                    if (destRuntime.StartsWith(runtimeDirFull, StringComparison.OrdinalIgnoreCase))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(destRuntime)!);
                        entry.ExtractToFile(destRuntime, overwrite: true);
                    }
                }

                applied++;
            }

            if (applied == 0)
                throw new InvalidDataException("Patch archive contained no valid runtime files.");

            EnsureGameScriptingAssemblies(gameDir);
            WriteLocalVersionState(hostRootDir, gameDir, newVersion, GetCurrentLauncherVersion());
            TryDelete(zipPath);
        }, ct);
    }

    public static void LaunchSelfUpdateAndExit(string downloadedExePath)
    {
        string currentExe = Application.ExecutablePath;
        int currentPid = Process.GetCurrentProcess().Id;
        string scriptPath = Path.Combine(Path.GetTempPath(), $"bb_launcher_update_{Guid.NewGuid():N}.cmd");

        // Wait for current PID to exit, swap exe, relaunch, then delete helper script
        string script =
            "@echo off\r\n" +
            "setlocal\r\n" +
            $"set \"PID={currentPid}\"\r\n" +
            $"set \"SRC={downloadedExePath}\"\r\n" +
            $"set \"DST={currentExe}\"\r\n" +
            ":wait\r\n" +
            "tasklist /FI \"PID eq %PID%\" 2>NUL | find /I \"%PID%\" >NUL\r\n" +
            "if %ERRORLEVEL%==0 (\r\n" +
            "  ping 127.0.0.1 -n 2 >NUL\r\n" +
            "  goto wait\r\n" +
            ")\r\n" +
            "move /Y \"%SRC%\" \"%DST%\" >NUL\r\n" +
            "if errorlevel 1 (\r\n" +
            "  copy /Y \"%SRC%\" \"%DST%\" >NUL\r\n" +
            "  del /F /Q \"%SRC%\" >NUL 2>&1\r\n" +
            ")\r\n" +
            "start \"\" \"%DST%\" --updated-launcher\r\n" +
            "(goto) 2>nul & del /F /Q \"%~f0\"\r\n";

        File.WriteAllText(scriptPath, script);

        Process.Start(new ProcessStartInfo("cmd.exe", $"/C \"{scriptPath}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath()
        });

        Application.Exit();
    }

    public static LocalVersionState ReadLocalVersionState(string hostRootDir, string gameDir, string fallbackGameVer)
    {
        foreach (string path in new[]
                 {
                     Path.Combine(gameDir, "version.json"),
                     Path.Combine(hostRootDir, "version.json")
                 })
        {
            if (!File.Exists(path)) continue;
            try
            {
                var st = JsonSerializer.Deserialize<LocalVersionState>(File.ReadAllText(path));
                if (st != null)
                {
                    if (string.IsNullOrWhiteSpace(st.GameVersion))
                        st.GameVersion = fallbackGameVer;
                    st.LauncherVersion = GetCurrentLauncherVersion();
                    return st;
                }
            }
            catch { }
        }

        return new LocalVersionState
        {
            GameVersion = fallbackGameVer,
            LauncherVersion = GetCurrentLauncherVersion()
        };
    }

    public static void WriteLocalVersionState(string hostRootDir, string gameDir, string gameVersion, string launcherVersion)
    {
        var st = new LocalVersionState
        {
            GameVersion = gameVersion,
            LauncherVersion = launcherVersion,
            LastCheckedUtc = DateTime.UtcNow.ToString("O")
        };
        string json = JsonSerializer.Serialize(st, new JsonSerializerOptions { WriteIndented = true });

        try
        {
            if (Directory.Exists(gameDir))
                File.WriteAllText(Path.Combine(gameDir, "version.json"), json);
        }
        catch { }

        try
        {
            if (Directory.Exists(hostRootDir))
                File.WriteAllText(Path.Combine(hostRootDir, "version.json"), json);
        }
        catch { }
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] units = { "B", "KB", "MB", "GB" };
        double v = bytes;
        int idx = 0;
        while (v >= 1024.0 && idx < units.Length - 1)
        {
            v /= 1024.0;
            idx++;
        }
        return idx >= 2 ? $"{v:0.00} {units[idx]}" : $"{v:0.0} {units[idx]}";
    }

    public static void EnsureGameScriptingAssemblies(string gameDir)
    {
        try
        {
            string dataDir = Path.Combine(gameDir, "BBWinHost_Data");
            string saPath = Path.Combine(dataDir, "ScriptingAssemblies.json");
            string managedDir = Path.Combine(dataDir, "Managed");
            if (!File.Exists(saPath) || !Directory.Exists(managedDir)) return;

            var root = JsonNode.Parse(File.ReadAllText(saPath))?.AsObject();
            if (root == null) return;
            var names = root["names"]?.AsArray();
            var types = root["types"]?.AsArray();
            if (names == null || types == null) return;

            var existing = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in names)
            {
                string? s = n?.GetValue<string>();
                if (!string.IsNullOrEmpty(s)) existing.Add(s);
            }

            string[] gameAssemblies =
            {
                "AstarPathfindingProject.dll", "NaughtyAttributes.Core.dll", "UnityLogsViewer.dll",
                "Hairibar.NaughtyExtensions.dll", "GameUpdate.dll", "Hairibar.EngineExtensions.dll",
                "Hairibar.Ragdoll.Core.dll", "Hairibar.Ragdoll.Animation.dll", "BakeryRuntimeAssembly.dll",
                "spine-unity.dll", "Assembly-CSharp.dll", "CriWareImpl.dll", "HostBootstrap.dll",
                "Cinemachine.dll", "DOTween.dll", "DOTween.Modules.dll", "DOTweenPro.dll", "DOTweenPro.Scripts.dll", "Newtonsoft.Json.dll",
                "LitJson.dll", "UniRx.Async.dll", "AOTMain.dll", "Pathfinding.Ionic.Zip.Reduced.dll",
                "Unpacker.dll", "HiveSDKv4.dll", "XIGNCode3.dll", "GooglePlayGamesUtil.dll"
            };

            int added = 0;
            foreach (string fn in gameAssemblies)
            {
                if (existing.Contains(fn)) continue;
                if (!File.Exists(Path.Combine(managedDir, fn))) continue;

                names.Add(fn);
                types.Add(16);
                existing.Add(fn);
                added++;
            }

            if (added > 0)
            {
                File.WriteAllText(saPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = false }), new UTF8Encoding(false));
            }
        }
        catch { }
    }

    private static bool IsGamePatchedMetadata(string rel)
    {
        string low = rel.ToLowerInvariant().Replace('/', '\\');
        return low.EndsWith("\\scriptingassemblies.json") ||
               low.Equals("scriptingassemblies.json") ||
               low.EndsWith("\\globalgamemanagers") ||
               low.Equals("globalgamemanagers");
    }

    private static bool IsProtectedPath(string rel)
    {
        string low = rel.ToLowerInvariant().Replace('/', '\\');
        return low.Contains("\\streamingassets\\") ||
               low.StartsWith("streamingassets\\") ||
               low.EndsWith(".log") ||
               low.EndsWith("launcher_config.json");
    }

    private static bool PathsEqual(string a, string b)
    {
        return string.Equals(
            Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
            Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct)
    {
        await using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        using var sha = SHA256.Create();
        byte[] hash = await sha.ComputeHashAsync(fs, ct).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
