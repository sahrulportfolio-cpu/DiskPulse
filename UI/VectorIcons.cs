using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DiskPulse.UI
{
    internal enum NavIconKind
    {
        Overview,
        Smart,
        Temperature,
        Surface,
        Performance,
        Info,
        Settings
    }

    internal static class VectorIcons
    {
        public static void DrawNavIcon(Graphics g, NavIconKind kind, RectangleF r, Color color)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, Theme.Sf(1.45f)))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                float x = r.X, y = r.Y, w = r.Width, h = r.Height;

                switch (kind)
                {
                    case NavIconKind.Overview:
                        // Minimal house / dashboard glyph (Nextmove style)
                        g.DrawPolygon(pen, new PointF[]
                        {
                            new PointF(x + w * 0.14f, y + h * 0.48f),
                            new PointF(x + w * 0.50f, y + h * 0.14f),
                            new PointF(x + w * 0.86f, y + h * 0.48f),
                            new PointF(x + w * 0.86f, y + h * 0.86f),
                            new PointF(x + w * 0.14f, y + h * 0.86f)
                        });
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.68f, x + w * 0.62f, y + h * 0.68f);
                        break;

                    case NavIconKind.Smart:
                        // Structured telemetry checklist/table rows
                        g.DrawRectangle(pen, x + w * 0.14f, y + h * 0.16f, w * 0.72f, h * 0.68f);
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.40f, x + w * 0.86f, y + h * 0.40f);
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.62f, x + w * 0.86f, y + h * 0.62f);
                        g.DrawLine(pen, x + w * 0.42f, y + h * 0.40f, x + w * 0.42f, y + h * 0.84f);
                        break;

                    case NavIconKind.Temperature:
                        // Clean thermometer
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.16f, x + w * 0.50f, y + h * 0.58f);
                        g.DrawArc(pen, x + w * 0.36f, y + h * 0.12f, w * 0.28f, h * 0.22f, 180, 180);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.23f, x + w * 0.36f, y + h * 0.56f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.23f, x + w * 0.64f, y + h * 0.56f);
                        g.DrawEllipse(pen, x + w * 0.30f, y + h * 0.54f, w * 0.40f, h * 0.36f);
                        break;

                    case NavIconKind.Surface:
                        // 2x2 sector matrix grid
                        float s = w * 0.29f;
                        g.DrawRectangle(pen, x + w * 0.15f, y + h * 0.15f, s, s);
                        g.DrawRectangle(pen, x + w * 0.56f, y + h * 0.15f, s, s);
                        g.DrawRectangle(pen, x + w * 0.15f, y + h * 0.56f, s, s);
                        g.DrawRectangle(pen, x + w * 0.56f, y + h * 0.56f, s, s);
                        break;

                    case NavIconKind.Performance:
                        // Analytics / Pulse waveform (Nextmove Analytics style)
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.16f, x + w * 0.14f, y + h * 0.84f);
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.84f, x + w * 0.86f, y + h * 0.84f);
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.24f, y + h * 0.64f),
                            new PointF(x + w * 0.44f, y + h * 0.42f),
                            new PointF(x + w * 0.60f, y + h * 0.56f),
                            new PointF(x + w * 0.82f, y + h * 0.28f)
                        });
                        break;

                    case NavIconKind.Info:
                        // Hardware chip / drive info
                        g.DrawRectangle(pen, x + w * 0.24f, y + h * 0.24f, w * 0.52f, h * 0.52f);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.44f, x + w * 0.50f, y + h * 0.62f);
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.12f, x + w * 0.38f, y + h * 0.24f);
                        g.DrawLine(pen, x + w * 0.62f, y + h * 0.12f, x + w * 0.62f, y + h * 0.24f);
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.76f, x + w * 0.38f, y + h * 0.88f);
                        g.DrawLine(pen, x + w * 0.62f, y + h * 0.76f, x + w * 0.62f, y + h * 0.88f);
                        break;

                    case NavIconKind.Settings:
                        // Minimal sliders / toggles (Nextmove Integrations style)
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.32f, x + w * 0.84f, y + h * 0.32f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.68f, x + w * 0.84f, y + h * 0.68f);
                        using (var br = new SolidBrush(Theme.BgRail))
                        {
                            g.FillEllipse(br, x + w * 0.28f, y + h * 0.21f, w * 0.22f, h * 0.22f);
                            g.DrawEllipse(pen, x + w * 0.28f, y + h * 0.21f, w * 0.22f, h * 0.22f);
                            g.FillEllipse(br, x + w * 0.52f, y + h * 0.57f, w * 0.22f, h * 0.22f);
                            g.DrawEllipse(pen, x + w * 0.52f, y + h * 0.57f, w * 0.22f, h * 0.22f);
                        }
                        break;
                }
            }
            g.SmoothingMode = prev;
        }

        public static void DrawThemeIcon(Graphics g, bool showSun, RectangleF r, Color color)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            using (var pen = new Pen(color, Theme.Sf(1.45f)))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (showSun)
                {
                    float cx = x + w * 0.5f, cy = y + h * 0.5f;
                    float cr = w * 0.22f;
                    g.DrawEllipse(pen, cx - cr, cy - cr, cr * 2f, cr * 2f);
                    float r1 = w * 0.34f, r2 = w * 0.45f;
                    for (int i = 0; i < 8; i++)
                    {
                        double ang = i * Math.PI / 4.0;
                        float ca = (float)Math.Cos(ang);
                        float sa = (float)Math.Sin(ang);
                        g.DrawLine(pen, cx + ca * r1, cy + sa * r1, cx + ca * r2, cy + sa * r2);
                    }
                }
                else
                {
                    // Minimal crescent moon
                    using (var path = new GraphicsPath())
                    {
                        path.AddArc(x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, 35, 250);
                        path.AddArc(x + w * 0.36f, y + h * 0.12f, w * 0.52f, h * 0.52f, 240, -165);
                        path.CloseFigure();
                        g.DrawPath(pen, path);
                    }
                }
            }
            g.SmoothingMode = prev;
        }
    }
}
