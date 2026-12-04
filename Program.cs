using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MemBai
{
    // MemBai v1.1 (WinForms) — a memory cleaner like MemReduct, with
    // the same dashboard as the WinUI version: a big RAM gauge, Used /
    // Free / Standby / Cached cards, a live 60-second graph, and a
    // Super Clean button. Settings live in Registry
    // HKCU\Software\MemBai; the log lives in
    // %LocalAppData%\MemBai\startup.log (one line at start, one line
    // per clean, plus errors — so a failure to open leaves a
    // readable log instead of dying silently).
    static class Program
    {
        // The green M icon, loaded from the embedded resource
        // (MemBai.ico). The window and the tray icon use this, so
        // they show the real MemBai icon.
        public static Icon AppIcon = LoadAppIcon();

        private static Icon LoadAppIcon()
        {
            try
            {
                using (var s = typeof(Program).Assembly.GetManifestResourceStream("MemBai.ico"))
                {
                    if (s != null) return new Icon(s);
                }
            }
            catch { }
            return null;
        }

        [STAThread]
        static void Main(string[] args)
        {
            try { Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory); } catch { }

            // Single instance: if MemBai is already running, do not
            // open a second copy.
            bool createdNew = false;
            Mutex mutex = null;
            try
            {
                mutex = new Mutex(true, "MemBai-WinForms-SingleInstance", out createdNew);
                if (!createdNew) return;
            }
            catch { }

            bool startInTray = false;
            try
            {
                foreach (string a in args)
                {
                    if (a != null && a.IndexOf("--tray", StringComparison.OrdinalIgnoreCase) >= 0)
                        startInTray = true;
                }
            }
            catch { }

            LogStartup("MemBai (WinForms) started. Admin=" + MemoryCleaner.IsAdmin + " TrayStart=" + startInTray);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
            {
                try { LogStartup("UNHANDLED: " + e.Exception.ToString()); } catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try { LogStartup("UNHANDLED: " + e.ExceptionObject.ToString()); } catch { }
            };

            MainForm form = null;
            try
            {
                form = new MainForm(startInTray);
            }
            catch (Exception ex)
            {
                LogStartup("MAIN FORM FAILED: " + ex.ToString());
                return;
            }

            try { Application.Run(form); } catch (Exception ex) { LogStartup("RUN FAILED: " + ex.ToString()); }
            try { if (mutex != null) mutex.Dispose(); } catch { }
        }

        // Append one line to the log in %LocalAppData%\MemBai.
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
    }
}
