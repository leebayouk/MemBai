using Microsoft.Win32;
using System;
using System.Diagnostics;

namespace MemBai
{
    // Settings live in the Registry, HKCU\Software\MemBai — the
    // same pattern as the GamesBai WinForms launcher (no data
    // folder). "Start with Windows" is a Registry Run key so
    // Windows starts the app at login.
    public static class Settings
    {
        private const string KeyPath = @"Software\MemBai";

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

        public static int Threshold
        {
            get
            {
                int t = 80;
                try { t = Convert.ToInt32(Get("Threshold", 80)); } catch { }
                if (t != 70 && t != 80 && t != 90) t = 80;
                return t;
            }
            set { Set("Threshold", value); }
        }

        public static bool MinimizeToTray
        {
            get { return GetBool("MinimizeToTray", true); }
            set { SetBool("MinimizeToTray", value); }
        }

        // Super Clean options — all on by default.
        public static bool CleanWorkingSets
        {
            get { return GetBool("CleanWorkingSets", true); }
            set { SetBool("CleanWorkingSets", value); }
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

        public static int WinW
        {
            get { int v = 880; try { v = Convert.ToInt32(Get("WinW", 880)); } catch { } return v < 860 ? 860 : v; }
            set { Set("WinW", value); }
        }

        public static int WinH
        {
            get { int v = 680; try { v = Convert.ToInt32(Get("WinH", 680)); } catch { } return v < 600 ? 600 : v; }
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

        public static bool StartWithWindows
        {
            get
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    {
                        if (key == null) return false;
                        return key.GetValue("MemBai") != null;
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
                            key.SetValue("MemBai", "\"" + exe + "\" --tray");
                        }
                        else
                        {
                            key.DeleteValue("MemBai", false);
                        }
                    }
                }
                catch (Exception ex) { Program.LogStartup("StartWithWindows failed: " + ex.Message); }
            }
        }
    }
}
