using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MemBai
{
    // MemBai v1.1 (WinForms) — the main window. Dark theme, green
    // accent, same dashboard as the WinUI version: big RAM gauge on
    // the left, Used / Free / Standby / Cached cards and a live
    // 60-second graph on the right, toggles along the bottom.
    //
    // v1.1 fixes (from Cedric's screenshot of v1.0):
    //   - SQUARE corners everywhere — RoundedPanel is gone.
    //   - The top Used/Free cards were half cut off: the old layout
    //     mixed a TableLayoutPanel + Dock Fill inside the right
    //     panel with fixed inner Y positions, so the first row
    //     overflowed its cell at Cedric's window size. v1.1 lays
    //     out EVERYTHING with explicit bounds computed from
    //     ClientSize in one LayoutAll() method — header 56px,
    //     bottom bar 64px, stat cards 64px tall with title at
    //     Y=8, value at Y=28, bar at Y=56 (all inside the card),
    //     graph below them. Layout math is checked in
    //     LayoutAll(): nothing overlaps, nothing is cut off.
    //   - The graph was empty on first paint (it returned early
    //     with <2 samples). GraphPanel now draws from 0 samples.
    //
    // The Clean button runs Super Clean: two passes over working
    // sets, file cache, modified list and standby list. The standby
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

        private MemoryCleaner.MemoryStats latestStats = null;
        private List<double> history = new List<double>();
        private double targetPct = 0;
        private double displayedPct = 0;

        private Timer refreshTimer;
        private Timer animTimer;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;

        private Panel header;
        private Panel bottom;
        private Panel main;
        private Panel rightPanel;
        private SquarePanel leftCard;
        private SquarePanel optionsCard;
        private SquarePanel graphCard;
        private Label lblVer;
        private Label lblOver;

        private GaugePanel gauge;
        private GraphPanel graph;
        private Button btnClean;
        private Button btnAdmin;
        private Label lblFreed;
        private Label lblLastCleaned;
        private Label lblAdmin;
        private Label lblGraph;
        private Label lblUsed;
        private Label lblFree;
        private Label lblStandby;
        private Label lblCached;
        private SquarePanel cardUsed;
        private SquarePanel cardFree;
        private SquarePanel cardStandby;
        private SquarePanel cardCached;
        private Label lblLivePct;
        private Label lblStatus;
        private CheckBox chkAutoClean;
        private ComboBox cmbThreshold;
        private CheckBox chkTray;
        private CheckBox chkStartup;
        private CheckBox chkWs;
        private CheckBox chkStandby;
        private CheckBox chkModified;
        private CheckBox chkCache;

        public MainForm(bool startInTray)
        {
            this.startInTray = startInTray;
            Text = "MemBai — Memory Cleaner";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9);
            try { DoubleBuffered = true; } catch { }
            MinimumSize = new Size(860, 670);
            StartPosition = FormStartPosition.Manual;
            try { this.Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Restore the saved window size and position — but only
            // if the saved rectangle is actually on a screen now.
            // (v1.0 restored it blindly, so a changed monitor setup
            // could put the window off-screen with no way to get it
            // back.) If it is off-screen, open centred instead.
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
                    Size = new Size(880, 680);
                    StartPosition = FormStartPosition.CenterScreen;
                }
            }
            catch { Size = new Size(880, 680); StartPosition = FormStartPosition.CenterScreen; }

            BuildUI();
            ApplyAdminState();
            LoadSettingsToUI();

            FormClosing += MainForm_FormClosing;
            Resize += MainForm_Resize;
            Load += MainForm_Load;

            refreshTimer = new Timer();
            refreshTimer.Interval = 1000;
            refreshTimer.Tick += RefreshTimer_Tick;
            refreshTimer.Start();

            animTimer = new Timer();
            animTimer.Interval = 50;
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();

            RefreshStats();
        }

        // WS_EX_COMPOSITED: Windows double-buffers the whole window
        // through the GPU-backed desktop compositor (DWM), so every
        // paint is flicker-free — the same trick as the GamesBai
        // WinForms launcher.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                return cp;
            }
        }

        private void BuildUI()
        {
            // ---- Header (56px, top) ----
            header = new Panel();
            header.Height = 56;
            header.BackColor = Theme.Bg;
            Controls.Add(header);

            var logoBox = new SquarePanel();
            logoBox.BackColor = Theme.Green;
            logoBox.Location = new Point(16, 10);
            logoBox.Size = new Size(36, 36);
            header.Controls.Add(logoBox);
            var logoLetter = new Label();
            logoLetter.Text = "M";
            logoLetter.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            logoLetter.ForeColor = Color.White;
            logoLetter.BackColor = Color.Transparent;
            logoLetter.AutoSize = false;
            logoLetter.TextAlign = ContentAlignment.MiddleCenter;
            logoLetter.Dock = DockStyle.Fill;
            logoBox.Controls.Add(logoLetter);

            var lblTitle = new Label();
            lblTitle.Text = "MemBai";
            lblTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(62, 7);
            header.Controls.Add(lblTitle);

            var lblSub = new Label();
            lblSub.Text = "Memory Cleaner  •  WinForms";
            lblSub.Font = new Font("Segoe UI", 9);
            lblSub.ForeColor = Theme.Muted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(64, 33);
            header.Controls.Add(lblSub);

            lblVer = new Label();
            lblVer.Text = "v1.1";
            lblVer.Font = new Font("Segoe UI", 9);
            lblVer.ForeColor = Theme.Muted;
            lblVer.AutoSize = true;
            header.Controls.Add(lblVer);

            // ---- Bottom bar (64px, bottom) ----
            bottom = new Panel();
            bottom.Height = 64;
            bottom.BackColor = Theme.Bg;
            Controls.Add(bottom);

            chkAutoClean = new CheckBox();
            chkAutoClean.Text = "Auto-clean";
            chkAutoClean.ForeColor = Theme.Text;
            chkAutoClean.AutoSize = true;
            chkAutoClean.CheckedChanged += (s, e) => { try { Settings.AutoClean = chkAutoClean.Checked; } catch { } };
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

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.ForeColor = Theme.Muted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 40);
            bottom.Controls.Add(lblStatus);

            // ---- Main area (explicit bounds, set in LayoutAll) ----
            main = new Panel();
            main.BackColor = Theme.Bg;
            Controls.Add(main);

            leftCard = new SquarePanel();
            leftCard.BackColor = Theme.Card;
            main.Controls.Add(leftCard);

            rightPanel = new Panel();
            rightPanel.BackColor = Theme.Bg;
            main.Controls.Add(rightPanel);

            // Stat cards: plain square panels, explicit bounds in
            // LayoutAll. Each card is 64px tall: title Y=8, value
            // Y=28 (15pt bold, ~25px tall, ends 53), bar Y=56..61
            // — everything inside the 64px card, nothing clipped.
            cardUsed = MakeStatCard("USED", out lblUsed);
            cardFree = MakeStatCard("FREE", out lblFree);
            cardStandby = MakeStatCard("STANDBY", out lblStandby);
            cardCached = MakeStatCard("CACHED", out lblCached);
            rightPanel.Controls.Add(cardUsed);
            rightPanel.Controls.Add(cardFree);
            rightPanel.Controls.Add(cardStandby);
            rightPanel.Controls.Add(cardCached);

            graphCard = new SquarePanel();
            graphCard.BackColor = Theme.Card;
            rightPanel.Controls.Add(graphCard);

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

            btnClean = new Button();
            btnClean.Text = "Super Clean";
            btnClean.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            btnClean.ForeColor = Color.White;
            btnClean.BackColor = Theme.Green;
            btnClean.FlatStyle = FlatStyle.Flat;
            btnClean.FlatAppearance.BorderSize = 0;
            btnClean.FlatAppearance.MouseOverBackColor = Theme.GreenDark;
            btnClean.Cursor = Cursors.Hand;
            btnClean.Click += (s, e) => { DoClean(false); };
            leftCard.Controls.Add(btnClean);

            lblFreed = new Label();
            lblFreed.Name = "lblFreed";
            lblFreed.Text = "Freed —";
            lblFreed.Font = new Font("Segoe UI", 17, FontStyle.Bold);
            lblFreed.ForeColor = Theme.Green;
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
            btnAdmin.ForeColor = Theme.Green;
            btnAdmin.BackColor = Theme.Card2;
            btnAdmin.FlatStyle = FlatStyle.Flat;
            btnAdmin.FlatAppearance.BorderSize = 1;
            btnAdmin.FlatAppearance.BorderColor = Theme.Green;
            btnAdmin.Cursor = Cursors.Hand;
            btnAdmin.Click += (s, e) =>
            {
                try
                {
                    if (MemoryCleaner.RestartAsAdmin())
                    {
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

            var lblOpt = new Label();
            lblOpt.Text = "Super Clean includes:";
            lblOpt.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            lblOpt.ForeColor = Theme.Text;
            lblOpt.AutoSize = true;
            lblOpt.Location = new Point(12, 8);
            optionsCard.Controls.Add(lblOpt);

            chkWs = MakeOptionCheck(optionsCard, "Working sets", 12, 30);
            chkWs.CheckedChanged += (s, e) => { try { Settings.CleanWorkingSets = chkWs.Checked; } catch { } };
            chkStandby = MakeOptionCheck(optionsCard, "Standby list", 150, 30);
            chkStandby.CheckedChanged += (s, e) => { try { Settings.CleanStandby = chkStandby.Checked; } catch { } };
            chkModified = MakeOptionCheck(optionsCard, "Modified list", 12, 54);
            chkModified.CheckedChanged += (s, e) => { try { Settings.CleanModified = chkModified.Checked; } catch { } };
            chkCache = MakeOptionCheck(optionsCard, "File cache", 150, 54);
            chkCache.CheckedChanged += (s, e) => { try { Settings.CleanFileCache = chkCache.Checked; } catch { } };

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
        // Returns the card; the value label comes out so the timer
        // can update it. Bounds are set in LayoutAll — the card is
        // 64px tall and title/value/bar all fit inside it.
        private SquarePanel MakeStatCard(string title, out Label valueLabel)
        {
            var card = new SquarePanel();
            card.BackColor = Theme.Card;

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9);
            lblTitle.ForeColor = Theme.Muted;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(12, 8);
            card.Controls.Add(lblTitle);

            valueLabel = new Label();
            valueLabel.Text = "—";
            valueLabel.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            valueLabel.ForeColor = Theme.Text;
            valueLabel.AutoSize = true;
            valueLabel.Location = new Point(12, 28);
            card.Controls.Add(valueLabel);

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
        // Default form 880x680 -> client ~864x641:
        //   header 0..56, bottom 577..641, main 56..577 (521 high)
        //   leftCard  (12,12,300,497)   rightPanel (324,12,528,497)
        //   stat cards 64 high, two rows at Y=0 and Y=72 (136 total)
        //   graphCard Y=148..497 (349 high), graph inside (12,36,504,297)
        //   left column: gauge 28..198, button 206..250, freed 256,
        //   last-cleaned 286, admin note 308..342, admin button
        //   344..374, options card bottom-anchored at Height-94.
        // MinimumSize (860,670) keeps the left column stack from
        // ever overlapping: it needs leftCard >= 478 high.
        private void LayoutAll()
        {
            if (header == null || main == null) return;
            int cw = ClientSize.Width;
            int ch = ClientSize.Height;
            if (cw < 100 || ch < 100) return;

            header.Bounds = new Rectangle(0, 0, cw, 56);
            bottom.Bounds = new Rectangle(0, ch - 64, cw, 64);
            main.Bounds = new Rectangle(0, 56, cw, ch - 120);

            // Version label: right-aligned in the header.
            lblVer.Location = new Point(cw - 48, 18);

            leftCard.Bounds = new Rectangle(12, 12, 300, main.Height - 24);
            rightPanel.Bounds = new Rectangle(324, 12, cw - 336, main.Height - 24);

            int rw = rightPanel.Width;
            int half = (rw - 12) / 2;
            cardUsed.Bounds = new Rectangle(0, 0, half, 64);
            cardFree.Bounds = new Rectangle(half + 12, 0, half, 64);
            cardStandby.Bounds = new Rectangle(0, 72, half, 64);
            cardCached.Bounds = new Rectangle(half + 12, 72, half, 64);

            graphCard.Bounds = new Rectangle(0, 148, rw, rightPanel.Height - 148);
            // Live % top-right of the graph card, same baseline as
            // the "LIVE — LAST 60 SEC" title (both at Y=9..10).
            int liveW = lblLivePct.PreferredWidth;
            lblLivePct.Location = new Point(graphCard.Width - 14 - liveW, 9);
            graph.Bounds = new Rectangle(12, 36, graphCard.Width - 24, graphCard.Height - 52);

            LayoutLeft();
            LayoutBottom();
        }

        private void LayoutLeft()
        {
            if (leftCard == null || gauge == null) return;
            int w = leftCard.Width;
            int h = leftCard.Height;
            int cx = w / 2;
            // The left column stack needs 478px at full size
            // (gauge 170 + button + labels + admin button +
            // options card). On a shorter window, shrink the gauge
            // (down to 110px) and shift everything below it up by
            // the same amount, so the options card — anchored to
            // the card's bottom — can never overlap the admin
            // button or run past the card's bottom edge. (v1.0
            // fixed the options card at Y=384, so on Cedric's
            // 635px-tall window it ran 14px past the card.)
            int shrink = 0;
            if (h < 478) shrink = Math.Min(60, 478 - h);
            int gaugeSize = 170 - shrink;
            foreach (Control c in leftCard.Controls)
            {
                if (c.Name == "lblGaugeTitle") { c.Location = new Point(0, 10); c.Size = new Size(w, 16); }
                else if (c.Name == "lblFreed") { c.Location = new Point(0, 256 - shrink); c.Size = new Size(w, 28); }
                else if (c.Name == "lblLastCleaned") { c.Location = new Point(0, 286 - shrink); c.Size = new Size(w, 16); }
                else if (c.Name == "lblAdmin") { c.Location = new Point(16, 308 - shrink); c.Size = new Size(w - 32, 34); }
            }
            gauge.Location = new Point(cx - gaugeSize / 2, 28);
            gauge.Size = new Size(gaugeSize, gaugeSize);
            btnClean.Location = new Point(20, 206 - shrink);
            btnClean.Size = new Size(w - 40, 44);
            btnAdmin.Location = new Point(20, 344 - shrink);
            btnAdmin.Size = new Size(w - 40, 30);
            optionsCard.Location = new Point(12, h - 94);
            optionsCard.Size = new Size(w - 24, 82);
        }

        // Bottom bar: all controls share one vertical centre (Y=21
        // in the 64px bar), so Auto-clean / "when over" / dropdown /
        // Minimize to tray / Start with Windows sit on one line.
        // "Ready" status is on its own line below, left-aligned.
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
            lblStatus.Location = new Point(16, 40);
        }

        private void LoadSettingsToUI()
        {
            try { chkAutoClean.Checked = Settings.AutoClean; } catch { }
            try { cmbThreshold.SelectedIndex = Settings.Threshold == 70 ? 0 : Settings.Threshold == 90 ? 2 : 1; } catch { }
            try { chkTray.Checked = Settings.MinimizeToTray; } catch { }
            try { chkStartup.Checked = Settings.StartWithWindows; } catch { }
            try { chkWs.Checked = Settings.CleanWorkingSets; } catch { }
            try { chkStandby.Checked = Settings.CleanStandby; } catch { }
            try { chkModified.Checked = Settings.CleanModified; } catch { }
            try { chkCache.Checked = Settings.CleanFileCache; } catch { }
            try
            {
                if (!string.IsNullOrEmpty(Settings.LastCleaned))
                    lblLastCleaned.Text = Settings.LastCleaned;
            }
            catch { }
        }

        private void ApplyAdminState()
        {
            try
            {
                if (MemoryCleaner.IsAdmin)
                {
                    lblAdmin.ForeColor = Theme.Green;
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
                if (!cleaning && Settings.AutoClean && latestStats != null &&
                    latestStats.UsedPercent >= Settings.Threshold &&
                    (DateTime.Now - lastAutoClean).TotalSeconds > 60)
                {
                    lastAutoClean = DateTime.Now;
                    DoClean(true);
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

            lblUsed.Text = MemoryCleaner.FormatGB(stats.UsedBytes);
            lblFree.Text = MemoryCleaner.FormatGB(stats.AvailableBytes);
            lblStandby.Text = stats.StandbyBytes.HasValue ? MemoryCleaner.FormatGB(stats.StandbyBytes.Value) : "—";
            lblCached.Text = MemoryCleaner.FormatGB(stats.CachedBytes);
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
            SetBar(lblStandby, stats.StandbyBytes.HasValue && stats.TotalBytes > 0 ? (double)stats.StandbyBytes.Value / stats.TotalBytes : 0, Theme.Green);
            SetBar(lblCached, stats.TotalBytes > 0 ? (double)stats.CachedBytes / stats.TotalBytes : 0, Theme.Muted);

            history.Add(stats.UsedPercent);
            while (history.Count > 60) history.RemoveAt(0);
            graph.History = history;
            graph.Invalidate();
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
        // freezes. The button shows "Cleaning…" while it runs, then
        // the freed amount is shown BIG — in the status line, in the
        // big "Freed X.XX GB" label, and in a tray balloon.
        private async void DoClean(bool fromAuto)
        {
            if (cleaning) return;
            cleaning = true;
            try { btnClean.Enabled = false; } catch { }
            try { btnClean.Text = "Cleaning…"; } catch { }
            try { lblStatus.Text = "Super Clean running…"; } catch { }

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
                result = await Task.Run(() => MemoryCleaner.Clean(opts));
            }
            catch (Exception ex)
            {
                Program.LogStartup("DoClean failed: " + ex.ToString());
                result = new MemoryCleaner.CleanResult();
            }

            cleaning = false;
            try { btnClean.Enabled = true; } catch { }
            try { btnClean.Text = "Super Clean"; } catch { }

            try { RefreshStats(); } catch { }

            string freed = MemoryCleaner.FormatFreedGB(result.FreedBytes);
            try
            {
                lblFreed.Text = "Freed " + freed;
                lblFreed.ForeColor = Theme.Green;
            }
            catch { }
            try
            {
                string line = "Last cleaned: " + DateTime.Now.ToString("HH:mm") + "  •  Freed " + freed;
                lblLastCleaned.Text = line;
                Settings.LastCleaned = line;
            }
            catch { }
            try
            {
                if (!string.IsNullOrEmpty(result.Note))
                {
                    lblStatus.Text = result.Note;
                }
                else if (result.StandbyAttempted && !result.StandbyPurged && opts.Standby)
                {
                    lblStatus.Text = "Super Clean done — freed " + freed + ". Standby purge did not run; try Run as administrator.";
                }
                else
                {
                    lblStatus.Text = "Super Clean done — freed " + freed + ".";
                }
            }
            catch { }

            ShowBalloon("MemBai — Super Clean", "Freed " + freed + " of memory.");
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

                var cleanItem = new ToolStripMenuItem("Clean Now (Super Clean)");
                cleanItem.Click += (s, e) => { try { ShowFromTray(); DoClean(false); } catch { } };
                trayMenu.Items.Add(cleanItem);

                trayMenu.Items.Add(new ToolStripSeparator());

                var exitItem = new ToolStripMenuItem("Exit");
                exitItem.Click += (s, e) => { try { Close(); } catch { } };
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
                WindowState = FormWindowState.Normal;
                Activate();
                BringToFront();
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
            try
            {
                if (startInTray)
                {
                    Hide();
                    WindowState = FormWindowState.Minimized;
                    ShowInTaskbar = false;
                }
            }
            catch { }
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            try { LayoutAll(); } catch { }
            try
            {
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

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Stop the timers first, so a closed window cannot keep
            // firing and touching disposed controls.
            try { if (refreshTimer != null) refreshTimer.Stop(); } catch { }
            try { if (animTimer != null) animTimer.Stop(); } catch { }

            // Save window size and position for the next start.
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
        }
    }
}
