using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Globalization;

namespace RamBai
{
    // Settings live in the Registry, HKCU\Software\RamBai — the
    // same pattern as the GamesBai WinForms launcher (no data
    // folder). "Start with Windows" is a Registry Run key so
    // Windows starts the app at login.
    public static class Settings
    {
        private const string KeyPath = @"Software\RamBai";

        // v1.5.14: the app used to be called MemBai, so old
        // installs keep their settings under HKCU\Software\MemBai.
        // On first run, copy them to the new RamBai key so nothing
        // is lost (auto-clean %, profiles, Game Mode, history...).
        // This is the ONE place that still reads "MemBai" on
        // purpose — the old key is only ever read, never written.
        private const string OldKeyPath = @"Software\MemBai";

        static Settings()
        {
            try { MigrateFromMemBai(); } catch { }
        }

        private static void MigrateFromMemBai()
        {
            try
            {
                using (RegistryKey oldKey = Registry.CurrentUser.OpenSubKey(OldKeyPath, false))
                {
                    if (oldKey == null) return;
                    string[] names = oldKey.GetValueNames();
                    if (names == null || names.Length == 0) return;
                    using (RegistryKey newKey = Registry.CurrentUser.OpenSubKey(KeyPath, false))
                    {
                        if (newKey != null && newKey.GetValueNames().Length > 0) return;
                    }
                    using (RegistryKey newKey = Registry.CurrentUser.CreateSubKey(KeyPath))
                    {
                        if (newKey == null) return;
                        foreach (string name in names)
                        {
                            try { newKey.SetValue(name, oldKey.GetValue(name), oldKey.GetValueKind(name)); } catch { }
                        }
                    }
                    Program.LogStartup("Migrated settings from MemBai to RamBai (" + names.Length + " values).");
                }
            }
            catch (Exception ex) { Program.LogStartup("Settings migration failed: " + ex.Message); }
        }

