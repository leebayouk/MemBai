using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;

namespace RamBai
{
    // Automatic updates + What's New (v1.2).
    //
    // How it works:
    //   - The app checks https://api.github.com/repos/leebayouk/RamBai/releases/latest
    //     for the newest release tag (e.g. v1.3), its body (the changelog)
    //     and the RamBai.exe asset download link.
    //   - If the tag is newer than this app's version (Program.AppVersion),
    //     it shows the What's New window with the release notes and
    //     "Update now / Later".
    //   - "Update now" downloads the new exe to %TEMP%, writes a tiny
    //     updater .bat, starts it and closes. The .bat waits for RamBai
    //     to exit, swaps the exe files and starts the new version.
    //     An exe cannot replace itself while it is running, so the
    //     helper is required.
    //   - The new version shows What's New once, the first time it
    //     starts (remembered in the Registry, see Settings).
    //   - No new libraries: only System.Net (HttpWebRequest/WebClient)
    //     and plain string parsing for the small JSON fields we need.
    //     All network errors are swallowed — an update check never
    //     crashes the app and never pops up when it fails.
    public static class UpdateChecker
    {
        public const string ReleasesApiUrl = "https://api.github.com/repos/leebayouk/RamBai/releases/latest";
        public const string AssetName = "RamBai.exe";

        // v1.5.5: the REAL reason the last check failed ("no
        // internet", "HTTP 403: ...", ...). GetLatestRelease used
        // to swallow every failure to a bare null, so the caller
        // could only guess "no release info" — the tray menu and
        // the log now show this instead.
        public static string LastError = "";

        public class ReleaseInfo
        {
            public string Tag;
            public string DownloadUrl;
            public string Body;
        }

        // True when the release tag is a newer version than this app.
        // Pure logic, tested: 1.2.0 < v1.3, 1.2.0 == v1.2,
        // 1.2.0 == 1.2.0, 1.2.0 < v1.10.0.
        public static bool IsNewer(string current, string tag)
        {
            try
            {
                int[] cur = ParseVersion(current);
                int[] latest = ParseVersion(tag);
                if (cur == null || latest == null) return false;
                int n = Math.Max(cur.Length, latest.Length);
                for (int i = 0; i < n; i++)
                {
                    int c = i < cur.Length ? cur[i] : 0;
                    int l = i < latest.Length ? latest[i] : 0;
                    if (l > c) return true;
                    if (l < c) return false;
                }
                return false;
            }
            catch { return false; }
        }

