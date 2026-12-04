using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MemBai
{
    // Mini Mode (v1.3.0): the tiny gaming window. 340x130, borderless,
    // dark, square corners, always on top (TopMost), draggable by
    // its header area. Just the RAM %, the GB, a Clean button and
    // Expand / tray buttons — small enough to sit in a corner while
    // a game is running.
    //
    // Mini is a second VIEW of the same MainForm, not a second app:
    // it owns no timers, no cleaning engine and no settings of its
    // own. MainForm pushes stats to it every second (RefreshStats),
    // its Clean button calls MainForm.RequestClean(), and it shares
    // the theme and Game Mode state. Esc goes back to the full
    // window; Alt+F4 goes to the tray, same as the main window.
    // Mini never quits the app. Quitting is only via tray Exit,
    // Ctrl+Q, or the full window.
    public class MiniForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        private MainForm main;
        private bool forceClose = false;
        private bool cleaning = false;

        private SquarePanel logoBox;
        private Label logoLetter;
        private Label lblGame;
        private Label lblPct;
        private Label lblGb;
        private Label lblMiniFreed;
        private Button btnMiniClean;
        private Button btnExpand;
        private Button btnTray;

        public MiniForm(MainForm owner)
        {
            main = owner;
            Text = "MemBai Mini";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9);
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(340, 130);
            MinimumSize = new Size(340, 130);
            MaximumSize = new Size(340, 130);
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = true;
            KeyPreview = true;
            try { DoubleBuffered = true; } catch { }
            try { Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Header row: logo, name, Game Mode dot, Expand, tray ----
            logoBox = new SquarePanel();
            logoBox.BackColor = Theme.Accent;
            logoBox.Location = new Point(10, 8);
            logoBox.Size = new Size(28, 28);
            Controls.Add(logoBox);
            logoBox.MouseDown += Drag_MouseDown;

            logoLetter = new Label();
            logoLetter.Text = "M";
            logoLetter.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            logoLetter.ForeColor = Theme.AccentText;
            logoLetter.BackColor = Color.Transparent;
            logoLetter.AutoSize = false;
            logoLetter.TextAlign = ContentAlignment.MiddleCenter;
            logoLetter.Dock = DockStyle.Fill;
            logoBox.Controls.Add(logoLetter);
            logoLetter.MouseDown += Drag_MouseDown;

            var lblTitle = new Label();
            lblTitle.Text = "MemBai";
            lblTitle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(46, 13);
            Controls.Add(lblTitle);
            lblTitle.MouseDown += Drag_MouseDown;

            // Game Mode dot: only visible while Game Mode is on.
            lblGame = new Label();
            lblGame.Text = "🎮 GAME MODE";
            lblGame.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            lblGame.ForeColor = Theme.Green;
            lblGame.AutoSize = true;
            lblGame.Location = new Point(112, 15);
            lblGame.Visible = false;
            Controls.Add(lblGame);
            lblGame.MouseDown += Drag_MouseDown;

            btnExpand = MakeMiniTitleButton("⛶", "Back to full window (Esc)");
            btnExpand.Location = new Point(270, 8);
            btnExpand.Click += (s, e) => { try { main.ShowFullMode(); } catch { } };
            Controls.Add(btnExpand);

            btnTray = MakeMiniTitleButton("—", "Minimise to tray");
            btnTray.Location = new Point(304, 8);
            btnTray.Click += (s, e) => { try { main.HideToTrayFromMini(); } catch { } };
            Controls.Add(btnTray);

            // ---- Big % (left), Clean button (right) ----
            lblPct = new Label();
            lblPct.Text = "—%";
            lblPct.Font = new Font("Segoe UI", 28, FontStyle.Bold);
            lblPct.ForeColor = Theme.Text;
            lblPct.AutoSize = false;
            lblPct.TextAlign = ContentAlignment.MiddleLeft;
            lblPct.Location = new Point(12, 44);
            lblPct.Size = new Size(180, 46);
            Controls.Add(lblPct);
            lblPct.MouseDown += Drag_MouseDown;

            lblGb = new Label();
            lblGb.Text = "— / —";
            lblGb.Font = new Font("Segoe UI", 9);
            lblGb.ForeColor = Theme.Muted;
            lblGb.AutoSize = false;
            lblGb.Location = new Point(14, 92);
            lblGb.Size = new Size(180, 18);
            Controls.Add(lblGb);
            lblGb.MouseDown += Drag_MouseDown;

            btnMiniClean = new Button();
            btnMiniClean.Text = "Clean";
            btnMiniClean.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            btnMiniClean.ForeColor = Theme.AccentText;
            btnMiniClean.BackColor = Theme.Accent;
            btnMiniClean.FlatStyle = FlatStyle.Flat;
            btnMiniClean.FlatAppearance.BorderSize = 0;
            btnMiniClean.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
            btnMiniClean.Cursor = Cursors.Hand;
            btnMiniClean.Location = new Point(228, 48);
            btnMiniClean.Size = new Size(100, 44);
            btnMiniClean.Click += (s, e) =>
            {
                try
                {
                    if (cleaning) return;
                    main.RequestClean();
                }
                catch { }
            };
            Controls.Add(btnMiniClean);

            lblMiniFreed = new Label();
            lblMiniFreed.Text = "";
            lblMiniFreed.Font = new Font("Segoe UI", 9);
            lblMiniFreed.ForeColor = Theme.Accent;
            lblMiniFreed.AutoSize = false;
            lblMiniFreed.TextAlign = ContentAlignment.MiddleCenter;
            lblMiniFreed.Location = new Point(228, 96);
            lblMiniFreed.Size = new Size(100, 16);
            Controls.Add(lblMiniFreed);

            MouseDown += Drag_MouseDown;
            KeyDown += MiniForm_KeyDown;
            FormClosing += MiniForm_FormClosing;
        }

        private Button MakeMiniTitleButton(string text, string toolTipText)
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
            b.Size = new Size(28, 28);
            if (toolTipText == "Minimise to tray")
            {
                b.FlatAppearance.MouseOverBackColor = Theme.Border;
            }
            return b;
        }

        private void Drag_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            catch { }
        }

        private void MiniForm_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Escape || (e.Control && e.KeyCode == Keys.M))
                {
                    e.Handled = true;
                    main.ShowFullMode();
                }
            }
            catch { }
        }

        // Alt+F4 on Mini goes back to the full window — it never
        // quits the app. Only ForceClose (from MainForm closing)
        // really closes it.
        private void MiniForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!forceClose)
            {
                // Closing Mini goes to the tray too (same rule as
                // the main window) — never back to full, never quit.
                e.Cancel = true;
                try { main.HideToTray(); } catch { }
            }
        }

        public void ForceClose()
        {
            forceClose = true;
            try { Close(); } catch { }
        }

        // Called every second by MainForm.RefreshStats.
        public void UpdateStats(int pct, string gbText, bool gameModeOn)
        {
            try
            {
                if (lblPct != null) lblPct.Text = pct + "%";
                if (lblGb != null) lblGb.Text = gbText ?? "";
                if (lblGame != null) lblGame.Visible = gameModeOn;
            }
            catch { }
        }

        public void SetCleaning(bool on)
        {
            try
            {
                cleaning = on;
                if (btnMiniClean != null)
                {
                    btnMiniClean.Enabled = !on;
                    btnMiniClean.Text = on ? "Cleaning…" : "Clean";
                }
            }
            catch { }
        }

        public void SetFreed(string freedText)
        {
            try
            {
                if (lblMiniFreed != null)
                    lblMiniFreed.Text = string.IsNullOrEmpty(freedText) ? "" : "Freed " + freedText;
            }
            catch { }
        }

        public void ApplyTheme()
        {
            try
            {
                if (logoBox != null) logoBox.BackColor = Theme.Accent;
                if (logoLetter != null) logoLetter.ForeColor = Theme.AccentText;
                if (btnMiniClean != null)
                {
                    btnMiniClean.BackColor = Theme.Accent;
                    btnMiniClean.ForeColor = Theme.AccentText;
                    btnMiniClean.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
                }
                if (lblMiniFreed != null) lblMiniFreed.ForeColor = Theme.Accent;
                Invalidate();
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            try
            {
                using (Pen pen = new Pen(Theme.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
            catch { }
        }
    }
}