        private static object Get(string name, object fallback)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, false))
                {
                    if (key == null) return fallback;
                    object v = key.GetValue(name);
                    return v != null ? v : fallback;
                }
            }
            catch { return fallback; }
        }

        private static void Set(string name, object value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key == null) return;
                    key.SetValue(name, value);
                }
            }
            catch (Exception ex) { Program.LogStartup("Settings save failed: " + ex.Message); }
        }

        private static bool GetBool(string name, bool fallback)
        {
            try { return Convert.ToInt32(Get(name, fallback ? 1 : 0)) != 0; } catch { return fallback; }
        }

        private static void SetBool(string name, bool value) { Set(name, value ? 1 : 0); }

        public static bool AutoClean
        {
            get { return GetBool("AutoClean", true); }
            set { SetBool("AutoClean", value); }
        }

        // Game Mode (v1.3.0): clean once on turn-on, pause
        // auto-clean while a fullscreen game is in the foreground.
        public static bool GameMode
        {
            get { return GetBool("GameMode", false); }
            set { SetBool("GameMode", value); }
        }

        // v1.5.13: any whole % from 50 to 95 (was only 70 / 80 /
        // 90). Old installs saved 70, 80 or 90 — all still valid,
        // so they load as the starting value. Anything outside
        // 50-95 (a hand-edited Registry value, or a bad read) falls
        // back to 80 instead of crashing or cleaning at a silly %.
        public static int Threshold
        {
            get
            {
                int t = 80;
                try { t = Convert.ToInt32(Get("Threshold", 80)); } catch { }
                if (t < 50 || t > 95) t = 80;
                return t;
            }
            set
            {
                if (value < 50) value = 50;
                if (value > 95) value = 95;
                Set("Threshold", value);
            }
        }

        public static bool MinimizeToTray
        {
            get { return GetBool("MinimizeToTray", true); }
            set { SetBool("MinimizeToTray", value); }
        }

        // Clean profile (v1.4.0): Light / Standard / Super.
        // Unknown saved values fall back to Super (the full
        // clean, and the behaviour of v1.0-v1.3).
        public static string CleanProfile
        {
            get
            {
                string p = Convert.ToString(Get("CleanProfile", "Super"));
                if (string.Equals(p, "Light", StringComparison.OrdinalIgnoreCase)) return "Light";
                if (string.Equals(p, "Standard", StringComparison.OrdinalIgnoreCase)) return "Standard";
                return "Super";
            }
            set { Set("CleanProfile", value); }
        }

        // Super Clean options — all on by default.
        public static bool CleanWorkingSets
        {
            get { return GetBool("CleanWorkingSets", true); }
            set { SetBool("CleanWorkingSets", value); }
        }

        // v1.5.16: the Super Clean warning dialog was dismissed
        // ("Don't show this again"). The dialog is only ever
        // shown for a manual Super Clean click — never for
        // auto-clean or Game Mode — so this only silences that
        // one dialog. There is no settings screen to turn it
        // back on; delete this value to see it again.
        public static bool SuperCleanWarningDismissed
        {
            get { return GetBool("SuperCleanWarningDismissed", false); }
            set { SetBool("SuperCleanWarningDismissed", value); }
        }

        public static bool CleanStandby
        {
            get { return GetBool("CleanStandby", true); }
            set { SetBool("CleanStandby", value); }
        }

        public static bool CleanModified
        {
            get { return GetBool("CleanModified", true); }
            set { SetBool("CleanModified", value); }
        }

        public static bool CleanFileCache
        {
            get { return GetBool("CleanFileCache", true); }
            set { SetBool("CleanFileCache", value); }
        }

        public static string LastCleaned
        {
            get { return Convert.ToString(Get("LastCleaned", "")); }
            set { Set("LastCleaned", value); }
        }

        // Last freed amount, e.g. "0.98 GB" — so the big "Freed"
        // label survives a restart instead of resetting to "Freed —"
        // while the "Last cleaned" line still shows the number.
        public static string LastFreed
        {
            get { return Convert.ToString(Get("LastFreed", "")); }
            set { Set("LastFreed", value); }
        }

        // ---- Clean history: last 10 cleans, "yyyy-MM-dd HH:mm|bytes" ----
        // The bottom bar shows "Total freed today" from this list.

        public static string CleanHistory
        {
            get { return Convert.ToString(Get("CleanHistory", "")); }
            set { Set("CleanHistory", value); }
        }

        public static void AddCleanHistory(long freedBytes)
        {
            try
            {
                string h = Convert.ToString(Get("CleanHistory", ""));
                var parts = new System.Collections.Generic.List<string>();
                if (!string.IsNullOrEmpty(h))
                {
                    foreach (string p in h.Split(';'))
                    {
                        if (!string.IsNullOrEmpty(p)) parts.Add(p);
                    }
                }
                parts.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + freedBytes);
                while (parts.Count > 10) parts.RemoveAt(0);
                Set("CleanHistory", string.Join(";", parts.ToArray()));
            }
            catch (Exception ex) { Program.LogStartup("AddCleanHistory failed: " + ex.Message); }
        }

        public static long TotalFreedToday()
        {
            try
            {
                long total = 0;
                string h = Convert.ToString(Get("CleanHistory", ""));
                if (string.IsNullOrEmpty(h)) return 0;
                foreach (string p in h.Split(';'))
                {
                    if (string.IsNullOrEmpty(p)) continue;
                    string[] kv = p.Split('|');
                    if (kv.Length != 2) continue;
                    DateTime when;
                    long bytes;
                    if (!DateTime.TryParseExact(kv[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out when)) continue;
                    if (!long.TryParse(kv[1], out bytes)) continue;
                    if (when.Date == DateTime.Today) total += bytes;
                }
                return total;
            }
            catch { return 0; }
        }

        // ---- Automatic updates ----

        // Last date an update check ran ("yyyy-MM-dd") — the app
        // checks at most once a day.
        public static string LastUpdateCheck
        {
            get { return Convert.ToString(Get("LastUpdateCheck", "")); }
            set { Set("LastUpdateCheck", value); }
        }

        public static bool AutoUpdateCheck
        {
            get { return GetBool("AutoUpdateCheck", true); }
            set { SetBool("AutoUpdateCheck", value); }
        }

        // v1.5.0: which release tag the updater already offered
        // today, and on which date — the prompt shows at most
        // once per day per version (a "Later" click is not
        // forgotten, but the CHECK still runs and retries).
        public static string LastUpdatePromptedTag
        {
            get { return Convert.ToString(Get("LastUpdatePromptedTag", "")); }
            set { Set("LastUpdatePromptedTag", value); }
        }

        public static string LastUpdatePromptedDate
        {
            get { return Convert.ToString(Get("LastUpdatePromptedDate", "")); }
            set { Set("LastUpdatePromptedDate", value); }
        }

        // v1.5.3: set by the OLD version just before it hands
        // over to the updater — the new version must pop its
        // window up on first start, even from a tray start.
        // Cleared by the new version once it has shown itself.
        public static bool ShowAfterUpdate
        {
            get { return GetBool("ShowAfterUpdate", false); }
            set { SetBool("ShowAfterUpdate", value); }
        }

        // ---- What's New ----

        // Version that already showed What's New ("1.2.0") — the
        // window shows once per version, never on every startup.
        public static string LastWhatsNewShown
        {
            get { return Convert.ToString(Get("LastWhatsNewShown", "")); }
            set { Set("LastWhatsNewShown", value); }
        }

        // Set by the OLD version just before it hands over to the
        // updater: the new version's tag ("v1.3") and its release
        // notes, so the new app can show What's New on first start.
        public static string PendingWhatsNew
        {
            get { return Convert.ToString(Get("PendingWhatsNew", "")); }
            set { Set("PendingWhatsNew", value); }
        }

        public static string PendingWhatsNewBody
        {
            get { return Convert.ToString(Get("PendingWhatsNewBody", "")); }
            set { Set("PendingWhatsNewBody", value); }
        }

        public static int WinW
        {
            get { int v = 800; try { v = Convert.ToInt32(Get("WinW", 800)); } catch { } return v < 780 ? 780 : v; }
            set { Set("WinW", value); }
        }

        public static int WinH
        {
            // v1.4.0: the window is smaller now (default 800x600,
            // minimum 780x580). A saved 880x680 size from v1.3
            // still opens fine — it is just bigger than the new
            // default. Clamp to 580 so a saved size always
            // migrates cleanly to the current minimum.
            get { int v = 600; try { v = Convert.ToInt32(Get("WinH", 600)); } catch { } return v < 580 ? 580 : v; }
            set { Set("WinH", value); }
        }

        public static int WinX
        {
            get { int v = -1; try { v = Convert.ToInt32(Get("WinX", -1)); } catch { } return v; }
            set { Set("WinX", value); }
        }

        public static int WinY
        {
            get { int v = -1; try { v = Convert.ToInt32(Get("WinY", -1)); } catch { } return v; }
            set { Set("WinY", value); }
        }

        public static bool WinMax
        {
            get { return GetBool("WinMax", false); }
            set { SetBool("WinMax", value); }
        }

        // ---- Start with Windows (Registry Run key) ----

        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        // If the exe was renamed or moved, the Run key still points
        // at the old path and Windows starts nothing (or the wrong
        // file) at login. Repair it on startup when it is stale.
        // v1.5.14: the old "MemBai" Run value (from before the
        // rename) is moved to "RamBai" too, so Start with Windows
        // keeps working — the old value is deleted after the move.
        public static void RepairStartupPath()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null) return;
                    string exe = Process.GetCurrentProcess().MainModule.FileName;
                    string want = "\"" + exe + "\" --tray";
                    object v = key.GetValue("RamBai");
                    if (v == null)
                    {
                        object old = key.GetValue("MemBai");
                        if (old != null)
                        {
                            key.SetValue("RamBai", want);
                            key.DeleteValue("MemBai", false);
                            Program.LogStartup("Moved Start with Windows from MemBai to RamBai.");
                            return;
                        }
                        return;
                    }
                    if (!string.Equals(Convert.ToString(v), want, StringComparison.OrdinalIgnoreCase))
                        key.SetValue("RamBai", want);
                }
            }
            catch (Exception ex) { Program.LogStartup("RepairStartupPath failed: " + ex.Message); }
        }

        public static bool StartWithWindows
        {
            get
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    {
                        if (key == null) return false;
                        // v1.5.14: also accept the old "MemBai" Run
                        // value (from before the rename) — RepairStartupPath
                        // moves it to "RamBai" at startup, but the
                        // checkbox is read before that runs.
                        return key.GetValue("RamBai") != null || key.GetValue("MemBai") != null;
                    }
                }
                catch { return false; }
            }
            set
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    {
                        if (key == null) return;
                        if (value)
                        {
                            string exe = Process.GetCurrentProcess().MainModule.FileName;
                            key.SetValue("RamBai", "\"" + exe + "\" --tray");
                            key.DeleteValue("MemBai", false);
                        }
                        else
                        {
                            key.DeleteValue("RamBai", false);
                            key.DeleteValue("MemBai", false);
                        }
                    }
                }
                catch (Exception ex) { Program.LogStartup("StartWithWindows failed: " + ex.Message); }
            }
        }
    }
}
