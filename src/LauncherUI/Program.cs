using System;
using System.Threading;
using System.Windows.Forms;

namespace BlackBeaconLauncher;

internal static class Program
{
    private const string MutexName = @"Local\BlackBeaconLauncher_SingleInstance";

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show(
                "Black Beacon Launcher is already running.",
                "Black Beacon Launcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.Run(new MainForm());
    }
}
