using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RamBai
{
    // "Super Clean warning" dialog (v1.5.16): shown once, before a
    // MANUAL Super Clean starts, because Super Clean is aggressive
    // — it trims working sets, clears the file cache and purges the
    // standby list, and the PC can freeze or stutter for a few
    // seconds while it runs. Same dark square style as the rest of
    // the app (Bg #1E1E1E, Card #252525, green #22C55E, square
    // corners, 44px dark header with a square close button).
    //
    //   - "Clean anyway" (DialogResult.OK) runs the clean.
    //   - "Cancel", Esc or X (DialogResult.Cancel) aborts it —
    //     nothing is cleaned, no history is written, the
    //     60-second cool-down never starts.
    //   - "Don't show this again" (DontShowAgain) is saved to
    //     Registry HKCU\Software\RamBai only when the user
    //     clicks "Clean anyway" — cancelling changes nothing.
    //     There is no settings screen to turn it back on; delete
    //     the SuperCleanWarningDismissed value to see it again.
    //
    // Only the main window's Clean button shows this dialog.
    // Light / Standard never show it, and auto-clean and Game
    // Mode's clean-on-turn-on never show it either (a popup
    // while gaming would be wrong) — they call DoClean directly.
    public class SuperCleanWarningForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        private CheckBox chkDontShow;

        public bool DontShowAgain
        {
            get { try { return chkDontShow != null && chkDontShow.Checked; } catch { return false; } }
        }

        public SuperCleanWarningForm()
        {
            Text = "Super Clean warning";
            BackColor = Ui.Bg;
            ForeColor = Ui.Text;
            Font = new Font("Segoe UI", 9);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(480, 300);
            MinimumSize = new Size(480, 300);
            MaximumSize = new Size(480, 300);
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
            lblTitle.Text = "Super Clean warning";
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

            // ---- Orange warning mark: a painted circle with "!" ----
            // (Painted, not an emoji — it renders the same on every
            // Windows 10 machine.)
            Panel warnMark = new Panel();
            warnMark.BackColor = Ui.Bg;
            warnMark.Bounds = new Rectangle(20, 64, 48, 48);
            warnMark.Paint += (s, e) =>
            {
                try
                {
                    using (Brush b = new SolidBrush(Ui.Orange))
                    {
                        e.Graphics.FillEllipse(b, 2, 2, 44, 44);
                    }
                    using (Font f = new Font("Segoe UI", 26, FontStyle.Bold))
                    using (Brush b = new SolidBrush(Color.White))
                    {
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        e.Graphics.DrawString("!", f, b, new RectangleF(0, 0, 48, 48), sf);
                    }
                }
                catch { }
            };
            Controls.Add(warnMark);

            // ---- Warning text ----
            // ~200 characters at 10pt in 380px wraps to about 4
            // lines (~68px) — the 96px label leaves room, so
            // nothing clips even with a wider system font.
            var lblBody = new Label();
            lblBody.Text = "Super Clean is aggressive — it trims working sets, clears the file cache, and purges the standby list. Your PC may freeze or stutter for a few seconds while it runs. Save your work first.";
            lblBody.Font = new Font("Segoe UI", 10);
            lblBody.ForeColor = Ui.Text;
            lblBody.AutoSize = false;
            lblBody.Bounds = new Rectangle(80, 64, 380, 96);
            Controls.Add(lblBody);

            // ---- "Don't show this again" ----
            chkDontShow = new CheckBox();
            chkDontShow.Text = "Don't show this again";
            chkDontShow.Font = new Font("Segoe UI", 10);
            chkDontShow.ForeColor = Ui.Text;
            chkDontShow.BackColor = Color.Transparent;
            chkDontShow.AutoSize = true;
            chkDontShow.Location = new Point(20, 182);
            Controls.Add(chkDontShow);

            // ---- Footer buttons ----
            var btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnCancel.ForeColor = Ui.Text;
            btnCancel.BackColor = Ui.Card2;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.BorderColor = Ui.Border;
            btnCancel.Size = new Size(100, 36);
            btnCancel.Location = new Point(236, 252);
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            var btnCleanAnyway = new Button();
            btnCleanAnyway.Text = "Clean anyway";
            btnCleanAnyway.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnCleanAnyway.ForeColor = Ui.AccentText;
            btnCleanAnyway.BackColor = Ui.Accent;
            btnCleanAnyway.FlatStyle = FlatStyle.Flat;
            btnCleanAnyway.FlatAppearance.BorderSize = 0;
            btnCleanAnyway.FlatAppearance.MouseOverBackColor = Ui.AccentDark;
            btnCleanAnyway.Size = new Size(120, 36);
            btnCleanAnyway.Location = new Point(348, 252);
            btnCleanAnyway.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(btnCleanAnyway);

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
