using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MemBai
{
    // MemBai v1.3.0 (WinForms) — the main window. Dark theme, same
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
    //     the green M; only the tray icon changes colour.
    //   - SMALLER WINDOW: the default size is now 800x600
    //     (minimum 780x580) instead of 880x680. The tiny
    //     always-on-top gaming window from v1.3 is REMOVED —
    //     the smaller main window replaces it. No more second
    //     window, header button, tray item or Ctrl+M for it.
    //
    // v1.2.1 changes:
    //   - THEMES: same 5 themes as the GamesBai Launcher — Green,
    //     Purple, Blue, Red, Gold. Five square swatches in the
    //     bottom bar; clicking one repaints the whole window at
    //     once (logo, Clean button, Freed text, graph, standby
    //     bar, links, What's New buttons). Saved in the Registry.
    //     The gauge ring keeps its status colours (green / orange
    //     / red by RAM level) so it still warns about high RAM.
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
        private bool trayBalloonShown = false;
        private DateTime lastAutoClean = DateTime.MinValue;
        private string autoCleanReason = "";
        private long sessionFreedBytes = 0;
        private string lastFreedText = "";
        private int lastTooltipPct = -1;
        private int tickCount = 0;
        private bool wasMaximizedBeforeMin = false;
        private bool gameModeOn = false;
        // True only when MemBai must REALLY quit (tray Exit,
        // Ctrl+Q, updater, Restart as admin). Every other Close()
        // is intercepted in FormClosing and hides to the tray.
        private bool realExit = false;
        private bool fullscreenNow = false;
        private MemoryCleaner.CleanProfile currentProfile = MemoryCleaner.CleanProfile.Super;
        private bool applyingProfile = false;
        private Icon trayStatusIcon = null;
        private int lastTrayStatus = -1;
        private Timer fullscreenTimer;

        private MemoryCleaner.MemoryStats latestStats = null;
        private List<double> history = new List<double>();
        private double targetPct = 0;
        private double displayedPct = 0;

        private Timer refreshTimer;
        private Timer animTimer;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem cleanMenuItem;
        private ToolStripMenuItem gameModeMenuItem;
        private ToolStripMenuItem updateAutoItem;
        private ToolTip tip;

        private Panel header;
        private Panel bottom;
        private Panel main;
        private Panel rightPanel;
        private SquarePanel leftCard;
        private SquarePanel optionsCard;
        private SquarePanel graphCard;
        private SquarePanel hogsCard;
        private SquarePanel logoBox;
        private Label logoLetter;
        private Label lblVer;
        private Label lblOver;
        private Label lblTheme;
        private Button[] themeSwatches = new Button[5];
        private LinkLabel lnkWhatsNew;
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
        private ComboBox cmbThreshold;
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
            Text = "MemBai — Memory Cleaner";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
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
            KeyDown += MainForm_KeyDown;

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

            RefreshStats();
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
            b.BackColor = Theme.Bg;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.Border;
            b.FlatAppearance.MouseDownBackColor = Theme.Border;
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
            header.BackColor = Theme.Bg;
            Controls.Add(header);
            header.MouseDown += Surface_MouseDown;

            var logoBox = new SquarePanel();
            logoBox.BackColor = Theme.Accent;
            logoBox.Location = new Point(16, 10);
            logoBox.Size = new Size(36, 36);
            header.Controls.Add(logoBox);
            logoBox.MouseDown += Surface_MouseDown;
            this.logoBox = logoBox;
            var logoLetter = new Label();
            logoLetter.Text = "M";
            logoLetter.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            logoLetter.ForeColor = Theme.AccentText;
            logoLetter.BackColor = Color.Transparent;
            logoLetter.AutoSize = false;
            logoLetter.TextAlign = ContentAlignment.MiddleCenter;
            logoLetter.Dock = DockStyle.Fill;
            logoBox.Controls.Add(logoLetter);
            logoLetter.MouseDown += Surface_MouseDown;
            this.logoLetter = logoLetter;

            var lblTitle = new Label();
            lblTitle.Text = "MemBai";
            lblTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(62, 7);
            header.Controls.Add(lblTitle);
            lblTitle.MouseDown += Surface_MouseDown;

            var lblSub = new Label();
            lblSub.Text = "Memory Cleaner  •  WinForms";
            lblSub.Font = new Font("Segoe UI", 9);
            lblSub.ForeColor = Theme.Muted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(64, 33);
            header.Controls.Add(lblSub);
            lblSub.MouseDown += Surface_MouseDown;

            lnkWhatsNew = new LinkLabel();
            lnkWhatsNew.Text = "What's new";
            lnkWhatsNew.Font = new Font("Segoe UI", 9);
            lnkWhatsNew.LinkColor = Theme.Accent;
            lnkWhatsNew.ActiveLinkColor = Theme.AccentDark;
            lnkWhatsNew.VisitedLinkColor = Theme.Accent;
            lnkWhatsNew.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkWhatsNew.AutoSize = true;
            lnkWhatsNew.TabStop = false;
            lnkWhatsNew.Click += (s, e) => { try { ShowWhatsNewCurrent(); } catch { } };
            header.Controls.Add(lnkWhatsNew);

            lblVer = new Label();
            lblVer.Text = Program.AppVersionDisplay;
            lblVer.Font = new Font("Segoe UI", 9);
            lblVer.ForeColor = Theme.Muted;
            lblVer.AutoSize = true;
            header.Controls.Add(lblVer);
            lblVer.MouseDown += Surface_MouseDown;

            // Square title buttons, far right, same dark colour.
            btnMin = MakeTitleButton("—", "Minimise");
            btnMin.Click += (s, e) => { try { WindowState = FormWindowState.Minimized; } catch { } };
            header.Controls.Add(btnMin);

            btnMax = MakeTitleButton("▢", "Maximise");
            btnMax.Click += (s, e) => { try { ToggleMaximize(); } catch { } };
            header.Controls.Add(btnMax);

            btnClose = MakeTitleButton("✕", "Close to tray — Exit from the tray menu to quit");
            btnClose.FlatAppearance.MouseOverBackColor = Theme.Red;
            btnClose.FlatAppearance.MouseDownBackColor = Theme.Red;
            btnClose.Click += (s, e) => { try { Close(); } catch { } };
            header.Controls.Add(btnClose);

            // Game Mode toggle pill in the header: when ON it is a
            // solid green "GAME MODE" pill; when OFF it is a quiet
            // dark button. Clicking it toggles Game Mode.
            btnGameMode = new Button();
            btnGameMode.Text = "🎮 Game Mode";
            btnGameMode.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnGameMode.ForeColor = Theme.Muted;
            btnGameMode.BackColor = Theme.Card2;
            btnGameMode.FlatStyle = FlatStyle.Flat;
            btnGameMode.FlatAppearance.BorderSize = 0;
            btnGameMode.Cursor = Cursors.Hand;
            if (tip != null) tip.SetToolTip(btnGameMode, "Game Mode: clean now, pause auto-clean while a game is fullscreen");
            btnGameMode.Click += (s, e) => { try { SetGameMode(!gameModeOn, true); } catch { } };
            header.Controls.Add(btnGameMode);

            // ---- Bottom bar (64px, bottom) ----
            bottom = new Panel();
            bottom.Height = 64;
            bottom.BackColor = Theme.Bg;
            Controls.Add(bottom);
            bottom.MouseDown += Surface_MouseDown;

            chkAutoClean = new CheckBox();
            chkAutoClean.Text = "Auto-clean";
            chkAutoClean.ForeColor = Theme.Text;
            chkAutoClean.AutoSize = true;
            chkAutoClean.CheckedChanged += (s, e) =>
            {
                try
                {
                    Settings.AutoClean = chkAutoClean.Checked;
                    // The limit dropdown only makes sense while
                    // auto-clean is on — grey it out otherwise.
                    cmbThreshold.Enabled = chkAutoClean.Checked;
                    lblOver.ForeColor = chkAutoClean.Checked ? Theme.Muted : Color.FromArgb(0x66, 0x66, 0x66);
                }
                catch { }
            };
            bottom.Controls.Add(chkAutoClean);

            lblOver = new Label();
            lblOver.Text = "when over";
            lblOver.ForeColor = Theme.Muted;
            lblOver.AutoSize = true;
            bottom.Controls.Add(lblOver);

            cmbThreshold = new ComboBox();
            cmbThreshold.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbThreshold.Items.AddRange(new object[] { "70%", "80%", "90%" });
            cmbThreshold.SelectedIndex = 1;
            cmbThreshold.Width = 64;
            cmbThreshold.BackColor = Theme.Card2;
            cmbThreshold.ForeColor = Theme.Text;
            cmbThreshold.SelectedIndexChanged += (s, e) =>
            {
                try
                {
                    int t = 80;
                    if (cmbThreshold.SelectedIndex == 0) t = 70;
                    else if (cmbThreshold.SelectedIndex == 2) t = 90;
                    Settings.Threshold = t;
                }
                catch { }
            };
            bottom.Controls.Add(cmbThreshold);

            chkTray = new CheckBox();
            chkTray.Text = "Minimize to tray";
            chkTray.ForeColor = Theme.Text;
            chkTray.AutoSize = true;
            chkTray.CheckedChanged += (s, e) => { try { Settings.MinimizeToTray = chkTray.Checked; } catch { } };
            bottom.Controls.Add(chkTray);

            chkStartup = new CheckBox();
            chkStartup.Text = "Start with Windows";
            chkStartup.ForeColor = Theme.Text;
            chkStartup.AutoSize = true;
            chkStartup.CheckedChanged += (s, e) => { try { Settings.StartWithWindows = chkStartup.Checked; } catch { } };
            bottom.Controls.Add(chkStartup);

            // ---- Theme picker (v1.2.1): same 5 themes as the
            // GamesBai Launcher. Five square colour swatches in
            // the bottom bar — click one and the whole window
            // repaints at once, no restart. The selected swatch
            // gets a white border.
            lblTheme = new Label();
            lblTheme.Text = "Theme:";
            lblTheme.ForeColor = Theme.Muted;
            lblTheme.AutoSize = true;
            bottom.Controls.Add(lblTheme);

            for (int i = 0; i < Theme.ThemeNames.Length; i++)
            {
                string name = Theme.ThemeNames[i];
                var sw = new Button();
                sw.Text = "";
                sw.Size = new Size(22, 22);
                sw.FlatStyle = FlatStyle.Flat;
                sw.FlatAppearance.BorderSize = 1;
                sw.FlatAppearance.BorderColor = Theme.Border;
                sw.BackColor = Theme.AccentFor(name);
                sw.Cursor = Cursors.Hand;
                sw.Tag = name;
                if (tip != null) tip.SetToolTip(sw, name);
                sw.Click += (s, e) =>
                {
                    try
                    {
                        string n = (string)((Button)s).Tag;
                        ApplyTheme(n);
                    }
                    catch { }
                };
                bottom.Controls.Add(sw);
                themeSwatches[i] = sw;
            }

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.ForeColor = Theme.Muted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 40);
            bottom.Controls.Add(lblStatus);

            lblTotals = new Label();
            lblTotals.Text = "";
            lblTotals.Font = new Font("Segoe UI", 9);
            lblTotals.ForeColor = Theme.Muted;
            lblTotals.AutoSize = true;
            bottom.Controls.Add(lblTotals);

            // ---- Main area (explicit bounds, set in LayoutAll) ----
            main = new Panel();
            main.BackColor = Theme.Bg;
            Controls.Add(main);
            main.MouseDown += Surface_MouseDown;

            leftCard = new SquarePanel();
            leftCard.BackColor = Theme.Card;
            main.Controls.Add(leftCard);
            leftCard.MouseDown += Surface_MouseDown;

            rightPanel = new Panel();
            rightPanel.BackColor = Theme.Bg;
            main.Controls.Add(rightPanel);
            rightPanel.MouseDown += Surface_MouseDown;

            // Stat cards: plain square panels, explicit bounds in
            // LayoutAll. Each card is 64px tall: title Y=8, value
            // Y=24 (17pt bold) with a small "GB" unit next to it,
            // bar Y=56..61 — everything inside the 64px card.
            cardUsed = MakeStatCard("USED", out lblUsed, out unitUsed);
            cardFree = MakeStatCard("FREE", out lblFree, out unitFree);
            cardStandby = MakeStatCard("STANDBY", out lblStandby, out unitStandby);
            cardCached = MakeStatCard("CACHED", out lblCached, out unitCached);
            rightPanel.Controls.Add(cardUsed);
            rightPanel.Controls.Add(cardFree);
            rightPanel.Controls.Add(cardStandby);
            rightPanel.Controls.Add(cardCached);

            graphCard = new SquarePanel();
            graphCard.BackColor = Theme.Card;
            rightPanel.Controls.Add(graphCard);
            graphCard.MouseDown += Surface_MouseDown;

            lblGraph = new Label();
            lblGraph.Text = "LIVE  —  LAST 60 SEC";
            lblGraph.Font = new Font("Segoe UI", 9);
            lblGraph.ForeColor = Theme.Muted;
            lblGraph.AutoSize = true;
            lblGraph.Location = new Point(14, 10);
            graphCard.Controls.Add(lblGraph);

            lblLivePct = new Label();
            lblLivePct.Text = "—";
            lblLivePct.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblLivePct.ForeColor = Theme.Text;
            lblLivePct.AutoSize = true;
            graphCard.Controls.Add(lblLivePct);

            graph = new GraphPanel();
            graph.BackColor = Theme.Card;
            graphCard.Controls.Add(graph);
            graph.MouseDown += Surface_MouseDown;

            // Top 5 memory hogs, under the graph.
            hogsCard = new SquarePanel();
            hogsCard.BackColor = Theme.Card;
            rightPanel.Controls.Add(hogsCard);
            hogsCard.MouseDown += Surface_MouseDown;

            var lblHogs = new Label();
            lblHogs.Text = "TOP MEMORY USE";
            lblHogs.Font = new Font("Segoe UI", 9);
            lblHogs.ForeColor = Theme.Muted;
            lblHogs.AutoSize = true;
            lblHogs.Location = new Point(14, 10);
            hogsCard.Controls.Add(lblHogs);

            for (int i = 0; i < 5; i++)
            {
                var n = new Label();
                n.Text = "—";
                n.Font = new Font("Segoe UI", 9);
                n.ForeColor = Theme.Text;
                n.AutoSize = false;
                n.TextAlign = ContentAlignment.MiddleLeft;
                hogsCard.Controls.Add(n);
                hogNames[i] = n;

                var v = new Label();
                v.Text = "";
                v.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                v.ForeColor = Theme.Text;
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
            lblGaugeTitle.ForeColor = Theme.Muted;
            lblGaugeTitle.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblGaugeTitle);

            gauge = new GaugePanel();
            gauge.BackColor = Theme.Card;
            leftCard.Controls.Add(gauge);
            gauge.MouseDown += Surface_MouseDown;

            btnClean = new Button();
            btnClean.Text = "Super Clean";
            btnClean.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            btnClean.ForeColor = Theme.AccentText;
            btnClean.BackColor = Theme.Accent;
            btnClean.FlatStyle = FlatStyle.Flat;
            btnClean.FlatAppearance.BorderSize = 0;
            btnClean.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
            btnClean.Cursor = Cursors.Hand;
            btnClean.Click += (s, e) => { DoClean(false); };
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
                pb.ForeColor = Theme.Text;
                pb.BackColor = Theme.Card2;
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
            lblFreed.ForeColor = Theme.Accent;
            lblFreed.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblFreed);

            lblLastCleaned = new Label();
            lblLastCleaned.Name = "lblLastCleaned";
            lblLastCleaned.Text = "Not cleaned yet";
            lblLastCleaned.Font = new Font("Segoe UI", 9);
            lblLastCleaned.ForeColor = Theme.Muted;
            lblLastCleaned.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblLastCleaned);

            lblAdmin = new Label();
            lblAdmin.Name = "lblAdmin";
            lblAdmin.Font = new Font("Segoe UI", 9);
            lblAdmin.ForeColor = Theme.Orange;
            lblAdmin.TextAlign = ContentAlignment.MiddleCenter;
            leftCard.Controls.Add(lblAdmin);

            btnAdmin = new Button();
            btnAdmin.Text = "Restart as administrator";
            btnAdmin.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            btnAdmin.ForeColor = Theme.Accent;
            btnAdmin.BackColor = Theme.Card2;
            btnAdmin.FlatStyle = FlatStyle.Flat;
            btnAdmin.FlatAppearance.BorderSize = 1;
            btnAdmin.FlatAppearance.BorderColor = Theme.Accent;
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
                        MessageBox.Show(this, "Could not restart as administrator. Right-click MemBai.exe and choose \"Run as administrator\".",
                            "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch { }
            };
            leftCard.Controls.Add(btnAdmin);

            optionsCard = new SquarePanel();
            optionsCard.BackColor = Theme.Card2;
            leftCard.Controls.Add(optionsCard);
            optionsCard.MouseDown += Surface_MouseDown;

            lblOpt = new Label();
            lblOpt.Text = "CLEAN INCLUDES:";
            lblOpt.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            lblOpt.ForeColor = Theme.Text;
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
            c.ForeColor = Theme.Text;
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
        private SquarePanel MakeStatCard(string title, out Label valueLabel, out Label unitLabel)
        {
            var card = new SquarePanel();
            card.BackColor = Theme.Card;
            card.MouseDown += Surface_MouseDown;

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9);
            lblTitle.ForeColor = Theme.Muted;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(12, 8);
            card.Controls.Add(lblTitle);

            valueLabel = new Label();
            valueLabel.Text = "—";
            valueLabel.Font = new Font("Segoe UI", 17, FontStyle.Bold);
            valueLabel.ForeColor = Theme.Text;
            valueLabel.AutoSize = true;
            valueLabel.Location = new Point(12, 24);
            card.Controls.Add(valueLabel);

            unitLabel = new Label();
            unitLabel.Text = "GB";
            unitLabel.Font = new Font("Segoe UI", 10);
            unitLabel.ForeColor = Theme.Muted;
            unitLabel.AutoSize = true;
            unitLabel.Location = new Point(40, 33);
            card.Controls.Add(unitLabel);

            var bar = new Panel();
            bar.Name = "bar";
            bar.BackColor = Theme.Border;
            bar.Location = new Point(12, 56);
            bar.Size = new Size(80, 5);
            card.Controls.Add(bar);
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
            // Version label + "What's new" link, right-aligned just
            // left of the Game Mode pill, on the same baseline.
            int linkW = lnkWhatsNew.PreferredWidth;
            lnkWhatsNew.Location = new Point(cw - 268 - 12 - linkW, 18);
            int verW = lblVer.PreferredWidth;
            lblVer.Location = new Point(cw - 268 - 12 - linkW - 10 - verW, 18);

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
        // in the 64px bar), so Auto-clean / "when over" / dropdown /
        // Minimize to tray / Start with Windows sit on one line.
        // The theme label + 5 swatches follow on the same line
        // (v1.2.1). "Ready" status is on its own line below,
        // left-aligned; the totals line is on the same line,
        // right-aligned.
        private void LayoutBottom()
        {
            if (bottom == null) return;
            const int cy = 21;
            int x = 16;
            chkAutoClean.Location = new Point(x, cy - chkAutoClean.Height / 2);
            x += chkAutoClean.Width + 8;
            lblOver.Location = new Point(x, cy - lblOver.Height / 2);
            x += lblOver.Width + 8;
            cmbThreshold.Location = new Point(x, cy - cmbThreshold.Height / 2);
            x += cmbThreshold.Width + 16;
            chkTray.Location = new Point(x, cy - chkTray.Height / 2);
            x += chkTray.Width + 16;
            chkStartup.Location = new Point(x, cy - chkStartup.Height / 2);
            x += chkStartup.Width + 16;
            // Theme picker: label + 5 square swatches on the same
            // baseline as the other bottom-bar controls.
            if (lblTheme != null)
            {
                lblTheme.Location = new Point(x, cy - lblTheme.Height / 2);
                x += lblTheme.Width + 8;
            }
            for (int i = 0; i < themeSwatches.Length; i++)
            {
                if (themeSwatches[i] == null) continue;
                themeSwatches[i].Location = new Point(x, cy - themeSwatches[i].Height / 2);
                x += themeSwatches[i].Width + 6;
            }
            lblStatus.Location = new Point(16, 40);
            if (lblTotals != null)
                lblTotals.Location = new Point(bottom.Width - 16 - lblTotals.PreferredWidth, 40);
        }

        // ---- Themes (v1.2.1) ----
        //
        // Applies a theme and repaints the WHOLE window at once —
        // no restart. Only the accent changes (logo box, Clean
        // button + hover, Freed text, admin button, What's-new
        // link, graph line + area, standby bar); the dark
        // background and cards stay the same in every theme, and
        // the gauge ring keeps its status colours (green / orange /
        // red by RAM level) so it still warns about high RAM.
        // The choice is saved in the Registry and loaded on start.
        private void ApplyTheme(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name) || !Theme.IsThemeName(name)) name = "Green";
                Theme.Set(name);
                Settings.Theme = name;

                if (logoBox != null) logoBox.BackColor = Theme.Accent;
                if (logoLetter != null) logoLetter.ForeColor = Theme.AccentText;
                if (lnkWhatsNew != null)
                {
                    lnkWhatsNew.LinkColor = Theme.Accent;
                    lnkWhatsNew.ActiveLinkColor = Theme.AccentDark;
                    lnkWhatsNew.VisitedLinkColor = Theme.Accent;
                }
                if (btnClean != null)
                {
                    btnClean.BackColor = Theme.Accent;
                    btnClean.ForeColor = Theme.AccentText;
                    btnClean.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
                }
                if (lblFreed != null) lblFreed.ForeColor = Theme.Accent;
                if (btnAdmin != null)
                {
                    btnAdmin.ForeColor = Theme.Accent;
                    btnAdmin.FlatAppearance.BorderColor = Theme.Accent;
                }
                // Admin note is accent-coloured when running as
                // admin; orange when it is warning about admin.
                if (lblAdmin != null && MemoryCleaner.IsAdmin) lblAdmin.ForeColor = Theme.Accent;
                // Selected swatch gets a white border, the rest a
                // plain dark border.
                for (int i = 0; i < themeSwatches.Length; i++)
                {
                    if (themeSwatches[i] == null) continue;
                    string n = (string)themeSwatches[i].Tag;
                    bool sel = string.Equals(n, Theme.CurrentName, StringComparison.OrdinalIgnoreCase);
                    themeSwatches[i].BackColor = Theme.AccentFor(n);
                    themeSwatches[i].FlatAppearance.BorderSize = sel ? 2 : 1;
                    themeSwatches[i].FlatAppearance.BorderColor = sel ? Color.White : Theme.Border;
                }
                // Recolour the standby bar to the new accent, then
                // repaint everything that draws in accent colours.
                try { RefreshStats(); } catch { }
                try { if (graph != null) graph.Invalidate(); } catch { }
                try { if (gauge != null) gauge.Invalidate(); } catch { }
                try { if (header != null) header.Invalidate(); } catch { }
                try { Invalidate(); } catch { }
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
                            profileButtons[i].BackColor = sel ? Theme.Accent : Theme.Card2;
                            profileButtons[i].ForeColor = sel ? Theme.AccentText : Theme.Text;
                        }
                    }
                    if (btnClean != null) btnClean.Text = MemoryCleaner.ProfileButtonText(p);
                    if (cleanMenuItem != null) cleanMenuItem.Text = "Clean Now (" + MemoryCleaner.ProfileDisplayName(p) + ")";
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
        // leak. The window/taskbar icon stays the green M.
        private void UpdateTrayIcon(double pct)
        {
            try
            {
                if (trayIcon == null) return;
                int band = pct > 85 ? 2 : pct > 75 ? 1 : 0;
                if (band == lastTrayStatus) return;
                lastTrayStatus = band;
                Icon old = trayStatusIcon;
                trayStatusIcon = TrayIconFactory.Create(Theme.ForPercent(pct));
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
                        btnGameMode.BackColor = Theme.Green;
                        btnGameMode.ForeColor = Color.White;
                    }
                    else
                    {
                        btnGameMode.Text = "🎮 Game Mode";
                        btnGameMode.BackColor = Theme.Card2;
                        btnGameMode.ForeColor = Theme.Muted;
                    }
                }
                if (gameModeMenuItem != null) gameModeMenuItem.Checked = gameModeOn;
            }
            catch { }
        }

        // Fullscreen check, every 2 seconds. Only the status line
        // changes when the state flips — the auto-clean gate itself
        // lives in RefreshTimer_Tick.
        private void FullscreenTimer_Tick(object sender, EventArgs e)
        {
            try
            {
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
        private bool IsFullscreenForeground()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return false;
                if (h == Handle) return false;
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
            }
            catch { }
        }

        private void LoadSettingsToUI()
        {
            try { ApplyTheme(Settings.Theme); } catch { }
            // Restore Game Mode quietly (no clean on startup — the
            // clean runs only when the user turns it on).
            try { SetGameMode(Settings.GameMode, false); } catch { }
            try { chkAutoClean.Checked = Settings.AutoClean; } catch { }
            try { cmbThreshold.SelectedIndex = Settings.Threshold == 70 ? 0 : Settings.Threshold == 90 ? 2 : 1; } catch { }
            try
            {
                cmbThreshold.Enabled = chkAutoClean.Checked;
                lblOver.ForeColor = chkAutoClean.Checked ? Theme.Muted : Color.FromArgb(0x66, 0x66, 0x66);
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
                    lblFreed.Text = "Freed " + Settings.LastFreed;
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
                    lblAdmin.ForeColor = Theme.Accent;
                    lblAdmin.Text = "Running as administrator — full Super Clean ready.";
                    btnAdmin.Visible = false;
                }
                else
                {
                    lblAdmin.ForeColor = Theme.Orange;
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
                if (!cleaning && Settings.AutoClean && latestStats != null && !(gameModeOn && fullscreenNow))
                {
                    string reason = null;
                    if (latestStats.UsedPercent >= Settings.Threshold)
                        reason = "RAM over " + Settings.Threshold + "%";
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
            }
            catch { }
        }

        private void RefreshStats()
        {
            MemoryCleaner.MemoryStats stats = MemoryCleaner.GetStats();
            latestStats = stats;
            targetPct = stats.UsedPercent;

            SetStatValue(lblUsed, unitUsed, stats.UsedBytes);
            SetStatValue(lblFree, unitFree, stats.AvailableBytes);
            SetStatValue(lblStandby, unitStandby, stats.StandbyBytes);
            SetStatValue(lblCached, unitCached, stats.CachedBytes);
            lblLivePct.Text = ((int)Math.Round(stats.UsedPercent)).ToString() + "%";
            // Live % width can change (e.g. 9% -> 21% -> 100%), so
            // re-right-align it after every update.
            try
            {
                int liveW = lblLivePct.PreferredWidth;
                lblLivePct.Location = new Point(graphCard.Width - 14 - liveW, 9);
            }
            catch { }

            gauge.GbText = MemoryCleaner.FormatGB(stats.UsedBytes) + " / " + MemoryCleaner.FormatGB(stats.TotalBytes);
            if (Math.Abs(displayedPct - targetPct) < 0.1)
            {
                displayedPct = targetPct;
                gauge.Percent = displayedPct;
                gauge.Invalidate();
            }

            SetBar(lblUsed, stats.UsedPercent / 100.0, Theme.ForPercent(stats.UsedPercent));
            SetBar(lblFree, stats.TotalBytes > 0 ? (double)stats.AvailableBytes / stats.TotalBytes : 0, Theme.Blue);
            SetBar(lblStandby, stats.StandbyBytes.HasValue && stats.TotalBytes > 0 ? (double)stats.StandbyBytes.Value / stats.TotalBytes : 0, Theme.Accent);
            SetBar(lblCached, stats.TotalBytes > 0 ? (double)stats.CachedBytes / stats.TotalBytes : 0, Theme.Muted);

            history.Add(stats.UsedPercent);
            while (history.Count > 60) history.RemoveAt(0);
            graph.History = history;
            graph.Invalidate();

            // Tray tooltip: current % + last freed amount. Only
            // update it when the rounded % changes, so it does not
            // flicker while the user hovers the tray icon.
            int pctInt = (int)Math.Round(stats.UsedPercent);
            if (pctInt != lastTooltipPct)
            {
                lastTooltipPct = pctInt;
                try
                {
                    if (trayIcon != null)
                    {
                        string tipText = "MemBai — " + pctInt + "% used";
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
        }

        private void SetStatValue(Label valueLabel, Label unitLabel, long bytes)
        {
            try
            {
                valueLabel.Text = MemoryCleaner.FormatGBValue(bytes);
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
                    valueLabel.Text = MemoryCleaner.FormatGBValue(bytes.Value);
                    unitLabel.Visible = true;
                    unitLabel.Location = new Point(12 + valueLabel.PreferredWidth + 4, 33);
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
                    if (string.IsNullOrEmpty(names[i]))
                    {
                        hogNames[i].Text = "—";
                        hogValues[i].Text = "";
                    }
                    else
                    {
                        string n = names[i].Length > 24 ? names[i].Substring(0, 24) + "…" : names[i];
                        hogNames[i].Text = n + ".exe";
                        hogValues[i].Text = MemoryCleaner.FormatGB(ws[i]);
                    }
                }
            }
            catch { }
        }

        private void SetBar(Label valueLabel, double frac, Color color)
        {
            try
            {
                if (valueLabel == null || valueLabel.Parent == null) return;
                foreach (Control c in valueLabel.Parent.Controls)
                {
                    if (c.Name == "bar")
                    {
                        if (frac < 0) frac = 0;
                        if (frac > 1) frac = 1;
                        int full = valueLabel.Parent.Width - 24;
                        if (full < 10) full = 10;
                        c.Width = Math.Max(4, (int)(full * frac));
                        c.BackColor = color;
                    }
                }
            }
            catch { }
        }

        // Runs Super Clean on a background thread so the window never
        // freezes. The button shows "Cleaning…" while it runs, the
        // status line shows the pass and step, then the freed amount
        // is shown BIG — in the status line, in the big "Freed
        // X.XX GB" label, and in a tray balloon.
        //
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
            try { if (cleanMenuItem != null) cleanMenuItem.Enabled = false; } catch { }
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
                        if (IsDisposed || !IsHandleCreated) return;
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

                string freed = MemoryCleaner.FormatFreedGB(result.FreedBytes);
                lastFreedText = freed;
                try { sessionFreedBytes += result.FreedBytes; } catch { }
                try
                {
                    lblFreed.Text = "Freed " + freed;
                    lblFreed.ForeColor = Theme.Accent;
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
                        string tipText = "MemBai — " + lblLivePct.Text + " used  •  Freed " + freed;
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
                    ShowBalloon("MemBai — " + reason + " (" + MemoryCleaner.ProfileDisplayName(prof) + ")", "Freed " + freed + " of memory.");
                }
                else
                {
                    ShowBalloon("MemBai — " + MemoryCleaner.ProfileDisplayName(prof) + " Clean", "Freed " + freed + " of memory.");
                }
            }
            finally
            {
                cleaning = false;
                try { btnClean.Enabled = true; } catch { }
                try { btnClean.Text = MemoryCleaner.ProfileButtonText(prof); } catch { }
                try { if (cleanMenuItem != null) cleanMenuItem.Enabled = true; } catch { }
            }
        }

        // ---- Updates + What's New ----

        private void MaybeAutoUpdateCheck()
        {
            try
            {
                if (!Settings.AutoUpdateCheck) return;
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                if (Settings.LastUpdateCheck == today) return;
                Settings.LastUpdateCheck = today;
                CheckForUpdates(false);
            }
            catch { }
        }

        private void CheckForUpdates(bool manual)
        {
            try
            {
                Task.Run(() =>
                {
                    UpdateChecker.ReleaseInfo rel = UpdateChecker.GetLatestRelease();
                    if (IsDisposed) return;
                    try
                    {
                        BeginInvoke((Action)(() => { UpdateCheckDone(rel, manual); }));
                    }
                    catch { }
                });
            }
            catch { }
        }

        private void UpdateCheckDone(UpdateChecker.ReleaseInfo rel, bool manual)
        {
            try
            {
                if (rel == null)
                {
                    if (manual)
                        MessageBox.Show(this, "Could not check for updates. Check your internet and try again.", "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!UpdateChecker.IsNewer(Program.AppVersion, rel.Tag))
                {
                    if (manual)
                        MessageBox.Show(this, "You are on the latest version (" + Program.AppVersionDisplay + ").", "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string ver = rel.Tag.StartsWith("v") ? rel.Tag : "v" + rel.Tag;
                string body = string.IsNullOrEmpty(rel.Body) ? Program.CurrentChangelog : rel.Body;
                DialogResult r = ShowWhatsNewDialog("MemBai " + ver + " is available", body, true);
                if (r != DialogResult.OK) return;
                if (cleaning)
                {
                    MessageBox.Show(this, "Please wait for the clean to finish, then update.", "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                StartUpdate(rel);
            }
            catch { }
        }

        private DialogResult ShowWhatsNewDialog(string title, string text, bool updateMode)
        {
            try
            {
                using (WhatsNewForm f = new WhatsNewForm(title, text, updateMode))
                {
                    return f.ShowDialog(this);
                }
            }
            catch { return DialogResult.Cancel; }
        }

        private void ShowWhatsNewCurrent()
        {
            try { ShowWhatsNewDialog("What's New in " + Program.AppVersionDisplay, Program.CurrentChangelog, false); } catch { }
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
                MessageBox.Show(this, "Could not download the update. Please try again later.", "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                // Remember the new version's notes, so the new app
                // can show What's New once when it first starts.
                Settings.PendingWhatsNew = rel.Tag;
                Settings.PendingWhatsNewBody = rel.Body ?? "";
            }
            catch { }
            try
            {
                if (UpdateChecker.StartUpdater(path))
                {
                    // Real exit: update.bat waits for MemBai.exe
                    // to exit before swapping the exe in — hiding
                    // to the tray here would stall the update
                    // forever.
                    realExit = true;
                    try { Close(); } catch { }
                }
                else
                {
                    MessageBox.Show(this, "Could not start the updater. The new version was downloaded to your temp folder.", "MemBai", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch { }
        }

        // ---- Tray ----

        private void BuildTray()
        {
            try
            {
                trayMenu = new ContextMenuStrip();
                var showItem = new ToolStripMenuItem("Show MemBai");
                showItem.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                showItem.Click += (s, e) => { try { ShowFromTray(); } catch { } };
                trayMenu.Items.Add(showItem);

                cleanMenuItem = new ToolStripMenuItem("Clean Now (Super Clean)");
                cleanMenuItem.Click += (s, e) => { try { ShowFromTray(); DoClean(false); } catch { } };
                trayMenu.Items.Add(cleanMenuItem);

                gameModeMenuItem = new ToolStripMenuItem("🎮 Game Mode");
                gameModeMenuItem.CheckOnClick = true;
                try { gameModeMenuItem.Checked = Settings.GameMode; } catch { }
                gameModeMenuItem.Click += (s, e) => { try { SetGameMode(gameModeMenuItem.Checked, true); } catch { } };
                trayMenu.Items.Add(gameModeMenuItem);

                trayMenu.Items.Add(new ToolStripSeparator());

                var updateItem = new ToolStripMenuItem("Check for updates");
                updateItem.Click += (s, e) => { try { CheckForUpdates(true); } catch { } };
                trayMenu.Items.Add(updateItem);

                var whatsNewItem = new ToolStripMenuItem("What's New");
                whatsNewItem.Click += (s, e) => { try { ShowFromTray(); ShowWhatsNewCurrent(); } catch { } };
                trayMenu.Items.Add(whatsNewItem);

                updateAutoItem = new ToolStripMenuItem("Check for updates automatically");
                updateAutoItem.CheckOnClick = true;
                try { updateAutoItem.Checked = Settings.AutoUpdateCheck; } catch { }
                updateAutoItem.Click += (s, e) => { try { Settings.AutoUpdateCheck = updateAutoItem.Checked; } catch { } };
                trayMenu.Items.Add(updateAutoItem);

                trayMenu.Items.Add(new ToolStripSeparator());

                // Hint: closing the window now keeps MemBai in
                // the tray — Exit here is the way to quit for real
                // (Ctrl+Q does the same). Disabled, so it can never
                // be clicked by accident.
                var hintItem = new ToolStripMenuItem("Closing the window keeps MemBai in the tray — Exit to quit");
                hintItem.Enabled = false;
                trayMenu.Items.Add(hintItem);

                var exitItem = new ToolStripMenuItem("Exit");
                exitItem.Click += (s, e) => { try { realExit = true; Close(); } catch { } };
                trayMenu.Items.Add(exitItem);

                trayIcon = new NotifyIcon();
                try { trayIcon.Icon = this.Icon; } catch { }
                if (trayIcon.Icon == null)
                {
                    try { trayIcon.Icon = System.Drawing.SystemIcons.Application; } catch { }
                }
                trayIcon.Text = "MemBai — click to open";
                trayIcon.ContextMenuStrip = trayMenu;
                trayIcon.Visible = true;
                trayIcon.MouseClick += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left) return;
                    try { ShowFromTray(); } catch { }
                };
                trayIcon.BalloonTipClicked += (s, e) => { try { ShowFromTray(); } catch { } };
            }
            catch { trayIcon = null; trayMenu = null; }
        }

        public void ShowFromTray()
        {
            try
            {
                Show();
                ShowInTaskbar = true;
                // Restore the state it had before it was minimised:
                // v1.1 always restored to Normal, so a maximised
                // window came back small after a trip to the tray.
                WindowState = wasMaximizedBeforeMin ? FormWindowState.Maximized : FormWindowState.Normal;
                Activate();
                BringToFront();
                ShowWhatsNewOnce();
            }
            catch { }
        }

        private void ShowBalloon(string title, string text)
        {
            try
            {
                if (trayIcon == null) return;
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
            try { Settings.RepairStartupPath(); } catch { }
            try
            {
                if (startInTray)
                {
                    Hide();
                    WindowState = FormWindowState.Minimized;
                    ShowInTaskbar = false;
                }
                else
                {
                    ShowWhatsNewOnce();
                    MaybeAutoUpdateCheck();
                }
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
                // on) instead of the taskbar. Close still quits.
                if (WindowState == FormWindowState.Minimized && Visible && Settings.MinimizeToTray)
                {
                    Hide();
                    ShowInTaskbar = false;
                    if (!trayBalloonShown)
                    {
                        trayBalloonShown = true;
                        ShowBalloon("MemBai", "MemBai is still running here — click the tray icon to open it.");
                    }
                }
            }
            catch { }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Escape)
                {
                    if (cmbThreshold != null && cmbThreshold.DroppedDown) return;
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
                if (!trayBalloonShown)
                {
                    trayBalloonShown = true;
                    ShowBalloon("MemBai", "MemBai is still running here — click the tray icon to open it.");
                }
            }
            catch { }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // CLOSE = HIDE TO TRAY (v1.3.0): the close button, Alt+F4
            // and any plain Close() only hide the window — MemBai
            // keeps running in the tray. Only a real exit (tray
            // Exit, Ctrl+Q, updater, Restart as admin) or Windows
            // shutting down / Task Manager really quits. The
            // realExit flag is the discriminator: the code paths
            // that call Close() for real also set it — CloseReason
            // alone cannot tell them apart (they all arrive here
            // as UserClosing).
            if (!realExit && e.CloseReason != CloseReason.WindowsShutDown &&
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
