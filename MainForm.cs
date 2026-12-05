using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RamBai
{
    // RamBai v1.5.0 (WinForms) — the main window. Dark, same
    // dashboard as the WinUI version: big RAM gauge on the left,
    // Used / Free / Standby / Cached cards, a live 60-second
    // graph, top memory hogs and a Super Clean button.
    //
    // v1.4.0 changes:
    //   - CLEAN PROFILES: Light / Standard / Super. Light is
    //     working sets only (1 pass, fast), Standard adds the
    //     file cache and modified list (1 pass), Super is the
    //     full two-pass clean from v1.0-v1.3. The Clean button,
    //     the tray "Clean Now" item and auto-clean all follow
    //     the selected profile, and the "includes" checkboxes
    //     show (and grey out) what each profile does.
    //   - TRAY ICON COLOUR: the tray icon changes with RAM
    //     usage — green <75%, orange 75-85%, red >85%, the same
    //     thresholds as the gauge. The window/taskbar icon stays
    //     the green R; only the tray icon changes colour.
    //   - SMALLER WINDOW: the default size is now 800x600
    //     (minimum 780x580) instead of 880x680. The tiny
    //     always-on-top gaming window from v1.3 is REMOVED —
    //     the smaller main window replaces it. No more second
    //     window, header button, tray item or Ctrl+M for it.
    //
    // v1.5.2 changes:
    //   - TRAY RIGHT-CLICK FIX: right-clicking the tray icon while
    //     the app is closed to the tray no longer pops the window
    //     up — it shows only the tray menu. Root cause: the
    //     MouseClick left-button guard was already correct, but the
    //     automatic update prompt called BringWindowForward()
    //     unconditionally, so the window was yanked out of the
    //     tray ~20s after startup whenever an update was found —
    //     exactly when the app had just been closed to the tray.
    //     An automatic update found while hidden now shows a
    //     balloon instead ("click here to update"); only the
    //     user's click on it brings the window forward. Tray
    //     clicks are also hardened: debounced left-click toggle
    //     (show if hidden, hide if visible), double-click shows
    //     at once, and a right-click / open menu can never
    //     trigger the toggle.
    //   - LIGHTER IN THE TRAY: stats run every 5s (not 1s) while
    //     hidden, with no graph / gauge / label work; the gauge
    //     animation timer stops when settled and when hidden; the
    //     fullscreen check only runs while Game Mode is ON.
    //   - BUG HUNT: desktop no longer counts as fullscreen (Game
    //     Mode used to pause auto-clean while the user just sat
    //     on the desktop), status line can no longer run under
    //     the totals at 780px wide, update-check dates are now
    //     culture-proof.
    //
    // v1.5.0 changes:
    //   - COLOUR THEMES REMOVED: the 5 themes from v1.2.1 are
    //     gone — RamBai is green only now, simpler and lighter.
    //     Old saved theme values in the Registry are ignored.
    //     The gauge ring and tray icon keep their green / orange
    //     / red status colours (those warn about high RAM).
    //   - AUTOMATIC UPDATE CHECK FIXED: see the update section
    //     below — the old check never ran on a tray start and a
    //     failed check used up the whole day.
    //   - OPTIMISED: cached fonts/brushes in the paint code,
    //     cached page size and admin check, cached stat bars,
    //     hogs list skipped while hidden in the tray, settings
    //     no longer re-read from the Registry every second.
    //   - BUG HUNT: see the audit notes at the fixes below.
    //
    // v1.2 changes (from user feedback on v1.1):
    //   - CUSTOM DARK TITLE BAR: the white Windows title bar is
    //     gone. The form is borderless (FormBorderStyle.None) and
    //     the 56px dark header IS the title bar — same #1E1E1E as
    //     the UI, with square minimise / maximise / close buttons
    //     at the far right. Drag the header to move the window,
    //     double-click it to maximise/restore, drag the 6px edges
    //     to resize. Maximise fills the working area only (the
    //     taskbar stays visible) via WM_GETMINMAXINFO.
    //   - Top 5 memory hogs list under the graph.
    //   - Clean history: last 10 cleans remembered, "Total freed
    //     today / this session" in the bottom bar.
    //   - Super Clean shows its progress in the status line
    //     ("Cleaning…  Pass 1/2 — working sets…").
    //   - Auto-clean also fires when free RAM drops below 2 GB.
    //   - Automatic updates: checks GitHub Releases, prompts with
    //     the release notes (What's New), downloads and swaps the
    //     exe with a tiny helper. "What's New" is in the tray menu
    //     and next to the version in the header.
    //   - Bug hunt: see the audit notes at the fixes below.
    //
    // v1.1 fixes (kept): square corners everywhere, explicit-bounds
    // layout (nothing clipped), graph draws from the first sample,
    // gauge background filled, privilege check, handle leak fix,
    // off-screen window guard.
    //
    // The Clean button runs the selected Clean Profile: Light
    // (working sets, 1 pass), Standard (+ file cache and modified
    // list, 1 pass) or Super (everything, 2 passes). The standby
    // purge is what frees ~1 GB, and it needs admin — when the app
    // is not admin the window says so plainly next to the button and
    // offers "Restart as administrator". The freed number shown is
    // always the real measured number.
    public class MainForm : Form
    {
        private bool startInTray;
        private bool cleaning = false;
        private DateTime lastAutoClean = DateTime.MinValue;
        private string autoCleanReason = "";
        private long sessionFreedBytes = 0;
        private string lastFreedText = "";
        private int lastTooltipPct = -1;
        private int tickCount = 0;
        private bool wasMaximizedBeforeMin = false;
        private bool gameModeOn = false;
        // True only when RamBai must REALLY quit (tray Exit,
        // Ctrl+Q, updater, Restart as admin). Every other Close()
        // is intercepted in FormClosing and hides to the tray —
        // but only while "Minimize to tray" is on (v1.5.17):
        // with the box unchecked, a plain Close() really quits.
        private bool realExit = false;
        private bool fullscreenNow = false;
        private MemoryCleaner.CleanProfile currentProfile = MemoryCleaner.CleanProfile.Super;
        private bool applyingProfile = false;
        private Icon trayStatusIcon = null;
        private int lastTrayStatus = -1;
        // v1.5.2: tray click handling. A plain MouseClick cannot
        // tell a single click from the first half of a double
        // click, and a right-click must never show the window —
        // so a left click is debounced (220ms one-shot timer):
        // a double-click cancels it and shows at once, a single
        // click toggles the window, and a right-click or an open
        // menu cancels the pending toggle outright.
        private Timer trayClickTimer;
        private bool trayClickPending = false;
        private bool trayMenuOpen = false;
        private bool trayRightDown = false;
        // v1.5.3: tray/menu state for the real right-click fix.
        // lastRightDownUtc guards BalloonTipClicked (a balloon
        // dismissed by a right-click must not open the window).
        // menuOpenedWhileHidden + showRequestedDuringMenu let
        // the menu's Closed handler re-assert "hidden" when the
        // form was hidden before the menu opened.
        private DateTime lastRightDownUtc = DateTime.MinValue;
        private bool menuOpenedWhileHidden = false;
        private bool showRequestedDuringMenu = false;
        // v1.5.3: update-check bookkeeping. lastUpdateCheckUtc
        // is when the last check STARTED (not the daily stamp);
        // lastUpdateCheckFailed + lastUpdateCheckError say why
        // it failed, so the tray menu can show it and the
        // timer can retry soon instead of in 6 hours.
        private DateTime lastUpdateCheckUtc = DateTime.MinValue;
        private bool lastUpdateCheckFailed = false;
        private string lastUpdateCheckError = "";
        private string lastUpdateBalloonTag = "";
        // v1.5.5: the balloon throttle is now by TIME, not by
        // day (see UpdateCheckDone) — a stashed update is
        // re-offered every hour while it waits, not once a day.
        private DateTime lastUpdateBalloonUtc = DateTime.MinValue;
        // v1.5.3: true when this start follows an update (the
        // --updated flag from update.bat, or the Registry flag
        // the old version set). The window must pop up then.
        private bool startAfterUpdate = false;
        private bool shownHandled = false;
        // v1.5.5: true once the post-update pop-up has run, by
        // EITHER path (Shown, or the Load fallback). Without
        // this the two paths could show What's New twice.
        private bool postUpdateHandled = false;
        // v1.5.2: what a balloon click should do. "show" opens
        // the window (the "still running" and clean-done
        // balloons); "update" opens the update prompt for the
        // release stashed in pendingUpdateRel.
        private string balloonAction = "show";
        private Timer fullscreenTimer;
        // Automatic update check (v1.5.0): a timer, not a
        // one-shot call in Load — see UpdateTimer_Tick.
        private Timer updateTimer;
        private bool updateCheckInFlight = false;
        private UpdateChecker.ReleaseInfo pendingUpdateRel = null;
        private bool whatsNewOpen = false;
        // v1.5.0: cached stat-card bars (was: found by scanning
        // the card's Controls on every 1-second tick).
        private Panel barUsed;
        private Panel barFree;
        private Panel barStandby;
        private Panel barCached;
        // v1.5.0: cached auto-clean settings (was: re-read from
        // the Registry on every 1-second tick).
        private bool autoCleanCached = true;
        private int thresholdCached = 80;
        // v1.5.0: hogs list is lazy — only after the window has
        // painted once, and never while hidden in the tray.
        private bool hogsEnabled = false;
        private int lastLivePctInt = -1;

        private MemoryCleaner.MemoryStats latestStats = null;
        private List<double> history = new List<double>();
        private double targetPct = 0;
        private double displayedPct = 0;

        private Timer refreshTimer;
        private Timer animTimer;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem gameModeMenuItem;
        private ToolStripMenuItem updateAutoItem;
        private ToolTip tip;

        private Panel header;
        private Panel bottom;
        private Panel main;
        private Panel rightPanel;
        private BorderlessPanel leftCard;
        private SquarePanel optionsCard;
        private SquarePanel graphCard;
        private SquarePanel hogsCard;
        private Label lblVer;
        private Label lblOver;
        // v1.5.1: click-vs-drag state for the About logo (the
        // header is also the drag area, so a logo press is only
        // an About click when the mouse did not move).
        private Point logoDownPos;
        private bool logoDragging;
        // v1.5.0: the colour themes are gone, so these fields are gone too.
        private LinkLabel lnkWhatsNew;
        private Button btnCheckUpdates;
        private Button btnMin;
        private Button btnGameMode;
        private Button btnMax;
        private Button btnClose;

        private GaugePanel gauge;
        private GraphPanel graph;
        private Button btnClean;
        private Button btnAdmin;
        private Label lblFreed;
        private Label lblLastCleaned;
        private Label lblAdmin;
        private Label lblOpt;
        private Button[] profileButtons = new Button[3];
        private Label lblGraph;
        private Label lblUsed;
        private Label lblFree;
        private Label lblStandby;
        private Label lblCached;
        private Label unitUsed;
        private Label unitFree;
        private Label unitStandby;
        private Label unitCached;
        private SquarePanel cardUsed;
        private SquarePanel cardFree;
        private SquarePanel cardStandby;
        private SquarePanel cardCached;
        private Label[] hogNames = new Label[5];
        private Label[] hogValues = new Label[5];
        private Label lblLivePct;
        private Label lblStatus;
        private Label lblTotals;
        private CheckBox chkAutoClean;
        // v1.5.13: the fixed 70/80/90 dropdown is now a numeric
        // box — any whole % from 50 to 95. lblPct is the "%"
        // after it.
        private NumericUpDown numThreshold;
        private Label lblPct;
        private CheckBox chkTray;
        private CheckBox chkStartup;
        private CheckBox chkWs;
        private CheckBox chkStandby;
        private CheckBox chkModified;
        private CheckBox chkCache;

        // ---- Borderless window: drag / resize / maximise ----
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        // v1.5.2: the desktop window's class name — its rect
        // covers the whole screen, so without this check the
        // desktop counts as a "fullscreen game" and Game Mode
        // pauses auto-clean while the user just sits on it.
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int WM_GETMINMAXINFO = 0x24;
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private const int Grip = 6;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        public MainForm(bool startInTray)
        {
            this.startInTray = startInTray;
            Text = "RamBai — Memory Cleaner";
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9);
            // No Windows title bar: the dark header below IS the
            // title bar. The taskbar icon / Alt-Tab still use the
            // form's Icon and Text.
            FormBorderStyle = FormBorderStyle.None;
            KeyPreview = true;
            try { DoubleBuffered = true; } catch { }
            MinimumSize = new Size(780, 580);
            StartPosition = FormStartPosition.Manual;
            try { this.Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Restore the saved window size and position — but only
            // if the saved rectangle is actually on a screen now.
            // If it is off-screen, open centred instead.
            try
            {
                Size = new Size(Settings.WinW, Settings.WinH);
                bool onScreen = false;
                if (Settings.WinX >= 0 && Settings.WinY >= 0)
                {
                    Rectangle want = new Rectangle(Settings.WinX, Settings.WinY, Settings.WinW, Settings.WinH);
                    foreach (Screen s in Screen.AllScreens)
                    {
                        if (s.WorkingArea.IntersectsWith(want)) { onScreen = true; break; }
                    }
                }
                if (onScreen)
                {
                    Location = new Point(Settings.WinX, Settings.WinY);
                    if (Settings.WinMax) WindowState = FormWindowState.Maximized;
                }
                else
                {
                    Size = new Size(800, 600);
                    StartPosition = FormStartPosition.CenterScreen;
                }
            }
            catch { Size = new Size(800, 600); StartPosition = FormStartPosition.CenterScreen; }

            BuildUI();
            ApplyAdminState();
            LoadSettingsToUI();

            FormClosing += MainForm_FormClosing;
            Resize += MainForm_Resize;
            Load += MainForm_Load;
            Shown += MainForm_Shown;
            KeyDown += MainForm_KeyDown;
            // v1.5.3: after an update the window must pop up on
            // first start — even if it would otherwise start
            // hidden in the tray. The flag comes from update.bat
            // (--updated) or the Registry (set by the old version
            // before it handed over to the updater).
            try { startAfterUpdate = Program.StartAfterUpdate || Settings.ShowAfterUpdate; } catch { }

            // No auto-clean in the first 60 seconds after start:
            // the app must not clean the moment it opens when RAM
            // is already over the limit — the user just started it.
            lastAutoClean = DateTime.Now;

            refreshTimer = new Timer();
            refreshTimer.Interval = 1000;
            refreshTimer.Tick += RefreshTimer_Tick;
            refreshTimer.Start();

            animTimer = new Timer();
            animTimer.Interval = 50;
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();

            // Fullscreen check for Game Mode: every 2 seconds, so
            // auto-clean can pause while a game is fullscreen.
            fullscreenTimer = new Timer();
            fullscreenTimer.Interval = 2000;
            fullscreenTimer.Tick += FullscreenTimer_Tick;
            fullscreenTimer.Start();

            // Automatic update check (v1.5.0 fix): the timer is
            // started HERE, in the constructor — not in Load — so
            // it also runs when the app starts minimised to the
            // tray (Start with Windows uses --tray). First check
            // 5 seconds after startup (v1.5.12: was 20 seconds —
            // the app is already up by then, and the check runs
            // on a background thread, so it cannot slow the
            // window opening), then every 30 minutes (v1.5.12:
            // was 1 hour — a new version should be seen sooner;
            // a failed check retries in 15 minutes, see
            // SetUpdateTimerInterval).
            updateTimer = new Timer();
            updateTimer.Interval = 5000;
            updateTimer.Tick += UpdateTimer_Tick;
            updateTimer.Start();

            // v1.5.2: force the full first paint — RefreshStats
            // takes the light (tray-only) path while the form is
            // not visible yet, and the form is not visible in the
            // constructor, so without this the labels would show
            // "—" until the first 1-second tick.
            RefreshStats(true);
        }

        // WS_EX_COMPOSITED: Windows double-buffers the whole window
        // through the GPU-backed desktop compositor (DWM), so every
        // paint is flicker-free — the same trick as the GamesBai
        // WinForms launcher. CS_DROPSHADOW gives the borderless
        // window a soft shadow so its edge is visible on dark
        // backgrounds (a borderless form has no shadow by itself).
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                cp.ClassStyle |= 0x00020000;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            // Cap a maximised borderless window to the working area
            // (so it never covers the taskbar) and enforce the
            // minimum tracking size.
            if (m.Msg == WM_GETMINMAXINFO)
            {
                try
                {
                    Screen scr = Screen.FromControl(this);
                    Rectangle wa = scr.WorkingArea;
                    MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                    mmi.ptMaxPosition.X = wa.Left;
                    mmi.ptMaxPosition.Y = wa.Top;
                    mmi.ptMaxSize.X = wa.Width;
                    mmi.ptMaxSize.Y = wa.Height;
                    mmi.ptMinTrackSize.X = 780;
                    mmi.ptMinTrackSize.Y = 580;
                    Marshal.StructureToPtr(mmi, m.LParam, true);
                }
                catch { }
                base.WndProc(ref m);
                return;
            }
            // Backstop for hit-testing bare form areas (almost all
            // of the window is covered by panels, which handle
            // drag/resize through Surface_MouseDown instead).
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                try
                {
                    if ((int)m.Result == HTCLIENT && WindowState == FormWindowState.Normal)
                    {
                        int lp = m.LParam.ToInt32();
                        int mx = (short)(lp & 0xFFFF);
                        int my = (short)((lp >> 16) & 0xFFFF);
                        Point p = PointToClient(new Point(mx, my));
                        int ht = HitTestBorder(p);
                        if (ht != 0) m.Result = (IntPtr)ht;
                        else if (p.Y < 56) m.Result = (IntPtr)HTCAPTION;
                    }
                }
                catch { }
                return;
            }
            base.WndProc(ref m);
        }

        // Which resize edge (if any) is the point on? 0 = not an edge.
        private int HitTestBorder(Point p)
        {
            if (p.Y <= Grip)
            {
                if (p.X <= Grip) return HTTOPLEFT;
                if (p.X >= Width - Grip) return HTTOPRIGHT;
                return HTTOP;
            }
            if (p.Y >= Height - Grip)
            {
                if (p.X <= Grip) return HTBOTTOMLEFT;
                if (p.X >= Width - Grip) return HTBOTTOMRIGHT;
                return HTBOTTOM;
            }
            if (p.X <= Grip) return HTLEFT;
            if (p.X >= Width - Grip) return HTRIGHT;
            return 0;
        }

        // Drag / resize from any empty surface of the window.
        // Double-click on the header toggles maximise. Dragging the
        // header of a maximised window restores it under the cursor
        // first, like a normal Windows title bar.
        private void Surface_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left) return;
                Point p = PointToClient(Cursor.Position);
                if (e.Clicks >= 2 && p.Y < 56) { ToggleMaximize(); return; }
                if (WindowState == FormWindowState.Maximized)
                {
                    if (p.Y >= 56) return;
                    RestoreAndDrag();
                    return;
                }
                int ht = HitTestBorder(p);
                if (ht != 0)
                {
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, ht, 0);
                    return;
                }
                if (p.Y < 56)
                {
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
                }
            }
            catch { }
        }

        // v1.5.1: click-vs-drag for the green R logo. A plain
        // click opens About RamBai; a press that moves more than
        // a few pixels drags the window instead, like the rest
        // of the header. The logo's own MouseDown starts the
        // tracking (not Surface_MouseDown, which would start the
        // OS drag loop and swallow the click).
        private void Logo_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left) return;
                logoDownPos = Cursor.Position;
                logoDragging = false;
            }
            catch { }
        }

        private void Logo_MouseMove(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left || logoDragging) return;
                if (Math.Abs(Cursor.Position.X - logoDownPos.X) > 4 ||
                    Math.Abs(Cursor.Position.Y - logoDownPos.Y) > 4)
                {
                    logoDragging = true;
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
                }
            }
            catch { }
        }

        private void Logo_MouseUp(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left) return;
                if (!logoDragging) ShowAbout();
                logoDragging = false;
            }
            catch { }
        }

        private void RestoreAndDrag()
        {
            try
            {
                Rectangle rb = RestoreBounds;
                double fx = (Width > 0) ? (double)Cursor.Position.X / Width : 0.5;
                int newW = rb.Width;
                int newH = rb.Height;
                int newX = Cursor.Position.X - (int)(fx * newW);
                Screen scr = Screen.FromPoint(Cursor.Position);
                Rectangle wa = scr.WorkingArea;
                if (newX < wa.Left) newX = wa.Left;
                if (newX + newW > wa.Right) newX = wa.Right - newW;
                int newY = Math.Max(wa.Top, Cursor.Position.Y - 20);
                WindowState = FormWindowState.Normal;
                Location = new Point(newX, newY);
                Size = new Size(newW, newH);
                UpdateTitleButtons();
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            catch { }
        }

        private void ToggleMaximize()
        {
            try
            {
                if (WindowState == FormWindowState.Maximized)
                {
                    WindowState = FormWindowState.Normal;
                }
                else
                {
                    try { MaximizedBounds = Screen.FromControl(this).WorkingArea; } catch { }
                    WindowState = FormWindowState.Maximized;
                }
                UpdateTitleButtons();
            }
            catch { }
        }

        // The maximise button shows ▢ when the window is normal and
        // ❐ when it is maximised (clicking it restores).
        private void UpdateTitleButtons()
        {
            try
            {
                if (btnMax != null)
                {
                    bool maxed = (WindowState == FormWindowState.Maximized);
                    btnMax.Text = maxed ? "❐" : "▢";
                    if (tip != null) tip.SetToolTip(btnMax, maxed ? "Restore" : "Maximise");
                }
            }
            catch { }
        }

        private Button MakeTitleButton(string text, string toolTipText)
        {
            var b = new Button();
            b.Text = text;
            b.Font = new Font("Segoe UI", 11);
            b.ForeColor = Color.White;
            b.BackColor = Ui.Bg;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Ui.Border;
            b.FlatAppearance.MouseDownBackColor = Ui.Border;
            b.Size = new Size(46, 56);
            b.TextAlign = ContentAlignment.MiddleCenter;
            if (tip != null) tip.SetToolTip(b, toolTipText);
            return b;
        }

        private void BuildUI()
        {
            tip = new ToolTip();

            // ---- Header (56px, top) — this IS the title bar now ----
            header = new Panel();
            header.Height = 56;
            header.BackColor = Ui.Bg;
            Controls.Add(header);
            header.MouseDown += Surface_MouseDown;

            var logoBox = new SquarePanel();
            logoBox.BackColor = Ui.Accent;
            logoBox.Location = new Point(16, 10);
            logoBox.Size = new Size(36, 36);
            logoBox.Cursor = Cursors.Hand;
            header.Controls.Add(logoBox);
            // v1.5.1: the green R logo opens About RamBai. The
            // header is also the drag area, so the logo tracks the
            // press: move more than a few pixels and it is a drag
            // (the window moves); do not move and it is a click.
            logoBox.MouseDown += Logo_MouseDown;
            logoBox.MouseMove += Logo_MouseMove;
            logoBox.MouseUp += Logo_MouseUp;
            if (tip != null) tip.SetToolTip(logoBox, "About RamBai — click to see who made it");
            var logoLetter = new Label();
            logoLetter.Text = "R";
            logoLetter.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            logoLetter.ForeColor = Ui.AccentText;
            logoLetter.BackColor = Color.Transparent;
            logoLetter.AutoSize = false;
            logoLetter.TextAlign = ContentAlignment.MiddleCenter;
            logoLetter.Dock = DockStyle.Fill;
            logoLetter.Cursor = Cursors.Hand;
            logoBox.Controls.Add(logoLetter);
            logoLetter.MouseDown += Logo_MouseDown;
            logoLetter.MouseMove += Logo_MouseMove;
            logoLetter.MouseUp += Logo_MouseUp;
            if (tip != null) tip.SetToolTip(logoLetter, "About RamBai — click to see who made it");

            var lblTitle = new Label();
            lblTitle.Text = "RamBai";
            lblTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblTitle.ForeColor = Ui.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(62, 7);
            header.Controls.Add(lblTitle);
            lblTitle.MouseDown += Surface_MouseDown;

            var lblSub = new Label();
            lblSub.Text = "Memory Cleaner  •  WinForms";
            lblSub.Font = new Font("Segoe UI", 9);
            lblSub.ForeColor = Ui.Muted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(64, 33);
            header.Controls.Add(lblSub);
            lblSub.MouseDown += Surface_MouseDown;

            lnkWhatsNew = new LinkLabel();
            lnkWhatsNew.Text = "What's new";
            lnkWhatsNew.Font = new Font("Segoe UI", 9);
            lnkWhatsNew.LinkColor = Ui.Accent;
            lnkWhatsNew.ActiveLinkColor = Ui.AccentDark;
            lnkWhatsNew.VisitedLinkColor = Ui.Accent;
            lnkWhatsNew.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkWhatsNew.AutoSize = true;
            lnkWhatsNew.TabStop = false;
            lnkWhatsNew.Click += (s, e) => { try { ShowWhatsNewCurrent(); } catch { } };
            header.Controls.Add(lnkWhatsNew);

            lblVer = new Label();
            lblVer.Text = Program.AppVersionDisplay;
            lblVer.Font = new Font("Segoe UI", 9);
            lblVer.ForeColor = Ui.Muted;
            lblVer.AutoSize = true;
            lblVer.Cursor = Cursors.Hand;
            header.Controls.Add(lblVer);
            // v1.5.1: the version label opens About too.
            if (tip != null) tip.SetToolTip(lblVer, "About RamBai — click to see who made it");
            lblVer.Click += (s, e) => { try { ShowAbout(); } catch { } };

            // Square title buttons, far right, same dark colour.
            btnMin = MakeTitleButton("—", "Minimise");
            btnMin.Click += (s, e) => { try { WindowState = FormWindowState.Minimized; } catch { } };
            header.Controls.Add(btnMin);

            btnMax = MakeTitleButton("▢", "Maximise");
            btnMax.Click += (s, e) => { try { ToggleMaximize(); } catch { } };
            header.Controls.Add(btnMax);

            btnClose = MakeTitleButton("✕", "Close to tray — Exit from the tray menu to quit");
            btnClose.FlatAppearance.MouseOverBackColor = Ui.Red;
            btnClose.FlatAppearance.MouseDownBackColor = Ui.Red;
            btnClose.Click += (s, e) => { try { Close(); } catch { } };
            header.Controls.Add(btnClose);

            // Game Mode toggle pill in the header: when ON it is a
            // solid green "GAME MODE" pill; when OFF it is a quiet
            // dark button. Clicking it toggles Game Mode.
            btnGameMode = new Button();
            btnGameMode.Text = "🎮 Game Mode";
            btnGameMode.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnGameMode.ForeColor = Ui.Muted;
            btnGameMode.BackColor = Ui.Card2;
            btnGameMode.FlatStyle = FlatStyle.Flat;
            btnGameMode.FlatAppearance.BorderSize = 0;
            btnGameMode.Cursor = Cursors.Hand;
            if (tip != null) tip.SetToolTip(btnGameMode, "Game Mode: clean now, pause auto-clean while a game is fullscreen");
            btnGameMode.Click += (s, e) => { try { SetGameMode(!gameModeOn, true); } catch { } };
            header.Controls.Add(btnGameMode);

            // v1.5.8: a visible "Check for updates" button in
            // the main window header, next to "What's new".
            // The automatic check has never reliably reached
            // the PC, so a button was added that can be clicked
            // directly — no tray menu needed. It runs a
            // MANUAL check at once (see ManualUpdateCheck):
            // it bypasses the timer and the once-a-day prompt
            // rule, and it always shows a result — update
            // prompt when one is found, "latest version"
            // when there is none, and the real reason when
            // the check fails.
            btnCheckUpdates = new Button();
            btnCheckUpdates.Text = "Check for updates";
            btnCheckUpdates.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnCheckUpdates.ForeColor = Ui.Accent;
            btnCheckUpdates.BackColor = Ui.Card2;
            btnCheckUpdates.FlatStyle = FlatStyle.Flat;
            btnCheckUpdates.FlatAppearance.BorderSize = 1;
            btnCheckUpdates.FlatAppearance.BorderColor = Ui.Accent;
            btnCheckUpdates.Cursor = Cursors.Hand;
            if (tip != null) tip.SetToolTip(btnCheckUpdates, "Check GitHub now for a newer RamBai version");
            btnCheckUpdates.Click += (s, e) => { try { ManualUpdateCheck(); } catch { } };
            header.Controls.Add(btnCheckUpdates);

            // ---- Bottom bar (64px, bottom) ----
            bottom = new Panel();
            bottom.Height = 64;
            bottom.BackColor = Ui.Bg;
            Controls.Add(bottom);
            bottom.MouseDown += Surface_MouseDown;

            chkAutoClean = new CheckBox();
            chkAutoClean.Text = "Auto-clean";
            chkAutoClean.ForeColor = Ui.Text;
            chkAutoClean.AutoSize = true;
            chkAutoClean.CheckedChanged += (s, e) =>
            {
                try
                {
                    Settings.AutoClean = chkAutoClean.Checked;
                    autoCleanCached = chkAutoClean.Checked;
                    // The % box only makes sense while auto-clean
                    // is on — grey it out otherwise.
                    numThreshold.Enabled = chkAutoClean.Checked;
                    lblPct.ForeColor = chkAutoClean.Checked ? Ui.Muted : Color.FromArgb(0x66, 0x66, 0x66);
                    lblOver.ForeColor = chkAutoClean.Checked ? Ui.Muted : Color.FromArgb(0x66, 0x66, 0x66);
                }
                catch { }
            };
            bottom.Controls.Add(chkAutoClean);

            lblOver = new Label();
            lblOver.Text = "when over";
            lblOver.ForeColor = Ui.Muted;
            lblOver.AutoSize = true;
            bottom.Controls.Add(lblOver);

            // v1.5.13: any whole % from 50 to 95 — a numeric box
            // instead of the old 70/80/90 dropdown. The control
            // itself clamps what you type (49 becomes 50, 96
            // becomes 95, text snaps back to the last good value),
            // and Settings.Threshold clamps again on save, so a bad
            // value can never reach the auto-clean check.
            numThreshold = new NumericUpDown();
            numThreshold.Minimum = 50;
            numThreshold.Maximum = 95;
            numThreshold.Increment = 1;
            numThreshold.DecimalPlaces = 0;
            numThreshold.Value = 80;
            numThreshold.Width = 58;
            numThreshold.BackColor = Ui.Card2;
            numThreshold.ForeColor = Ui.Text;
            numThreshold.TextAlign = HorizontalAlignment.Center;
            numThreshold.ValueChanged += (s, e) =>
            {
                try
                {
                    int t = (int)numThreshold.Value;
                    Settings.Threshold = t;
                    thresholdCached = t;
                    if (tip != null) tip.SetToolTip(numThreshold,
                        "Auto-clean at " + t + "% — cleans when RAM is over this, or free RAM is below 2 GB");
                }
                catch { }
            };
            if (tip != null) tip.SetToolTip(numThreshold,
                "Auto-clean at 80% — cleans when RAM is over this, or free RAM is below 2 GB");
            bottom.Controls.Add(numThreshold);

            lblPct = new Label();
            lblPct.Text = "%";
            lblPct.ForeColor = Ui.Muted;
            lblPct.AutoSize = true;
            bottom.Controls.Add(lblPct);

            chkTray = new CheckBox();
            chkTray.Text = "Minimize to tray";
            chkTray.ForeColor = Ui.Text;
            chkTray.AutoSize = true;
            chkTray.CheckedChanged += (s, e) => { try { Settings.MinimizeToTray = chkTray.Checked; } catch { } };
            bottom.Controls.Add(chkTray);

            chkStartup = new CheckBox();
            chkStartup.Text = "Start with Windows";
            chkStartup.ForeColor = Ui.Text;
            chkStartup.AutoSize = true;
            chkStartup.CheckedChanged += (s, e) => { try { Settings.StartWithWindows = chkStartup.Checked; } catch { } };
            bottom.Controls.Add(chkStartup);

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.ForeColor = Ui.Muted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 40);
            bottom.Controls.Add(lblStatus);

            lblTotals = new Label();
            lblTotals.Text = "";
            lblTotals.Font = new Font("Segoe UI", 9);
            lblTotals.ForeColor = Ui.Muted;
            lblTotals.AutoSize = true;
            bottom.Controls.Add(lblTotals);

            // ---- Main area (explicit bounds, set in LayoutAll) ----
            main = new Panel();
            main.BackColor = Ui.Bg;
            Controls.Add(main);
            main.MouseDown += Surface_MouseDown;

            leftCard = new BorderlessPanel();
            leftCard.BackColor = Ui.Card;
            main.Controls.Add(leftCard);
            leftCard.MouseDown += Surface_MouseDown;

            rightPanel = new Panel();
            rightPanel.BackColor = Ui.Bg;
            main.Controls.Add(rightPanel);
            rightPanel.MouseDown += Surface_MouseDown;

            // Stat cards: plain square panels, explicit bounds in
            // LayoutAll. Each card is 64px tall: title Y=8, value
            // Y=24 (17pt bold) with a small "GB" unit next to it,
            // bar Y=56..61 — everything inside the 64px card.
            cardUsed = MakeStatCard("USED", out lblUsed, out unitUsed, out barUsed);
            cardFree = MakeStatCard("FREE", out lblFree, out unitFree, out barFree);
            cardStandby = MakeStatCard("STANDBY", out lblStandby, out unitStandby, out barStandby);
            cardCached = MakeStatCard("CACHED", out lblCached, out unitCached, out barCached);
            rightPanel.Controls.Add(cardUsed);
            rightPanel.Controls.Add(cardFree);
            rightPanel.Controls.Add(cardStandby);
            rightPanel.Controls.Add(cardCached);

            graphCard = new SquarePanel();
            graphCard.BackColor = Ui.Card;
            rightPanel.Controls.Add(graphCard);
            graphCard.MouseDown += Surface_MouseDown;

            lblGraph = new Label();
            lblGraph.Text = "LIVE  —  LAST 60 SEC";
            lblGraph.Font = new Font("Segoe UI", 9);
            lblGraph.ForeColor = Ui.Muted;
            lblGraph.AutoSize = true;
            lblGraph.Location = new Point(14, 10);
            graphCard.Controls.Add(lblGraph);

            lblLivePct = new Label();
            lblLivePct.Text = "—";
            lblLivePct.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblLivePct.ForeColor = Ui.Text;
            lblLivePct.AutoSize = true;
            graphCard.Controls.Add(lblLivePct);

            graph = new GraphPanel();
            graph.BackColor = Ui.Card;
            graphCard.Controls.Add(graph);
            graph.MouseDown += Surface_MouseDown;

            // Top 5 memory hogs, under the graph.
            hogsCard = new SquarePanel();
            hogsCard.BackColor = Ui.Card;
            rightPanel.Controls.Add(hogsCard);
            hogsCard.MouseDown += Surface_MouseDown;

            var lblHogs = new Label();
            lblHogs.Text = "TOP MEMORY USE";
            lblHogs.Font = new Font("Segoe UI", 9);
            lblHogs.ForeColor = Ui.Muted;
            lblHogs.AutoSize = true;
            lblHogs.Location = new Point(14, 10);
            hogsCard.Controls.Add(lblHogs);

            for (int i = 0; i < 5; i++)
            {
                var n = new Label();
                n.Text = "—";
                n.Font = new Font("Segoe UI", 9);
                n.ForeColor = Ui.Text;
                n.AutoSize = false;
                n.TextAlign = ContentAlignment.MiddleLeft;
                hogsCard.Controls.Add(n);
                hogNames[i] = n;

                var v = new Label();
                v.Text = "";
                v.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                v.ForeColor = Ui.Text;
                v.AutoSize = false;
                v.TextAlign = ContentAlignment.MiddleRight;
                hogsCard.Controls.Add(v);
                hogValues[i] = v;
            }

            // ---- Left card contents (laid out in LayoutLeft) ----
            var lblGaugeTitle = new Label();
            lblGaugeTitle.Name = "lblGaugeTitle";
            lblGaugeTitle.Text = "RAM USAGE";
            lblGaugeTitle.Font = new Font("Segoe UI", 9);
            lblGaugeTitle.ForeColor = Ui.Muted;
            lblGaugeTitle.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblGaugeTitle);

            gauge = new GaugePanel();
            gauge.BackColor = Ui.Card;
            leftCard.Controls.Add(gauge);
            gauge.MouseDown += Surface_MouseDown;

            btnClean = new Button();
            btnClean.Text = "Super Clean";
            btnClean.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            btnClean.ForeColor = Ui.AccentText;
            btnClean.BackColor = Ui.Accent;
            btnClean.FlatStyle = FlatStyle.Flat;
            btnClean.FlatAppearance.BorderSize = 0;
            btnClean.FlatAppearance.MouseOverBackColor = Ui.AccentDark;
            btnClean.Cursor = Cursors.Hand;
            btnClean.Click += (s, e) =>
            {
                // v1.5.16: warn before a MANUAL Super Clean — it
                // is aggressive and the PC can freeze or stutter
                // for a few seconds. Light / Standard never show
                // it, and auto-clean / Game Mode never show it
                // either (they call DoClean directly, below).
                // Cancel (or Esc / X) aborts: DoClean never runs,
                // so nothing is cleaned, no history is written
                // and the 60-second cool-down never starts.
                // "Don't show this again" is only saved when the
                // user clicks "Clean anyway" — cancelling changes
                // nothing. If the dialog itself fails to open,
                // fail closed: do not clean without the warning.
                if (currentProfile == MemoryCleaner.CleanProfile.Super &&
                    !Settings.SuperCleanWarningDismissed)
                {
                    bool proceed = false;
                    try
                    {
                        using (var warn = new SuperCleanWarningForm())
                        {
                            if (warn.ShowDialog(this) == DialogResult.OK)
                            {
                                proceed = true;
                                if (warn.DontShowAgain)
                                {
                                    try { Settings.SuperCleanWarningDismissed = true; } catch { }
                                }
                            }
                        }
                    }
                    catch { proceed = false; }
                    if (!proceed) return;
                }
                DoClean(false);
            };
            leftCard.Controls.Add(btnClean);

            // ---- Clean Profiles (v1.4.0): Light / Standard / Super ----
            // Three square toggle buttons under the gauge. The
            // profile decides what a clean does (see ApplyProfile
            // and MemoryCleaner.Clean) — Super is the full clean
            // from v1.0-v1.3 and stays the default.
            string[] profileNames = new string[] { "Light", "Standard", "Super" };
            for (int i = 0; i < profileNames.Length; i++)
            {
                string pn = profileNames[i];
                var pb = new Button();
                pb.Text = pn;
                pb.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                pb.ForeColor = Ui.Text;
                pb.BackColor = Ui.Card2;
                pb.FlatStyle = FlatStyle.Flat;
                pb.FlatAppearance.BorderSize = 0;
                pb.Cursor = Cursors.Hand;
                pb.Tag = pn;
                if (tip != null) tip.SetToolTip(pb, pn + " clean — " + (pn == "Light" ? "working sets only, fast" : pn == "Standard" ? "working sets + file cache + modified list" : "everything, two passes"));
                pb.Click += (s, e) => { try { ApplyProfile((string)((Button)s).Tag); } catch { } };
                leftCard.Controls.Add(pb);
                profileButtons[i] = pb;
            }

            lblFreed = new Label();
            lblFreed.Name = "lblFreed";
            lblFreed.Text = "Freed —";
            lblFreed.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            lblFreed.ForeColor = Ui.Accent;
            lblFreed.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblFreed);

            lblLastCleaned = new Label();
            lblLastCleaned.Name = "lblLastCleaned";
            lblLastCleaned.Text = "Not cleaned yet";
            lblLastCleaned.Font = new Font("Segoe UI", 9);
            lblLastCleaned.ForeColor = Ui.Muted;
            lblLastCleaned.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblLastCleaned);

            lblAdmin = new Label();
            lblAdmin.Name = "lblAdmin";
            lblAdmin.Font = new Font("Segoe UI", 9);
            lblAdmin.ForeColor = Ui.Orange;
            lblAdmin.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblAdmin);

            btnAdmin = new Button();
            btnAdmin.Text = "Restart as administrator";
            btnAdmin.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnAdmin.ForeColor = Ui.Accent;
            btnAdmin.BackColor = Ui.Card2;
            btnAdmin.FlatStyle = FlatStyle.Flat;
            btnAdmin.FlatAppearance.BorderSize = 1;
            btnAdmin.FlatAppearance.BorderColor = Ui.Accent;
            btnAdmin.Cursor = Cursors.Hand;
            btnAdmin.Click += (s, e) =>
            {
                try
                {
                    if (MemoryCleaner.RestartAsAdmin())
                    {
                        // Real exit: the new admin copy needs this
                        // process gone. (Plain Close() would now
                        // just hide to the tray.)
                        realExit = true;
                        try { Close(); } catch { }
                    }
                    else
                    {
                        MessageBox.Show(this, "Could not restart as administrator. Right-click RamBai.exe and choose \"Run as administrator\".",
                            "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch { }
            };
            leftCard.Controls.Add(btnAdmin);

            optionsCard = new SquarePanel();
            optionsCard.BackColor = Ui.Card2;
            leftCard.Controls.Add(optionsCard);
            optionsCard.MouseDown += Surface_MouseDown;

            lblOpt = new Label();
            lblOpt.Text = "CLEAN INCLUDES:";
            lblOpt.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            lblOpt.ForeColor = Ui.Text;
            lblOpt.AutoSize = true;
            lblOpt.Location = new Point(12, 8);
            optionsCard.Controls.Add(lblOpt);

            chkWs = MakeOptionCheck(optionsCard, "Working sets", 12, 30);
            chkWs.CheckedChanged += (s, e) => { if (applyingProfile) return; try { Settings.CleanWorkingSets = chkWs.Checked; } catch { } };
            chkStandby = MakeOptionCheck(optionsCard, "Standby list", 150, 30);
            chkStandby.CheckedChanged += (s, e) => { if (applyingProfile) return; try { Settings.CleanStandby = chkStandby.Checked; } catch { } };
            chkModified = MakeOptionCheck(optionsCard, "Modified list", 12, 54);
            chkModified.CheckedChanged += (s, e) => { if (applyingProfile) return; try { Settings.CleanModified = chkModified.Checked; } catch { } };
            chkCache = MakeOptionCheck(optionsCard, "File cache", 150, 54);
            chkCache.CheckedChanged += (s, e) => { if (applyingProfile) return; try { Settings.CleanFileCache = chkCache.Checked; } catch { } };

            BuildTray();
            LayoutAll();
        }

        private CheckBox MakeOptionCheck(Control parent, string text, int x, int y)
        {
            var c = new CheckBox();
            c.Text = text;
            c.ForeColor = Ui.Text;
            c.BackColor = Color.Transparent;
            c.AutoSize = true;
            c.Location = new Point(x, y);
            parent.Controls.Add(c);
            return c;
        }

        // One stat card: a square panel with a small title (top-left)
        // and a big value below it on the same X, plus a thin bar.
        // The value is a big bold number with a small "GB" unit next
        // to it (the unit is repositioned after every update, since
        // the number gets wider and narrower). Bounds are set in
        // LayoutAll — the card is 64px tall and title/value/bar all
        // fit inside it.
        private SquarePanel MakeStatCard(string title, out Label valueLabel, out Label unitLabel, out Panel barPanel)
        {
            var card = new SquarePanel();
            card.BackColor = Ui.Card;
            card.MouseDown += Surface_MouseDown;

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9);
            lblTitle.ForeColor = Ui.Muted;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(12, 8);
            card.Controls.Add(lblTitle);

            valueLabel = new Label();
            valueLabel.Text = "—";
            valueLabel.Font = new Font("Segoe UI", 17, FontStyle.Bold);
            valueLabel.ForeColor = Ui.Text;
            valueLabel.AutoSize = true;
            valueLabel.Location = new Point(12, 24);
            card.Controls.Add(valueLabel);

            unitLabel = new Label();
            unitLabel.Text = "GB";
            unitLabel.Font = new Font("Segoe UI", 10);
            unitLabel.ForeColor = Ui.Muted;
            unitLabel.AutoSize = true;
            unitLabel.Location = new Point(40, 33);
            card.Controls.Add(unitLabel);

            var bar = new Panel();
            bar.Name = "bar";
            bar.BackColor = Ui.Border;
            bar.Location = new Point(12, 56);
            bar.Size = new Size(80, 5);
            card.Controls.Add(bar);
            barPanel = bar;
            return card;
        }

        // ---- Layout: every bound computed from ClientSize ----
        //
        // Default form 800x600 (borderless, so ClientSize == Size):
        //   header 0..56, bottom 536..600, main 56..536 (480 high)
        //   leftCard  (12,12,300,456)   rightPanel (324,12,464,456)
        //   stat cards 64 high, two rows at Y=0 and Y=72 (136 total)
        //   graphCard Y=148..298 (150 high, taller on tall
        //   windows), hogsCard takes the rest (146 high at 600).
        //   left column: gauge 28..176, profile row 184..210,
        //   button 218..262, freed 266, last-cleaned 300, admin
        //   note 318..352, admin button 352..382, options card
        //   bottom-anchored at Height-94. MinimumSize (780,580)
        //   keeps the stack from ever overlapping: the gauge
        //   shrinks (down to ~100px) before anything can clash.
        private void LayoutAll()
        {
            if (header == null || main == null) return;
            int cw = ClientSize.Width;
            int ch = ClientSize.Height;
            if (cw < 100 || ch < 100) return;

            header.Bounds = new Rectangle(0, 0, cw, 56);
            bottom.Bounds = new Rectangle(0, ch - 64, cw, 64);
            main.Bounds = new Rectangle(0, 56, cw, ch - 120);

            // Header right cluster (268px): Game Mode pill 118px
            // + minimise / maximise / close, 46px each.
            // At the 780px minimum width the version + "What's new"
            // link still have ~300px clear of the title/subtitle.
            btnClose.Bounds = new Rectangle(cw - 46, 0, 46, 56);
            btnMax.Bounds = new Rectangle(cw - 92, 0, 46, 56);
            btnMin.Bounds = new Rectangle(cw - 138, 0, 46, 56);
            btnGameMode.Bounds = new Rectangle(cw - 268, 13, 118, 30);
            // v1.5.8: "Check for updates" button, 140px wide,
            // just left of the Game Mode pill. The version +
            // "What's new" link shift left by the same amount.
            if (btnCheckUpdates != null) btnCheckUpdates.Bounds = new Rectangle(cw - 268 - 12 - 140, 13, 140, 30);
            // Version label + "What's new" link, right-aligned just
            // left of the Check-for-updates button, on the same baseline.
            int linkW = lnkWhatsNew.PreferredWidth;
            lnkWhatsNew.Location = new Point(cw - 268 - 12 - 140 - 12 - linkW, 18);
            int verW = lblVer.PreferredWidth;
            lblVer.Location = new Point(cw - 268 - 12 - 140 - 12 - linkW - 10 - verW, 18);

            leftCard.Bounds = new Rectangle(12, 12, 300, main.Height - 24);
            rightPanel.Bounds = new Rectangle(324, 12, cw - 336, main.Height - 24);

            int rw = rightPanel.Width;
            int half = (rw - 12) / 2;
            cardUsed.Bounds = new Rectangle(0, 0, half, 64);
            cardFree.Bounds = new Rectangle(half + 12, 0, half, 64);
            cardStandby.Bounds = new Rectangle(0, 72, half, 64);
            cardCached.Bounds = new Rectangle(half + 12, 72, half, 64);

            // Graph is 150px tall; the hogs card takes the rest.
            // On a tall window the hogs card stays at 186px and
            // the extra room goes to the graph (as in v1.3) — so
            // the right column always fills its panel.
            // On short windows the hogs list shows fewer rows
            // instead of overflowing (LayoutHogs).
            int graphH = 150;
            int hogsH = rightPanel.Height - 148 - 12 - graphH;
            if (hogsH > 186) { graphH += hogsH - 186; hogsH = 186; }
            if (hogsH < 100) { hogsH = 100; graphH = rightPanel.Height - 148 - 12 - hogsH; }
            graphCard.Bounds = new Rectangle(0, 148, rw, graphH);
            hogsCard.Bounds = new Rectangle(0, 148 + graphH + 12, rw, hogsH);
            // Live % top-right of the graph card, same baseline as
            // the "LIVE — LAST 60 SEC" title (both at Y=9..10).
            int liveW = lblLivePct.PreferredWidth;
            lblLivePct.Location = new Point(graphCard.Width - 14 - liveW, 9);
            graph.Bounds = new Rectangle(12, 36, graphCard.Width - 24, graphCard.Height - 52);

            LayoutHogs();
            LayoutLeft();
            LayoutBottom();
        }

        // Hogs rows: title at Y=10, rows start at Y=36, 24px each.
        // On a short window fewer rows fit, so hide the extra ones
        // instead of letting them run past the card's bottom edge.
        private void LayoutHogs()
        {
            if (hogsCard == null) return;
            int rows = 0;
            if (hogsCard.Height >= 44) rows = Math.Min(5, (hogsCard.Height - 44) / 24);
            for (int i = 0; i < 5; i++)
            {
                bool show = i < rows;
                if (hogNames[i] != null) hogNames[i].Visible = show;
                if (hogValues[i] != null) hogValues[i].Visible = show;
                if (show)
                {
                    int y = 36 + i * 24;
                    hogNames[i].Location = new Point(14, y);
                    hogNames[i].Size = new Size(hogsCard.Width - 90, 18);
                    hogValues[i].Location = new Point(hogsCard.Width - 76, y);
                    hogValues[i].Size = new Size(62, 18);
                }
            }
        }

        private void LayoutLeft()
        {
            if (leftCard == null || gauge == null) return;
            int w = leftCard.Width;
            int h = leftCard.Height;
            int cx = w / 2;
            // The left column stack, laid out top-down from Y=10:
            // title, gauge, profile row (26px), Clean button
            // (44px), "Freed" line, "Not cleaned yet", admin note,
            // admin button, then the options card anchored to the
            // bottom (top = Height - 94). The gauge shrinks as the
            // window gets shorter (170px at full size), and if the
            // stack would still run into the options card, the
            // gauge shrinks a little more (down to 100px) — so
            // nothing can ever overlap at the small 800x600
            // default size or the 780x580 minimum.
            int shrink = 0;
            if (h < 478) shrink = Math.Min(60, 478 - h);
            int gaugeSize = 170 - shrink;
            int gaugeTop = 28;
            int profileTop, btnTop, freedTop, lastTop, adminTop, adminBtnTop;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                profileTop = gaugeTop + gaugeSize + 8;
                btnTop = profileTop + 26 + 8;
                freedTop = btnTop + 44 + 4;
                lastTop = freedTop + 34;
                adminTop = lastTop + 18;
                adminBtnTop = adminTop + 34;
                if (adminBtnTop + 30 <= h - 94 - 6) break;
                int over = (adminBtnTop + 30) - (h - 94 - 6);
                if (gaugeSize <= 100) break;
                gaugeSize = Math.Max(100, gaugeSize - over);
            }
            profileTop = gaugeTop + gaugeSize + 8;
            btnTop = profileTop + 26 + 8;
            freedTop = btnTop + 44 + 4;
            lastTop = freedTop + 34;
            adminTop = lastTop + 18;
            adminBtnTop = adminTop + 34;
            foreach (Control c in leftCard.Controls)
            {
                if (c.Name == "lblGaugeTitle") { c.Location = new Point(0, 10); c.Size = new Size(w, 16); }
                else if (c.Name == "lblFreed") { c.Location = new Point(0, freedTop); c.Size = new Size(w, 34); }
                else if (c.Name == "lblLastCleaned") { c.Location = new Point(0, lastTop); c.Size = new Size(w, 16); }
                else if (c.Name == "lblAdmin") { c.Location = new Point(16, adminTop); c.Size = new Size(w - 32, 34); }
            }
            gauge.Location = new Point(cx - gaugeSize / 2, gaugeTop);
            gauge.Size = new Size(gaugeSize, gaugeSize);
            // Profile row: three square toggle buttons.
            if (profileButtons != null)
            {
                int avail = w - 40;
                int each = (avail - 12) / 3;
                for (int i = 0; i < profileButtons.Length; i++)
                {
                    if (profileButtons[i] == null) continue;
                    profileButtons[i].Location = new Point(20 + i * (each + 6), profileTop);
                    profileButtons[i].Size = new Size(each, 26);
                }
            }
            btnClean.Location = new Point(20, btnTop);
            btnClean.Size = new Size(w - 40, 44);
            btnAdmin.Location = new Point(20, adminBtnTop);
            btnAdmin.Size = new Size(w - 40, 30);
            optionsCard.Location = new Point(12, h - 94);
            optionsCard.Size = new Size(w - 24, 82);
        }

        // Bottom bar: all controls share one vertical centre (Y=21
        // in the 64px bar), so Auto-clean / "when over" / % box /
        // Minimize to tray / Start with Windows sit on one line.
        // (v1.5.0: the colour themes were removed, so the bottom
        // row ends after Start with Windows.) "Ready" status is
        // on its own line below, left-aligned; the totals line is
        // on the same line, right-aligned.
        private void LayoutBottom()
        {
            if (bottom == null) return;
            const int cy = 21;
            int x = 16;
            chkAutoClean.Location = new Point(x, cy - chkAutoClean.Height / 2);
            x += chkAutoClean.Width + 8;
            lblOver.Location = new Point(x, cy - lblOver.Height / 2);
            x += lblOver.Width + 8;
            numThreshold.Location = new Point(x, cy - numThreshold.Height / 2);
            x += numThreshold.Width + 4;
            lblPct.Location = new Point(x, cy - lblPct.Height / 2);
            x += lblPct.Width + 16;
            chkTray.Location = new Point(x, cy - chkTray.Height / 2);
            x += chkTray.Width + 16;
            chkStartup.Location = new Point(x, cy - chkStartup.Height / 2);
            x += chkStartup.Width + 16;
            lblStatus.Location = new Point(16, 40);
            if (lblTotals != null)
                lblTotals.Location = new Point(bottom.Width - 16 - lblTotals.PreferredWidth, 40);
            // v1.5.2: the status line shares Y=40 with the
            // right-aligned totals, and a long status ("Super
            // Clean done — freed 0.98 GB. Standby purge did not
            // run; try Run as administrator.") ran UNDER the
            // totals at 780px wide. Cap the status width so it
            // ellipsises instead of overlapping.
            CapStatusWidth();
        }

        // v1.5.2: keep the status text left of the totals line.
        private void CapStatusWidth()
        {
            try
            {
                if (lblStatus == null || bottom == null) return;
                lblStatus.AutoEllipsis = true;
                int totalsW = (lblTotals != null) ? lblTotals.PreferredWidth : 0;
                int maxW = Math.Max(80, bottom.Width - 32 - totalsW - 8);
                lblStatus.MaximumSize = new Size(maxW, 0);
            }
            catch { }
        }

        // ---- Clean Profiles (v1.4.0) ----
        //
        // The profile decides what a clean does. The button, the
        // tray "Clean Now" item and auto-clean all follow it.
        // Light = working sets only, Standard = + file cache and
        // modified list, Super = everything (the full clean from
        // v1.0-v1.3, and the only one with the checkboxes active).
        // Steps a profile does not do are unchecked AND disabled
        // in the "includes" box, so the boxes can never
        // contradict the profile. applyingProfile stops the
        // checkbox handlers from saving those forced values over
        // the user's Super choices in the Registry.
        private void ApplyProfile(string name)
        {
            try
            {
                MemoryCleaner.CleanProfile p = MemoryCleaner.ParseProfile(name);
                currentProfile = p;
                Settings.CleanProfile = MemoryCleaner.ProfileDisplayName(p);
                applyingProfile = true;
                try
                {
                    if (profileButtons != null)
                    {
                        for (int i = 0; i < profileButtons.Length; i++)
                        {
                            if (profileButtons[i] == null) continue;
                            bool sel = string.Equals((string)profileButtons[i].Tag, MemoryCleaner.ProfileDisplayName(p), StringComparison.OrdinalIgnoreCase);
                            profileButtons[i].BackColor = sel ? Ui.Accent : Ui.Card2;
                            profileButtons[i].ForeColor = sel ? Ui.AccentText : Ui.Text;
                        }
                    }
                    if (btnClean != null) btnClean.Text = MemoryCleaner.ProfileButtonText(p);
                    if (p == MemoryCleaner.CleanProfile.Light)
                    {
                        if (chkWs != null) { chkWs.Checked = true; chkWs.Enabled = false; }
                        if (chkStandby != null) { chkStandby.Checked = false; chkStandby.Enabled = false; }
                        if (chkModified != null) { chkModified.Checked = false; chkModified.Enabled = false; }
                        if (chkCache != null) { chkCache.Checked = false; chkCache.Enabled = false; }
                    }
                    else if (p == MemoryCleaner.CleanProfile.Standard)
                    {
                        if (chkWs != null) { chkWs.Checked = true; chkWs.Enabled = false; }
                        if (chkStandby != null) { chkStandby.Checked = false; chkStandby.Enabled = false; }
                        if (chkModified != null) { chkModified.Checked = true; chkModified.Enabled = false; }
                        if (chkCache != null) { chkCache.Checked = true; chkCache.Enabled = false; }
                    }
                    else
                    {
                        if (chkWs != null) { chkWs.Enabled = true; chkWs.Checked = Settings.CleanWorkingSets; }
                        if (chkStandby != null) { chkStandby.Enabled = true; chkStandby.Checked = Settings.CleanStandby; }
                        if (chkModified != null) { chkModified.Enabled = true; chkModified.Checked = Settings.CleanModified; }
                        if (chkCache != null) { chkCache.Enabled = true; chkCache.Checked = Settings.CleanFileCache; }
                    }
                }
                finally { applyingProfile = false; }
                if (lblOpt != null) lblOpt.Text = MemoryCleaner.ProfileDisplayName(p).ToUpper() + " CLEAN INCLUDES:";
            }
            catch { applyingProfile = false; }
        }

        // Tray icon colour (v1.4.0): the tray icon changes with
        // RAM usage — green <75%, orange 75-85%, red >85%, the
        // same thresholds as the gauge. Only replaced when the
        // status band changes, so the tray never flickers, and
        // the old icon is disposed first so no icon handles
        // leak. The window/taskbar icon stays the green R.
        private void UpdateTrayIcon(double pct)
        {
            try
            {
                if (trayIcon == null) return;
                int band = pct > 85 ? 2 : pct > 75 ? 1 : 0;
                if (band == lastTrayStatus) return;
                lastTrayStatus = band;
                Icon old = trayStatusIcon;
                trayStatusIcon = TrayIconFactory.Create(Ui.ForPercent(pct));
                if (trayStatusIcon != null) trayIcon.Icon = trayStatusIcon;
                try { if (old != null) old.Dispose(); } catch { }
            }
            catch { }
        }

        // ---- Game Mode (v1.3.0) ----
        //
        // Turning it ON runs Super Clean once and shows a green
        // GAME MODE pill in the header. While it is ON, auto-clean
        // pauses whenever a fullscreen app (a game) is in the
        // foreground — checked every 2 seconds. Manual Super Clean
        // always works, in or out of Game Mode.

        public void SetGameMode(bool on, bool runClean)
        {
            try
            {
                gameModeOn = on;
                Settings.GameMode = on;
                UpdateGameModeUI();
                // v1.5.2: the fullscreen timer only runs while
                // Game Mode is ON (see UpdateTimerModes).
                try { UpdateTimerModes(); } catch { }
                if (on)
                {
                    if (runClean)
                    {
                        try { lblStatus.Text = "🎮 Game Mode ON — cleaning RAM, ready to play…"; } catch { }
                        DoClean(false);
                    }
                    else
                    {
                        try { lblStatus.Text = "🎮 Game Mode ON — auto-clean pauses while a game is fullscreen."; } catch { }
                    }
                }
                else
                {
                    try { lblStatus.Text = "Ready"; } catch { }
                }
            }
            catch { }
        }

        private void UpdateGameModeUI()
        {
            try
            {
                if (btnGameMode != null)
                {
                    if (gameModeOn)
                    {
                        btnGameMode.Text = "🎮 GAME MODE";
                        btnGameMode.BackColor = Ui.Green;
                        btnGameMode.ForeColor = Color.White;
                    }
                    else
                    {
                        btnGameMode.Text = "🎮 Game Mode";
                        btnGameMode.BackColor = Ui.Card2;
                        btnGameMode.ForeColor = Ui.Muted;
                    }
                }
                if (gameModeMenuItem != null) gameModeMenuItem.Checked = gameModeOn;
            }
            catch { }
        }

        // Fullscreen check, every 2 seconds while Game Mode is
        // ON (UpdateTimerModes stops this timer when Game Mode is
        // off — polling the foreground window for a feature that
        // is off was pure waste). Only the status line changes
        // when the state flips — the auto-clean gate itself lives
        // in RefreshTimer_Tick.
        private void FullscreenTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (!gameModeOn) return;
                bool fs = IsFullscreenForeground();
                if (fs == fullscreenNow) return;
                fullscreenNow = fs;
                if (gameModeOn && !cleaning)
                {
                    try
                    {
                        lblStatus.Text = fs
                            ? "🎮 Game Mode — auto-clean paused while the game is fullscreen."
                            : "🎮 Game Mode ON — RAM cleaned, ready to play.";
                    }
                    catch { }
                }
            }
            catch { }
        }

        // True when the foreground window fills the whole screen
        // (a fullscreen game). Read-only: no hooking, no killing.
        // Fails safe — any error means "not fullscreen", so
        // auto-clean keeps working exactly as before.
        // v1.5.2: the Windows desktop itself fills the screen, so
        // its window (Progman / WorkerW) used to count as a
        // fullscreen game — with Game Mode ON, auto-clean paused
        // forever while the user just sat on the desktop. The
        // desktop and the taskbar are excluded by class name.
        private bool IsFullscreenForeground()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return false;
                if (h == Handle) return false;
                try
                {
                    StringBuilder cls = new StringBuilder(256);
                    if (GetClassName(h, cls, cls.Capacity) > 0)
                    {
                        string c = cls.ToString();
                        if (string.Equals(c, "Progman", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(c, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(c, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase))
                            return false;
                    }
                }
                catch { }
                RECT r;
                if (!GetWindowRect(h, out r)) return false;
                if (r.Right - r.Left <= 0 || r.Bottom - r.Top <= 0) return false;
                Rectangle screen;
                try { screen = Screen.FromHandle(h).Bounds; }
                catch { screen = Screen.PrimaryScreen.Bounds; }
                const int tol = 4;
                return r.Left <= screen.Left + tol && r.Top <= screen.Top + tol &&
                       r.Right >= screen.Right - tol && r.Bottom >= screen.Bottom - tol;
            }
            catch { return false; }
        }

        private void UpdateTotalsLabel()
        {
            try
            {
                if (lblTotals == null) return;
                long today = Settings.TotalFreedToday();
                lblTotals.Text = "Today: " + MemoryCleaner.FormatFreedGB(today) +
                    "  •  Session: " + MemoryCleaner.FormatFreedGB(sessionFreedBytes);
                if (bottom != null)
                    lblTotals.Location = new Point(bottom.Width - 16 - lblTotals.PreferredWidth, 40);
                // The totals just got wider/narrower — re-cap the
                // status line so it still cannot run under them.
                try { CapStatusWidth(); } catch { }
            }
            catch { }
        }

        private void LoadSettingsToUI()
        {
            // v1.5.0: no colour switching any more — there is only green.
            // Restore Game Mode quietly (no clean on startup — the
            // clean runs only when the user turns it on).
            try { SetGameMode(Settings.GameMode, false); } catch { }
            try { chkAutoClean.Checked = Settings.AutoClean; } catch { }
            try { autoCleanCached = Settings.AutoClean; thresholdCached = Settings.Threshold; } catch { }
            // v1.5.13: the number box takes any whole % 50-95, so
            // the saved value goes straight in — no mapping from a
            // fixed list any more. Settings.Threshold already
            // clamps to 50-95, so this assignment can never throw.
            try
            {
                numThreshold.Value = Settings.Threshold;
                if (tip != null) tip.SetToolTip(numThreshold,
                    "Auto-clean at " + Settings.Threshold + "% — cleans when RAM is over this, or free RAM is below 2 GB");
            }
            catch { }
            try
            {
                numThreshold.Enabled = chkAutoClean.Checked;
                lblPct.ForeColor = chkAutoClean.Checked ? Ui.Muted : Color.FromArgb(0x66, 0x66, 0x66);
                lblOver.ForeColor = chkAutoClean.Checked ? Ui.Muted : Color.FromArgb(0x66, 0x66, 0x66);
            }
            catch { }
            try { chkTray.Checked = Settings.MinimizeToTray; } catch { }
            try { chkStartup.Checked = Settings.StartWithWindows; } catch { }
            try { chkWs.Checked = Settings.CleanWorkingSets; } catch { }
            try { chkStandby.Checked = Settings.CleanStandby; } catch { }
            try { chkModified.Checked = Settings.CleanModified; } catch { }
            try { chkCache.Checked = Settings.CleanFileCache; } catch { }
            try { ApplyProfile(Settings.CleanProfile); } catch { }
            try
            {
                if (!string.IsNullOrEmpty(Settings.LastCleaned))
                    lblLastCleaned.Text = Settings.LastCleaned;
                if (!string.IsNullOrEmpty(Settings.LastFreed))
                {
                    SetFreedLabel("Freed " + Settings.LastFreed);
                    lastFreedText = Settings.LastFreed;
                }
            }
            catch { }
            try { UpdateTotalsLabel(); } catch { }
        }

        private void ApplyAdminState()
        {
            try
            {
                if (MemoryCleaner.IsAdmin)
                {
                    lblAdmin.ForeColor = Ui.Accent;
                    lblAdmin.Text = "Running as administrator — full Super Clean ready.";
                    btnAdmin.Visible = false;
                }
                else
                {
                    lblAdmin.ForeColor = Ui.Orange;
                    lblAdmin.Text = "Run as administrator for Super Clean — standby needs admin to free ~1 GB.";
                    btnAdmin.Visible = true;
                }
            }
            catch { }
        }

        // ---- Timers, stats, Super Clean, tray ----

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            try { RefreshStats(); } catch { }
            try
            {
                tickCount++;
                if (tickCount % 3 == 0) RefreshHogs();
            }
            catch { }
            try
            {
                // Game Mode: never auto-clean while a fullscreen
                // game is in the foreground (no stutter mid-game).
                if (!cleaning && autoCleanCached && latestStats != null && !(gameModeOn && fullscreenNow))
                {
                    string reason = null;
                    if (latestStats.UsedPercent >= thresholdCached)
                        reason = "RAM over " + thresholdCached + "%";
                    else if (latestStats.AvailableBytes < 2L * 1024 * 1024 * 1024)
                        reason = "free RAM below 2 GB";
                    if (reason != null && (DateTime.Now - lastAutoClean).TotalSeconds > 60)
                    {
                        lastAutoClean = DateTime.Now;
                        autoCleanReason = reason;
                        DoClean(true);
                    }
                }
            }
            catch { }
        }

        // v1.5.2: timer speeds follow visibility. When the window
        // is hidden in the tray (or minimised), the user cannot
        // see the gauge, graph or hogs — so stats run every 5
        // seconds instead of 1 (tray icon, tooltip and the
        // auto-clean gate only), the gauge animation stops, and
        // the fullscreen check stops too unless Game Mode is ON
        // (it is the only thing that needs it). Showing the
        // window restores full speed at once, with one immediate
        // full refresh. Auto-clean still works in the tray — it
        // is checked on every (5-second) tick from latestStats.
        private void UpdateTimerModes()
        {
            try
            {
                bool vis = Visible && WindowState != FormWindowState.Minimized;
                if (refreshTimer != null) refreshTimer.Interval = vis ? 1000 : 5000;
                if (animTimer != null)
                {
                    if (!vis) animTimer.Stop();
                    else if (Math.Abs(targetPct - displayedPct) > 0.1) animTimer.Start();
                }
                if (fullscreenTimer != null)
                {
                    if (gameModeOn) fullscreenTimer.Start();
                    else fullscreenTimer.Stop();
                }
            }
            catch { }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                double diff = targetPct - displayedPct;
                if (Math.Abs(diff) > 0.05)
                {
                    displayedPct += diff * 0.2;
                    if (Math.Abs(targetPct - displayedPct) < 0.1) displayedPct = targetPct;
                    gauge.Percent = displayedPct;
                    gauge.Invalidate();
                }
                else
                {
                    // v1.5.2: settled — stop the timer instead of
                    // waking up 20 times a second to do nothing.
                    // RefreshStats restarts it when the target
                    // moves again.
                    try { animTimer.Stop(); } catch { }
                }
            }
            catch { }
        }

        private void RefreshStats(bool forceFull = false)
        {
            MemoryCleaner.MemoryStats stats = MemoryCleaner.GetStats();
            latestStats = stats;
            targetPct = stats.UsedPercent;

            int pctInt = (int)Math.Round(stats.UsedPercent);

            // Tray tooltip: current % + last freed amount. Only
            // update it when the rounded % changes, so it does not
            // flicker while the user hovers the tray icon. Needed
            // even when hidden — the tooltip IS the visible part
            // in the tray.
            // v1.5.5: while an update waits, the tooltip says so
            // (set by RefreshUpdateTooltip) — do not let
            // the % text overwrite it here.
            if (pctInt != lastTooltipPct && pendingUpdateRel == null)
            {
                lastTooltipPct = pctInt;
                try
                {
                    if (trayIcon != null)
                    {
                        string tipText = "RamBai — " + pctInt + "% used";
                        if (!string.IsNullOrEmpty(lastFreedText)) tipText += "  •  Freed " + lastFreedText;
                        if (tipText.Length > 63) tipText = tipText.Substring(0, 63);
                        trayIcon.Text = tipText;
                    }
                }
                catch { }
            }
            // Tray icon colour follows the same % (green / orange
            // / red) — updated here, once a second at most.
            try { UpdateTrayIcon(stats.UsedPercent); } catch { }

            // v1.5.2 LIGHT MODE: while the window is hidden in
            // the tray (or minimised), the graph, gauge, stat
            // cards and bars are invisible — skip all of that
            // work. The numbers above (tray icon + tooltip) and
            // latestStats (for the auto-clean gate in the timer
            // tick) are all the hidden mode needs.
            if (!forceFull && (!Visible || WindowState == FormWindowState.Minimized)) return;

            SetStatValue(lblUsed, unitUsed, stats.UsedBytes);
            SetStatValue(lblFree, unitFree, stats.AvailableBytes);
            SetStatValue(lblStandby, unitStandby, stats.StandbyBytes);
            SetStatValue(lblCached, unitCached, stats.CachedBytes);
            // v1.5.0: only touch the label (and measure its width)
            // when the rounded % actually changed — it was measured
            // and re-laid-out on every 1-second tick before.
            if (pctInt != lastLivePctInt)
            {
                lastLivePctInt = pctInt;
                lblLivePct.Text = pctInt.ToString() + "%";
                // Live % width can change (e.g. 9% -> 21% -> 100%),
                // so re-right-align it after an update.
                try
                {
                    int liveW = lblLivePct.PreferredWidth;
                    lblLivePct.Location = new Point(graphCard.Width - 14 - liveW, 9);
                }
                catch { }
            }

            gauge.GbText = MemoryCleaner.FormatGB(stats.UsedBytes) + " / " + MemoryCleaner.FormatGB(stats.TotalBytes);
            if (Math.Abs(displayedPct - targetPct) < 0.1)
            {
                displayedPct = targetPct;
                gauge.Percent = displayedPct;
                gauge.Invalidate();
            }
            // v1.5.2: restart the gauge animation when the target
            // moved — the timer stops itself once settled (see
            // AnimTimer_Tick), so it only runs while animating.
            if (Math.Abs(displayedPct - targetPct) >= 0.1)
            {
                try { if (animTimer != null && !animTimer.Enabled) animTimer.Start(); } catch { }
            }

            SetBar(barUsed, stats.UsedPercent / 100.0, Ui.ForPercent(stats.UsedPercent));
            SetBar(barFree, stats.TotalBytes > 0 ? (double)stats.AvailableBytes / stats.TotalBytes : 0, Ui.Blue);
            SetBar(barStandby, stats.StandbyBytes.HasValue && stats.TotalBytes > 0 ? (double)stats.StandbyBytes.Value / stats.TotalBytes : 0, Ui.Green);
            SetBar(barCached, stats.TotalBytes > 0 ? (double)stats.CachedBytes / stats.TotalBytes : 0, Ui.Muted);

            history.Add(stats.UsedPercent);
            while (history.Count > 60) history.RemoveAt(0);
            graph.History = history;
            graph.Invalidate();
        }

        private void SetStatValue(Label valueLabel, Label unitLabel, long bytes)
        {
            try
            {
                // v1.5.0: only set the text (and measure its width)
                // when it changed — the old code rewrote all four
                // values and measured them on every 1-second tick.
                string text = MemoryCleaner.FormatGBValue(bytes);
                if (valueLabel.Text == text && unitLabel.Visible) return;
                valueLabel.Text = text;
                unitLabel.Visible = true;
                unitLabel.Location = new Point(12 + valueLabel.PreferredWidth + 4, 33);
            }
            catch { }
        }

        private void SetStatValue(Label valueLabel, Label unitLabel, long? bytes)
        {
            try
            {
                if (bytes.HasValue)
                {
                    string text = MemoryCleaner.FormatGBValue(bytes.Value);
                    if (valueLabel.Text != text || !unitLabel.Visible)
                    {
                        valueLabel.Text = text;
                        unitLabel.Visible = true;
                        unitLabel.Location = new Point(12 + valueLabel.PreferredWidth + 4, 33);
                    }
                }
                else
                {
                    valueLabel.Text = "—";
                    unitLabel.Visible = false;
                }
            }
            catch { }
        }

        // Top 5 processes by working set, read-only (no kill button).
        // Runs every 3 seconds. A process that refuses to be read is
        // skipped, never crashes the list.
        private void RefreshHogs()
        {
            try
            {
                // v1.5.0: skip while the window is hidden in the
                // tray (nobody can see the list) and until the
                // window has painted once — enumerating every
                // process and reading WorkingSet64 every 3 seconds
                // for an invisible list was pure waste.
                if (!hogsEnabled || !Visible) return;
                Process[] procs;
                try { procs = Process.GetProcesses(); } catch { return; }
                string[] names = new string[5];
                long[] ws = new long[5];
                foreach (Process p in procs)
                {
                    long w = 0;
                    string name = "";
                    try { w = p.WorkingSet64; name = p.ProcessName; } catch { }
                    finally { try { p.Dispose(); } catch { } }
                    if (w <= 0 || string.IsNullOrEmpty(name)) continue;
                    for (int i = 0; i < 5; i++)
                    {
                        if (w > ws[i])
                        {
                            for (int j = 4; j > i; j--) { ws[j] = ws[j - 1]; names[j] = names[j - 1]; }
                            ws[i] = w;
                            names[i] = name;
                            break;
                        }
                    }
                }
                for (int i = 0; i < 5; i++)
                {
                    if (hogNames[i] == null) continue;
                    // v1.5.0: only rewrite a row that changed.
                    if (string.IsNullOrEmpty(names[i]))
                    {
                        if (hogNames[i].Text != "—") hogNames[i].Text = "—";
                        if (hogValues[i].Text != "") hogValues[i].Text = "";
                    }
                    else
                    {
                        string n = names[i].Length > 24 ? names[i].Substring(0, 24) + "…" : names[i];
                        string nt = n + ".exe";
                        string vt = MemoryCleaner.FormatGB(ws[i]);
                        if (hogNames[i].Text != nt) hogNames[i].Text = nt;
                        if (hogValues[i].Text != vt) hogValues[i].Text = vt;
                    }
                }
            }
            catch { }
        }

        // v1.5.0: takes the cached bar panel instead of
        // scanning the card's Controls for it on every tick, and
        // skips the bar entirely when its width and colour did
        // not change (RAM usually moves slowly, so most ticks
        // change nothing on the bars).
        private void SetBar(Panel bar, double frac, Color color)
        {
            try
            {
                if (bar == null || bar.Parent == null) return;
                if (frac < 0) frac = 0;
                if (frac > 1) frac = 1;
                int full = bar.Parent.Width - 24;
                if (full < 10) full = 10;
                int w = Math.Max(4, (int)(full * frac));
                string key = w + "|" + color.ToArgb();
                if (string.Equals(bar.Tag as string, key, StringComparison.Ordinal)) return;
                bar.Tag = key;
                bar.Width = w;
                bar.BackColor = color;
            }
            catch { }
        }

        // Runs Super Clean on a background thread so the window never
        // freezes. The button shows "Cleaning…" while it runs, the
        // status line shows the pass and step, then the freed amount
        // is shown BIG — in the status line, in the big "Freed
        // X.XX GB" label, and in a tray balloon.
        //
        // v1.5.15: the big "Freed" label now also shows how long
        // the clean took ("Freed 1.77 GB in 2.3s"), and that text
        // is longer than the old "Freed 1.77 GB" — at 20pt bold it
        // can be wider than the 300px left card, so shrink the
        // font (20 → 18 → 16 → 14 → 12) until it fits instead of
        // letting it clip. The font is reset to 20pt first every
        // time, so a shorter text after a long one goes back to
        // full size. Used both after a clean and when restoring
        // the last clean from settings on startup.
        private void SetFreedLabel(string text)
        {
            try
            {
                if (lblFreed == null) return;
                lblFreed.Font = new Font("Segoe UI", 20, FontStyle.Bold);
                lblFreed.Text = text;
                for (int size = 18; size >= 12; size -= 2)
                {
                    int w = 0;
                    try { w = TextRenderer.MeasureText(text, lblFreed.Font).Width; } catch { break; }
                    if (w <= lblFreed.Width - 4) break;
                    lblFreed.Font = new Font("Segoe UI", size, FontStyle.Bold);
                }
            }
            catch { }
        }

        // AUDIT FIX (v1.2): v1.1 set cleaning=false and re-enabled
        // the button BEFORE the post-clean UI work, so a timer tick
        // in that gap could start a second clean while the first one
        // was still finishing. Now the flag stays on until the very
        // end (try/finally), so the button can never be stuck off
        // and two cleans can never overlap.
        private async void DoClean(bool fromAuto)
        {
            if (cleaning) return;
            cleaning = true;
            MemoryCleaner.CleanProfile prof = currentProfile;
            try { btnClean.Enabled = false; } catch { }
            // v1.5.0: the profile buttons and the Game Mode toggle
            // stay clickable during a clean in v1.4.0, so switching
            // profile mid-clean changed the checkboxes while the
            // clean was already running with the old snapshot —
            // the UI and the clean disagreed. Disable them here.
            try { if (profileButtons != null) foreach (Button pb in profileButtons) { if (pb != null) pb.Enabled = false; } } catch { }
            try { if (btnGameMode != null) btnGameMode.Enabled = false; } catch { }
            try { if (gameModeMenuItem != null) gameModeMenuItem.Enabled = false; } catch { }
            try { btnClean.Text = "Cleaning…"; } catch { }
            try { lblStatus.Text = MemoryCleaner.ProfileDisplayName(prof) + " Clean running…"; } catch { }

            var opts = new MemoryCleaner.CleanOptions();
            try
            {
                opts.WorkingSets = chkWs.Checked;
                opts.Standby = chkStandby.Checked;
                opts.Modified = chkModified.Checked;
                opts.FileCache = chkCache.Checked;
            }
            catch { }

            MemoryCleaner.CleanResult result = null;
            try
            {
                result = await Task.Run(() => MemoryCleaner.Clean(opts, prof, (pass, total, step) =>
                {
                    try
                    {
                        // v1.5.2: no progress UI while hidden in
                        // the tray — nobody can see the status
                        // line, and the final refresh after the
                        // clean covers it. (The BeginInvoke itself
                        // was cheap, but it woke the UI thread on
                        // every step for nothing.)
                        if (IsDisposed || !IsHandleCreated || !Visible) return;
                        BeginInvoke((Action)(() =>
                        {
                            try { if (cleaning) lblStatus.Text = "Cleaning…  " + MemoryCleaner.ProfileDisplayName(prof) + " — Pass " + pass + "/" + total + " — " + step + "…"; } catch { }
                        }));
                    }
                    catch { }
                }));
            }
            catch (Exception ex)
            {
                Program.LogStartup("DoClean failed: " + ex.ToString());
                result = new MemoryCleaner.CleanResult();
            }

            try
            {
                try { RefreshStats(); } catch { }

                // v1.5.15: the freed amount now carries how long
                // the clean took ("1.77 GB in 2.3s") — the big
                // label, the "Last cleaned" line, the tray tip and
                // the saved LastFreed all show it, so the speed is
                // visible instead of guessed. The balloon keeps
                // just the GB (freedGB), so it still reads
                // "Freed 1.77 GB of memory." instead of the
                // awkward "Freed 1.77 GB in 2.3s of memory."
                string freedGB = MemoryCleaner.FormatFreedGB(result.FreedBytes);
                string freed = freedGB + " in " + result.Duration.TotalSeconds.ToString("0.0") + "s";
                lastFreedText = freed;
                try { sessionFreedBytes += result.FreedBytes; } catch { }
                try
                {
                    SetFreedLabel("Freed " + freed);
                    lblFreed.ForeColor = Ui.Accent;
                }
                catch { }
                try
                {
                    string line = "Last cleaned: " + DateTime.Now.ToString("HH:mm") + "  •  Freed " + freed;
                    lblLastCleaned.Text = line;
                    Settings.LastCleaned = line;
                    Settings.LastFreed = freed;
                    Settings.AddCleanHistory(result.FreedBytes);
                }
                catch { }
                try { UpdateTotalsLabel(); } catch { }
                try
                {
                    if (!string.IsNullOrEmpty(result.Note))
                    {
                        lblStatus.Text = result.Note;
                    }
                    else if (result.StandbyAttempted && !result.StandbyPurged && opts.Standby)
                    {
                        lblStatus.Text = MemoryCleaner.ProfileDisplayName(prof) + " Clean done — freed " + freed + ". Standby purge did not run; try Run as administrator.";
                    }
                    else
                    {
                        lblStatus.Text = MemoryCleaner.ProfileDisplayName(prof) + " Clean done — freed " + freed + ".";
                    }
                    // Game Mode: after a clean, say the PC is ready
                    // to play (unless the standby warning above is
                    // showing — that warning stays).
                    if (gameModeOn && string.IsNullOrEmpty(result.Note) &&
                        !(result.StandbyAttempted && !result.StandbyPurged && opts.Standby))
                        lblStatus.Text = "🎮 Game Mode ON — RAM cleaned, ready to play.";
                }
                catch { }
                try
                {
                    if (trayIcon != null)
                    {
                        string tipText = "RamBai — " + lblLivePct.Text + " used  •  Freed " + freed;
                        if (tipText.Length > 63) tipText = tipText.Substring(0, 63);
                        trayIcon.Text = tipText;
                    }
                }
                catch { }

                // Cool-down after ANY clean (manual or auto), so
                // auto-clean cannot fire again one second after a
                // manual clean while RAM is still over the limit.
                lastAutoClean = DateTime.Now;
                if (fromAuto)
                {
                    string reason = string.IsNullOrEmpty(autoCleanReason) ? "Auto-clean" : "Auto-clean: " + autoCleanReason;
                    autoCleanReason = "";
                    ShowBalloon("RamBai — " + reason + " (" + MemoryCleaner.ProfileDisplayName(prof) + ")", "Freed " + freedGB + " of memory.");
                }
                else
                {
                    ShowBalloon("RamBai — " + MemoryCleaner.ProfileDisplayName(prof) + " Clean", "Freed " + freedGB + " of memory.");
                }
            }
            finally
            {
                cleaning = false;
                try { btnClean.Enabled = true; } catch { }
                try { btnClean.Text = MemoryCleaner.ProfileButtonText(prof); } catch { }
                try { if (profileButtons != null) foreach (Button pb in profileButtons) { if (pb != null) pb.Enabled = true; } } catch { }
                try { if (btnGameMode != null) btnGameMode.Enabled = true; } catch { }
                try { if (gameModeMenuItem != null) gameModeMenuItem.Enabled = true; } catch { }
                // An update the user accepted while a clean was
                // running was stashed — offer it now the clean
                // is done instead of dropping it silently.
                try
                {
                    if (pendingUpdateRel != null)
                    {
                        UpdateChecker.ReleaseInfo rel = pendingUpdateRel;
                        pendingUpdateRel = null;
                        UpdateCheckDone(rel, false);
                    }
                }
                catch { }
            }
        }

        // ---- Updates + What's New ----

        // ---- Automatic update check (v1.5.0 fix) ----
        //
        // ROOT CAUSE of the v1.4.0 bug (the app never checked by
        // itself): the old MaybeAutoUpdateCheck
        //  (1) only ran from MainForm_Load when the window opened
        //      VISIBLY — Start with Windows launches RamBai with
        //      --tray, so on a normal login it never ran at all;
        //  (2) stamped LastUpdateCheck = today BEFORE the network
        //      call, so one failed check (no network yet at
        //      startup, GitHub busy) used up the whole day and it
        //      never retried; (3) there was no re-check at all
        //      while the app sat in the tray for days; (4) the
        //      update prompt used ShowDialog(this) even when the
        //      window was hidden in the tray, so it could never
        //      be seen. Manual "Check for updates" worked — that
        //      is why the bug looked like "automatic check only".
        // FIX: a timer started in the constructor fires 5 seconds
        // after startup (v1.5.12: was 20 seconds) and every 30
        // minutes after that (v1.5.12: was 1 hour, before that 6
        // hours), whether the window is visible or in the tray. A
        // failed check does NOT count as checked, so it retries
        // on the next tick. A successful check stamps the day.
        // The prompt shows at most once per day per version.
        // Every attempt and result is logged to
        // %LocalAppData%\\RamBai\\startup.log.
        // v1.5.5: the CHECK and the PROMPT are now decoupled.
        // Before, a successful morning check stamped the day, so
        // a release published that afternoon was never seen until
        // tomorrow — and a FAILED check at login (network not up
        // yet) waited a full 6 hours before retrying. That is why
        // the auto-update "did not find new updates": the check
        // ran once, at the worst moment, then went quiet.
        // Now the CHECK runs every 30 minutes no matter what
        // (v1.5.12: was 1 hour — a new version should be seen
        // sooner, and 30 minutes is still far inside GitHub's
        // 60-requests-per-hour limit for the update API), a
        // failed check retries in 15 minutes, and the once-a-day
        // rule applies ONLY to the prompt (see UpdateCheckDone).
        // A stashed update is offered again here, but the balloon
        // for one version goes out at most once an hour.
        // v1.5.5 ROOT CAUSE (the 15-minute retry never worked):
        // the timer interval was FIXED at 6 hours, so the tick
        // that could retry a failed check only arrived 6 hours
        // later — the "retry in 15 minutes" branch could never
        // fire in 15 minutes. The interval is now SET by the
        // check result (see SetUpdateTimerInterval): 15 minutes
        // after a failure, 30 minutes after a success, 30 minutes
        // while an update waits. The spacing guards below only make
        // sense because the interval now matches them.
        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (updateTimer != null && updateTimer.Interval < 100000)
                    SetUpdateTimerInterval(false);
                if (pendingUpdateRel != null && !whatsNewOpen && !cleaning)
                {
                    // An update is waiting and the user has not
                    // taken it yet — re-offer it every hour, not
                    // once a day. A 3-second balloon once a day
                    // is why the user never saw v1.5.4 at all.
                    if ((DateTime.UtcNow - lastUpdateBalloonUtc).TotalHours >= 1)
                    {
                        UpdateChecker.ReleaseInfo rel = pendingUpdateRel;
                        pendingUpdateRel = null;
                        UpdateCheckDone(rel, false);
                    }
                    try { RefreshUpdateTooltip(); } catch { }
                    return;
                }
                if (!Settings.AutoUpdateCheck) return;
                if (lastUpdateCheckFailed)
                {
                    // Failed last time (often: no network yet at
                    // login) — retry in 15 minutes, not 6 hours.
                    // The timer interval is 15 minutes after a
                    // failure (see SetUpdateTimerInterval), so
                    // this tick really is 15 minutes later.
                    if ((DateTime.UtcNow - lastUpdateCheckUtc).TotalMinutes < 15) return;
                }
                else if (lastUpdateCheckUtc != DateTime.MinValue &&
                         (DateTime.UtcNow - lastUpdateCheckUtc).TotalMinutes < 30) return;
                RunAutoUpdateCheck();
            }
            catch { }
        }

        // v1.5.5: the timer interval follows the last result —
        // this is what makes the retry / re-offer timing real
        // instead of a comment. 5s first tick is set in the
        // constructor; after that, 30 minutes normally (v1.5.12:
        // was 1 hour), 15 minutes after a failed check.
        private void SetUpdateTimerInterval(bool failed)
        {
            try
            {
                if (updateTimer == null) return;
                updateTimer.Interval = failed ? 15 * 60 * 1000 : 30 * 60 * 1000;
                Program.LogStartup("Update check: next check in " + (failed ? "15 minutes (last check failed)" : "30 minutes"));
            }
            catch { }
        }

        private void RunAutoUpdateCheck()
        {
            try
            {
                if (updateCheckInFlight) return;
                lastUpdateCheckUtc = DateTime.UtcNow;
                Program.LogStartup("Update check: auto check started");
                CheckForUpdates(false);
            }
            catch { }
        }

        // v1.5.8: the header "Check for updates" button.
        // Runs a MANUAL check at once: it bypasses the
        // timer, the once-a-day prompt rule and
        // LastUpdateCheck, and UpdateCheckDone always
        // shows a result (update prompt / "latest version"
        // / failure reason). The button is disabled and
        // shows "Checking…" while the check runs, and is
        // restored in UpdateCheckDone — the single exit
        // point of every check, manual or automatic.
        private void ManualUpdateCheck()
        {
            try
            {
                if (updateCheckInFlight) return;
                if (btnCheckUpdates != null)
                {
                    btnCheckUpdates.Enabled = false;
                    btnCheckUpdates.Text = "Checking…";
                }
                Program.LogStartup("Update check: manual check started (header button)");
                CheckForUpdates(true);
            }
            catch
            {
                try { if (btnCheckUpdates != null) { btnCheckUpdates.Enabled = true; btnCheckUpdates.Text = "Check for updates"; } } catch { }
            }
        }

        private void CheckForUpdates(bool manual)
        {
            try
            {
                // v1.5.0: in-flight guard — spamming the tray's
                // "Check for updates" used to launch parallel
                // checks and could show the prompt twice.
                if (updateCheckInFlight) return;
                updateCheckInFlight = true;
                if (manual) Program.LogStartup("Update check: manual check started");
                lastUpdateCheckUtc = DateTime.UtcNow;
                Task.Run(() =>
                {
                    UpdateChecker.ReleaseInfo rel = null;
                    try { rel = UpdateChecker.GetLatestRelease(); }
                    catch (Exception ex)
                    {
                        // v1.5.3: keep the REAL reason — before,
                        // every failure collapsed to "no release
                        // info" with no reason, so nobody could
                        // tell a TLS failure from no internet.
                        lastUpdateCheckError = ex.Message;
                        rel = null;
                    }
                    if (IsDisposed) { updateCheckInFlight = false; return; }
                    try
                    {
                        BeginInvoke((Action)(() => { UpdateCheckDone(rel, manual); }));
                    }
                    catch { updateCheckInFlight = false; }
                });
            }
            catch { updateCheckInFlight = false; }
        }

        private void UpdateCheckDone(UpdateChecker.ReleaseInfo rel, bool manual)
        {
            updateCheckInFlight = false;
            // v1.5.8: restore the header button, whatever the
            // result was — this is the single exit point.
            try { if (btnCheckUpdates != null) { btnCheckUpdates.Enabled = true; btnCheckUpdates.Text = "Check for updates"; } } catch { }
            try
            {
                if (rel == null)
                {
                    // v1.5.3: a FAILED check does not count as
                    // checked, and it retries in 15 minutes (see
                    // UpdateTimer_Tick) — not tomorrow, not in
                    // 6 hours. The reason is logged and shown in
                    // the tray menu, so the check is provable.
                    // v1.5.5: the reason is the REAL one now
                    // (UpdateChecker.LastError), not a guess —
                    // GetLatestRelease used to swallow it to a
                    // bare null. And the timer really is set to
                    // 15 minutes (see SetUpdateTimerInterval) —
                    // before, the 6-hour interval made the
                    // "15-minute retry" dead code.
                    lastUpdateCheckFailed = true;
                    if (!string.IsNullOrEmpty(UpdateChecker.LastError)) lastUpdateCheckError = UpdateChecker.LastError;
                    else if (string.IsNullOrEmpty(lastUpdateCheckError)) lastUpdateCheckError = "no release info";
                    Program.LogStartup("Update check: failed (" + lastUpdateCheckError + ") — will retry in 15 min");
                    try { SetUpdateTimerInterval(true); } catch { }
                    try { RefreshUpdateTooltip(); } catch { }
                    if (manual)
                        MessageBox.Show(this, "Could not check for updates (" + lastUpdateCheckError + "). Check your internet and try again.", "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                // A successful check stamps the day and clears
                // the failure flag — even when there is no newer
                // version. The 1-hour spacing is kept in
                // UpdateTimer_Tick from lastUpdateCheckUtc.
                lastUpdateCheckFailed = false;
                lastUpdateCheckError = "";
                lastUpdateCheckUtc = DateTime.UtcNow;
                try { SetUpdateTimerInterval(false); } catch { }
                try { Settings.LastUpdateCheck = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); } catch { }
                try { RefreshUpdateTooltip(); } catch { }
                if (!UpdateChecker.IsNewer(Program.AppVersion, rel.Tag))
                {
                    Program.LogStartup("Update check: no update (latest " + rel.Tag + ")");
                    if (manual)
                        MessageBox.Show(this, "You are on the latest version (" + Program.AppVersionDisplay + ").", "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Program.LogStartup("Update check: found " + rel.Tag);
                string ver = rel.Tag.StartsWith("v") ? rel.Tag : "v" + rel.Tag;
                string body = string.IsNullOrEmpty(rel.Body) ? Program.CurrentChangelog : rel.Body;
                if (!manual)
                {
                    // At most one prompt per day per version.
                    // v1.5.2: InvariantCulture — "yyyy-MM-dd" uses
                    // the current culture's date separator, so a
                    // locale change could make the stored date and
                    // today's date disagree (same class of bug as
                    // the v1.5.0 clean-history locale fix).
                    string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    if (string.Equals(Settings.LastUpdatePromptedTag, rel.Tag, StringComparison.OrdinalIgnoreCase) &&
                        Settings.LastUpdatePromptedDate == today)
                    {
                        Program.LogStartup("Update check: already offered " + rel.Tag + " today — not nagging again");
                        return;
                    }
                }
                // If another What's New dialog is open, stash the
                // update and offer it again on the next timer tick
                // instead of stacking two modal dialogs.
                if (whatsNewOpen)
                {
                    // v1.5.11 BUG FIX: a MANUAL check that found
                    // an update while a What's New dialog was
                    // open used to stash the release and return
                    // with NO feedback at all — the user clicked
                    // "Check for updates", an update was found,
                    // and nothing visible happened (the stash was
                    // only re-offered up to an hour later). Now a
                    // manual check also shows the balloon (once
                    // an hour per version, so clicking it cannot
                    // loop), so the user sees the update is there.
                    pendingUpdateRel = rel;
                    Program.LogStartup("Update check: dialog already open — update stashed for later");
                    if (manual &&
                        ((DateTime.UtcNow - lastUpdateBalloonUtc).TotalHours >= 1 ||
                         !string.Equals(lastUpdateBalloonTag, rel.Tag, StringComparison.OrdinalIgnoreCase)))
                    {
                        lastUpdateBalloonTag = rel.Tag;
                        lastUpdateBalloonUtc = DateTime.UtcNow;
                        try { RefreshUpdateTooltip(); } catch { }
                        ShowBalloon("RamBai " + ver + " is available", "Click here to see what's new and update.", "update");
                    }
                    return;
                }
                // v1.5.2: NEVER yank the window out of the tray
                // for an AUTOMATIC check. v1.5.0 brought the window
                // forward unconditionally here, so the window popped
                // out of the tray ~20s after startup whenever an
                // update was found — exactly when the app had just
                // been closed to the tray, so from the user's side
                // it looked like right-clicking the tray icon did
                // it. Now an automatic check found while the window
                // is hidden shows a balloon instead; only the user's
                // click on that balloon brings the window forward
                // and shows the prompt. A MANUAL check (the user
                // asked from the tray menu) still brings the window
                // forward, because the user asked for it.
                if (!Visible)
                {
                    if (manual)
                    {
                        try { BringWindowForward(); } catch { }
                    }
                    else
                    {
                        // v1.5.5 ROOT CAUSE of "cannot auto
                        // detect": before, an update found while
                        // hidden was delivered ONLY as one
                        // 3-second balloon, at most once a DAY —
                        // and the release was then stashed
                        // silently until tomorrow. A user who
                        // lives in the tray misses a 3-second
                        // balloon almost every time, so the
                        // update was found by the code and never
                        // seen by the user. the screenshot
                        // proves it: its track was #3A3A3A, the
                        // pre-1.5.4 colour — v1.5.4 was released
                        // and never reached him. Now the update
                        // is VISIBLE and stays visible: the tray
                        // tooltip says "update available" (see
                        // RefreshUpdateTooltip), the balloon is
                        // re-shown every HOUR while the update
                        // waits (not once a day), and opening the
                        // window offers the update at once. The
                        // once-a-day rule still applies only to
                        // the DIALOG prompt below — the tooltip
                        // and the balloon are not the prompt, they
                        // are how the user finds it. (v1.5.11:
                        // the bold tray-menu item is gone — the
                        // user asked for it out of the menu.)
                        pendingUpdateRel = rel;
                        try { RefreshUpdateTooltip(); } catch { }
                        if ((DateTime.UtcNow - lastUpdateBalloonUtc).TotalHours < 1 &&
                            string.Equals(lastUpdateBalloonTag, rel.Tag, StringComparison.OrdinalIgnoreCase))
                        {
                            Program.LogStartup("Update check: found " + rel.Tag + " — already ballooned this hour, tooltip shows it");
                            return;
                        }
                        lastUpdateBalloonTag = rel.Tag;
                        lastUpdateBalloonUtc = DateTime.UtcNow;
                        Program.LogStartup("Update check: found " + rel.Tag + " — window hidden, showing balloon + tray tooltip instead of popping up");
                        ShowBalloon("RamBai " + ver + " is available", "Click here to see what's new and update.", "update");
                        return;
                    }
                }
                DialogResult r = ShowWhatsNewDialog("RamBai " + ver + " is available", body, true);
                if (r != DialogResult.OK)
                {
                    // "Later" — do not nag about this version again today.
                    try { Settings.LastUpdatePromptedTag = rel.Tag; Settings.LastUpdatePromptedDate = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); } catch { }
                    return;
                }
                if (cleaning)
                {
                    MessageBox.Show(this, "Please wait for the clean to finish, then update.", "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    pendingUpdateRel = rel;
                    return;
                }
                StartUpdate(rel);
            }
            catch { }
        }

        private DialogResult ShowWhatsNewDialog(string title, string text, bool updateMode)
        {
            whatsNewOpen = true;
            try
            {
                using (WhatsNewForm f = new WhatsNewForm(title, text, updateMode))
                {
                    return f.ShowDialog(this);
                }
            }
            catch { return DialogResult.Cancel; }
            finally { whatsNewOpen = false; }
        }

        private void ShowWhatsNewCurrent()
        {
            try { ShowWhatsNewDialog("What's New in " + Program.AppVersionDisplay, Program.CurrentChangelog, false); } catch { }
        }

        // v1.5.1: About RamBai — opened by clicking the green R
        // logo, the version label, or "About RamBai" in the tray
        // menu. Shows who made the app (leebayouk & STVET) and
        // how it was made. Modal, so it never fights the main
        // window's timers; closing it returns cleanly.
        private void ShowAbout()
        {
            try
            {
                using (AboutForm f = new AboutForm())
                {
                    f.ShowDialog(this);
                }
            }
            catch { }
        }

        // Shows What's New once per version: after an update (the
        // old version saved the new release notes first), or on the
        // first start of a version. Remembered in the Registry, so
        // it never pops up on every startup.
        private void ShowWhatsNewOnce()
        {
            try
            {
                string pending = Settings.PendingWhatsNew;
                string body = Settings.PendingWhatsNewBody;
                if (!string.IsNullOrEmpty(pending))
                {
                    Settings.PendingWhatsNew = "";
                    Settings.PendingWhatsNewBody = "";
                    Settings.LastWhatsNewShown = Program.AppVersion;
                    string text = string.IsNullOrEmpty(body) ? Program.CurrentChangelog : body;
                    string title = "What's New in " + (pending.StartsWith("v") ? pending : "v" + pending);
                    ShowWhatsNewDialog(title, text, false);
                    return;
                }
                if (Settings.LastWhatsNewShown != Program.AppVersion)
                {
                    Settings.LastWhatsNewShown = Program.AppVersion;
                    ShowWhatsNewDialog("What's New in " + Program.AppVersionDisplay, Program.CurrentChangelog, false);
                }
            }
            catch { }
        }

        private async void StartUpdate(UpdateChecker.ReleaseInfo rel)
        {
            try { lblStatus.Text = "Downloading update…"; } catch { }
            string path = null;
            try { path = await Task.Run(() => UpdateChecker.DownloadUpdate(rel)); } catch { path = null; }
            if (string.IsNullOrEmpty(path))
            {
                try { lblStatus.Text = "Update download failed — still on " + Program.AppVersionDisplay + "."; } catch { }
                MessageBox.Show(this, "Could not download the update. Please try again later.", "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // v1.5.11 BUG FIX: the old code set PendingWhatsNew
            // and ShowAfterUpdate BEFORE StartUpdater() ran — so
            // when the updater could not start, the flags stayed
            // set and the NEXT launch popped the window up and
            // showed "What's New in vX.Y" for an update that was
            // never installed. The flags are set only now, after
            // the updater really started, and cleared if it did not.
            bool updaterStarted = false;
            try { updaterStarted = UpdateChecker.StartUpdater(path); } catch { updaterStarted = false; }
            if (updaterStarted)
            {
                try
                {
                    // Remember the new version's notes, so the new app
                    // can show What's New once when it first starts.
                    Settings.PendingWhatsNew = rel.Tag;
                    Settings.PendingWhatsNewBody = rel.Body ?? "";
                    // v1.5.3: remember that the next start follows
                    // an update — the new version must pop its window
                    // up (see MainForm_Shown). A Registry flag, so it
                    // survives a reboot between update and restart.
                    Settings.ShowAfterUpdate = true;
                }
                catch { }
                // Real exit: update.bat waits for RamBai.exe
                // to exit before swapping the exe in — hiding
                // to the tray here would stall the update
                // forever.
                realExit = true;
                try { Close(); } catch { }
            }
            else
            {
                try { Settings.PendingWhatsNew = ""; Settings.PendingWhatsNewBody = ""; Settings.ShowAfterUpdate = false; } catch { }
                MessageBox.Show(this, "Could not start the updater. The new version was downloaded to your temp folder.", "RamBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---- Tray ----

        private void BuildTray()
        {
            try
            {
                trayMenu = new ContextMenuStrip();
                // v1.5.9: dark, compact tray menu — the default
                // white Windows menu is gone. DarkTrayRenderer
                // (Controls.cs) paints the menu #252525 with
                // light text, green checks and a dark hover.
                // Smaller font + tight outer padding make the
                // whole menu shorter and narrower.
                trayMenu.Renderer = new DarkTrayRenderer();
                // v1.5.10: smaller text (8pt, was 8.5pt) and
                // tighter outer padding (1px, was 2px) — the
                // whole menu is shorter and narrower.
                trayMenu.Font = new Font("Segoe UI", 8f);
                trayMenu.BackColor = Ui.Card;
                trayMenu.ForeColor = Ui.Text;
                trayMenu.Padding = new Padding(1, 1, 1, 1);
                trayMenu.ImageScalingSize = new Size(16, 16);
                var showItem = new ToolStripMenuItem("Show RamBai");
                showItem.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
                showItem.Click += (s, e) => { try { ShowFromTray(); } catch { } };
                trayMenu.Items.Add(showItem);

                gameModeMenuItem = new ToolStripMenuItem("🎮 Game Mode");
                gameModeMenuItem.CheckOnClick = true;
                try { gameModeMenuItem.Checked = Settings.GameMode; } catch { }
                gameModeMenuItem.Click += (s, e) => { try { SetGameMode(gameModeMenuItem.Checked, true); } catch { } };
                trayMenu.Items.Add(gameModeMenuItem);

                var aboutItem = new ToolStripMenuItem("About RamBai");
                aboutItem.Click += (s, e) => { try { ShowFromTray(false); ShowAbout(); } catch { } };
                trayMenu.Items.Add(aboutItem);

                updateAutoItem = new ToolStripMenuItem("Check for updates automatically");
                updateAutoItem.CheckOnClick = true;
                try { updateAutoItem.Checked = Settings.AutoUpdateCheck; } catch { }
                updateAutoItem.Click += (s, e) => { try { Settings.AutoUpdateCheck = updateAutoItem.Checked; } catch { } };
                trayMenu.Items.Add(updateAutoItem);

                trayMenu.Items.Add(new ToolStripSeparator());

                var exitItem = new ToolStripMenuItem("Exit");
                exitItem.Click += (s, e) => { try { realExit = true; Close(); } catch { } };
                trayMenu.Items.Add(exitItem);

                // v1.5.11: the tray menu is short now — Show RamBai,
                // Game Mode, About RamBai, Check for updates
                // automatically, Exit. The five removed items live
                // on in the main window instead: Clean Now is the
                // Super Clean button, What's New is the "What's new"
                // link in the header, Check for updates is the
                // button in the header, and the last-check info is
                // in the startup log. Every item gets the light
                // dashboard text.
                foreach (ToolStripItem it in trayMenu.Items)
                {
                    try { it.ForeColor = it.Enabled ? Ui.Text : Ui.Muted; } catch { }
                }

                trayIcon = new NotifyIcon();
                try { trayIcon.Icon = this.Icon; } catch { }
                if (trayIcon.Icon == null)
                {
                    try { trayIcon.Icon = System.Drawing.SystemIcons.Application; } catch { }
                }
                trayIcon.Text = "RamBai — click to open";
                trayIcon.ContextMenuStrip = trayMenu;
                trayIcon.Visible = true;
                // v1.5.2 TRAY CLICKS — hardened. The old code only
                // had a MouseClick handler with a left-button
                // guard. That guard was correct, but it had three
                // holes: (1) a left click only ever SHOWED the
                // window (it never toggled it back to the tray);
                // (2) a double-click fired ShowFromTray twice;
                // (3) nothing stopped a click that arrived while
                // the tray menu was opening from acting on the
                // window. Now: a left click is debounced (220ms
                // one-shot) — a double-click cancels the pending
                // single click and shows at once, a single click
                // toggles (show if hidden/minimised, hide if
                // visible). A right-click, and any click while
                // the menu is open, does nothing at all — the
                // menu is the only thing a right-click shows.
                trayClickTimer = new Timer();
                trayClickTimer.Interval = 220;
                trayClickTimer.Tick += (s, e) =>
                {
                    try
                    {
                        trayClickTimer.Stop();
                        if (!trayClickPending) return;
                        trayClickPending = false;
                        if (trayMenuOpen || trayRightDown) return;
                        ToggleTrayWindow();
                    }
                    catch { }
                };
                trayMenu.Opening += (s, e) =>
                {
                    trayMenuOpen = true;
                    menuOpenedWhileHidden = !Visible;
                    showRequestedDuringMenu = false;
                    try { if (trayClickTimer != null) trayClickTimer.Stop(); } catch { }
                    trayClickPending = false;
                    // v1.5.12: opening the tray menu also refreshes
                    // the update check when the last one is over 30
                    // minutes old — so a user who opens the tray to
                    // look for an update actually checks, instead
                    // of seeing a stale "latest" state. Same guard
                    // as ShowFromTray: the toggle must be on, no
                    // check may be running, and the check itself
                    // runs on a background thread (RunAutoUpdateCheck),
                    // so the menu still opens at once.
                    try
                    {
                        if (Settings.AutoUpdateCheck && !updateCheckInFlight &&
                            (lastUpdateCheckUtc == DateTime.MinValue ||
                             (DateTime.UtcNow - lastUpdateCheckUtc).TotalMinutes >= 30))
                        {
                            Program.LogStartup("Update check: tray menu opened — last check over 30 minutes ago, checking now");
                            RunAutoUpdateCheck();
                        }
                    }
                    catch { }
                };
                // v1.5.3: MouseDown(Right) only records WHEN the
                // right button went down — a balloon click that
                // arrives just after a right-click is the balloon
                // being dismissed by that click, not a real click
                // on the balloon (see BalloonTipClicked below).
                trayIcon.MouseDown += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        lastRightDownUtc = DateTime.UtcNow;
                        trayRightDown = true;
                        try { if (trayClickTimer != null) trayClickTimer.Stop(); } catch { }
                        trayClickPending = false;
                    }
                };
                trayIcon.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right) trayRightDown = false;
                };
                trayIcon.MouseClick += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left) return;
                    if (trayMenuOpen || trayRightDown) return;
                    try
                    {
                        if (trayClickTimer == null) return;
                        trayClickPending = true;
                        trayClickTimer.Stop();
                        trayClickTimer.Start();
                    }
                    catch { }
                };
                trayIcon.MouseDoubleClick += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left) return;
                    try
                    {
                        if (trayClickTimer != null) trayClickTimer.Stop();
                        trayClickPending = false;
                        ShowWindow("tray-double-click");
                    }
                    catch { }
                };
                // v1.5.3: menu Closed re-asserts "hidden". The
                // menu is a top-level window owned by the form's
                // handle; whatever Windows does while it is up,
                // the form must end hidden if it was hidden when
                // the menu opened and nothing during the menu
                // asked to show it.
                trayMenu.Closed += (s, e) =>
                {
                    trayMenuOpen = false;
                    try
                    {
                        if (menuOpenedWhileHidden && !showRequestedDuringMenu && !Visible)
                        {
                            Hide();
                            ShowInTaskbar = false;
                            Program.LogStartup("Tray: menu closed — window kept hidden");
                        }
                    }
                    catch { }
                };
                // v1.5.3: a balloon click only counts when it is
                // a REAL click on the balloon. Ignore it while
                // the tray menu is open, or within 1 second of a
                // right MouseDown — that is the balloon being
                // dismissed by the right-click, and it used to
                // pop the window up (the v1.5.2 bug in disguise:
                // close to tray -> "still running" balloon pops
                // -> right-click the icon -> BalloonTipClicked
                // -> ShowFromTray). The "still running" balloon
                // itself is gone in v1.5.3 (HideToTray no longer
                // shows it), so only clean-done and
                // update-available balloons remain, and both are
                // guarded here.
                trayIcon.BalloonTipClicked += (s, e) =>
                {
                    try
                    {
                        if (trayMenuOpen) return;
                        if ((DateTime.UtcNow - lastRightDownUtc).TotalMilliseconds < 1000) return;
                        if (balloonAction == "update" && pendingUpdateRel != null)
                        {
                            UpdateChecker.ReleaseInfo rel = pendingUpdateRel;
                            pendingUpdateRel = null;
                            ShowWindow("balloon-update");
                            UpdateCheckDone(rel, false);
                        }
                        else ShowFromTray();
                    }
                    catch { }
                };
                try { RefreshUpdateTooltip(); } catch { }
            }
            catch { trayIcon = null; trayMenu = null; }
        }

        // v1.5.2: left-click toggle for the tray icon — show the
        // window when it is hidden or minimised, hide it to the
        // tray when it is visible. Called only from the debounced
        // single-click timer, never directly from a click event.
        private void ToggleTrayWindow()
        {
            try
            {
                if (!Visible || WindowState == FormWindowState.Minimized) ShowFromTray();
                else HideToTray();
            }
            catch { }
        }

        // v1.5.0: showWhatsNew defaults to true (tray clicks).
        // Callers that need the window NOW — tray "Clean Now",
        // the update prompt — pass false, so the What's New
        // dialog can never pop up in front of what the user
        // actually asked for.
        // v1.5.3: the ONLY place that makes the window visible.
        // Every show path routes through here, and every call is
        // logged with its caller name — so the startup log proves
        // exactly what showed the window, instead of guessing
        // after the fact. Nothing else in this file may call
        // Show(), set ShowInTaskbar = true, or Activate() on the
        // main form.
        public void ShowWindow(string caller)
        {
            try
            {
                Program.LogStartup("ShowWindow: " + caller + " (was Visible=" + Visible + ")");
                showRequestedDuringMenu = true;
                if (!Visible) Show();
                ShowInTaskbar = true;
                // Restore the state it had before it was minimised:
                // v1.1 always restored to Normal, so a maximised
                // window came back small after a trip to the tray.
                WindowState = wasMaximizedBeforeMin ? FormWindowState.Maximized : FormWindowState.Normal;
                Activate();
                BringToFront();
                // Back to full speed at once, with one immediate
                // full refresh (the tray-light mode may have left
                // the labels up to 5 seconds stale).
                try { UpdateTimerModes(); } catch { }
                try { RefreshStats(); } catch { }
            }
            catch { }
        }

        public void ShowFromTray(bool showWhatsNew = true)
        {
            try
            {
                ShowWindow("ShowFromTray");
                // A stashed update is offered the moment the user
                // opens the window on purpose — instead of waiting
                // for the next timer tick.
                if (pendingUpdateRel != null && !whatsNewOpen && !cleaning)
                {
                    UpdateChecker.ReleaseInfo rel = pendingUpdateRel;
                    pendingUpdateRel = null;
                    try { RefreshUpdateTooltip(); } catch { }
                    UpdateCheckDone(rel, false);
                    return;
                }
                try { RefreshUpdateTooltip(); } catch { }
                // v1.5.5: opening the window also refreshes the
                // update check when the last one is over 30
                // minutes old (v1.5.12: was 1 hour) — so a user
                // who opens RamBai hears about a new version at
                // once instead of waiting for the next tick.
                try
                {
                    if (Settings.AutoUpdateCheck && !updateCheckInFlight &&
                        (lastUpdateCheckUtc == DateTime.MinValue ||
                         (DateTime.UtcNow - lastUpdateCheckUtc).TotalMinutes >= 30))
                    {
                        Program.LogStartup("Update check: window opened — last check over 30 minutes ago, checking now");
                        RunAutoUpdateCheck();
                    }
                }
                catch { }
                // v1.5.5: if the post-update flag is still set
                // (Shown never ran — e.g. the form started hidden
                // and was only now opened), clear it and show
                // What's New now, so the update is never silent.
                try
                {
                    if (Settings.ShowAfterUpdate && !postUpdateHandled)
                    {
                        postUpdateHandled = true;
                        Settings.ShowAfterUpdate = false;
                        Program.LogStartup("First show after update (via tray) — showing What's New");
                        ShowWhatsNewOnce();
                        return;
                    }
                }
                catch { }
                if (showWhatsNew) ShowWhatsNewOnce();
            }
            catch { }
        }

        // Bring the window forward WITHOUT the What's New dialog
        // — for the automatic update prompt, which must be seen
        // even when RamBai is sitting hidden in the tray.
        private void BringWindowForward()
        {
            try { ShowWindow("BringWindowForward"); } catch { }
        }

        // v1.5.11: the tray menu no longer shows update
        // info (no "Last update check" line, no bold "Update
        // available" item — the user asked for them out), so
        // the TRAY TOOLTIP is now the visible home of a waiting
        // update instead. While an update waits, the tooltip
        // says so; when nothing waits, it goes back to the
        // "% used • Freed X" text. BUG FIX (v1.5.11): the old
        // code only rewrote the tooltip when the rounded %
        // changed, so once an update was declined the stale
        // "update available" tooltip could sit there forever
        // on a steady % — this method restores the % text
        // every time it is called with nothing pending.
        private void RefreshUpdateTooltip()
        {
            try
            {
                if (trayIcon == null) return;
                string tip;
                if (pendingUpdateRel != null && !string.IsNullOrEmpty(pendingUpdateRel.Tag))
                {
                    string ver = pendingUpdateRel.Tag.StartsWith("v") ? pendingUpdateRel.Tag : "v" + pendingUpdateRel.Tag;
                    tip = "RamBai — update " + ver + " available";
                }
                else if (lastTooltipPct >= 0)
                {
                    tip = "RamBai — " + lastTooltipPct + "% used";
                    if (!string.IsNullOrEmpty(lastFreedText)) tip += "  •  Freed " + lastFreedText;
                }
                else
                {
                    tip = "RamBai — click to open";
                }
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                trayIcon.Text = tip;
            }
            catch { }
        }

        // v1.5.2: "action" says what a click on THIS balloon
        // should do — "show" opens the window (the default, for
        // the "still running" and clean-done balloons), "update"
        // opens the update prompt for pendingUpdateRel. The
        // BalloonTipClicked handler reads it.
        private void ShowBalloon(string title, string text, string action = "show")
        {
            try
            {
                if (trayIcon == null) return;
                balloonAction = string.IsNullOrEmpty(action) ? "show" : action;
                trayIcon.BalloonTipTitle = title;
                trayIcon.BalloonTipText = text;
                trayIcon.ShowBalloonTip(3000);
            }
            catch { }
        }

        // ---- Window lifetime ----

        private void MainForm_Load(object sender, EventArgs e)
        {
            try { LayoutAll(); } catch { }
            // v1.5.0: the hogs list starts refreshing only after
            // the window has painted once (see RefreshHogs).
            try { hogsEnabled = true; } catch { }
            try { Settings.RepairStartupPath(); } catch { }
            try
            {
                // v1.5.3: after an update the window must pop up
                // on first start — so a post-update start never
                // hides to the tray, even with --tray / Start
                // with Windows. What's New is shown from Shown
                // now (see MainForm_Shown): a modal dialog owned
                // by a not-yet-visible form is fragile, and the
                // form must be visible first.
                if (startInTray && !startAfterUpdate && !Settings.ShowAfterUpdate)
                {
                    Hide();
                    WindowState = FormWindowState.Minimized;
                    ShowInTaskbar = false;
                }
                // v1.5.5: belt-and-braces for the post-update
                // pop-up. Shown is the main path (see
                // MainForm_Shown), but if the form ever starts
                // hidden and Shown does not fire until later,
                // this queued call still pops the window up and
                // shows What's New on first start after an
                // update. postUpdateHandled stops the two paths
                // showing What's New twice.
                try
                {
                    if (startAfterUpdate || Settings.ShowAfterUpdate)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            try
                            {
                                if (postUpdateHandled) return;
                                bool after = startAfterUpdate || Settings.ShowAfterUpdate;
                                if (!after) return;
                                postUpdateHandled = true;
                                Settings.ShowAfterUpdate = false;
                                Program.LogStartup("First start after update (via Load) — showing window + What's New");
                                ShowWindow("post-update-load");
                                ShowWhatsNewOnce();
                            }
                            catch { }
                        }));
                    }
                }
                catch { }
                // v1.5.0: no MaybeAutoUpdateCheck() call here any
                // more — the automatic check is a timer started
                // in the constructor, so it runs on a tray start
                // too (see UpdateTimer_Tick).
            }
            catch { }
            // v1.5.2: a tray start goes straight to the light
            // timer mode (stats every 5s, no gauge/graph work).
            try { UpdateTimerModes(); } catch { }
        }

        // v1.5.3: first-start work happens here, not in Load —
        // Shown fires AFTER the form is visible, so a modal
        // What's New dialog is owned by a visible window.
        private void MainForm_Shown(object sender, EventArgs e)
        {
            try
            {
                if (shownHandled) return;
                shownHandled = true;
                // After an update, ALWAYS show the window and
                // What's New on first start — even if the app
                // would otherwise start hidden in the tray. The
                // flag is set by the old version (Registry, so
                // it survives a reboot) and by update.bat
                // (--updated). It is cleared here, so only the
                // first start after the update pops up.
                bool afterUpdate = false;
                try { afterUpdate = startAfterUpdate; if (Settings.ShowAfterUpdate) afterUpdate = true; } catch { }
                if (afterUpdate && !postUpdateHandled)
                {
                    postUpdateHandled = true;
                    try { Settings.ShowAfterUpdate = false; } catch { }
                    Program.LogStartup("First start after update — showing window + What's New");
                    ShowWindow("post-update");
                    ShowWhatsNewOnce();
                    return;
                }
                if (!startInTray) ShowWhatsNewOnce();
            }
            catch { }
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            try { LayoutAll(); } catch { }
            try { UpdateTitleButtons(); } catch { }
            try
            {
                // Remember whether the window was maximised, so
                // ShowFromTray can restore it instead of shrinking it.
                if (WindowState == FormWindowState.Maximized) wasMaximizedBeforeMin = true;
                else if (WindowState == FormWindowState.Normal) wasMaximizedBeforeMin = false;

                // Minimize sends the window to the tray (if that is
                // on) instead of the taskbar. Close is handled in
                // FormClosing: it hides to the tray only while
                // the box is on, and really quits when it is off.
                if (WindowState == FormWindowState.Minimized && Visible && Settings.MinimizeToTray)
                {
                    Hide();
                    ShowInTaskbar = false;
                }
            }
            catch { }
            // v1.5.2: a minimise (to tray or taskbar) switches to
            // the light timer mode; a restore switches back.
            try { UpdateTimerModes(); } catch { }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Escape)
                {
                    // v1.5.13: Esc while typing in the % box just
                    // leaves the box (it does not hide the window).
                    if (numThreshold != null && numThreshold.Focused) { try { btnClean.Focus(); } catch { } return; }
                    e.Handled = true;
                    if (Settings.MinimizeToTray) { Hide(); ShowInTaskbar = false; }
                    else WindowState = FormWindowState.Minimized;
                }
                else if (e.Control && e.KeyCode == Keys.Q)
                {
                    e.Handled = true;
                    realExit = true;
                    Close();
                }
            }
            catch { }
        }

        // Hide the main window to the tray. Timers keep running,
        // so auto-clean and Game Mode
        // keep working in the background. The balloon shows once.
        public void HideToTray()
        {
            try
            {
                Hide();
                ShowInTaskbar = false;
                // v1.5.2: switch to the light timer mode now —
                // stats every 5s, no gauge/graph/hogs work.
                try { UpdateTimerModes(); } catch { }
                // v1.5.3: NO "still running" balloon here any
                // more. That balloon was the real right-click
                // bug in disguise: it popped up the moment the
                // app closed to the tray, and right-clicking the
                // tray icon dismissed it — which fired
                // BalloonTipClicked and popped the window up.
                // The tray icon itself is proof the app is
                // still running. Balloons are now only for
                // clean-done and update-available.
            }
            catch { }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // CLOSE = HIDE TO TRAY — but only while "Minimize
            // to tray" is on (v1.5.17 fix): with the box
            // unchecked, the close button, Alt+F4 and any plain
            // Close() really quit the app instead. The old code
            // hid to the tray no matter what the box said, so
            // unchecking it did nothing — exactly what Cedric
            // reported. Only a real exit (tray Exit, Ctrl+Q,
            // updater, Restart as admin) or Windows shutting
            // down / Task Manager really quits while the box
            // is on. The realExit flag is the discriminator:
            // the code paths that call Close() for real also
            // set it — CloseReason alone cannot tell them
            // apart (they all arrive here as UserClosing).
            // Safe mid-clean: DoClean runs on a background
            // thread and every UI touch after it is guarded,
            // so quitting mid-clean just lets the in-flight
            // kernel calls finish and the process exit — and
            // StartUpdate is blocked while cleaning, so
            // update.bat can never be waiting on a clean.
            bool hideToTray = true;
            try { hideToTray = Settings.MinimizeToTray; } catch { hideToTray = true; }
            if (hideToTray && !realExit && e.CloseReason != CloseReason.WindowsShutDown &&
                e.CloseReason != CloseReason.TaskManagerClosing &&
                e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                try { HideToTray(); } catch { }
                return;
            }
            // Real exit from here on: stop the timers first, so a
            // closed window cannot keep firing and touching
            // disposed controls.
            try { if (refreshTimer != null) refreshTimer.Stop(); } catch { }
            try { if (animTimer != null) animTimer.Stop(); } catch { }
            try { if (fullscreenTimer != null) fullscreenTimer.Stop(); } catch { }
            try { if (updateTimer != null) updateTimer.Stop(); } catch { }
            try { if (trayClickTimer != null) trayClickTimer.Stop(); } catch { }

            // Save window size and position for the next start.
            // AUDIT FIX (v1.2): v1.1 saved nothing when closing
            // while minimised (e.g. Exit from the tray menu), so
            // the last size was lost. Minimised closes now save
            // RestoreBounds instead.
            try
            {
                if (WindowState == FormWindowState.Maximized)
                {
                    Settings.WinMax = true;
                    Rectangle rb = RestoreBounds;
                    Settings.WinW = rb.Width;
                    Settings.WinH = rb.Height;
                    Settings.WinX = rb.X;
                    Settings.WinY = rb.Y;
                }
                else if (WindowState == FormWindowState.Minimized)
                {
                    Settings.WinMax = wasMaximizedBeforeMin;
                    Rectangle rb = RestoreBounds;
                    Settings.WinW = rb.Width;
                    Settings.WinH = rb.Height;
                    Settings.WinX = rb.X;
                    Settings.WinY = rb.Y;
                }
                else if (WindowState == FormWindowState.Normal)
                {
                    Settings.WinMax = false;
                    Settings.WinW = Width;
                    Settings.WinH = Height;
                    Settings.WinX = Location.X;
                    Settings.WinY = Location.Y;
                }
            }
            catch { }

            try { if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); } } catch { }
            try { if (trayStatusIcon != null) trayStatusIcon.Dispose(); } catch { }
        }
    }
}
