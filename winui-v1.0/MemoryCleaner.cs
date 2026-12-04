using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace MemBai
{
    // The memory engine: reads real RAM numbers and frees memory,
    // the same job MemReduct does. Every native call is guarded, so
    // a process that refuses to be trimmed (a protected system
    // process, for example) is skipped and logged instead of
    // crashing the app.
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

        // What to ask NtSetSystemInformation to do with the standby
        // list. These are the MEMORY_LIST_COMMAND values.
        private const uint MemoryFlushModifiedList = 3;
        private const uint MemoryPurgeStandbyList = 4;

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
            catch (Exception ex) { App.LogStartup("GetStats GlobalMemoryStatusEx failed: " + ex.Message); }

            try
            {
                PERFORMANCE_INFORMATION pi;
                if (GetPerformanceInfo(out pi, Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION))))
                {
                    long pageSize = pi.PageSize.ToInt64();
                    stats.CachedBytes = pi.SystemCache.ToInt64() * pageSize;
                }
            }
            catch (Exception ex) { App.LogStartup("GetStats GetPerformanceInfo failed: " + ex.Message); }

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
                        long pageSize = 4096;
                        try
                        {
                            PERFORMANCE_INFORMATION pi2;
                            if (GetPerformanceInfo(out pi2, Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION))))
                                pageSize = pi2.PageSize.ToInt64();
                        }
                        catch { }
                        long standbyPages = 0;
                        if (info.PageCountByPriority != null)
                            foreach (ulong p in info.PageCountByPriority) standbyPages += (long)p;
                        stats.StandbyBytes = standbyPages * pageSize;
                    }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            catch (Exception ex) { App.LogStartup("GetStats standby query failed: " + ex.Message); }

            return stats;
        }

        // ---------- Cleaning ----------

        public class CleanResult
        {
            public long FreedBytes;
            public int WorkingSetsEmptied;
            public bool CacheCleared;
            public bool StandbyPurged;
            public bool StandbyAttempted;
            public string Note = "";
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

        // Frees memory in three steps, like MemReduct does:
        // 1) empty the working set of every process (each one tried
        //    on its own, so a protected process is just skipped),
        // 2) clear the file system cache, 3) purge the standby list
        // (needs admin — without it this step is skipped and the
        // result says so, instead of claiming a full clean).
        // Returns how much memory became free, measured from the
        // Available number before and after.
        public static CleanResult Clean()
        {
            var result = new CleanResult();
            long beforeAvail = 0;
            try { beforeAvail = GetStats().AvailableBytes; } catch { }

            // 1) Working sets.
            try
            {
                Process[] procs;
                try { procs = Process.GetProcesses(); } catch { procs = new Process[0]; }
                foreach (Process p in procs)
                {
                    IntPtr h = IntPtr.Zero;
                    try
                    {
                        h = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, false, p.Id);
                        if (h != IntPtr.Zero && EmptyWorkingSet(h)) result.WorkingSetsEmptied++;
                    }
                    catch { }
                    finally
                    {
                        try { if (h != IntPtr.Zero) CloseHandle(h); } catch { }
                        try { p.Dispose(); } catch { }
                    }
                }
            }
            catch (Exception ex) { App.LogStartup("Clean working sets failed: " + ex.Message); }

            // 2) File system cache. Needs extra rights; a failure
            // here is normal without admin and is not fatal.
            try
            {
                result.CacheCleared = SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0);
            }
            catch (Exception ex) { App.LogStartup("Clean SetSystemFileCacheSize failed: " + ex.Message); }

            // 3) Standby list purge. Needs admin.
            if (IsAdmin)
            {
                result.StandbyAttempted = true;
                try
                {
                    // Write modified pages out first, then purge.
                    SendMemoryCommand(MemoryFlushModifiedList);
                    result.StandbyPurged = SendMemoryCommand(MemoryPurgeStandbyList);
                }
                catch (Exception ex) { App.LogStartup("Clean standby purge failed: " + ex.Message); }
            }
            else
            {
                result.Note = "Standby clean needs admin — right-click Run as administrator for a full clean.";
            }

            try
            {
                long afterAvail = GetStats().AvailableBytes;
                result.FreedBytes = afterAvail - beforeAvail;
                if (result.FreedBytes < 0) result.FreedBytes = 0;
            }
            catch { }

            App.LogStartup("Clean done. Freed=" + result.FreedBytes + " WorkingSets=" + result.WorkingSetsEmptied +
                " Cache=" + result.CacheCleared + " Standby=" + result.StandbyPurged + " Admin=" + IsAdmin);
            return result;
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

        public static bool IsAdmin
        {
            get
            {
                try
                {
                    WindowsIdentity id = WindowsIdentity.GetCurrent();
                    WindowsPrincipal p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
                catch { return false; }
            }
        }

        // Restart this app with admin rights (shows the Windows
        // "do you want to allow this app" prompt).
        public static bool RestartAsAdmin()
        {
            try
            {
                string exe = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exe)) exe = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                App.LogStartup("RestartAsAdmin failed: " + ex.Message);
                return false;
            }
        }

        public static string FormatGB(long bytes)
        {
            double gb = bytes / 1073741824.0;
            return gb.ToString("0.0") + " GB";
        }
    }
}
