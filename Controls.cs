using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemBai
{
    // Owner-drawn controls for the MemBai dashboard. Every panel
    // that repaints often is double-buffered, and rounded shapes are
    // drawn in Paint and clipped to the rounded shape — the same
    // no-flicker rules as the GamesBai WinForms launcher. There is
    // no Mica in WinForms, so the cards are dark solid colours with
    // rounded corners instead.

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

        public static Color ForPercent(double pct)
        {
            if (pct > 85) return Red;
            if (pct > 75) return Orange;
            return Green;
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // A panel that paints itself as a rounded dark card.
    internal class RoundedPanel : Panel
    {
        public int CornerRadius = 16;

        public RoundedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Do nothing: OnPaint draws the rounded background.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, CornerRadius))
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
                using (Pen pen = new Pen(Theme.Border, 1))
                {
                    g.DrawPath(pen, path);
                }
            }
            base.OnPaint(e);
        }
    }

    // The big circular RAM gauge, drawn with GDI+: a track ring, a
    // coloured arc (green <75%, orange 75-85%, red >85%), the % in
    // the middle and the GB below it.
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
            using (Pen arc = new Pen(c, 13))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                float sweep = (float)(Percent * 3.6);
                if (sweep > 0.5f) g.DrawArc(arc, ring, -90, sweep);
            }

            string pct = ((int)Math.Round(Percent)).ToString() + "%";
            using (Font f = new Font("Segoe UI", 28, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Theme.Text))
            {
                SizeF s = g.MeasureString(pct, f);
                g.DrawString(pct, f, b, (Width - s.Width) / 2, Height / 2 - s.Height / 2 - 8);
            }
            if (!string.IsNullOrEmpty(GbText))
            {
                using (Font f = new Font("Segoe UI", 10))
                using (SolidBrush b = new SolidBrush(Theme.Muted))
                {
                    SizeF s = g.MeasureString(GbText, f);
                    g.DrawString(GbText, f, b, (Width - s.Width) / 2, Height / 2 + 16);
                }
            }
            using (Font f = new Font("Segoe UI", 9))
            using (SolidBrush b = new SolidBrush(c))
            {
                string status = Percent > 85 ? "Very high" : Percent > 75 ? "High" : "Normal";
                SizeF s = g.MeasureString(status, f);
                g.DrawString(status, f, b, (Width - s.Width) / 2, Height / 2 + 36);
            }
        }
    }

    // The live 60-second graph: a polyline with a translucent area
    // fill underneath, on a double-buffered panel.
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

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, 12))
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                g.FillPath(brush, path);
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

            if (History == null || History.Count < 2) return;

            PointF[] pts = new PointF[History.Count];
            for (int i = 0; i < History.Count; i++)
            {
                double pct = History[i];
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                float px = padL + (float)(w * i / 59.0);
                float py = padT + (float)(h * (1.0 - pct / 100.0));
                pts[i] = new PointF(px, py);
            }

            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLines(pts);
                area.AddLine(pts[pts.Length - 1], new PointF(pts[pts.Length - 1].X, padT + h));
                area.AddLine(new PointF(pts[pts.Length - 1].X, padT + h), new PointF(pts[0].X, padT + h));
                area.CloseFigure();
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(36, 0x22, 0xC5, 0x5E)))
                {
                    g.FillPath(fill, area);
                }
            }
            using (Pen line = new Pen(Theme.Green, 2))
            {
                g.DrawLines(line, pts);
            }

            PointF last = pts[pts.Length - 1];
            using (SolidBrush dot = new SolidBrush(Theme.Green))
            {
                g.FillEllipse(dot, last.X - 3, last.Y - 3, 6, 6);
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
}
