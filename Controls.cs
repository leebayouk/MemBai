using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemBai
{
    // Owner-drawn controls for the MemBai dashboard. v1.2: SQUARE
    // corners everywhere (same as v1.1). Every card is a plain square
    // panel with a 1px border. The gauge RING stays circular (that
    // is a circle, not a corner). Every panel that repaints often
    // is double-buffered — the same no-flicker rules as the
    // GamesBai WinForms launcher. There is no Mica in WinForms,
    // so the cards are dark solid colours.

    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(0x1E, 0x1E, 0x1E);
        public static readonly Color Card = Color.FromArgb(0x25, 0x25, 0x25);
        public static readonly Color Card2 = Color.FromArgb(0x2C, 0x2C, 0x2C);
        public static readonly Color Border = Color.FromArgb(0x3A, 0x3A, 0x3A);
        public static readonly Color Text = Color.FromArgb(0xF0, 0xF0, 0xF0);
        public static readonly Color Muted = Color.FromArgb(0x9A, 0x9A, 0x9A);
        public static readonly Color Green = Color.FromArgb(0x22, 0xC5, 0x5E);
        public static readonly Color GreenDark = Color.FromArgb(0x16, 0xA3, 0x4A);
        public static readonly Color Orange = Color.FromArgb(0xF5, 0x9E, 0x0B);
        public static readonly Color Red = Color.FromArgb(0xEF, 0x44, 0x44);
        public static readonly Color Blue = Color.FromArgb(0x3B, 0x82, 0xF6);

        // ---- Themes (v1.2.1): same 5 themes as the GamesBai
        // Launcher — Green, Purple, Blue, Red, Gold. Only the
        // ACCENT changes; the dark background and cards stay the
        // same for every theme. Green is the default.
        // The accent colours match the GamesBai theme colours
        // (Green is MemBai's own #22C55E green).
        public static readonly string[] ThemeNames =
            new string[] { "Green", "Purple", "Blue", "Red", "Gold" };
        public static string CurrentName = "Green";

        public static Color Accent { get { return AccentFor(CurrentName); } }
        public static Color AccentDark { get { return AccentDarkFor(CurrentName); } }
        // Text that sits ON the accent colour (Clean button, logo
        // letter): white on every theme except Gold, where black
        // reads much better on the yellow.
        public static Color AccentText { get { return CurrentName == "Gold" ? Color.Black : Color.White; } }

        public static Color AccentFor(string name)
        {
            if (name == "Purple") return Color.FromArgb(0xA8, 0x55, 0xF7);
            if (name == "Blue") return Color.FromArgb(0x3B, 0x82, 0xF6);
            if (name == "Red") return Color.FromArgb(0xEF, 0x44, 0x44);
            if (name == "Gold") return Color.FromArgb(0xEA, 0xB3, 0x08);
            return Green;
        }

        public static Color AccentDarkFor(string name)
        {
            if (name == "Purple") return Color.FromArgb(0x93, 0x33, 0xEA);
            if (name == "Blue") return Color.FromArgb(0x25, 0x63, 0xEB);
            if (name == "Red") return Color.FromArgb(0xDC, 0x26, 0x26);
            if (name == "Gold") return Color.FromArgb(0xCA, 0x8A, 0x04);
            return GreenDark;
        }

        public static bool IsThemeName(string name)
        {
            foreach (string n in ThemeNames)
            {
                if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static void Set(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            foreach (string n in ThemeNames)
            {
                if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase))
                {
                    CurrentName = n;
                    return;
                }
            }
        }

        // Status colour for the gauge ring and the Used bar: green
        // under 75%, orange 75-85%, red over 85%. This is NOT the
        // theme accent — it warns about high RAM, so it stays the
        // same in every theme.
        public static Color ForPercent(double pct)
        {
            if (pct > 85) return Red;
            if (pct > 75) return Orange;
            return Green;
        }
    }

    // A panel that paints itself as a SQUARE dark card: full square
    // fill plus a 1px square border. No rounded path anywhere.
    internal class SquarePanel : Panel
    {
        public SquarePanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Do nothing: OnPaint draws the square background.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillRectangle(brush, 0, 0, Width, Height);
            }
            using (Pen pen = new Pen(Theme.Border, 1))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
            base.OnPaint(e);
        }
    }

    // The big circular RAM gauge, drawn with GDI+: a track ring, a
    // coloured arc (green <75%, orange 75-85%, red >85%) with a
    // subtle glow in the same colour, the % in the middle and the
    // GB below it. Text is drawn with a centred StringFormat so
    // % / GB / status are all centred on the gauge centre X.
    internal class GaugePanel : Panel
    {
        public double Percent = 0;
        public string GbText = "";

        public GaugePanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Square background fill — never leave the panel
            // unpainted (that was the black square in v1.0).
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }

            int size = Math.Min(Width, Height) - 16;
            if (size < 40) return;
            int x = (Width - size) / 2;
            int y = (Height - size) / 2;
            Rectangle ring = new Rectangle(x, y, size, size);

            using (Pen track = new Pen(Theme.Border, 13))
            {
                g.DrawArc(track, ring, 0, 360);
            }
            Color c = Theme.ForPercent(Percent);
            float sweep = (float)(Percent * 3.6);
            if (sweep > 0.5f)
            {
                // Subtle outer glow in the gauge colour, drawn
                // first so the crisp arc sits on top of it.
                using (Pen glow = new Pen(Color.FromArgb(50, c), 19))
                {
                    g.DrawArc(glow, ring, -90, sweep);
                }
            }
            using (Pen arc = new Pen(c, 13))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                if (sweep > 0.5f) g.DrawArc(arc, ring, -90, sweep);
            }

            // Centred text in fixed bands around the centre, so the
            // % / GB / status lines can never drift left or right.
            using (StringFormat centre = new StringFormat())
            {
                centre.Alignment = StringAlignment.Center;
                centre.LineAlignment = StringAlignment.Center;
                string pct = ((int)Math.Round(Percent)).ToString() + "%";
                using (Font f = new Font("Segoe UI", 28, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(Theme.Text))
                {
                    g.DrawString(pct, f, b, new RectangleF(0, Height / 2 - 36, Width, 40), centre);
                }
                if (!string.IsNullOrEmpty(GbText))
                {
                    using (Font f = new Font("Segoe UI", 10))
                    using (SolidBrush b = new SolidBrush(Theme.Muted))
                    {
                        g.DrawString(GbText, f, b, new RectangleF(0, Height / 2 + 10, Width, 18), centre);
                    }
                }
                using (Font f = new Font("Segoe UI", 9))
                using (SolidBrush b = new SolidBrush(c))
                {
                    string status = Percent > 85 ? "Very high" : Percent > 75 ? "High" : "Normal";
                    g.DrawString(status, f, b, new RectangleF(0, Height / 2 + 30, Width, 16), centre);
                }
            }
        }
    }

    // The live 60-second graph: a polyline with a gradient area
    // fill underneath (green, fading down), on a double-buffered
    // panel. It draws from 0 samples:
    //   - 0 samples: a flat dashed line at 0% so the panel is never
    //     empty black, plus grid and axis labels.
    //   - 1 sample: a short flat line at that % on the right edge
    //     plus a dot — a line from the first paint, not nothing.
    //   - 2+ samples: the full line, right-aligned so the newest
    //     point is always at the right edge (old points scroll
    //     left as history fills up).
    internal class GraphPanel : Panel
    {
        public List<double> History = new List<double>();

        public GraphPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Square background fill + 1px border (v1.0 drew a
            // rounded path here and left the corners unpainted).
            using (SolidBrush bg = new SolidBrush(BackColor))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }
            using (Pen border = new Pen(Theme.Border, 1))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            int padL = 8, padR = 8, padT = 8, padB = 18;
            int w = Width - padL - padR;
            int h = Height - padT - padB;
            if (w < 10 || h < 10) return;

            using (Pen grid = new Pen(Color.FromArgb(0x33, 0x33, 0x33), 1))
            {
                for (int i = 1; i <= 3; i++)
                {
                    int gy = padT + h * i / 4;
                    g.DrawLine(grid, padL, gy, padL + w, gy);
                }
            }

            int count = (History == null) ? 0 : History.Count;
            float baseY = padT + h; // 0% line (bottom of the plot)

            if (count == 0)
            {
                // Nothing sampled yet: flat dashed line at 0% so
                // the panel is never empty black.
                using (Pen dashed = new Pen(Theme.Muted, 1))
                {
                    dashed.DashStyle = DashStyle.Dash;
                    g.DrawLine(dashed, padL, baseY, padL + w, baseY);
                }
            }
            else if (count == 1)
            {
                // One sample: short flat line at that % on the
                // right edge, plus a dot.
                double pct = History[0];
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                float py = padT + (float)(h * (1.0 - pct / 100.0));
                float x0 = padL + w - 40;
                if (x0 < padL) x0 = padL;
                using (Pen line = new Pen(Theme.Accent, 2))
                {
                    g.DrawLine(line, x0, py, padL + w, py);
                }
                using (SolidBrush dot = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(dot, padL + w - 3, py - 3, 6, 6);
                }
            }
            else
            {
                // Right-aligned: newest point at the right edge.
                PointF[] pts = new PointF[count];
                for (int i = 0; i < count; i++)
                {
                    double pct = History[i];
                    if (pct < 0) pct = 0;
                    if (pct > 100) pct = 100;
                    float px = padL + (float)(w * (i + (60 - count)) / 59.0);
                    float py = padT + (float)(h * (1.0 - pct / 100.0));
                    pts[i] = new PointF(px, py);
                }

                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddLines(pts);
                    area.AddLine(pts[pts.Length - 1], new PointF(pts[pts.Length - 1].X, baseY));
                    area.AddLine(new PointF(pts[pts.Length - 1].X, baseY), new PointF(pts[0].X, baseY));
                    area.CloseFigure();
                    // Gradient fill: solid accent at the top, fading
                    // to transparent at the bottom of the plot.
                    Color ac = Theme.Accent;
                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        new Rectangle(padL, padT, w, h),
                        Color.FromArgb(80, ac.R, ac.G, ac.B),
                        Color.FromArgb(0, ac.R, ac.G, ac.B),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(fill, area);
                    }
                }
                using (Pen line = new Pen(Theme.Accent, 2))
                {
                    g.DrawLines(line, pts);
                }

                PointF last = pts[pts.Length - 1];
                using (SolidBrush dot = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(dot, last.X - 3, last.Y - 3, 6, 6);
                }
            }

            using (Font f = new Font("Segoe UI", 8))
            using (SolidBrush b = new SolidBrush(Theme.Muted))
            {
                g.DrawString("60s ago", f, b, padL, Height - 15);
                string now = "Now";
                SizeF s = g.MeasureString(now, f);
                g.DrawString(now, f, b, Width - padR - s.Width, Height - 15);
            }
        }
    }

    // Tray icon factory (v1.4.0): draws the tray icon at runtime
    // as a coloured square with a bold white M, so the tray icon
    // can change colour with RAM usage (green <75%, orange
    // 75-85%, red >85% — the same thresholds as the gauge).
    // The window/taskbar icon stays the normal green M; only the
    // TRAY icon changes colour. Create() returns a fresh Icon
    // each time — the caller must Dispose the old one first, or
    // icon handles leak.
    internal static class TrayIconFactory
    {
        public static Icon Create(Color statusColor)
        {
            Bitmap bmp = new Bitmap(32, 32);
            try
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    using (SolidBrush bg = new SolidBrush(statusColor))
                    {
                        g.FillRectangle(bg, 0, 0, 32, 32);
                    }
                    using (Font f = new Font("Segoe UI", 20, FontStyle.Bold))
                    using (SolidBrush b = new SolidBrush(Color.White))
                    using (StringFormat centre = new StringFormat())
                    {
                        centre.Alignment = StringAlignment.Center;
                        centre.LineAlignment = StringAlignment.Center;
                        g.DrawString("M", f, b, new RectangleF(0, 0, 32, 32), centre);
                    }
                }
                IntPtr h = bmp.GetHicon();
                try
                {
                    // Clone it, so the original handle can be
                    // destroyed right away and the Icon owns its
                    // own copy.
                    return (Icon)Icon.FromHandle(h).Clone();
                }
                finally
                {
                    try { DestroyIcon(h); } catch { }
                }
            }
            finally
            {
                try { bmp.Dispose(); } catch { }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
