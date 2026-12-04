using Microsoft.Win32;
using System;
using Windows.Storage;

namespace MemBai
{
    // Settings live in LocalSettings (one place for everything),
    // except "Start with Windows", which has to be a Registry Run
    // key so Windows starts the app at login.
    public static class Settings
    {
        private static ApplicationDataContainer Store
        {
            get { return ApplicationData.Current.LocalSettings; }
        }

        private static object Get(string key, object fallback)
        {
            try
            {
                object v = Store.Values[key];
                if (v != null) return v;
            }
            catch { }
            return fallback;
        }

        private static void Set(string key, object value)
        {
            try { Store.Values[key] = value; } catch { }
        }

        public static bool AutoClean
        {
            get { return Convert.ToBoolean(Get("AutoClean", true)); }
            set { Set("AutoClean", value); }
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
            get { return Convert.ToBoolean(Get("MinimizeToTray", true)); }
            set { Set("MinimizeToTray", value); }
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
            get { int v = 640; try { v = Convert.ToInt32(Get("WinH", 640)); } catch { } return v < 540 ? 540 : v; }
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
            get { return Convert.ToBoolean(Get("WinMax", false)); }
            set { Set("WinMax", value); }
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
                            string exe = Environment.ProcessPath;
                            if (string.IsNullOrEmpty(exe))
                                exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                            key.SetValue("MemBai", "\"" + exe + "\" --tray");
                        }
                        else
                        {
                            key.DeleteValue("MemBai", false);
                        }
                    }
                }
                catch (Exception ex) { App.LogStartup("StartWithWindows failed: " + ex.Message); }
            }
        }
    }
}
