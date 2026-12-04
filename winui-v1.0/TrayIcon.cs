using Microsoft.UI.Xaml;
using System;
using System.Runtime.InteropServices;

namespace MemBai
{
    // System tray icon for MemBai. WinUI 3 has no built-in tray
    // icon, so this uses the classic Shell_NotifyIcon API with a
    // small hidden window, the same way the GamesBai Launcher does.
    // Left-click shows or hides MemBai. Right-click shows a menu
    // with Show, Clean Now and Exit. Balloons are used when an
    // auto-clean runs.
    public sealed class TrayIcon
    {
        private const uint NIM_ADD = 0x00000000;
        private const uint NIM_MODIFY = 0x00000001;
        private const uint NIM_DELETE = 0x00000002;
        private const uint NIF_MESSAGE = 0x00000001;
        private const uint NIF_ICON = 0x00000002;
        private const uint NIF_TIP = 0x00000004;
        private const uint NIF_INFO = 0x00000010;
        private const uint NIIF_INFO = 0x00000001;
        private const uint WM_USER = 0x0400;
        private const uint WM_TRAY = WM_USER + 1;
        private const uint WM_LBUTTONUP = 0x0202;
        private const uint WM_RBUTTONUP = 0x0205;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATA
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uID;
            public uint uFlags;
            public uint uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
            public uint dwState;
            public uint dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szInfo;
            public uint uTimeoutOrVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string szInfoTitle;
            public uint dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWindowEx(uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle, int x, int y, int w, int h, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);
        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")]
        private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadImage(IntPtr hInstance, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
        private const uint IMAGE_ICON = 1;
        private const uint LR_LOADFROMFILE = 0x00000010;
        private const uint LR_DEFAULTSIZE = 0x00000040;

        private static IntPtr LoadImageFile(string path)
        {
            try { return LoadImage(IntPtr.Zero, path, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE); }
            catch { return IntPtr.Zero; }
        }
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

        // Native popup menu for the tray right-click. A WinUI
        // MenuFlyout cannot show when the window is hidden in the
        // tray — which is exactly when you right-click the tray
        // icon — so a Win32 popup menu is used instead.
        [DllImport("user32.dll")]
        private static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll")]
        private static extern bool DestroyMenu(IntPtr hMenu);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);
        [DllImport("user32.dll")]
        private static extern uint TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        private const uint MF_STRING = 0x00000000;
        private const uint MF_SEPARATOR = 0x00000800;
        private const uint TPM_RETURNCMD = 0x00000100;
        private const uint TPM_RIGHTBUTTON = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        private MainWindow window;
        private IntPtr hwnd = IntPtr.Zero;
        private IntPtr icon = IntPtr.Zero;
        private WndProcDelegate wndProc;
        private GCHandle wndProcHandle;
        private bool shown = false;

