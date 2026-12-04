using System;
using System.Drawing;
using System.Net;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MemBai
{
    // MemBai v1.5.11 (WinForms) — a memory cleaner like MemReduct, with
    // the same dashboard as the WinUI version: a big RAM gauge, Used /
    // Free / Standby / Cached cards, a live 60-second graph, and a
    // Super Clean button. Settings live in Registry
    // HKCU\Software\MemBai; the log lives in
    // %LocalAppData%\MemBai\startup.log (one line at start, one line
    // per clean, plus errors — so a failure to open leaves a
    // readable log instead of dying silently).
    static class Program
    {
        // ONE place for the version: the header label, the update
        // check and the What's New window all read it from here.
        public const string AppVersion = "1.5.11";
        public const string AppVersionDisplay = "v1.5.11";

        // Built-in changelog for this version, shown when the
        // What's New window has no release notes to show (offline,
        // or viewing the current version). The GitHub Release body
        // for v1.5.11 says the same thing in the same words.
        public const string CurrentChangelog =
            "\U0001F4DD About has more info — the About box (click the M logo) now says more about how MemBai was made: WinForms and .NET Framework 4.8, one small exe, the real memory engine, Clean Profiles, Game Mode, the live gauge and graph, and automatic updates.\n" +
            "\U0001F5B1\uFE0F Tray menu is shorter — Clean Now, What's New, Check for updates, the last-check line and the closing note are gone from the right-click menu. It is just Show MemBai, Game Mode, About MemBai, Check for updates automatically, and Exit now. Nothing was deleted: Clean Now is still the Super Clean button, What's New is still the \"What's new\" link, and Check for updates is still the button in the header.\n" +
            "\U0001F41B Bug fixes — the updater no longer leaves a What's New behind for an update that never installed; a stalled update download can no longer hang forever (it now times out, and the downloaded file is checked to really be a newer version); a manual update check while a What's New window is open no longer vanishes silently; and the tray tooltip no longer keeps saying \"update available\" after the update is gone.\n" +
            "Everything else from v1.5.10 is still here: About MemBai (click the M logo — leebayouk & STVET), green-only design, Game Mode, Clean Profiles, dark title bar, top memory hogs, clean history, auto-clean, automatic updates and What's New.";
        // The green M icon, loaded from the embedded resource
        // (MemBai.ico). The window and the tray icon use this, so
        // they show the real MemBai icon.
        // v1.5.3: true when this process was started by
        // update.bat after swapping the exe in.
        public static bool StartAfterUpdate = false;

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
            // open a second copy. AUDIT FIX (v1.2): v1.1 just quit
            // silently, so double-clicking the exe while MemBai was
            // minimised to the tray looked like nothing happened.
            // Now the second copy signals the first one through a
            // named event, and the first one brings its window
            // forward (see the watcher thread below).
            bool createdNew = false;
            Mutex mutex = null;
            EventWaitHandle showEvent = null;
            try
            {
                bool eventNew;
                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "MemBai-WinForms-ShowEvent", out eventNew);
            }
            catch { }
            try
            {
                mutex = new Mutex(true, "MemBai-WinForms-SingleInstance", out createdNew);
                if (!createdNew)
                {
                    try { if (showEvent != null) showEvent.Set(); } catch { }
                    return;
                }
            }
            catch (AbandonedMutexException ex)
            {
                // v1.5.0: the previous copy died without releasing
                // the mutex (crash / killed in Task Manager). The
                // old code swallowed this and ran anyway with
                // mutex == null, so a second copy could run next
                // to the first one. Take ownership instead.
                try { mutex = ex.Mutex; createdNew = true; } catch { }
            }
            catch { }

            bool startInTray = false;
            try
            {
                foreach (string a in args)
                {
                    if (a != null && a.IndexOf("--tray", StringComparison.OrdinalIgnoreCase) >= 0)
                        startInTray = true;
                    // v1.5.3: update.bat starts the new version
                    // with --updated after swapping the exe in.
                    if (a != null && a.IndexOf("--updated", StringComparison.OrdinalIgnoreCase) >= 0)
                        StartAfterUpdate = true;
                }
            }
            catch { }

            // v1.5.3: GitHub needs TLS 1.2+. Say so explicitly:
            // on some Windows 10 machines the .NET Framework
            // default can still negotiate TLS 1.0, and then every
            // update check fails with a handshake error — silently,
            // because the old code swallowed the reason.
            try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls; } catch { }

            LogStartup("MemBai (WinForms) started. Admin=" + MemoryCleaner.IsAdmin + " TrayStart=" + startInTray);
            // v1.5.5: prove the post-update flag arrived — if
            // this line is missing after an update, update.bat
            // did not pass --updated (check update.log).
            if (StartAfterUpdate) LogStartup("Started after update (--updated)");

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

            // Watcher thread: when a second copy of MemBai is
            // started, it signals the named event above — bring
            // this window forward. Background thread, so it never
            // keeps the process alive on its own.
            if (showEvent != null && form != null)
            {
                try
                {
                    MainForm f = form;
                    EventWaitHandle ev = showEvent;
                    Thread watcher = new Thread(() =>
                    {
                        while (true)
                        {
                            try { ev.WaitOne(); } catch { return; }
                            try
                            {
                                if (f.IsDisposed) return;
                                f.BeginInvoke((Action)(() => { try { f.ShowFromTray(); } catch { } }));
                            }
                            catch { }
                        }
                    });
                    watcher.IsBackground = true;
                    watcher.Start();
                }
                catch { }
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
