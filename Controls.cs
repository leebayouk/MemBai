using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RamBai
{
    // Owner-drawn controls for the RamBai dashboard. v1.2: SQUARE
    // corners everywhere (same as v1.1). Every card is a plain square
    // panel with a 1px border. The gauge RING stays circular (that
    // is a circle, not a corner). Every panel that repaints often
    // is double-buffered — the same no-flicker rules as the
    // GamesBai WinForms launcher. There is no Mica in WinForms,
    // so the cards are dark solid colours.

    // Colours for the RamBai dashboard. v1.5.0: the 5 colour
    // themes were removed — RamBai is green only now, simpler
    // and lighter. Accent is always the green #22C55E.
    // The gauge ring and tray icon keep their green / orange /
    // red status colours (ForPercent) — those warn about high
    // RAM, they are not themes. Old saved theme values in the
    // Registry are simply never read any more.
    internal static class Ui
    {
        public static readonly Color Bg = Color.FromArgb(0x1E, 0x1E, 0x1E);
        public static readonly Color Card = Color.FromArgb(0x25, 0x25, 0x25);
        public static readonly Color Card2 = Color.FromArgb(0x2C, 0x2C, 0x2C);
        public static readonly Color Border = Color.FromArgb(0x3A, 0x3A, 0x3A);
        public static readonly Color Text = Color.FromArgb(0xF0, 0xF0, 0xF0);
        public static readonly Color Muted = Color.FromArgb(0x9A, 0x9A, 0x9A);
        // v1.5.10: tray-menu hover. The v1.5.9 hover used Card2
        // (#2C2C2C) and on the real PC it showed as a clear
        // lighter band across the whole row whenever the cursor
        // moved over an item. The hover must be barely there:
        // #2A2A2A is only 5 levels above the #252525 menu
        // background, so the row is just a touch lighter —
        // no bright highlight, no border.
        public static readonly Color MenuHover = Color.FromArgb(0x2A, 0x2A, 0x2A);
        public static readonly Color Green = Color.FromArgb(0x22, 0xC5, 0x5E);
        public static readonly Color GreenDark = Color.FromArgb(0x16, 0xA3, 0x4A);
        public static readonly Color Orange = Color.FromArgb(0xF5, 0x9E, 0x0B);
        public static readonly Color Red = Color.FromArgb(0xEF, 0x44, 0x44);
        public static readonly Color Blue = Color.FromArgb(0x3B, 0x82, 0xF6);
        public static readonly Color Accent = Green;
        public static readonly Color AccentDark = GreenDark;
        public static readonly Color AccentText = Color.White;

        // Status colour for the gauge ring and the Used bar: green
        // under 75%, orange 75-85%, red over 85%. This is NOT a
        // theme accent — it warns about high RAM.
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
        // v1.5.0: the border pen is cached — every card repaint
        // used to allocate a new Pen.
        private static readonly Pen BorderPen = new Pen(Ui.Border, 1);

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
            g.DrawRectangle(BorderPen, 0, 0, Width - 1, Height - 1);
            base.OnPaint(e);
        }
    }

    // v1.5.8: a panel with NO border at all — just a solid
    // fill. The left card uses this now: the old SquarePanel
    // drew a 1px #3A3A3A rectangle around the whole left
    // column, and in the v1.5.7 screenshot that rectangle
    // is visible as dark lines around the gauge area
    // (58,58,58 at the card's left/right/top edges). A
    // borderless card has no line to see — its edge against
    // the #1E1E1E form background is just a colour step.
    internal class BorderlessPanel : Panel
    {
        public BorderlessPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Paint the background here, so the whole rect —
            // edges included — is the card colour.
            using (SolidBrush brush = new SolidBrush(BackColor))
            {
                e.Graphics.FillRectangle(brush, 0, 0, Width, Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

    // v1.5.9: dark tray menu. The tray right-click menu used to
    // be the default white Windows menu — big, light, nothing
    // like the app. This renderer paints it the same dark as the
    // dashboard (#252525 card, #3A3A3A borders), with light text,
    // green checkmarks, a dark hover, square corners, and no
    // light image column down the left side.
    internal sealed class DarkMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Ui.Card; } }
        public override Color MenuBorder { get { return Ui.Border; } }
        public override Color MenuItemBorder { get { return Ui.MenuHover; } }
        // v1.5.10: the hover/pressed colours are ALL the same
        // barely-lighter MenuHover (#2A2A2A). The base renderer
        // consults several of these in different paths (selected
        // fill, pressed fill, check background), so every one of
        // them is set here — no path can fall back to a bright
        // default highlight. The check column background is the
        // same colour too, so a hovered row is one uniform
        // barely-lighter band, not a bright box behind the tick.
        public override Color MenuItemSelected { get { return Ui.MenuHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Ui.MenuHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Ui.MenuHover; } }
        public override Color MenuItemPressedGradientBegin { get { return Ui.MenuHover; } }
        public override Color MenuItemPressedGradientEnd { get { return Ui.MenuHover; } }
        public override Color ImageMarginGradientBegin { get { return Ui.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Ui.Card; } }
        public override Color ImageMarginGradientEnd { get { return Ui.Card; } }
        public override Color CheckBackground { get { return Ui.MenuHover; } }
        public override Color CheckSelectedBackground { get { return Ui.MenuHover; } }
        public override Color CheckPressedBackground { get { return Ui.MenuHover; } }
        public override Color SeparatorDark { get { return Ui.Border; } }
        public override Color SeparatorLight { get { return Ui.Card; } }
        public override Color MenuStripGradientBegin { get { return Ui.Card; } }
        public override Color MenuStripGradientEnd { get { return Ui.Card; } }
    }

    // The renderer for the tray menu. Overrides the few paint
    // steps where the default renderer would use light Windows
    // colours: the menu background and border, the image margin
    // (the check column — kept, but dark, so the checkmarks
    // still have somewhere to sit), the separator line, the
    // hover background, the item text (light on dark, grey for
    // the two disabled info lines) and the checkmark itself,
    // drawn green. Everything else (layout, measuring, clicks)
    // is the normal ToolStrip behaviour, unchanged.
    internal sealed class DarkTrayRenderer : ToolStripProfessionalRenderer
    {
        private static readonly SolidBrush MenuBrush = new SolidBrush(Ui.Card);
        // v1.5.10: hover fill is the barely-lighter MenuHover
        // (#2A2A2A), not Card2 (#2C2C2C) — the v1.5.9 hover
        // showed as a clear light band on the real PC.
        private static readonly SolidBrush HoverBrush = new SolidBrush(Ui.MenuHover);
        private static readonly Pen BorderPen = new Pen(Ui.Border, 1);
        private static readonly Pen CheckPen = new Pen(Ui.Green, 2);

        public DarkTrayRenderer() : base(new DarkMenuColors()) { }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.FillRectangle(MenuBrush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            e.Graphics.DrawRectangle(BorderPen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            e.Graphics.FillRectangle(MenuBrush, e.AffectedBounds);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            e.Graphics.FillRectangle(MenuBrush, e.Item.Bounds);
            int y = e.Item.Bounds.Y + e.Item.Bounds.Height / 2;
            e.Graphics.DrawLine(BorderPen, e.Item.Bounds.X + 6, y, e.Item.Bounds.Right - 6, y);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            // v1.5.10: hover is a barely-lighter flat fill and
            // nothing else — no border is drawn around the
            // hovered item (the base renderer would outline it
            // with MenuItemBorder, and MenuItemBorder is set to
            // the same MenuHover in DarkMenuColors, so even a
            // base-class path cannot draw a contrasting edge).
            // Disabled info lines never get a hover fill.
            if (e.Item.Selected && e.Item.Enabled)
                e.Graphics.FillRectangle(HoverBrush, e.Item.Bounds);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            // Enabled items use their own ForeColor (light text,
            // green for the "Update available" item). The two
            // disabled info lines ("Last update check…", the
            // closing note) are drawn in the muted grey, so they
            // stay readable on the dark menu instead of the
            // default black-on-dark.
            Color c = e.Item.Enabled ? e.Item.ForeColor : Ui.Muted;
            TextRenderer.DrawText(e.Graphics, e.Text, e.Item.Font, e.TextRectangle, c,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // A green tick, centred in the check rectangle.
            Rectangle r = e.ImageRectangle;
            int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            e.Graphics.DrawLines(CheckPen, new Point[] {
                new Point(cx - 6, cy), new Point(cx - 2, cy + 4), new Point(cx + 6, cy - 5) });
        }
    }

    // The big circular RAM gauge, drawn with GDI+: a mid-grey
    // track ring with a coloured arc on top of it (green <75%,
    // orange 75-85%, red >85%), a subtle glow in the same
    // colour, the % in the middle and the GB below it.
    // v1.5.10: the track is back (see TrackPen below) — the
    // same #5C5C5C ring as v1.5.5. The v1.5.8 redesign stays:
    // no border around the left card, no panel-edge black line
    // (background painted with a 1px outset, ring inset 24px
    // from the panel edge). Text is drawn with a centred
    // StringFormat so % / GB / status are all centred on the
    // gauge centre X.
    internal class GaugePanel : Panel
    {
        public double Percent = 0;
        public string GbText = "";

        // v1.5.0: fonts, brushes and the track pen are cached —
        // the gauge repaints up to 20x a second while it animates,
        // and creating 3 Fonts + 3 brushes per paint was pure
        // garbage. These live for the life of the app. The arc
        // and glow pens still vary with the status colour, so
        // they are created per paint (2 objects, not 8).
        private static readonly Font PctFont = new Font("Segoe UI", 28, FontStyle.Bold);
        private static readonly Font GbFont = new Font("Segoe UI", 10);
        private static readonly Font StatusFont = new Font("Segoe UI", 9);
        private static readonly StringFormat CentreFormat = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        private static readonly SolidBrush CardBrush = new SolidBrush(Ui.Card);
        private static readonly SolidBrush TextBrush = new SolidBrush(Ui.Text);
        private static readonly SolidBrush MutedBrush = new SolidBrush(Ui.Muted);
        private static readonly SolidBrush GreenBrush = new SolidBrush(Ui.Green);
        private static readonly SolidBrush OrangeBrush = new SolidBrush(Ui.Orange);
        private static readonly SolidBrush RedBrush = new SolidBrush(Ui.Red);
        // v1.5.10: THE TRACK IS BACK. The user asked for it back
        // after v1.5.9: the same clear mid-grey track as v1.5.5
        // (#5C5C5C, 92 vs the #252525 card = 55 levels, clearly
        // grey not black), 13px, round caps, drawn as a closed
        // ellipse so it has no seam. The v1.5.8 redesign stays:
        // no border around the left card (BorderlessPanel) and
        // no panel-edge black line (background painted with a
        // 1px outset, ring inset 24px from the panel edge).
        // Only the track itself returns.
        private static readonly Pen TrackPen = new Pen(Color.FromArgb(0x5C, 0x5C, 0x5C), 13)
            { StartCap = LineCap.Round, EndCap = LineCap.Round };

        private static SolidBrush BrushFor(Color c)
        {
            if (c == Ui.Red) return RedBrush;
            if (c == Ui.Orange) return OrangeBrush;
            return GreenBrush;
        }

        public GaugePanel()
        {
            // v1.5.8: explicitly no border — the panel must
            // not draw any edge of its own around the gauge.
            BorderStyle = BorderStyle.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        // v1.5.8: NO empty OnPaintBackground any more. The
        // empty override was the black line: with the
        // background suppressed, the panel's 1px top/left
        // edge was never painted and showed as (19,19,19)
        // in the v1.5.7 screenshot, exactly along the
        // panel rectangle. The base now paints the whole
        // rect in BackColor (Ui.Card).
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Background fill with a 1px outset, so even the
            // panel's own edge pixels are the card colour —
            // no dark line can survive at the edge.
            g.FillRectangle(CardBrush, -1, -1, Width + 2, Height + 2);

            // v1.5.8: ring inset 24px (was 16px), so the arc
            // and its glow sit further from the panel edge.
            int size = Math.Min(Width, Height) - 24;
            if (size < 40) return;
            int x = (Width - size) / 2;
            int y = (Height - size) / 2;
            Rectangle ring = new Rectangle(x, y, size, size);

            // v1.5.10: the track is back — a closed ellipse in
            // clear mid-grey #5C5C5C, drawn BEFORE the glow and
            // the arc so the coloured arc sits on top of it.
            // Closed ellipse = no start/end, so no seam.
            g.DrawEllipse(TrackPen, ring);

            Color c = Ui.ForPercent(Percent);
            float sweep = (float)(Percent * 3.6);
            if (sweep > 0.5f)
            {
                // Subtle outer glow in the gauge colour, drawn
                // first so the crisp arc sits on top of it.
                // v1.5.4: round caps — the old flat caps ended
                // abruptly at the arc ends, a hard step.
                // v1.5.5: glow is 17px (was 19px) — the old glow
                // was much wider than the 13px arc, so the arc
                // looked fat beside the bare track.
                // v1.5.10: the track is back, so the glow sits
                // on the grey track now, same as v1.5.5.
                using (Pen glow = new Pen(Color.FromArgb(50, c), 17))
                {
                    glow.StartCap = LineCap.Round;
                    glow.EndCap = LineCap.Round;
                    if (sweep >= 359.5f) g.DrawEllipse(glow, ring);
                    else g.DrawArc(glow, ring, -90, sweep);
                }
            }
            using (Pen arc = new Pen(c, 13))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                // v1.5.4: at 100% draw the arc as a closed
                // ellipse too, so the coloured ring has no 360
                // seam either.
                if (sweep > 0.5f && sweep >= 359.5f) g.DrawEllipse(arc, ring);
                else if (sweep > 0.5f) g.DrawArc(arc, ring, -90, sweep);
            }

            // Centred text in fixed bands around the centre, so the
            // % / GB / status lines can never drift left or right.
            // (Fonts and brushes are cached statics now, see above.)
            string pct = ((int)Math.Round(Percent)).ToString() + "%";
            g.DrawString(pct, PctFont, TextBrush, new RectangleF(0, Height / 2 - 36, Width, 40), CentreFormat);
            if (!string.IsNullOrEmpty(GbText))
            {
                g.DrawString(GbText, GbFont, MutedBrush, new RectangleF(0, Height / 2 + 10, Width, 18), CentreFormat);
            }
            string status = Percent > 85 ? "Very high" : Percent > 75 ? "High" : "Normal";
            g.DrawString(status, StatusFont, BrushFor(c), new RectangleF(0, Height / 2 + 30, Width, 16), CentreFormat);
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

        // v1.5.0: cached — the graph repaints every second and
        // used to allocate a Font, a brush and a grid pen per
        // paint. The gradient brush still varies with the plot
        // rectangle, so it is created per paint (1 object).
        private static readonly Font SmallFont = new Font("Segoe UI", 8);
        private static readonly SolidBrush CardBrush = new SolidBrush(Ui.Card);
        private static readonly SolidBrush MutedBrush = new SolidBrush(Ui.Muted);
        private static readonly SolidBrush AccentBrush = new SolidBrush(Ui.Green);
        private static readonly Pen BorderPen = new Pen(Ui.Border, 1);
        private static readonly Pen GridPen = new Pen(Color.FromArgb(0x33, 0x33, 0x33), 1);
        private static readonly Pen LinePen = new Pen(Ui.Green, 2);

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
            g.FillRectangle(CardBrush, 0, 0, Width, Height);
            g.DrawRectangle(BorderPen, 0, 0, Width - 1, Height - 1);

            int padL = 8, padR = 8, padT = 8, padB = 18;
            int w = Width - padL - padR;
            int h = Height - padT - padB;
            if (w < 10 || h < 10) return;

            for (int i = 1; i <= 3; i++)
            {
                int gy = padT + h * i / 4;
                g.DrawLine(GridPen, padL, gy, padL + w, gy);
            }

            int count = (History == null) ? 0 : History.Count;
            float baseY = padT + h; // 0% line (bottom of the plot)

            if (count == 0)
            {
                // Nothing sampled yet: flat dashed line at 0% so
                // the panel is never empty black.
                using (Pen dashed = new Pen(Ui.Muted, 1))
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
                g.DrawLine(LinePen, x0, py, padL + w, py);
                g.FillEllipse(AccentBrush, padL + w - 3, py - 3, 6, 6);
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
                    // Gradient fill: solid green at the top, fading
                    // to transparent at the bottom of the plot.
                    Color ac = Ui.Green;
                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        new Rectangle(padL, padT, w, h),
                        Color.FromArgb(80, ac.R, ac.G, ac.B),
                        Color.FromArgb(0, ac.R, ac.G, ac.B),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(fill, area);
                    }
                }
                g.DrawLines(LinePen, pts);

                PointF last = pts[pts.Length - 1];
                g.FillEllipse(AccentBrush, last.X - 3, last.Y - 3, 6, 6);
            }

            g.DrawString("60s ago", SmallFont, MutedBrush, padL, Height - 15);
            string now = "Now";
            SizeF s = g.MeasureString(now, SmallFont);
            g.DrawString(now, SmallFont, MutedBrush, Width - padR - s.Width, Height - 15);
        }
    }

    // Tray icon factory (v1.4.0): draws the tray icon at runtime
    // as a coloured square with a bold white M, so the tray icon
    // can change colour with RAM usage (green <75%, orange
    // 75-85%, red >85% — the same thresholds as the gauge).
    // The window/taskbar icon stays the normal green R; only the
    // TRAY icon changes colour. Create() returns a fresh Icon
    // each time — the caller must Dispose the old one first, or
    // icon handles leak.
    internal static class TrayIconFactory
    {
        // v1.5.0: the 32x32 bitmap is drawn ONCE per status colour
        // and cached — the old code redrew the bitmap and created
        // a Font on every tray-icon change. Create() still returns
        // a fresh Icon each time (GetHicon + Clone), so the caller
        // keeps owning — and disposing — the Icon it is given.
        // The cached bitmaps are never disposed (app lifetime).
        private static readonly Bitmap[] cachedBitmaps = new Bitmap[3];
        private static readonly object cacheLock = new object();

        private static Bitmap BitmapFor(Color statusColor)
        {
            int idx = statusColor == Ui.Red ? 2 : statusColor == Ui.Orange ? 1 : 0;
            lock (cacheLock)
            {
                if (cachedBitmaps[idx] != null) return cachedBitmaps[idx];
                Bitmap bmp = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    using (SolidBrush bg = new SolidBrush(statusColor))
                    {
                        g.FillRectangle(bg, 0, 0, 32, 32);
                    }
                    using (Font f = new Font("Segoe UI", 20, FontStyle.Bold))
                    using (SolidBrush br = new SolidBrush(Color.White))
                    using (StringFormat centre = new StringFormat())
                    {
                        centre.Alignment = StringAlignment.Center;
                        centre.LineAlignment = StringAlignment.Center;
                        g.DrawString("R", f, br, new RectangleF(0, 0, 32, 32), centre);
                    }
                }
                cachedBitmaps[idx] = bmp;
                return bmp;
            }
        }

        public static Icon Create(Color statusColor)
        {
            Bitmap bmp = BitmapFor(statusColor);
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

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }

}
