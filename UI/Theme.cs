using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.UI
{
    internal static class Theme
    {
        public static bool IsLight { get; private set; }
        public static float Scale { get; private set; }

        // Dynamic palette (Dark = Matte Obsidian, Light = Matte Alabaster)
        public static Color BgRail;
        public static Color BgWorkspace;
        public static Color BgCard;
        public static Color BgCardHover;
        public static Color BgCardSelected;
        public static Color BgWell;
        public static Color BgRowAlt;
        public static Color BgPill;
        public static Color BgGridSelect;
        public static Color BgNavHover;
        public static Color BgPendingCell;

        public static Color BorderSubtle;
        public static Color Border;
        public static Color BorderBright;
        public static Color NavSelectedBorder;

        public static Color TextPrimary;
        public static Color TextSecondary;
        public static Color TextMuted;

        public static Color PulseGreen;
        public static Color PulseGreenHover;
        public static Color PulseGreenPressed;
        public static Color PrimaryButtonFg;
        public static Color PulseCyan;
        public static Color PulseGreenBg;
        public static Color Warning;
        public static Color WarningBg;
        public static Color WarningHover;
        public static Color WarningPressed;
        public static Color Critical;
        public static Color CriticalBg;
        public static Color CriticalHover;
        public static Color CriticalPressed;
        public static Color PulsePurple;

        public static int DwmBorderBgr;

        private static readonly PrivateFontCollection _pfc = new PrivateFontCollection();
        private static FontFamily _jakartaMedium;
        private static FontFamily _jakartaSemiBold;
        private static FontFamily _jakartaBold;

        private static readonly string UiFamily = HasFont("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        private static readonly string UiSemiFamily = HasFont("Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI Semibold";
        private static readonly string MonoFamily = HasFont("Cascadia Mono") ? "Cascadia Mono" : "Consolas";

        public static Font FontBrand;
        public static Font FontPageTitle;
        public static Font FontSection;
        public static Font FontCardTitle;
        public static Font FontNav;
        public static Font FontNavActive;
        public static Font FontBody;
        public static Font FontBodyBold;
        public static Font FontSmall;
        public static Font FontSmallBold;
        public static Font FontTiny;

        public static Font FontMono;
        public static Font FontMonoBold;
        public static Font FontMetricLg;
        public static Font FontMetricHero;

        private static Bitmap _cachedLogo;
        private static Icon _cachedIcon;

        static Theme()
        {
            LoadEmbeddedFonts();
            Scale = DetectSystemDpiScale();
            RebuildFonts();
            SetLightMode(false);
        }

        private static void LoadEmbeddedFonts()
        {
            LoadEmbeddedFontResource("PlusJakartaSans-Medium.ttf");
            LoadEmbeddedFontResource("PlusJakartaSans-SemiBold.ttf");
            LoadEmbeddedFontResource("PlusJakartaSans-Bold.ttf");

            foreach (var fam in _pfc.Families)
            {
                if (string.Equals(fam.Name, "Plus Jakarta Sans Medium", StringComparison.OrdinalIgnoreCase))
                    _jakartaMedium = fam;
                else if (string.Equals(fam.Name, "Plus Jakarta Sans SemiBold", StringComparison.OrdinalIgnoreCase))
                    _jakartaSemiBold = fam;
                else if (string.Equals(fam.Name, "Plus Jakarta Sans", StringComparison.OrdinalIgnoreCase))
                    _jakartaBold = fam;
            }
        }

        private static void LoadEmbeddedFontResource(string resourceName)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(resourceName))
                {
                    if (s == null) return;
                    byte[] data = new byte[s.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = s.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);
                    try
                    {
                        Marshal.Copy(data, 0, ptr, data.Length);
                        uint dummy;
                        NativeInterop.AddFontMemResourceEx(ptr, (uint)data.Length, IntPtr.Zero, out dummy);
                        _pfc.AddMemoryFont(ptr, data.Length);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(ptr);
                    }
                }
            }
            catch { }
        }

        private static float DetectSystemDpiScale()
        {
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    float s = g.DpiX / 96.0f;
                    if (s < 1.0f) s = 1.0f;
                    if (s > 3.0f) s = 3.0f;
                    return s;
                }
            }
            catch { return 1.0f; }
        }

        public static void OverrideScaleForTesting(float scale)
        {
            if (scale < 1.0f) scale = 1.0f;
            if (scale > 2.5f) scale = 2.5f;
            Scale = scale;
            RebuildFonts();
        }

        public static int S(int px)
        {
            return (int)Math.Round(px * Scale);
        }

        public static float Sf(float px)
        {
            return px * Scale;
        }

        public static Size Sz(int w, int h)
        {
            return new Size(S(w), S(h));
        }

        public static Point Pt(int x, int y)
        {
            return new Point(S(x), S(y));
        }

        public static Padding Pad(int all)
        {
            int v = S(all);
            return new Padding(v);
        }

        public static Padding Pad(int left, int top, int right, int bottom)
        {
            return new Padding(S(left), S(top), S(right), S(bottom));
        }

        private static Font MakeUiFont(FontFamily embedded, string fallbackFamily, float pxAt96Dpi, FontStyle style)
        {
            float px = pxAt96Dpi * Scale;
            if (embedded != null)
            {
                FontStyle actual = embedded.IsStyleAvailable(style) ? style : FontStyle.Regular;
                return new Font(embedded, px, actual, GraphicsUnit.Pixel);
            }
            return new Font(fallbackFamily, px, style, GraphicsUnit.Pixel);
        }

        private static Font MakeMonoFont(float pxAt96Dpi, FontStyle style)
        {
            return new Font(MonoFamily, pxAt96Dpi * Scale, style, GraphicsUnit.Pixel);
        }

        private static void RebuildFonts()
        {
            // Plus Jakarta Sans (Medium / SemiBold / Bold) — enlarged +2px over v2.1 for crisp readability
            FontBrand      = MakeUiFont(_jakartaBold,     UiSemiFamily, 17.5f, FontStyle.Bold);
            FontPageTitle  = MakeUiFont(_jakartaBold,     UiSemiFamily, 20.0f, FontStyle.Bold);
            FontSection    = MakeUiFont(_jakartaSemiBold, UiSemiFamily, 14.5f, FontStyle.Regular);
            FontCardTitle  = MakeUiFont(_jakartaBold,     UiSemiFamily, 15.0f, FontStyle.Bold);
            FontNav        = MakeUiFont(_jakartaMedium,   UiFamily,     14.5f, FontStyle.Regular);
            FontNavActive  = MakeUiFont(_jakartaBold,     UiSemiFamily, 14.5f, FontStyle.Bold);
            FontBody       = MakeUiFont(_jakartaMedium,   UiFamily,     14.0f, FontStyle.Regular);
            FontBodyBold   = MakeUiFont(_jakartaBold,     UiSemiFamily, 14.0f, FontStyle.Bold);
            FontSmall      = MakeUiFont(_jakartaMedium,   UiFamily,     13.0f, FontStyle.Regular);
            FontSmallBold  = MakeUiFont(_jakartaSemiBold, UiSemiFamily, 13.0f, FontStyle.Regular);
            FontTiny       = MakeUiFont(_jakartaMedium,   UiFamily,     12.0f, FontStyle.Regular);

            FontMono       = MakeMonoFont(13.5f, FontStyle.Regular);
            FontMonoBold   = MakeMonoFont(13.5f, FontStyle.Bold);
            FontMetricLg   = MakeUiFont(_jakartaBold, MonoFamily, 22.5f, FontStyle.Bold);
            FontMetricHero = MakeUiFont(_jakartaBold, MonoFamily, 36.5f, FontStyle.Bold);
        }

        public static void SetLightMode(bool light)
        {
            IsLight = light;
            if (!light)
            {
                // Matte Obsidian Neutral Palette (Dark Mode)
                BgRail = Color.FromArgb(16, 16, 18);              // #101012
                BgWorkspace = Color.FromArgb(22, 22, 25);         // #161619
                BgCard = Color.FromArgb(28, 28, 32);              // #1C1C20
                BgCardHover = Color.FromArgb(35, 35, 41);         // #232329
                BgCardSelected = Color.FromArgb(32, 32, 37);      // #202025
                BgWell = Color.FromArgb(18, 18, 21);              // #121215
                BgRowAlt = Color.FromArgb(21, 21, 25);            // #151519
                BgPill = Color.FromArgb(34, 34, 40);              // #222228
                BgGridSelect = Color.FromArgb(30, 42, 52);
                BgNavHover = Color.FromArgb(24, 24, 29);
                BgPendingCell = Color.FromArgb(29, 29, 35);

                BorderSubtle = Color.FromArgb(34, 34, 40);        // #222228
                Border = Color.FromArgb(42, 42, 48);              // #2A2A30
                BorderBright = Color.FromArgb(58, 58, 66);        // #3A3A42
                NavSelectedBorder = Color.FromArgb(66, 255, 255, 255);

                TextPrimary = Color.FromArgb(240, 241, 244);      // #F0F1F4
                TextSecondary = Color.FromArgb(154, 156, 166);    // #9A9CA6
                TextMuted = Color.FromArgb(100, 103, 115);        // #646773

                PulseGreen = Color.FromArgb(16, 232, 138);        // #10E88A
                PulseGreenHover = Color.FromArgb(26, 240, 148);
                PulseGreenPressed = Color.FromArgb(14, 185, 110);
                PrimaryButtonFg = Color.FromArgb(12, 16, 14);
                PulseCyan = Color.FromArgb(6, 214, 214);          // #06D6D6
                PulseGreenBg = Color.FromArgb(18, 42, 32);        // #122A20
                Warning = Color.FromArgb(245, 158, 11);           // #F59E0B
                WarningBg = Color.FromArgb(44, 34, 15);           // #2C220F
                WarningHover = Color.FromArgb(56, 42, 17);
                WarningPressed = Color.FromArgb(62, 46, 18);
                Critical = Color.FromArgb(244, 63, 94);           // #F43F5E
                CriticalBg = Color.FromArgb(48, 20, 27);          // #30141B
                CriticalHover = Color.FromArgb(58, 22, 31);
                CriticalPressed = Color.FromArgb(65, 22, 32);
                PulsePurple = Color.FromArgb(168, 85, 247);       // #A855F7

                DwmBorderBgr = 0x00302A2A;
            }
            else
            {
                // Matte Alabaster Neutral Palette (Light Mode — crisp, high contrast)
                BgRail = Color.FromArgb(241, 242, 246);           // #F1F2F6
                BgWorkspace = Color.FromArgb(248, 249, 251);      // #F8F9FB
                BgCard = Color.FromArgb(255, 255, 255);           // #FFFFFF
                BgCardHover = Color.FromArgb(240, 242, 247);      // #F0F2F7
                BgCardSelected = Color.FromArgb(255, 255, 255);   // #FFFFFF
                BgWell = Color.FromArgb(236, 238, 244);           // #ECEEF4
                BgRowAlt = Color.FromArgb(245, 246, 250);         // #F5F6FA
                BgPill = Color.FromArgb(228, 231, 239);           // #E4E7EF
                BgGridSelect = Color.FromArgb(218, 243, 232);     // #DAF3E8
                BgNavHover = Color.FromArgb(230, 233, 240);
                BgPendingCell = Color.FromArgb(219, 223, 232);

                BorderSubtle = Color.FromArgb(228, 231, 238);     // #E4E7EE
                Border = Color.FromArgb(212, 216, 226);           // #D4D8E2
                BorderBright = Color.FromArgb(180, 187, 200);     // #B4BBC8
                NavSelectedBorder = Color.FromArgb(196, 204, 216);

                TextPrimary = Color.FromArgb(17, 20, 26);         // #11141A
                TextSecondary = Color.FromArgb(78, 85, 100);      // #4E5564
                TextMuted = Color.FromArgb(118, 125, 142);        // #767D8E

                PulseGreen = Color.FromArgb(5, 150, 105);         // #059669
                PulseGreenHover = Color.FromArgb(4, 130, 91);
                PulseGreenPressed = Color.FromArgb(6, 110, 78);
                PrimaryButtonFg = Color.White;
                PulseCyan = Color.FromArgb(8, 145, 178);          // #0891B2
                PulseGreenBg = Color.FromArgb(232, 250, 242);     // #E8FAF2
                Warning = Color.FromArgb(217, 119, 6);            // #D97706
                WarningBg = Color.FromArgb(254, 247, 224);        // #FEF7E0
                WarningHover = Color.FromArgb(253, 238, 198);
                WarningPressed = Color.FromArgb(252, 228, 170);
                Critical = Color.FromArgb(225, 29, 72);           // #E11D48
                CriticalBg = Color.FromArgb(255, 238, 242);       // #FFEEF2
                CriticalHover = Color.FromArgb(255, 224, 232);
                CriticalPressed = Color.FromArgb(254, 206, 218);
                PulsePurple = Color.FromArgb(124, 58, 237);       // #7C3AED

                DwmBorderBgr = 0x00E2D8D4;
            }
        }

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
                Color accent = worstSeverity == HealthSeverity.Critical ? Color.FromArgb(244, 63, 94)
                    : (worstSeverity == HealthSeverity.Warning ? Color.FromArgb(245, 158, 11) : Color.FromArgb(16, 232, 138));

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
