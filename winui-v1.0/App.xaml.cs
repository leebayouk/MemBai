using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using System;
using System.IO;
using System.Threading.Tasks;

namespace MemBai
{
    // MemBai v1.0 — a memory cleaner like MemReduct, rebuilt in
    // WinUI 3 with a modern dashboard: a big RAM gauge, Used / Free /
    // Standby / Cached cards, a live 60-second graph, and a Clean
    // Memory button. Settings live in LocalSettings; the startup log
    // lives in %LocalAppData%\MemBai\startup.log.
    public partial class App : Application
    {
        public static Window MainWindowInstance { get; private set; }

        public App()
        {
            InitializeComponent();
            UnhandledException += (s, e) =>
            {
                try { LogStartup("UNHANDLED: " + e.Exception.ToString()); } catch { }
                try { e.Handled = true; } catch { }
            };
        }

        // Append one line to the startup log in
        // %LocalAppData%\MemBai\startup.log, so a failure to open
        // leaves a readable log instead of dying silently.
        public static void LogStartup(string line)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemBai");
                try { Directory.CreateDirectory(dir); } catch { }
                string path = Path.Combine(dir, "startup.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n");
            }
            catch { }
        }

        // Fully qualified LaunchActivatedEventArgs: the short name is
        // ambiguous in WinUI 3 and fails the build with CS0104.
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            // Single instance: if MemBai is already running, bring
            // its window forward instead of opening a second copy.
            AppInstance main = AppInstance.FindOrRegisterForKey("MemBai");
            if (!main.IsCurrent)
            {
                var activatedArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
                main.RedirectActivationToAsync(activatedArgs).AsTask().Wait();
                Environment.Exit(0);
                return;
            }
            main.Activated += (s, e) =>
            {
                MainWindowInstance?.DispatcherQueue.TryEnqueue(() =>
                {
                    if (MainWindowInstance is MainWindow mw) mw.ShowFromTray();
                });
            };

            // "Start with Windows" launches the app with --tray, so
            // it should start quietly in the tray, not pop a window
            // open on every reboot.
            bool startInTray = false;
            try
            {
                string launchArgs = args != null ? args.Arguments : "";
                if (!string.IsNullOrEmpty(launchArgs) && launchArgs.Contains("--tray")) startInTray = true;
            }
            catch { }

            LogStartup("MemBai started. Admin=" + MemoryCleaner.IsAdmin + " TrayStart=" + startInTray);

            try
            {
                MainWindowInstance = new MainWindow();
            }
            catch (Exception ex)
            {
                LogStartup("MAIN WINDOW FAILED: " + ex.ToString());
                try { Environment.Exit(1); } catch { }
                return;
            }

            if (startInTray)
            {
                // Tray start: the window is built (so the tray icon
                // is up) but never shown.
                return;
            }
            try
            {
                (MainWindowInstance as MainWindow)?.Activate();
            }
            catch (Exception ex)
            {
                LogStartup("MAIN WINDOW ACTIVATE FAILED: " + ex.ToString());
                try { Environment.Exit(1); } catch { }
                return;
            }
        }
    }
}
