using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.UI
{
    internal static class Theme
    {
        // Matte Obsidian Neutral Palette (Nextmove & Around inspired — zero muddy blue cast)
        public static readonly Color BgRail = Color.FromArgb(16, 16, 18);           // #101012
        public static readonly Color BgWorkspace = Color.FromArgb(22, 22, 25);      // #161619
        public static readonly Color BgCard = Color.FromArgb(28, 28, 32);           // #1C1C20
        public static readonly Color BgCardHover = Color.FromArgb(35, 35, 41);      // #232329
        public static readonly Color BgWell = Color.FromArgb(18, 18, 21);           // #121215
        public static readonly Color BgRowAlt = Color.FromArgb(21, 21, 25);         // #151519
        public static readonly Color BgPill = Color.FromArgb(34, 34, 40);           // #222228

        public static readonly Color BorderSubtle = Color.FromArgb(34, 34, 40);     // #222228
        public static readonly Color Border = Color.FromArgb(42, 42, 48);           // #2A2A30
        public static readonly Color BorderBright = Color.FromArgb(58, 58, 66);     // #3A3A42

        public static readonly Color TextPrimary = Color.FromArgb(240, 241, 244);   // #F0F1F4
        public static readonly Color TextSecondary = Color.FromArgb(154, 156, 166); // #9A9CA6
        public static readonly Color TextMuted = Color.FromArgb(100, 103, 115);     // #646773

        // Signature DiskPulse Accents (extracted from user's uploaded DiskPulse icon)
        public static readonly Color PulseGreen = Color.FromArgb(16, 232, 138);     // #10E88A
        public static readonly Color PulseCyan = Color.FromArgb(6, 214, 214);       // #06D6D6
        public static readonly Color PulseGreenBg = Color.FromArgb(18, 42, 32);     // #122A20
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);        // #F59E0B
        public static readonly Color WarningBg = Color.FromArgb(44, 34, 15);        // #2C220F
        public static readonly Color Critical = Color.FromArgb(244, 63, 94);        // #F43F5E
        public static readonly Color CriticalBg = Color.FromArgb(48, 20, 27);       // #30141B
        public static readonly Color PulsePurple = Color.FromArgb(168, 85, 247);    // #A855F7 (Remapped / Repaired)

        // DWM border BGR (#2A2A30 -> 0x00302A2A)
        public const int DwmBorderBgr = 0x00302A2A;

        // Crisp Native Typography
        private static readonly string UiFamily = HasFont("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        private static readonly string UiSemiFamily = HasFont("Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI Semibold";
        private static readonly string MonoFamily = HasFont("Cascadia Mono") ? "Cascadia Mono" : "Consolas";

        public static readonly Font FontBrand = new Font(UiSemiFamily, 11.5f, FontStyle.Bold);
        public static readonly Font FontPageTitle = new Font(UiSemiFamily, 13.5f, FontStyle.Bold);
        public static readonly Font FontSection = new Font(UiSemiFamily, 9.5f, FontStyle.Bold);
        public static readonly Font FontCardTitle = new Font(UiSemiFamily, 9.75f, FontStyle.Bold);
        public static readonly Font FontNav = new Font(UiFamily, 9.5f, FontStyle.Regular);
        public static readonly Font FontNavActive = new Font(UiSemiFamily, 9.5f, FontStyle.Bold);
        public static readonly Font FontBody = new Font(UiFamily, 9.0f, FontStyle.Regular);
        public static readonly Font FontBodyBold = new Font(UiSemiFamily, 9.0f, FontStyle.Bold);
        public static readonly Font FontSmall = new Font(UiFamily, 8.25f, FontStyle.Regular);
        public static readonly Font FontSmallBold = new Font(UiSemiFamily, 8.25f, FontStyle.Bold);
        public static readonly Font FontTiny = new Font(UiFamily, 7.5f, FontStyle.Regular);

        public static readonly Font FontMono = new Font(MonoFamily, 8.75f, FontStyle.Regular);
        public static readonly Font FontMonoBold = new Font(MonoFamily, 8.75f, FontStyle.Bold);
        public static readonly Font FontMetricLg = new Font(MonoFamily, 15.5f, FontStyle.Bold);
        public static readonly Font FontMetricHero = new Font(MonoFamily, 26f, FontStyle.Bold);

        private static Bitmap _cachedLogo;
        private static Icon _cachedIcon;

        private static bool HasFont(string name)
        {
            try
            {
                using (var f = new Font(name, 9f))
                    return string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        public static Bitmap LoadBrandLogo()
        {
            if (_cachedLogo != null) return _cachedLogo;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("DiskPulse.png"))
                {
                    if (s != null)
                    {
                        _cachedLogo = new Bitmap(s);
                        return _cachedLogo;
                    }
                }
            }
            catch { }

            try
            {
                string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DiskPulse.png");
                if (File.Exists(local))
                {
                    _cachedLogo = new Bitmap(local);
                    return _cachedLogo;
                }
            }
            catch { }
            return null;
        }

        public static Icon LoadAppIcon()
        {
            if (_cachedIcon != null) return _cachedIcon;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("DiskPulse.ico"))
                {
                    if (s != null)
                    {
                        _cachedIcon = new Icon(s);
                        return _cachedIcon;
                    }
                }
            }
            catch { }

            try
            {
                _cachedIcon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
                return _cachedIcon;
            }
            catch { return SystemIcons.Application; }
        }

        public static Icon CreateTrayTempIcon(int? tempC, HealthSeverity worstSeverity)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                Color accent = worstSeverity == HealthSeverity.Critical ? Critical
                    : (worstSeverity == HealthSeverity.Warning ? Warning : PulseGreen);

                using (var p = RoundedRect(new Rectangle(1, 1, 30, 30), 7))
                using (var bg = new SolidBrush(Color.FromArgb(20, 22, 26)))
                using (var pen = new Pen(accent, 2.2f))
                {
                    g.FillPath(bg, p);
                    g.DrawPath(pen, p);
                }

                string txt = tempC.HasValue ? tempC.Value.ToString() : "--";
                using (var f = new Font(MonoFamily, 11.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var br = new SolidBrush(accent))
                {
                    g.DrawString(txt, f, br, new RectangleF(0, 1, 32, 31), sf);
                }

                IntPtr hIco = bmp.GetHicon();
                try
                {
                    using (var tmp = Icon.FromHandle(hIco))
                        return (Icon)tmp.Clone();
                }
                finally { NativeInterop.DestroyIcon(hIco); }
            }
        }

        public static Color GetHealthColor(int percent, HealthSeverity sev)
        {
            if (sev == HealthSeverity.Critical || (percent >= 0 && percent < 50)) return Critical;
            if (sev == HealthSeverity.Warning || (percent >= 0 && percent < 80)) return Warning;
            if (percent < 0 || sev == HealthSeverity.Unknown) return TextMuted;
            return PulseGreen;
        }

        public static Color GetSeverityBg(HealthSeverity sev)
        {
            switch (sev)
            {
                case HealthSeverity.Good: return PulseGreenBg;
                case HealthSeverity.Warning: return WarningBg;
                case HealthSeverity.Critical: return CriticalBg;
                default: return BgPill;
            }
        }

        public static Color GetTempColor(int? tempC, int warnC, int critC)
        {
            if (!tempC.HasValue) return TextMuted;
            if (tempC.Value >= critC) return Critical;
            if (tempC.Value >= warnC) return Warning;
            if (tempC.Value <= 42) return PulseGreen;
            return PulseCyan;
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            if (radius <= 0 || r.Width < d || r.Height < d)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
