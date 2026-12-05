using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace RamBai
{
    // The memory engine: reads real RAM numbers and frees memory,
    // the same job MemReduct does. Every native call is guarded, so
    // a process that refuses to be trimmed (a protected system
    // process, for example) is skipped and logged instead of
    // crashing the app.
    //
    // SUPER CLEAN (what the Clean button runs): two full passes, in
    // this order, because the second pass is what frees the big
    // chunk — the first pass pushes pages out of working sets into
    // the modified/standby lists, and the second pass purges those
    // lists for real.
    //   Pass, each step:
    //     1) EmptyWorkingSet for every process (each one tried on
    //        its own, so a protected process is just skipped), plus
    //        the native MemoryEmptyWorkingSets command (2).
    //     2) Clear the file system cache with
    //        SetSystemFileCacheSize(-1, -1, 0).
    //     3) Flush the modified list (command 3), purge the standby
    //        list (command 4), purge the low-priority standby list
    //        (command 5).
    //   Then the whole pass runs once more.
    //
    // NOTE on the commands: the valid SYSTEM_MEMORY_LIST_COMMAND
    // values are only 0-5 (0 capture accessed bits, 1 capture and
    // reset, 2 empty working sets, 3 flush modified, 4 purge
    // standby, 5 purge low-priority standby). There is NO separate
    // "purge modified list" command — anything above 5 fails with
    // STATUS_INVALID_PARAMETER. Flushing the modified list (3) IS
    // the modified-list step: it writes modified pages out so they
    // can then be purged as standby.
    //
    // The standby purge is the part that frees ~1 GB on a normal PC
    // (the standby list is usually 1-3 GB). It needs admin rights:
    // without admin the purge fails and the freed amount stays
    // small. The UI says this plainly and offers "Restart as admin".
    // The freed number shown is always the real measured number
    // (Available RAM after minus before) — never a guess.
    //
    // v1.4.0: Light (working sets only, 1 pass) and Standard
    // (working sets + file cache + modified, 1 pass) profiles
    // join Super (everything, 2 passes) — see CleanProfile.
    //
    // v1.5.12: working sets are trimmed in PARALLEL (4 workers)
    // instead of one process at a time, and the process list is
    // enumerated ONCE per clean and reused for both passes —
    // v1.5.11 re-enumerated it at the start of every pass.
    // Processes with a working set under 8 MB are skipped
    // (almost nothing to free there, and opening them costs
    // more than the trim saves). The file-cache / modified /
    // standby steps are single system calls, so they are
    // unchanged. The freed amount is still the real measured
    // Available after minus before.
    //
    // v1.5.15: Super Clean speed pass, measured first in a
    // harness (see the release notes for the numbers). The
    // harness says the clean is dominated by two single kernel
    // calls no code can parallelise — the standby purge (~620 ms
    // of a ~1.1 s clean) and the modified-list flush (~150 ms).
    // What CAN be faster: (1) the trim workers follow the CPU
    // now, min(ProcessorCount, 8) instead of the fixed 4 —
    // on a Ryzen 5 3600 (6 cores / 12 threads) that is 8
    // workers, worth roughly 30 ms on a dirty PC; (2) the
    // file-cache clear runs on its own thread at the same time
    // as the working-set trims (independent syscalls), worth
    // ~40 ms over two passes; (3) the second pass is adaptive —
    // after pass 1, if it freed under 100 MB the PC is already
    // clean, so pass 2 is skipped and the clean finishes in
    // about half the time (a just-cleaned PC: ~360 ms down to
    // ~180 ms in the harness). When pass 1 freed a lot (the
    // normal dirty-PC clean), pass 2 still runs and frees its
    // usual second chunk. Tested and REJECTED by the harness:
    // raising the skip threshold to 16/32 MB (saves ~3 ms,
    // loses freed GB) and re-filtering the pass-2 trim list
    // (saves ~1 ms) — so the threshold stays at 8 MB. The
    // clean now also reports how long it took (CleanResult.
    // Duration), so the real PC time is visible instead of
    // guessed.
    public static class MemoryCleaner
    {
        // ---------- Current RAM numbers ----------

        public class MemoryStats
        {
            public long TotalBytes;
            public long AvailableBytes;
            public long UsedBytes { get { return TotalBytes - AvailableBytes; } }
            public double UsedPercent { get { return TotalBytes > 0 ? (double)UsedBytes * 100.0 / TotalBytes : 0; } }
            public long CachedBytes;
            // Standby is only set when the native standby query
            // works. When it does not, it stays null and the UI
            // shows "—" instead of a made-up number.
            //
            // NUMBERS SANITY (audit, v1.1): Used = Total - Available
            // and Free = Available, so Used + Free = Total always
            // holds (e.g. 3.3 + 12.6 = 15.9 GB). Standby and Cached
            // are SUB-PARTS of Available, not extra RAM on top of
            // it — they are never added to Used or Free, so nothing
            // is double-counted. Cached (SystemCache) and Standby
            // do overlap each other (standby pages sit inside the
            // system cache), which is why Cached can read slightly
            // below Standby; both are reported as-is from their own
            // native calls, taken moments apart.
            public long? StandbyBytes;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        private struct PERFORMANCE_INFORMATION
        {
            public uint cb;
            public IntPtr CommitTotal;
            public IntPtr CommitLimit;
            public IntPtr CommitPeak;
            public IntPtr PhysicalTotal;
            public IntPtr PhysicalAvailable;
            public IntPtr SystemCache;
            public IntPtr KernelTotal;
            public IntPtr KernelPaged;
            public IntPtr KernelNonpaged;
            public IntPtr PageSize;
            public uint HandleCount;
            public uint ProcessCount;
            public uint ThreadCount;
        }

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, int cb);

        // Standby list, read with NtQuerySystemInformation class 80
        // (SystemMemoryListInformation). PageCountByPriority holds
        // the standby pages in 8 priority buckets; their sum times
        // the page size is the standby list size.
        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_MEMORY_LIST_INFORMATION
        {
            public ulong ZeroPageCount;
            public ulong FreePageCount;
            public ulong ModifiedPageCount;
            public ulong ModifiedNoWritePageCount;
            public ulong BadPageCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public ulong[] PageCountByPriority;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public ulong[] RepurposedPagesByPriority;
            public ulong ModifiedPageCountPageFile;
        }

        private const int SystemMemoryListInformation = 80;

        [DllImport("ntdll.dll")]
        private static extern uint NtQuerySystemInformation(
            int SystemInformationClass, IntPtr SystemInformation,
            uint SystemInformationLength, out uint ReturnLength);

        [DllImport("ntdll.dll")]
        private static extern uint NtSetSystemInformation(
            int SystemInformationClass, IntPtr SystemInformation,
            uint SystemInformationLength);

        // MEMORY_LIST_COMMAND values (the only valid ones are 0-5).
        private const uint MemoryEmptyWorkingSets = 2;
        private const uint MemoryFlushModifiedList = 3;
        private const uint MemoryPurgeStandbyList = 4;
        private const uint MemoryPurgeLowPriorityStandbyList = 5;

        // v1.5.0: the OS page size never changes while Windows
        // runs — read it once instead of calling
        // GetPerformanceInfo twice on every 1-second stats tick.
        private static long cachedPageSize = 0;

        private static long PageSize()
        {
            if (cachedPageSize > 0) return cachedPageSize;
            try
            {
                PERFORMANCE_INFORMATION pi;
                if (GetPerformanceInfo(out pi, Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION))))
                    cachedPageSize = pi.PageSize.ToInt64();
            }
            catch { }
            return cachedPageSize > 0 ? cachedPageSize : 4096;
        }

        public static MemoryStats GetStats()
        {
            var stats = new MemoryStats();
            try
            {
                var mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref mem))
                {
                    stats.TotalBytes = (long)mem.ullTotalPhys;
                    stats.AvailableBytes = (long)mem.ullAvailPhys;
                }
            }
            catch (Exception ex) { Program.LogStartup("GetStats GlobalMemoryStatusEx failed: " + ex.Message); }

            try
            {
                PERFORMANCE_INFORMATION pi;
                if (GetPerformanceInfo(out pi, Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION))))
                {
                    long pageSize = pi.PageSize.ToInt64();
                    if (cachedPageSize <= 0) cachedPageSize = pageSize;
                    stats.CachedBytes = pi.SystemCache.ToInt64() * pageSize;
                }
            }
            catch (Exception ex) { Program.LogStartup("GetStats GetPerformanceInfo failed: " + ex.Message); }

            try
            {
                int size = Marshal.SizeOf(typeof(SYSTEM_MEMORY_LIST_INFORMATION));
                IntPtr buf = Marshal.AllocHGlobal(size);
                try
                {
                    uint retLen;
                    uint status = NtQuerySystemInformation(SystemMemoryListInformation, buf, (uint)size, out retLen);
                    if (status == 0)
                    {
                        var info = (SYSTEM_MEMORY_LIST_INFORMATION)Marshal.PtrToStructure(buf, typeof(SYSTEM_MEMORY_LIST_INFORMATION));
                        long pageSize = PageSize();
                        long standbyPages = 0;
                        if (info.PageCountByPriority != null)
                            foreach (ulong p in info.PageCountByPriority) standbyPages += (long)p;
                        stats.StandbyBytes = standbyPages * pageSize;
                    }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            catch (Exception ex) { Program.LogStartup("GetStats standby query failed: " + ex.Message); }

            return stats;
        }

        // ---------- Super Clean ----------

        // What Super Clean includes. All on by default — the four
        // checkboxes on the main window map straight to these.
        public class CleanOptions
        {
            public bool WorkingSets = true;
            public bool Standby = true;
            public bool Modified = true;
            public bool FileCache = true;
        }

        // Clean profiles (v1.4.0): Light / Standard / Super.
        //   Light    — working sets only, 1 pass. Fast, for when
        //              you are in a hurry.
        //   Standard — working sets + file cache + modified list,
        //              1 pass. No standby purge.
        //   Super    — everything, 2 passes. The full clean from
        //              v1.0-v1.3, and the one that can free ~1 GB
        //              as admin. In Super the checkboxes still
        //              choose the steps; in Light/Standard the
        //              profile decides and the boxes just show it.
        public enum CleanProfile { Light, Standard, Super }

        public static string ProfileDisplayName(CleanProfile p)
        {
            if (p == CleanProfile.Light) return "Light";
            if (p == CleanProfile.Standard) return "Standard";
            return "Super";
        }

        public static CleanProfile ParseProfile(string name)
        {
            if (string.Equals(name, "Light", StringComparison.OrdinalIgnoreCase)) return CleanProfile.Light;
            if (string.Equals(name, "Standard", StringComparison.OrdinalIgnoreCase)) return CleanProfile.Standard;
            return CleanProfile.Super;
        }

        // Button text for the profile: "Light Clean" / "Clean" /
        // "Super Clean".
        public static string ProfileButtonText(CleanProfile p)
        {
            if (p == CleanProfile.Light) return "Light Clean";
            if (p == CleanProfile.Standard) return "Clean";
            return "Super Clean";
        }

        public class CleanResult
        {
            public long FreedBytes;
            public int WorkingSetsEmptied;
            public bool CacheCleared;
            public bool ModifiedFlushed;
            public bool StandbyPurged;
            public bool LowPriorityPurged;
            public bool StandbyAttempted;
            public string Note = "";
            // v1.5.15: how long the clean took, and whether the
            // adaptive rule skipped the second pass — the UI
            // shows the time next to the freed amount.
            public TimeSpan Duration;
            public bool SecondPassSkipped;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetSystemFileCacheSize(IntPtr MinimumFileCacheSize, IntPtr MaximumFileCacheSize, uint Flags);

        private const uint PROCESS_SET_QUOTA = 0x0100;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;

        // --- Privileges (same idea as MemReduct): the standby purge
        // needs SeProfileSingleProcessPrivilege and the file-cache
        // clear needs SeIncreaseQuotaPrivilege. An admin account has
        // them, but they are off by default, so turn them on for this
        // process first. A failure here is not fatal — the clean
        // still tries, it just may free less.
        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID_AND_ATTRIBUTES
        {
            public LUID Luid;
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_PRIVILEGES
        {
            public uint PrivilegeCount;
            public LUID_AND_ATTRIBUTES Privileges;
        }

        private const uint SE_PRIVILEGE_ENABLED = 0x00000002;
        private const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
        private const uint TOKEN_QUERY = 0x0008;

        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LUID lpLuid);

        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AdjustTokenPrivileges(IntPtr TokenHandle,
            [MarshalAs(UnmanagedType.Bool)] bool DisableAllPrivileges,
            ref TOKEN_PRIVILEGES NewState, uint BufferLength,
            IntPtr PreviousState, IntPtr ReturnLength);

        private static bool EnablePrivilege(string name)
        {
            IntPtr token = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(Process.GetCurrentProcess().Handle, TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out token))
                    return false;
                LUID luid;
                if (!LookupPrivilegeValue(null, name, out luid))
                    return false;
                TOKEN_PRIVILEGES tp = new TOKEN_PRIVILEGES();
                tp.PrivilegeCount = 1;
                tp.Privileges.Luid = luid;
                tp.Privileges.Attributes = SE_PRIVILEGE_ENABLED;
                bool ok = AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                if (!ok) return false;
                // AUDIT FIX (v1.1): AdjustTokenPrivileges returns
                // true even when the privilege was NOT actually
                // granted — in that case GetLastError is 1300
                // (ERROR_NOT_ALL_ASSIGNED). v1.0 treated that as
                // success. A non-admin token has no such privilege,
                // so report failure honestly; the clean still tries
                // and the admin gate + result flags say what ran.
                return Marshal.GetLastWin32Error() != 1300;
            }
            catch { return false; }
            finally
            {
                try { if (token != IntPtr.Zero) CloseHandle(token); } catch { }
            }
        }

        private static void EnableCleanPrivileges()
        {
            try
            {
                EnablePrivilege("SeProfileSingleProcessPrivilege");
                EnablePrivilege("SeIncreaseQuotaPrivilege");
            }
            catch { }
        }

        // Runs Super Clean: two passes over working sets, file cache,
        // modified list and standby list. Returns how much memory
        // became free, measured from the Available number before and
        // after — the real number, never a guess.
        //
        // onProgress (optional) is called with the pass number and
        // step name ("working sets", "file cache", "modified list",
        // "standby list") so the UI can show what it is doing
        // instead of a frozen button. It is called from the clean
        // thread — the caller must marshal to the UI thread.
        public static CleanResult Clean(CleanOptions opts, CleanProfile profile, Action<int, int, string> onProgress)
        {
            if (opts == null) opts = new CleanOptions();
            var result = new CleanResult();
            var sw = Stopwatch.StartNew();
            long beforeAvail = 0;
            try { beforeAvail = GetStats().AvailableBytes; } catch { }

            EnableCleanPrivileges();

            // What this profile actually does. Super honours the
            // checkboxes; Light/Standard are fixed by the profile.
            int passes = profile == CleanProfile.Super ? 2 : 1;
            bool doWs = true;
            bool doCache = profile != CleanProfile.Light;
            bool doModified = profile != CleanProfile.Light;
            bool doStandby = profile == CleanProfile.Super;
            if (profile == CleanProfile.Super)
            {
                doWs = opts.WorkingSets;
                doCache = opts.FileCache;
                doModified = opts.Modified;
                doStandby = opts.Standby;
            }

            bool wantsStandbyWork = doStandby || doModified;
            if (wantsStandbyWork && !IsAdmin)
            {
                result.Note = profile == CleanProfile.Super
                    ? "Standby clean needs admin — right-click Run as administrator for Super Clean."
                    : "The modified-list flush needs admin — right-click Run as administrator for the full clean.";
            }
            if (wantsStandbyWork && IsAdmin) result.StandbyAttempted = true;

            // v1.5.12: the process list is enumerated ONCE per
            // clean and reused for both passes — v1.5.11 called
            // Process.GetProcesses() again at the start of every
            // pass. Only the process ids whose working set is
            // worth trimming are kept (8 MB or more — a smaller
            // one has almost nothing to free, and opening it
            // costs more than the trim saves). The app's own
            // process is NOT skipped: v1.5.11 trimmed it too,
            // and trimming it is harmless. v1.5.15: the 8 MB
            // threshold stays — the harness tried 16 MB and
            // 32 MB and they saved only ~3 ms while losing
            // freed GB (16 MB loses 0.02 GB, 32 MB loses
            // 0.06 GB on a dirty PC), so there is no trade
            // worth making. Processes that cannot
            // be opened (protected / system ones) are still
            // skipped by the OpenProcess check inside the trim,
            // exactly as before. WorkingSet64 is read from the
            // handle the Process object already holds, so this
            // is one cheap query per process — no new handle is
            // opened here.
            int[] trimIds = null;
            if (doWs)
            {
                try
                {
                    var ids = new List<int>();
                    Process[] procs;
                    try { procs = Process.GetProcesses(); } catch { procs = new Process[0]; }
                    foreach (Process p in procs)
                    {
                        try
                        {
                            if (p.WorkingSet64 >= 8L * 1024 * 1024) ids.Add(p.Id);
                        }
                        catch { }
                        finally { try { p.Dispose(); } catch { } }
                    }
                    trimIds = ids.ToArray();
                }
                catch (Exception ex) { Program.LogStartup("Clean process list failed: " + ex.Message); trimIds = new int[0]; }
            }

            // v1.5.15: the trim workers follow the CPU instead of
            // the fixed 4 from v1.5.12 — min(ProcessorCount, 8).
            // On Cedric's Ryzen 5 3600 (6 cores / 12 threads)
            // that is 8 workers. The harness says this saves
            // roughly 30 ms on a dirty PC (the trim phase is
            // only ~70 ms of a ~1.1 s clean), and it costs
            // nothing: trimming different processes from
            // different threads is safe, as in v1.5.12.
            int trimWorkers = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));

            // Two passes: the first pass pushes pages out of working
            // sets into the modified/standby lists, the second pass
            // purges those lists — that is what frees the big chunk.
            for (int pass = 1; pass <= passes; pass++)
            {
                // 2) File system cache — started FIRST, on its own
                // thread, so it runs at the same time as the
                // working-set trims below (independent syscalls:
                // clearing the file cache never touches a working
                // set). Joined right after the trims, before the
                // modified / standby steps. No logging inside the
                // task: LogStartup has no lock, so concurrent
                // writes from the pool thread could lose a line
                // (same reason the trim workers never log, v1.5.12)
                // — a failure here just leaves CacheCleared false,
                // exactly as the old synchronous call did.
                // Worth ~40 ms over two passes in the harness.
                Task<bool> cacheTask = null;
                if (doCache)
                {
                    cacheTask = Task.Run(() =>
                    {
                        try { return SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0); }
                        catch { return false; }
                    });
                }

                // 1) Working sets.
                if (doWs)
                {
                    ReportProgress(onProgress, pass, passes, "working sets");
                    try
                    {
                        int[] ids = trimIds ?? new int[0];
                        int emptied = 0;
                        int done = 0;
                        int lastBucket = 0;
                        object progressLock = new object();
                        // v1.5.12: trim in PARALLEL — each process
                        // handled by exactly one worker, each with
                        // its own handle, so one slow or protected
                        // process never blocks the others.
                        // EmptyWorkingSet on DIFFERENT processes
                        // from different threads is safe (separate
                        // handles, separate processes); the same
                        // process is never trimmed twice at once
                        // because the list is split by process id.
                        // No log calls run inside the workers:
                        // LogStartup has no lock, so concurrent
                        // writes from the workers could lose a
                        // line — errors here are swallowed, as
                        // they were in the sequential loop.
                        Parallel.ForEach(ids, new ParallelOptions { MaxDegreeOfParallelism = trimWorkers }, id =>
                        {
                            IntPtr h = IntPtr.Zero;
                            try
                            {
                                h = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, false, id);
                                if (h != IntPtr.Zero && EmptyWorkingSet(h)) Interlocked.Increment(ref emptied);
                            }
                            catch { }
                            finally { try { if (h != IntPtr.Zero) CloseHandle(h); } catch { } }
                            // Progress in quarters, so the status
                            // line keeps moving during the long
                            // working-sets step instead of sitting
                            // still until the step ends.
                            int d = Interlocked.Increment(ref done);
                            int bucket = ids.Length > 0 ? (d * 4 / ids.Length) : 4;
                            if (bucket > 0)
                            {
                                lock (progressLock)
                                {
                                    if (bucket > lastBucket)
                                    {
                                        lastBucket = bucket;
                                        ReportProgress(onProgress, pass, passes, "working sets (" + (bucket * 25) + "%)");
                                    }
                                }
                            }
                        });
                        result.WorkingSetsEmptied += emptied;
                    }
                    catch (Exception ex) { Program.LogStartup("Clean working sets failed: " + ex.Message); }

                    // Native "empty all working sets" as well.
                    try { SendMemoryCommand(MemoryEmptyWorkingSets); } catch { }
                }

                // Join the file-cache task (started above, at the
                // same time as the trims). If there were no trims
                // this pass, the join just waits for the one call.
                if (cacheTask != null)
                {
                    ReportProgress(onProgress, pass, passes, "file cache");
                    try { if (cacheTask.Result) result.CacheCleared = true; } catch { }
                }

                // 3) Modified list, then standby, then low-priority
                // standby — in that order, so flushed modified pages
                // land in standby and get purged right after.
                // Standby commands need admin; without it they are
                // skipped and the result says so.
                if (IsAdmin)
                {
                    if (doModified)
                    {
                        ReportProgress(onProgress, pass, passes, "modified list");
                        try
                        {
                            if (SendMemoryCommand(MemoryFlushModifiedList))
                                result.ModifiedFlushed = true;
                        }
                        catch (Exception ex) { Program.LogStartup("Clean flush modified failed: " + ex.Message); }
                    }
                    if (doStandby)
                    {
                        ReportProgress(onProgress, pass, passes, "standby list");
                        try
                        {
                            if (SendMemoryCommand(MemoryPurgeStandbyList))
                                result.StandbyPurged = true;
                        }
                        catch (Exception ex) { Program.LogStartup("Clean purge standby failed: " + ex.Message); }
                        try
                        {
                            if (SendMemoryCommand(MemoryPurgeLowPriorityStandbyList))
                                result.LowPriorityPurged = true;
                        }
                        catch (Exception ex) { Program.LogStartup("Clean purge low-priority standby failed: " + ex.Message); }
                    }
                }

                // v1.5.15: adaptive second pass. After pass 1,
                // measure what it actually freed. If it freed
                // under 100 MB, the PC is already clean and pass
                // 2 would only repeat the same steps for almost
                // nothing, so skip it and finish sooner — a
                // just-cleaned PC goes from ~360 ms to ~180 ms
                // in the harness. When pass 1 freed a lot (the
                // normal dirty-PC clean), pass 2 still runs and
                // frees its usual second chunk. Light/Standard
                // have only one pass, so this never triggers
                // for them.
                if (pass == 1 && passes == 2)
                {
                    try
                    {
                        long afterPass1 = GetStats().AvailableBytes;
                        long pass1Freed = afterPass1 - beforeAvail;
                        if (pass1Freed < 100L * 1024 * 1024)
                        {
                            result.SecondPassSkipped = true;
                            Program.LogStartup("Clean pass 2 skipped — pass 1 freed only " +
                                FormatFreedGB(pass1Freed < 0 ? 0 : pass1Freed) + ".");
                            break;
                        }
                    }
                    catch { }
                }
            }

            try
            {
                long afterAvail = GetStats().AvailableBytes;
                result.FreedBytes = afterAvail - beforeAvail;
                if (result.FreedBytes < 0) result.FreedBytes = 0;
            }
            catch { }

            result.Duration = sw.Elapsed;
            Program.LogStartup("Clean done. Profile=" + profile + " Freed=" + result.FreedBytes +
                " Time=" + result.Duration.TotalSeconds.ToString("0.0") + "s" +
                (result.SecondPassSkipped ? " Pass2=skipped" : "") +
                " WorkingSets=" + result.WorkingSetsEmptied +
                " Cache=" + result.CacheCleared + " Modified=" + result.ModifiedFlushed +
                " Standby=" + result.StandbyPurged + " LowPri=" + result.LowPriorityPurged +
                " Admin=" + IsAdmin);
            return result;
        }

        private static void ReportProgress(Action<int, int, string> onProgress, int pass, int totalPasses, string step)
        {
            try { if (onProgress != null) onProgress(pass, totalPasses, step); } catch { }
        }

        private static bool SendMemoryCommand(uint command)
        {
            IntPtr buf = Marshal.AllocHGlobal(4);
            try
            {
                Marshal.WriteInt32(buf, (int)command);
                uint status = NtSetSystemInformation(SystemMemoryListInformation, buf, 4);
                return status == 0;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        // ---------- Admin ----------

        // v1.5.0: cached — admin status cannot change for a
        // running process, so there is no reason to build a fresh
        // WindowsIdentity + WindowsPrincipal on every call (Clean
        // used to do that once per pass plus the gate check).
        private static bool? cachedIsAdmin = null;

        public static bool IsAdmin
        {
            get
            {
                if (cachedIsAdmin.HasValue) return cachedIsAdmin.Value;
                bool v = false;
                try
                {
                    // AUDIT FIX (v1.1): WindowsIdentity is
                    // IDisposable — v1.0 never disposed it (small
                    // handle leak on every check, and IsAdmin is
                    // called on every clean).
                    using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    {
                        WindowsPrincipal p = new WindowsPrincipal(id);
                        v = p.IsInRole(WindowsBuiltInRole.Administrator);
                    }
                }
                catch { v = false; }
                cachedIsAdmin = v;
                return v;
            }
        }

        // Restart this app with admin rights (shows the Windows
        // "do you want to allow this app" prompt).
        public static bool RestartAsAdmin()
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Program.LogStartup("RestartAsAdmin failed: " + ex.Message);
                return false;
            }
        }

        public static string FormatGB(long bytes)
        {
            double gb = bytes / 1073741824.0;
            return gb.ToString("0.0") + " GB";
        }

        // Number only ("3.3") — the stat cards draw the "GB" unit
        // separately in a smaller font next to the big number.
        public static string FormatGBValue(long bytes)
        {
            double gb = bytes / 1073741824.0;
            return gb.ToString("0.0");
        }

        // Freed amount with 2 decimals, so "Freed 0.98 GB" reads
        // like MemReduct's number.
        public static string FormatFreedGB(long bytes)
        {
            double gb = bytes / 1073741824.0;
            return gb.ToString("0.00") + " GB";
        }
    }
}