        public TrayIcon(MainWindow window)
        {
            this.window = window;
            try
            {
                wndProc = new WndProcDelegate(TrayWndProc);
                wndProcHandle = GCHandle.Alloc(wndProc);
                var wc = new WNDCLASSEX();
                wc.cbSize = (uint)Marshal.SizeOf(typeof(WNDCLASSEX));
                wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(wndProc);
                wc.hInstance = GetModuleHandle(null);
                wc.lpszClassName = "MemBaiTrayWindow";
                RegisterClassEx(ref wc);
                hwnd = CreateWindowEx(0, "MemBaiTrayWindow", "MemBaiTray", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
                try
                {
                    string baseDir = System.AppContext.BaseDirectory;
                    string exe = System.IO.Path.Combine(baseDir, "MemBai.exe");
                    string assetIcon = System.IO.Path.Combine(baseDir, "Assets", "MemBai.ico");
                    if (System.IO.File.Exists(assetIcon))
                    {
                        icon = LoadImage(IntPtr.Zero, assetIcon, IMAGE_ICON, 16, 16, LR_LOADFROMFILE);
                        if (icon == IntPtr.Zero)
                            icon = LoadImageFile(assetIcon);
                    }
                    if (icon == IntPtr.Zero)
                        icon = ExtractIcon(IntPtr.Zero, exe, 0);
                    if (icon == IntPtr.Zero)
                        icon = ExtractIcon(GetModuleHandle(null), exe, 0);
                }
                catch { }
                if (icon == IntPtr.Zero) icon = LoadIcon(IntPtr.Zero, new IntPtr(32512)); // IDI_APPLICATION
            }
            catch { }
        }

        private IntPtr TrayWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (msg == WM_TRAY)
                {
                    uint mouseMsg = (uint)lParam.ToInt32() & 0xFFFF;
                    if (mouseMsg == WM_LBUTTONUP)
                    {
                        window.DispatcherQueue.TryEnqueue(() => window.ToggleWindow());
                    }
                    else if (mouseMsg == WM_RBUTTONUP)
                    {
                        window.DispatcherQueue.TryEnqueue(() => ShowTrayMenu());
                    }
                }
            }
            catch { }
            return DefWindowProc(hWnd, msg, wParam, lParam);
        }

        private void ShowTrayMenu()
        {
            try
            {
                IntPtr menu = CreatePopupMenu();
                if (menu == IntPtr.Zero) return;
                try
                {
                    AppendMenu(menu, MF_STRING, 1001, "Show MemBai");
                    AppendMenu(menu, MF_STRING, 1002, "Clean Now");
                    AppendMenu(menu, MF_SEPARATOR, 0, null);
                    AppendMenu(menu, MF_STRING, 1003, "Exit");
                    POINT pt;
                    GetCursorPos(out pt);
                    SetForegroundWindow(hwnd);
                    uint picked = TrackPopupMenu(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, pt.X, pt.Y, 0, hwnd, IntPtr.Zero);
                    if (picked == 1001)
                        window.DispatcherQueue.TryEnqueue(() => window.ShowFromTray());
                    else if (picked == 1002)
                        window.DispatcherQueue.TryEnqueue(() => window.CleanNowFromTray());
                    else if (picked == 1003)
                        window.DispatcherQueue.TryEnqueue(() => window.QuitApp());
                }
                finally
                {
                    try { DestroyMenu(menu); } catch { }
                }
            }
            catch { }
        }

        public void Show()
        {
            if (shown || hwnd == IntPtr.Zero) return;
            try
            {
                var data = new NOTIFYICONDATA();
                data.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATA));
                data.hWnd = hwnd;
                data.uID = 1;
                data.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
                data.uCallbackMessage = WM_TRAY;
                data.hIcon = icon;
                data.szTip = "MemBai";
                if (Shell_NotifyIcon(NIM_ADD, ref data)) shown = true;
            }
            catch { }
        }

        public void Hide()
        {
            if (!shown || hwnd == IntPtr.Zero) return;
            try
            {
                var data = new NOTIFYICONDATA();
                data.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATA));
                data.hWnd = hwnd;
                data.uID = 1;
                Shell_NotifyIcon(NIM_DELETE, ref data);
                shown = false;
            }
            catch { }
            try { if (hwnd != IntPtr.Zero) DestroyWindow(hwnd); } catch { }
            hwnd = IntPtr.Zero;
            try { if (wndProcHandle.IsAllocated) wndProcHandle.Free(); } catch { }
        }

        public void ShowBalloon(string title, string text)
        {
            if (!shown || hwnd == IntPtr.Zero) return;
            try
            {
                var data = new NOTIFYICONDATA();
                data.cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONDATA));
                data.hWnd = hwnd;
                data.uID = 1;
                data.uFlags = NIF_INFO;
                data.szInfo = text;
                data.szInfoTitle = title;
                data.dwInfoFlags = NIIF_INFO;
                Shell_NotifyIcon(NIM_MODIFY, ref data);
            }
            catch { }
        }
    }
}
