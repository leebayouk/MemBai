using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MemBai
{
    // "What's New" window (v1.2): dark, square corners like the rest
    // of the app — no white Windows title bar, the same 44px dark
    // header with a square close button. Shows the changelog as
    // plain readable text, wrapped and scrollable.
    //
    // Two modes:
    //   - View mode: title "What's New in v1.2", one "Close" button.
    //   - Update-prompt mode: title "MemBai v1.3 is available",
    //     buttons "Update now" and "Later".
    public class WhatsNewForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        // Turns release-notes markdown into plain readable lines:
        // "# Title" -> "Title", "**bold**" -> "bold", "- item" stays.
        public static string ToPlainText(string markdown)
        {
            if (string.IsNullOrEmpty(markdown)) return "";
            StringBuilder sb = new StringBuilder();
            string[] lines = markdown.Replace("\r\n", "\n").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                while (line.StartsWith("#")) line = line.Substring(1).TrimStart();
                line = line.Replace("**", "").Replace("__", "");
                sb.AppendLine(line);
            }
            return sb.ToString().Trim() + "\r\n";
        }

        public WhatsNewForm(string title, string changelogText, bool updateMode)
        {
            Text = title;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(480, 400);
            MinimumSize = new Size(480, 400);
            MaximumSize = new Size(480, 400);
            ShowInTaskbar = false;
            KeyPreview = true;
            try { DoubleBuffered = true; } catch { }
            try { Icon = Program.AppIcon ?? Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Dark header (44px) with drag + square close button ----
            Panel header = new Panel();
            header.BackColor = Theme.Bg;
            header.Bounds = new Rectangle(0, 0, 480, 44);
            Controls.Add(header);
            header.MouseDown += Header_MouseDown;

            var lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblTitle.ForeColor = Theme.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(14, 11);
            header.Controls.Add(lblTitle);
            lblTitle.MouseDown += Header_MouseDown;

            var btnX = new Button();
            btnX.Text = "✕";
            btnX.Font = new Font("Segoe UI", 11);
            btnX.ForeColor = Color.White;
            btnX.BackColor = Theme.Bg;
            btnX.FlatStyle = FlatStyle.Flat;
            btnX.FlatAppearance.BorderSize = 0;
            btnX.FlatAppearance.MouseOverBackColor = Theme.Red;
            btnX.FlatAppearance.MouseDownBackColor = Theme.Red;
            btnX.Size = new Size(44, 44);
            btnX.Location = new Point(436, 0);
            btnX.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            header.Controls.Add(btnX);

            // ---- Changelog text (read-only, wrapped, scrollable) ----
            Panel body = new Panel();
            body.BackColor = Theme.Card;
            body.Bounds = new Rectangle(12, 56, 456, 284);
            Controls.Add(body);

            var txt = new TextBox();
            txt.Multiline = true;
            txt.ReadOnly = true;
            txt.ScrollBars = ScrollBars.Vertical;
            txt.WordWrap = true;
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = Theme.Card;
            txt.ForeColor = Theme.Text;
            txt.Font = new Font("Segoe UI", 10);
            txt.Text = ToPlainText(changelogText);
            txt.Dock = DockStyle.Fill;
            body.Controls.Add(txt);

            // ---- Footer buttons ----
            if (updateMode)
            {
                var btnLater = new Button();
                btnLater.Text = "Later";
                btnLater.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnLater.ForeColor = Theme.Text;
                btnLater.BackColor = Theme.Card2;
                btnLater.FlatStyle = FlatStyle.Flat;
                btnLater.FlatAppearance.BorderSize = 1;
                btnLater.FlatAppearance.BorderColor = Theme.Border;
                btnLater.Size = new Size(100, 36);
                btnLater.Location = new Point(236, 352);
                btnLater.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
                Controls.Add(btnLater);

                var btnUpdate = new Button();
                btnUpdate.Text = "Update now";
                btnUpdate.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnUpdate.ForeColor = Theme.AccentText;
                btnUpdate.BackColor = Theme.Accent;
                btnUpdate.FlatStyle = FlatStyle.Flat;
                btnUpdate.FlatAppearance.BorderSize = 0;
                btnUpdate.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
                btnUpdate.Size = new Size(120, 36);
                btnUpdate.Location = new Point(348, 352);
                btnUpdate.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
                Controls.Add(btnUpdate);
            }
            else
            {
                var btnClose = new Button();
                btnClose.Text = "Close";
                btnClose.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnClose.ForeColor = Theme.AccentText;
                btnClose.BackColor = Theme.Accent;
                btnClose.FlatStyle = FlatStyle.Flat;
                btnClose.FlatAppearance.BorderSize = 0;
                btnClose.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
                btnClose.Size = new Size(100, 36);
                btnClose.Location = new Point(368, 352);
                btnClose.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
                Controls.Add(btnClose);
            }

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
                using (Pen pen = new Pen(Theme.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
            catch { }
        }
    }
}