        private static int[] ParseVersion(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash >= 0) s = s.Substring(0, dash);
            string[] parts = s.Split('.');
            if (parts.Length == 0) return null;
            int[] v = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                if (!int.TryParse(parts[i].Trim(), out n)) return null;
                if (n < 0) return null;
                v[i] = n;
            }
            return v;
        }

        // Asks GitHub for the latest release. Returns null when there
        // is no release yet, no internet, or any error at all.
        // v1.5.3: TLS 1.2, set here as well as in Program.Main
        // — the check must not depend on one call site.
        private static void EnsureTls12()
        {
            try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls; } catch { }
        }

        public static ReleaseInfo GetLatestRelease()
        {
            try
            {
                EnsureTls12();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ReleasesApiUrl);
                req.Method = "GET";
                req.UserAgent = "RamBai";
                req.Accept = "application/vnd.github+json";
                req.Timeout = 10000;
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                using (StreamReader r = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
                {
                    ReleaseInfo rel = ParseReleaseJson(r.ReadToEnd());
                    if (rel != null) LastError = "";
                    return rel;
                }
            }
            catch (WebException ex)
            {
                // v1.5.3: log the REAL reason (HTTP status +
                // message) instead of a bare null — before, a
                // TLS handshake failure and "no internet" looked
                // identical, so the auto-check failure could
                // never be diagnosed from the log.
                // v1.5.5: also keep it in LastError, so the
                // caller can show it in the tray menu.
                try
                {
                    string st = "";
                    try { HttpWebResponse r = ex.Response as HttpWebResponse; if (r != null) st = " HTTP " + (int)r.StatusCode; } catch { }
                    LastError = "no internet" + st + ": " + ex.Message;
                    Program.LogStartup("Update check: GitHub request failed" + st + ": " + ex.Message);
                }
                catch { }
                return null;
            }
            catch (Exception ex)
            {
                try { LastError = ex.Message; Program.LogStartup("Update check: failed: " + ex.Message); } catch { }
                return null;
            }
        }

        // Parses only the fields we need out of the release JSON:
        // tag_name, body, and the browser_download_url of the asset
        // named RamBai.exe. No JSON library needed.
        internal static ReleaseInfo ParseReleaseJson(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json)) return null;
                string tag = ExtractString(json, "\"tag_name\"", 0);
                if (string.IsNullOrEmpty(tag)) return null;
                string body = ExtractString(json, "\"body\"", 0);
                string url = null;
                int idx = 0;
                while (true)
                {
                    int nameIdx = json.IndexOf("\"name\"", idx, StringComparison.Ordinal);
                    if (nameIdx < 0) break;
                    string name = ExtractString(json, "\"name\"", nameIdx);
                    if (name == AssetName)
                    {
                        url = ExtractString(json, "\"browser_download_url\"", nameIdx);
                        break;
                    }
                    idx = nameIdx + 6;
                }
                if (string.IsNullOrEmpty(url)) return null;
                return new ReleaseInfo { Tag = tag, DownloadUrl = url, Body = body ?? "" };
            }
            catch { return null; }
        }

        // Reads a JSON string value for "key", starting the search at
        // "from". Handles the escapes (\n, \", \\, \uXXXX). Returns
        // null when the key is missing or its value is JSON null.
        private static string ExtractString(string json, string key, int from)
        {
            int k = json.IndexOf(key, from, StringComparison.Ordinal);
            if (k < 0) return null;
            int colon = json.IndexOf(':', k + key.Length);
            if (colon < 0) return null;
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == '\r' || json[i] == '\n')) i++;
            if (i >= json.Length || json[i] != '"') return null;
            StringBuilder sb = new StringBuilder();
            for (i = i + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"') return sb.ToString();
                if (c == '\\' && i + 1 < json.Length)
                {
                    i++;
                    char e = json[i];
                    if (e == 'n') sb.Append('\n');
                    else if (e == 'r') sb.Append('\r');
                    else if (e == 't') sb.Append('\t');
                    else if (e == 'u' && i + 4 < json.Length)
                    {
                        int code;
                        if (int.TryParse(json.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                    }
                    else sb.Append(e);
                }
                else sb.Append(c);
            }
            return null;
        }

        // Downloads the release exe to a temp folder. Returns the
        // full path, or null when the download fails.
        // v1.5.11 BUG FIX: this used WebClient.DownloadFile, which
        // has NO timeout — a stalled download hung forever on the
        // background thread, the UI sat on "Downloading update…"
        // with no way out, and updateCheckInFlight stayed true so
        // no later check (manual or automatic) could ever run
        // again until restart. Now it uses HttpWebRequest with a
        // 30-second connect timeout and a 60-second read timeout,
        // and it also checks the downloaded exe really is a NEWER
        // version (FileVersionInfo) — a truncated or stale file
        // that only passed the old "bigger than 10 KB" check can
        // no longer be swapped in as an "update".
        public static string DownloadUpdate(ReleaseInfo rel)
        {
            try
            {
                if (rel == null || string.IsNullOrEmpty(rel.DownloadUrl)) return null;
                string dir = Path.Combine(Path.GetTempPath(), "RamBai-update");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, AssetName);
                EnsureTls12();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(rel.DownloadUrl);
                req.Method = "GET";
                req.UserAgent = "RamBai";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 60000;
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                using (Stream src = res.GetResponseStream())
                using (FileStream dst = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = src.Read(buf, 0, buf.Length)) > 0) dst.Write(buf, 0, n);
                }
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists || fi.Length < 10000) return null;
                try
                {
                    string fv = FileVersionInfo.GetVersionInfo(path).FileVersion;
                    if (!string.IsNullOrEmpty(fv) && !IsNewer(Program.AppVersion, fv))
                    {
                        Program.LogStartup("Update download rejected: downloaded exe is version " + fv + ", not newer than " + Program.AppVersion);
                        try { File.Delete(path); } catch { }
                        return null;
                    }
                }
                catch (Exception ex) { Program.LogStartup("Update download version check skipped: " + ex.Message); }
                return path;
            }
            catch (Exception ex) { Program.LogStartup("Update download failed: " + ex.Message); return null; }
        }

        // Writes the tiny updater .bat and starts it. The .bat waits
        // until RamBai has exited, swaps the new exe in place of the
        // old one, starts the new version, then deletes itself.
        // Returns false when the helper could not be written.
        public static bool StartUpdater(string downloadedExe)
        {
            try
            {
                string currentExe = Process.GetCurrentProcess().MainModule.FileName;
                string procName = Process.GetCurrentProcess().ProcessName + ".exe";
                string dir = Path.GetDirectoryName(downloadedExe);
                string bat = Path.Combine(dir, "update.bat");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("set \"LOG=%TEMP%\\RamBai-update\\update.log\"");
                sb.AppendLine("echo [%DATE% %TIME%] updater started >> \"%LOG%\"");
                sb.AppendLine("set \"NEWFILE=" + downloadedExe + "\"");
                sb.AppendLine("set \"TARGET=" + currentExe + "\"");
                sb.AppendLine("set \"PROC=" + procName + "\"");
                sb.AppendLine(":wait");
                sb.AppendLine("tasklist /FI \"IMAGENAME eq %PROC%\" 2>nul | find /I \"%PROC%\" >nul");
                sb.AppendLine("if %ERRORLEVEL%==0 (ping -n 2 127.0.0.1 >nul & goto wait)");
                sb.AppendLine("echo [%DATE% %TIME%] old process gone, swapping >> \"%LOG%\"");
                sb.AppendLine("set TRIES=0");
                sb.AppendLine(":move");
                sb.AppendLine("move /Y \"%NEWFILE%\" \"%TARGET%\" >> \"%LOG%\" 2>&1");
                sb.AppendLine("if %ERRORLEVEL%==0 goto swapped");
                sb.AppendLine("set /A TRIES+=1");
                sb.AppendLine("if %TRIES% GEQ 10 goto failed");
                sb.AppendLine("ping -n 2 127.0.0.1 >nul");
                sb.AppendLine("goto move");
                sb.AppendLine(":failed");
                sb.AppendLine("echo [%DATE% %TIME%] swap FAILED after 10 tries >> \"%LOG%\"");
                sb.AppendLine("start \"\" \"%TARGET%\"");
                sb.AppendLine("del \"%~f0\"");
                sb.AppendLine("exit /b 0");
                sb.AppendLine(":swapped");
                sb.AppendLine("echo [%DATE% %TIME%] swapped OK, starting new version >> \"%LOG%\"");
                // v1.5.3: the new version starts with --updated,
                // so it knows to pop its window up and show
                // What's New — instead of possibly starting
                // hidden in the tray with no window at all.
                // v1.5.5: log the exact start line, so update.log
                // proves the --updated flag was really passed.
                sb.AppendLine("echo [%DATE% %TIME%] starting \"%TARGET%\" --updated >> \"%LOG%\"");
                sb.AppendLine("start \"\" \"%TARGET%\" --updated");
                sb.AppendLine("del \"%~f0\"");
                File.WriteAllText(bat, sb.ToString(), Encoding.ASCII);
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = bat;
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex) { Program.LogStartup("StartUpdater failed: " + ex.Message); return false; }
        }
    }
}
