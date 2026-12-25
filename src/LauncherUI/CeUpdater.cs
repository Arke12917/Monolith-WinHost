using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace BlackBeaconLauncher;

// What the update check found: whether any of the game's files is behind, which release it would bring, how much it downloads and its notes.
// Error is empty when the check worked; a failed check leaves the game playable (an offline player must still be able to start it).
internal sealed record CeUpdateStatus(bool Available, string Latest, double Megabytes, string Notes, string Error);

// The Cerulean Eternity in-game updater, as the PC launcher uses it: the launcher does not know the update format itself, it runs the updater program
// that the installer puts into the kit (scripts\ce_update\updrun.py, with the embedded Python) and reads the lines that program prints.
// Why a program and not C# code: the signed index, the step files and the apply logic are the same Python modules every other target is built and tested with.
internal static class CeUpdater
{
    // Where the updater program is, relative to the launcher's folder. A kit made before the updater existed does not have it, and then no update is offered.
    private const string ProgramPath = @"scripts\ce_update\updrun.py";

    // The folder under the game folder that holds the game's bundles, which are the files the updater tracks.
    private const string BundleFolder = @"BBWinHost_Data\StreamingAssets\assetbundles";

    // The words the program prints in front of each value (see the top of updrun.py).
    private const string KeyStatus = "STATUS ";
    private const string KeyNotes = "NOTES ";
    private const string KeyProgress = "PROGRESS ";
    private const string KeyError = "ERROR ";

    // True when this kit carries the updater, so the launcher knows whether a check can be made at all.
    public static bool IsInstalled(string rootDir) => File.Exists(Path.Combine(rootDir, ProgramPath));

    // Checks whether the game in `gameDir` is behind the published release; never throws, a problem comes back in Error.
    public static async Task<CeUpdateStatus> CheckAsync(string rootDir, string gameDir)
    {
        var lines = new List<string>();
        int code = await RunAsync(rootDir, "check", gameDir, lines.Add);
        string error = Find(lines, KeyError);
        if (code != 0 || error.Length > 0)
            return new CeUpdateStatus(false, "", 0, "", error.Length > 0 ? error : "the update check failed");

        string status = Find(lines, KeyStatus);
        if (!status.StartsWith("update ", StringComparison.Ordinal))
            return new CeUpdateStatus(false, "", 0, "", "");

        // The status reads "update <release> <megabytes>".
        string[] parts = status.Split(' ');
        double.TryParse(parts.Length > 2 ? parts[2] : "0", NumberStyles.Float, CultureInfo.InvariantCulture, out double megabytes);
        return new CeUpdateStatus(true, parts.Length > 1 ? parts[1] : "", megabytes, Find(lines, KeyNotes), "");
    }

    // Brings the game's files up to date, reporting (fraction, text) as the updater prints its progress; returns the error text, or "" when it worked.
    public static async Task<string> ApplyAsync(string rootDir, string gameDir, Action<double, string> progress)
    {
        var lines = new List<string>();
        int code = await RunAsync(rootDir, "apply", gameDir, line =>
        {
            lines.Add(line);
            if (!line.StartsWith(KeyProgress, StringComparison.Ordinal)) return;

            // A progress line reads "PROGRESS <fraction> <text>".
            string[] parts = line.Substring(KeyProgress.Length).Split(new[] { ' ' }, 2);
            if (double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double fraction))
                progress(fraction, parts.Length > 1 ? parts[1] : "");
        });
        string error = Find(lines, KeyError);
        if (error.Length > 0) return error;
        return code == 0 && Find(lines, KeyStatus) == "done" ? "" : "the update did not finish";
    }

    // The value of the last line that starts with `key`, or "" when there is none.
    private static string Find(List<string> lines, string key)
    {
        for (int i = lines.Count - 1; i >= 0; i--)
            if (lines[i].StartsWith(key, StringComparison.Ordinal))
                return lines[i].Substring(key.Length).Trim();
        return "";
    }

    // Runs the updater program with the kit's embedded Python and hands each line it prints to `onLine`; returns its exit code, or -1 when it could not be started.
    // "-I" keeps the program from reading any Python settings of the machine, so a player's own Python cannot change what it does.
    private static async Task<int> RunAsync(string rootDir, string command, string gameDir, Action<string> onLine)
    {
        string python = Path.Combine(rootDir, "python_embed", "python.exe");
        string program = Path.Combine(rootDir, ProgramPath);
        if (!File.Exists(python) || !File.Exists(program)) return -1;

        var info = new ProcessStartInfo(python)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        info.ArgumentList.Add("-I");
        info.ArgumentList.Add(program);
        info.ArgumentList.Add(command);
        info.ArgumentList.Add("--game-dir");
        info.ArgumentList.Add(Path.Combine(gameDir, BundleFolder));

        try
        {
            using var process = Process.Start(info);
            if (process == null) return -1;
            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();
            string? line;
            while ((line = await process.StandardOutput.ReadLineAsync()) != null)
                onLine(line);
            await process.WaitForExitAsync();
            return process.ExitCode;
        }
        catch (Exception ex) when (ex is IOException || ex is System.ComponentModel.Win32Exception)
        {
            onLine(KeyError + ex.Message);
            return -1;
        }
    }
}
