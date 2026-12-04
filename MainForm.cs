using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MemBai
{
    // MemBai v1.0 (WinForms) — the main window. Dark theme, green
    // accent, same dashboard as the WinUI version: big RAM gauge on
    // the left, Used / Free / Standby / Cached cards and a live
    // 60-second graph on the right, toggles along the bottom.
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

        private GaugePanel gauge;
        private GraphPanel graph;
        private Button btnClean;
        private Button btnAdmin;
        private Label lblFreed;
        private Label lblLastCleaned;
        private Label lblAdmin;
        private Label lblUsed;
        private Label lblFree;
        private Label lblStandby;
        private Label lblCached;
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
        private RoundedPanel leftCard;
        private RoundedPanel optionsCard;

        public MainForm(bool startInTray)
        {
            this.startInTray = startInTray;
            Text = "MemBai — Memory Cleaner";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9);
            try { DoubleBuffered = true; } catch { }
            MinimumSize = new Size(860, 540);
            StartPosition = FormStartPosition.Manual;
            try { this.Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Restore the saved window size and position.
            try
            {
                Size = new Size(Settings.WinW, Settings.WinH);
                if (Settings.WinX >= 0 && Settings.WinY >= 0)
                {
                    Location = new Point(Settings.WinX, Settings.WinY);
                    if (Settings.WinMax) WindowState = FormWindowState.Maximized;
                }
                else
                {
                    StartPosition = FormStartPosition.CenterScreen;
                }
            }
            catch { Size = new Size(880, 640); StartPosition = FormStartPosition.CenterScreen; }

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
            // ---- Header ----
            var header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 56;
            header.BackColor = Theme.Bg;
            Controls.Add(header);

            var logoBox = new RoundedPanel();
            logoBox.CornerRadius = 10;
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

            var lblVer = new Label();
            lblVer.Text = "v1.0";
            lblVer.Font = new Font("Segoe UI", 9);
            lblVer.ForeColor = Theme.Muted;
            lblVer.AutoSize = true;
            lblVer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblVer.Location = new Point(Width - 60, 20);
            header.Controls.Add(lblVer);

            // ---- Bottom bar ----
            var bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 64;
            bottom.BackColor = Theme.Bg;
            Controls.Add(bottom);

            chkAutoClean = new CheckBox();
            chkAutoClean.Text = "Auto-clean";
            chkAutoClean.ForeColor = Theme.Text;
            chkAutoClean.AutoSize = true;
            chkAutoClean.Location = new Point(16, 10);
            chkAutoClean.CheckedChanged += (s, e) => { try { Settings.AutoClean = chkAutoClean.Checked; } catch { } };
            bottom.Controls.Add(chkAutoClean);

            var lblOver = new Label();
            lblOver.Text = "when over";
            lblOver.ForeColor = Theme.Muted;
            lblOver.AutoSize = true;
            lblOver.Location = new Point(108, 12);
            bottom.Controls.Add(lblOver);

            cmbThreshold = new ComboBox();
            cmbThreshold.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbThreshold.Items.AddRange(new object[] { "70%", "80%", "90%" });
            cmbThreshold.SelectedIndex = 1;
            cmbThreshold.Width = 64;
            cmbThreshold.Location = new Point(172, 8);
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
            chkTray.Location = new Point(256, 10);
            chkTray.CheckedChanged += (s, e) => { try { Settings.MinimizeToTray = chkTray.Checked; } catch { } };
            bottom.Controls.Add(chkTray);

            chkStartup = new CheckBox();
            chkStartup.Text = "Start with Windows";
            chkStartup.ForeColor = Theme.Text;
            chkStartup.AutoSize = true;
            chkStartup.Location = new Point(392, 10);
            chkStartup.CheckedChanged += (s, e) => { try { Settings.StartWithWindows = chkStartup.Checked; } catch { } };
            bottom.Controls.Add(chkStartup);

            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.ForeColor = Theme.Muted;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 38);
            bottom.Controls.Add(lblStatus);

            // ---- Main area ----
            var main = new Panel();
            main.Dock = DockStyle.Fill;
            main.BackColor = Theme.Bg;
            main.Padding = new Padding(12);
            Controls.Add(main);

            leftCard = new RoundedPanel();
            leftCard.BackColor = Theme.Card;
            leftCard.Location = new Point(12, 12);
            leftCard.Size = new Size(300, 460);
            leftCard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            main.Controls.Add(leftCard);
            leftCard.Resize += (s, e) => LayoutLeft();

            var rightPanel = new Panel();
            rightPanel.BackColor = Theme.Bg;
            rightPanel.Location = new Point(324, 12);
            rightPanel.Size = new Size(520, 460);
            rightPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            main.Controls.Add(rightPanel);

            var statsTable = new TableLayoutPanel();
            statsTable.ColumnCount = 2;
            statsTable.RowCount = 2;
            statsTable.Dock = DockStyle.Top;
            statsTable.Height = 132;
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            statsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            statsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            rightPanel.Controls.Add(statsTable);

            lblUsed = MakeStatCard(statsTable, "USED", 0, 0);
            lblFree = MakeStatCard(statsTable, "FREE", 1, 0);
            lblStandby = MakeStatCard(statsTable, "STANDBY", 0, 1);
            lblCached = MakeStatCard(statsTable, "CACHED", 1, 1);

            var graphCard = new RoundedPanel();
            graphCard.BackColor = Theme.Card;
            graphCard.Dock = DockStyle.Fill;
            graphCard.Location = new Point(0, 144);
            rightPanel.Controls.Add(graphCard);

            var lblGraph = new Label();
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
            lblLivePct.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblLivePct.Location = new Point(graphCard.Width - 60, 9);
            graphCard.Controls.Add(lblLivePct);

            graph = new GraphPanel();
            graph.BackColor = Theme.Card;
            graph.Location = new Point(10, 36);
            graph.Size = new Size(300, 120);
            graph.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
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

            optionsCard = new RoundedPanel();
            optionsCard.CornerRadius = 12;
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
            LayoutLeft();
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

        // One stat card: a rounded panel with a small title and a
        // big value. Returns the value label so the timer can update it.
        private Label MakeStatCard(TableLayoutPanel table, string title, int col, int row)
        {
            var card = new RoundedPanel();
            card.BackColor = Theme.Card;
            card.Margin = new Padding(0, 0, 8, 8);
            card.Dock = DockStyle.Fill;
            table.Controls.Add(card, col, row);

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9);
            lblTitle.ForeColor = Theme.Muted;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(12, 10);
            card.Controls.Add(lblTitle);

            var lblValue = new Label();
            lblValue.Text = "—";
            lblValue.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            lblValue.ForeColor = Theme.Text;
            lblValue.AutoSize = true;
            lblValue.Location = new Point(12, 30);
            card.Controls.Add(lblValue);

            var bar = new Panel();
            bar.Name = "bar";
            bar.BackColor = Theme.Border;
            bar.Location = new Point(12, 58);
            bar.Size = new Size(80, 5);
            card.Controls.Add(bar);
            return lblValue;
        }

        private void LayoutLeft()
        {
            if (leftCard == null || gauge == null) return;
            int w = leftCard.Width;
            int cx = w / 2;
            foreach (Control c in leftCard.Controls)
            {
                if (c.Name == "lblGaugeTitle") { c.Location = new Point(0, 10); c.Size = new Size(w, 16); }
                else if (c.Name == "lblFreed") { c.Location = new Point(0, 256); c.Size = new Size(w, 28); }
                else if (c.Name == "lblLastCleaned") { c.Location = new Point(0, 286); c.Size = new Size(w, 16); }
                else if (c.Name == "lblAdmin") { c.Location = new Point(16, 308); c.Size = new Size(w - 32, 34); }
            }
            gauge.Location = new Point(cx - 85, 28);
            gauge.Size = new Size(170, 170);
            btnClean.Location = new Point(20, 206);
            btnClean.Size = new Size(w - 40, 44);
            btnAdmin.Location = new Point(20, 344);
            btnAdmin.Size = new Size(w - 40, 30);
            optionsCard.Location = new Point(12, 384);
            optionsCard.Size = new Size(w - 24, 82);
            _ = cx;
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
            try
            {
                if (lblLivePct != null && lblLivePct.Parent != null)
                    lblLivePct.Location = new Point(lblLivePct.Parent.Width - 64, 9);
            }
            catch { }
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
