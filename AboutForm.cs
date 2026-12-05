using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RamBai
{
    // "About RamBai" window (v1.5.1): opened by clicking the green
    // R logo in the header, the version label, or "About RamBai"
    // in the tray menu. Dark, square corners like the rest of the
    // app — no white Windows title bar, the same 44px dark header
    // with a square close button. Shows who made the app
    // (leebayouk & STVET) and how it was made. The version shown
    // always comes from Program.AppVersionDisplay, never a
    // hardcoded string, so it can never go stale.
    public class AboutForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        public AboutForm()
        {
            Text = "About RamBai";
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(480, 572);
            MinimumSize = new Size(480, 572);
            MaximumSize = new Size(480, 572);
            ShowInTaskbar = false;
            KeyPreview = true;
            try { DoubleBuffered = true; } catch { }
            try { Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Dark header (44px) with drag + square close button ----
            Panel header = new Panel();
            header.BackColor = Ui.Bg;
            header.Bounds = new Rectangle(0, 0, 480, 44);
            Controls.Add(header);
            header.MouseDown += Header_MouseDown;

            var lblTitle = new Label();
            lblTitle.Text = "About RamBai";
            lblTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblTitle.ForeColor = Ui.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(14, 11);
            header.Controls.Add(lblTitle);
            lblTitle.MouseDown += Header_MouseDown;

            var btnX = new Button();
            btnX.Text = "✕";
            btnX.Font = new Font("Segoe UI", 11);
            btnX.ForeColor = Color.White;
            btnX.BackColor = Ui.Bg;
            btnX.FlatStyle = FlatStyle.Flat;
            btnX.FlatAppearance.BorderSize = 0;
            btnX.FlatAppearance.MouseOverBackColor = Ui.Red;
            btnX.FlatAppearance.MouseDownBackColor = Ui.Red;
            btnX.Size = new Size(44, 44);
            btnX.Location = new Point(436, 0);
            btnX.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            header.Controls.Add(btnX);

            // ---- Big green R logo, centred ----
            var logoBox = new SquarePanel();
            logoBox.BackColor = Ui.Accent;
            logoBox.Bounds = new Rectangle(212, 60, 56, 56);
            Controls.Add(logoBox);
            var logoLetter = new Label();
            logoLetter.Text = "R";
            logoLetter.Font = new Font("Segoe UI", 28, FontStyle.Bold);
            logoLetter.ForeColor = Ui.AccentText;
            logoLetter.BackColor = Color.Transparent;
            logoLetter.AutoSize = false;
            logoLetter.TextAlign = ContentAlignment.MiddleCenter;
            logoLetter.Dock = DockStyle.Fill;
            logoBox.Controls.Add(logoLetter);

            // ---- Name, version, tagline — all centred ----
            AddCentredLabel("RamBai", new Font("Segoe UI", 20, FontStyle.Bold), Ui.Text, 124, 32);
            AddCentredLabel(Program.AppVersionDisplay, new Font("Segoe UI", 10), Ui.Muted, 156, 18);
            AddCentredLabel("Free Your RAM in One Click!", new Font("Segoe UI", 10), Ui.Accent, 176, 18);

            // ---- Divider ----
            var divider = new Panel();
            divider.BackColor = Ui.Border;
            divider.Bounds = new Rectangle(40, 204, 400, 1);
            Controls.Add(divider);

            // ---- Created by leebayouk & STVET ----
            AddCentredLabel("Created by", new Font("Segoe UI", 9), Ui.Muted, 216, 16);
            AddCentredLabel("leebayouk & STVET", new Font("Segoe UI", 15, FontStyle.Bold), Ui.Accent, 234, 28);

            // ---- How it was made ----
            var lblHow = new Label();
            lblHow.Text = "How it was made";
            lblHow.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblHow.ForeColor = Ui.Text;
            lblHow.AutoSize = true;
            lblHow.Location = new Point(40, 272);
            Controls.Add(lblHow);

            var lblBody = new Label();
            lblBody.Text = "Built in WinForms with .NET Framework 4.8 — one small exe, about 130 KB, nothing to install.\r\n" +
                "A real memory engine: it trims working sets, clears the file cache, and flushes the standby and modified lists.\r\n" +
                "Clean Profiles let you pick Light, Standard or Super Clean, and Game Mode cleans once, then pauses auto-clean while a game is fullscreen.\r\n" +
                "A live RAM gauge and 60-second graph, top memory hogs, clean history, minimize to tray, and automatic updates from GitHub Releases.";
            lblBody.Font = new Font("Segoe UI", 10);
            lblBody.ForeColor = Ui.Text;
            lblBody.AutoSize = false;
            // 4 lines of text, each wrapping to 2-3 lines at 10pt in
            // 400px — 10 lines total, ~160px, so the label is 160px
            // tall and nothing below it can overlap it. (Measured
            // with a word-wrap check: 2+2+3+3 lines. A 128px label
            // would have clipped the last two lines.)
            lblBody.Bounds = new Rectangle(40, 296, 400, 160);
            Controls.Add(lblBody);

            // ---- Project link ----
            var lnkRepo = new LinkLabel();
            lnkRepo.Text = "github.com/leebayouk/RamBai";
            lnkRepo.Font = new Font("Segoe UI", 10);
            lnkRepo.LinkColor = Ui.Accent;
            lnkRepo.ActiveLinkColor = Ui.AccentDark;
            lnkRepo.VisitedLinkColor = Ui.Accent;
            lnkRepo.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkRepo.AutoSize = true;
            lnkRepo.Location = new Point((480 - lnkRepo.PreferredWidth) / 2, 472);
            lnkRepo.LinkClicked += (s, e) =>
            {
                try { Process.Start("https://github.com/leebayouk/RamBai"); } catch { }
            };
            Controls.Add(lnkRepo);

            AddCentredLabel("Thank you for using RamBai!", new Font("Segoe UI", 10), Ui.Muted, 498, 18);

            // ---- Close button, centred at the bottom ----
            var btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnClose.ForeColor = Ui.AccentText;
            btnClose.BackColor = Ui.Accent;
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Ui.AccentDark;
            btnClose.Size = new Size(100, 36);
            btnClose.Location = new Point(190, 524);
            btnClose.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnClose);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };
        }

        private void AddCentredLabel(string text, Font font, Color color, int y, int height)
        {
            var lbl = new Label();
            lbl.Text = text;
            // v1.5.6: UseMnemonic = false — a Label treats "&"
            // as a mnemonic prefix by default and hides it, so
            // "leebayouk & STVET" showed as "leebayouk STVET"
            // on the user's PC. With mnemonics off the "&"
            // is drawn as a normal character.
            lbl.UseMnemonic = false;
            lbl.Font = font;
            lbl.ForeColor = color;
            lbl.BackColor = Color.Transparent;
            lbl.AutoSize = false;
            lbl.Bounds = new Rectangle(0, y, 480, height);
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(lbl);
        }

        private void Header_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            try
            {
                using (Pen pen = new Pen(Ui.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
            catch { }
        }
    }
}
