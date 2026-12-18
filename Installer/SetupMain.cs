using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DiskPulseSetup
{
    internal static class NativeWin
    {
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWA_BORDER_COLOR = 34;

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string subApp, string subId);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public static void ApplyDark(IntPtr hwnd)
        {
            try
            {
                int dark = 1, round = 2, border = 0x00302A2A;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
            }
            catch { }
        }

        public static void Drag(IntPtr hwnd)
        {
            ReleaseCapture();
            SendMessage(hwnd, 0xA1, 0x2, 0);
        }
    }

    internal static class SetupTheme
    {
        public static readonly Color BgRail = Color.FromArgb(16, 16, 18);
        public static readonly Color BgBody = Color.FromArgb(22, 22, 25);
        public static readonly Color BgCard = Color.FromArgb(28, 28, 32);
        public static readonly Color BgWell = Color.FromArgb(18, 18, 21);
        public static readonly Color Border = Color.FromArgb(42, 42, 48);
        public static readonly Color BorderBright = Color.FromArgb(58, 58, 66);
        public static readonly Color TextPrimary = Color.FromArgb(240, 241, 244);
        public static readonly Color TextSecondary = Color.FromArgb(154, 156, 166);
        public static readonly Color TextMuted = Color.FromArgb(100, 103, 115);
        public static readonly Color PulseGreen = Color.FromArgb(16, 232, 138);
        public static readonly Color PulseCyan = Color.FromArgb(6, 214, 214);
        public static readonly Color Critical = Color.FromArgb(244, 63, 94);

        private static Font PxFont(string family, float pt, FontStyle style)
        {
            return new Font(family, pt * (96.0f / 72.0f), style, GraphicsUnit.Pixel);
        }

        public static readonly Font FontHero = PxFont("Segoe UI Semibold", 15f, FontStyle.Regular);
        public static readonly Font FontTitle = PxFont("Segoe UI Semibold", 11.5f, FontStyle.Regular);
        public static readonly Font FontBody = PxFont("Segoe UI", 9.25f, FontStyle.Regular);
        public static readonly Font FontSmall = PxFont("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font FontSmallBold = PxFont("Segoe UI Semibold", 8.5f, FontStyle.Regular);
        public static readonly Font FontMono = PxFont("Consolas", 8.5f, FontStyle.Regular);

        public static GraphicsPath Rounded(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Bitmap LoadLogo()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("DiskPulse.png"))
                    if (s != null) return new Bitmap(s);
            }
            catch { }
            return null;
        }

        public static Icon LoadIcon()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("DiskPulse.ico"))
                    if (s != null) return new Icon(s);
            }
            catch { }
            return SystemIcons.Application;
        }

        public static string LoadLicense()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE.txt"))
                if (s != null)
                using (var r = new StreamReader(s, Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch { }
            return "DiskPulse Freeware License (MIT).";
        }
    }

    internal class WizButton : Control
    {
        private bool _hover;
        public bool Primary { get; set; }
        public bool Danger { get; set; }

        public WizButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Size = new Size(98, 32);
            Font = SetupTheme.FontSmallBold;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : SetupTheme.BgBody);

            Color bg, brd, fg;
            if (!Enabled) { bg = SetupTheme.BgWell; brd = SetupTheme.Border; fg = SetupTheme.TextMuted; }
            else if (Primary) { bg = _hover ? Color.FromArgb(30, 242, 150) : SetupTheme.PulseGreen; brd = bg; fg = Color.FromArgb(12, 16, 14); }
            else if (Danger) { bg = _hover ? Color.FromArgb(65, 22, 32) : Color.FromArgb(48, 20, 27); brd = SetupTheme.Critical; fg = SetupTheme.Critical; }
            else { bg = _hover ? Color.FromArgb(38, 38, 45) : SetupTheme.BgCard; brd = _hover ? SetupTheme.BorderBright : SetupTheme.Border; fg = SetupTheme.TextPrimary; }

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = SetupTheme.Rounded(rect, 7))
            using (var b = new SolidBrush(bg))
            using (var pen = new Pen(brd, 1f))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal class WizProgressBar : Control
    {
        private int _pct;
        public int Percent { get { return _pct; } set { _pct = Math.Max(0, Math.Min(100, value)); Invalidate(); } }

        public WizProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Height = 12;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SetupTheme.BgBody);
            var tr = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var tp = SetupTheme.Rounded(tr, 6))
            using (var tb = new SolidBrush(SetupTheme.BgWell))
            {
                g.FillPath(tb, tp);
                if (_pct > 0)
                {
                    int fw = Math.Max(10, (int)(tr.Width * (_pct / 100.0)));
                    var fr = new Rectangle(0, 0, Math.Min(fw, tr.Width), tr.Height);
                    using (var fp = SetupTheme.Rounded(fr, 6))
                    using (var grad = new LinearGradientBrush(fr, SetupTheme.PulseCyan, SetupTheme.PulseGreen, LinearGradientMode.Horizontal))
                        g.FillPath(grad, fp);
                }
                using (var pen = new Pen(SetupTheme.Border, 1f)) g.DrawPath(pen, tp);
            }
        }
    }

    internal class SetupWizardForm : Form
    {
        private readonly Bitmap _logo;
        private readonly string[] _steps = new string[] { "Welcome", "License Agreement", "Install Location", "Options", "Install" };
        private int _step;

        private Panel _rail;
        private Panel _body;
        private Panel _footer;
        private WizButton _btnBack;
        private WizButton _btnNext;
        private WizButton _btnCancel;

        // Step panels
        private Panel _pWelcome, _pLicense, _pLocation, _pOptions, _pInstall;
        private CheckBox _chkAccept;
        private TextBox _txtPath;
        private Label _lblSpace;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkAutorun;
        private CheckBox _chkTray;
        private WizProgressBar _progBar;
        private Label _lblProgDetail;
        private CheckBox _chkLaunchAfter;
        private bool _installDone;
        private string _installedExePath;

        public SetupWizardForm()
        {
            _logo = SetupTheme.LoadLogo();
            Text = "DiskPulse v2.3 Setup";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(710, 500);
            BackColor = SetupTheme.BgRail;
            ForeColor = SetupTheme.TextPrimary;
            Font = SetupTheme.FontBody;
            DoubleBuffered = true;
            Icon = SetupTheme.LoadIcon();

            BuildUi();
            Load += delegate { NativeWin.ApplyDark(Handle); ShowStep(0); };
        }

        private void BuildUi()
        {
            // Left Step Rail
            _rail = new Panel { Dock = DockStyle.Left, Width = 205, BackColor = SetupTheme.BgRail };
            _rail.Paint += PaintRail;
            _rail.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) NativeWin.Drag(Handle); };

            // Right Body Container
            var rightWrap = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgRail, Padding = new Padding(0, 8, 8, 8) };
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody, Padding = new Padding(1) };
            frame.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(SetupTheme.Border, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1);
            };

            // Top drag / close bar
            var topBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = SetupTheme.BgBody };
            topBar.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) NativeWin.Drag(Handle); };
            var lblTop = new Label { Text = "DiskPulse v2.3 Setup Wizard", Font = SetupTheme.FontSmall, ForeColor = SetupTheme.TextMuted, Location = new Point(22, 12), AutoSize = true };
            lblTop.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) NativeWin.Drag(Handle); };
            var closeBtn = new Label { Text = "×", Font = new Font("Segoe UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel), ForeColor = SetupTheme.TextSecondary, Size = new Size(34, 30), TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Right, Cursor = Cursors.Hand };
            closeBtn.MouseEnter += delegate { closeBtn.BackColor = SetupTheme.Critical; closeBtn.ForeColor = Color.White; };
            closeBtn.MouseLeave += delegate { closeBtn.BackColor = SetupTheme.BgBody; closeBtn.ForeColor = SetupTheme.TextSecondary; };
            closeBtn.Click += delegate { Close(); };
            topBar.Controls.Add(lblTop);
            topBar.Controls.Add(closeBtn);

            // Footer Buttons
            _footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = SetupTheme.BgBody, Padding = new Padding(22, 12, 22, 12) };
            _footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(SetupTheme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
            };

            _btnCancel = new WizButton { Text = "Cancel", Width = 86, Height = 32, Location = new Point(22, 13) };
            _btnCancel.Click += delegate { Close(); };

            _btnNext = new WizButton { Text = "Next  ›", Width = 104, Height = 32, Primary = true, Anchor = AnchorStyles.Right | AnchorStyles.Top, Location = new Point(frame.Width - 130, 13) };
            _btnNext.Click += OnNextClick;

            _btnBack = new WizButton { Text = "‹  Back", Width = 92, Height = 32, Anchor = AnchorStyles.Right | AnchorStyles.Top, Location = new Point(frame.Width - 230, 13) };
            _btnBack.Click += delegate { if (_step > 0 && !_installDone) ShowStep(_step - 1); };

            _footer.Controls.Add(_btnCancel);
            _footer.Controls.Add(_btnBack);
            _footer.Controls.Add(_btnNext);

            _body = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody, Padding = new Padding(24, 8, 24, 12) };

            BuildStepPanels();
            _body.Controls.AddRange(new Control[] { _pWelcome, _pLicense, _pLocation, _pOptions, _pInstall });

            frame.Controls.Add(_body);
            frame.Controls.Add(topBar);
            frame.Controls.Add(_footer);
            rightWrap.Controls.Add(frame);

            Controls.Add(rightWrap);
            Controls.Add(_rail);
        }

        private void PaintRail(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(SetupTheme.BgRail);

            if (_logo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_logo, new Rectangle(22, 22, 34, 34));
            }
            TextRenderer.DrawText(g, "DiskPulse", SetupTheme.FontTitle, new Rectangle(64, 21, 130, 22), SetupTheme.TextPrimary, TextFormatFlags.Left);
            TextRenderer.DrawText(g, "Free Edition · v2.2", SetupTheme.FontSmall, new Rectangle(64, 41, 130, 16), SetupTheme.TextMuted, TextFormatFlags.Left);

            for (int i = 0; i < _steps.Length; i++)
            {
                var r = new Rectangle(14, 90 + i * 44, _rail.Width - 28, 36);
                bool active = (i == _step);
                bool done = (i < _step) || _installDone;

                if (active)
                {
                    using (var p = SetupTheme.Rounded(r, 8))
                    using (var b = new SolidBrush(SetupTheme.BgCard))
                    {
                        g.FillPath(b, p);
                        g.SetClip(p);
                        using (var gb = new LinearGradientBrush(r, Color.Transparent, Color.FromArgb(66, SetupTheme.PulseGreen), LinearGradientMode.Horizontal))
                        {
                            var cb = new ColorBlend();
                            cb.Positions = new float[] { 0.0f, 0.40f, 0.80f, 1.0f };
                            cb.Colors = new Color[]
                            {
                                Color.FromArgb(0, SetupTheme.PulseGreen),
                                Color.FromArgb(0, SetupTheme.PulseGreen),
                                Color.FromArgb(24, SetupTheme.PulseGreen),
                                Color.FromArgb(68, SetupTheme.PulseGreen)
                            };
                            gb.InterpolationColors = cb;
                            g.FillRectangle(gb, r);
                        }
                        using (var bar = new SolidBrush(SetupTheme.PulseGreen))
                            g.FillRectangle(bar, r.Right - 4, r.Y + 6, 3, r.Height - 12);
                        g.ResetClip();
                        using (var pen = new Pen(SetupTheme.BorderBright, 1f)) g.DrawPath(pen, p);
                    }
                }

                string num = done && !active ? "✓" : (i + 1).ToString();
                Color nc = active ? SetupTheme.PulseGreen : (done ? SetupTheme.PulseGreen : SetupTheme.TextMuted);
                TextRenderer.DrawText(g, num, SetupTheme.FontSmallBold, new Rectangle(r.X + 10, r.Y, 20, r.Height), nc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, _steps[i], active ? SetupTheme.FontSmallBold : SetupTheme.FontSmall,
                    new Rectangle(r.X + 34, r.Y, r.Width - 42, r.Height),
                    active ? SetupTheme.TextPrimary : (done ? SetupTheme.TextSecondary : SetupTheme.TextMuted),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }

            TextRenderer.DrawText(g, "100% Free & Local\nNo Telemetry · No Ads", SetupTheme.FontSmall,
                new Rectangle(20, _rail.Height - 54, 165, 36), SetupTheme.TextMuted, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }

        private void BuildStepPanels()
        {
            // Step 0: Welcome
            _pWelcome = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody };
            var pic = new PictureBox { Image = _logo, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(64, 64), Location = new Point(0, 10), BackColor = Color.Transparent };
            var h1 = new Label { Text = "Welcome to DiskPulse Setup", Font = SetupTheme.FontHero, ForeColor = SetupTheme.TextPrimary, Location = new Point(78, 12), AutoSize = true };
            var hSub = new Label { Text = "Lightweight Native Disk Health & S.M.A.R.T. Diagnostics", UseMnemonic = false, Font = SetupTheme.FontSmall, ForeColor = SetupTheme.PulseGreen, Location = new Point(80, 44), AutoSize = true };
            var body = new Label
            {
                UseMnemonic = false,
                Text = "This wizard will install DiskPulse v2.2 on your computer.\n\n" +
                       "What's included:\n" +
                       "  •  Native NVMe, SATA, and USB SAT S.M.A.R.T. health telemetry\n" +
                       "  •  Non-destructive Surface Read Scanner & Auto-Poll Self-Test\n" +
                       "  •  Real-time Disk Performance & Random Seek Benchmark\n" +
                       "  •  Multi-day Temp/Health Trends, SSD TRIM, APM/AAM & Reports\n" +
                       "  •  Bilingual UI (EN / ID), USB Hot-Plug, Zero forced autorun\n\n" +
                       "Click Next to review the Terms & License Agreement.",
                Font = SetupTheme.FontBody,
                ForeColor = SetupTheme.TextSecondary,
                Location = new Point(2, 92),
                Size = new Size(440, 260)
            };
            _pWelcome.Controls.AddRange(new Control[] { pic, h1, hSub, body });

            // Step 1: License Agreement (EULA)
            _pLicense = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody };
            var lTitle = new Label { Text = "License Agreement & Terms of Use", UseMnemonic = false, Font = SetupTheme.FontTitle, ForeColor = SetupTheme.TextPrimary, Dock = DockStyle.Top, Height = 28 };
            var lSub = new Label { Text = "Please read the following Terms and Agreement carefully before installing.", UseMnemonic = false, Font = SetupTheme.FontSmall, ForeColor = SetupTheme.TextMuted, Dock = DockStyle.Top, Height = 24 };
            var txtLic = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                BackColor = SetupTheme.BgWell,
                ForeColor = SetupTheme.TextSecondary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = SetupTheme.FontMono,
                Text = SetupTheme.LoadLicense().Replace("\r\n", "\n").Replace("\n", "\r\n")
            };
            txtLic.HandleCreated += delegate { NativeWin.SetWindowTheme(txtLic.Handle, "DarkMode_Explorer", null); };

            _chkAccept = new CheckBox
            {
                Text = "I have read and accept the License Agreement && Terms of Use",
                Dock = DockStyle.Bottom,
                Height = 36,
                Font = SetupTheme.FontSmallBold,
                ForeColor = SetupTheme.TextPrimary,
                BackColor = SetupTheme.BgBody,
                Cursor = Cursors.Hand
            };
            _chkAccept.CheckedChanged += delegate { UpdateNavButtons(); };
            _pLicense.Controls.Add(txtLic);
            _pLicense.Controls.Add(lSub);
            _pLicense.Controls.Add(lTitle);
            _pLicense.Controls.Add(_chkAccept);

            // Step 2: Install Location
            _pLocation = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody };
            var pTitle = new Label { Text = "Choose Install Location", Font = SetupTheme.FontTitle, ForeColor = SetupTheme.TextPrimary, Location = new Point(0, 6), AutoSize = true };
            var pDesc = new Label { Text = "Setup will install DiskPulse into the following folder. To install in a different folder, click Browse.", Font = SetupTheme.FontBody, ForeColor = SetupTheme.TextSecondary, Location = new Point(0, 38), Size = new Size(440, 44) };
            var pLbl = new Label { Text = "Destination Folder:", Font = SetupTheme.FontSmallBold, ForeColor = SetupTheme.TextSecondary, Location = new Point(0, 102), AutoSize = true };
            _txtPath = new TextBox
            {
                Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "DiskPulse"),
                Location = new Point(0, 126),
                Width = 342,
                BackColor = SetupTheme.BgWell,
                ForeColor = SetupTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = SetupTheme.FontMono
            };
            _txtPath.TextChanged += delegate { UpdateSpaceInfo(); };

            var btnBrowse = new WizButton { Text = "Browse...", Location = new Point(350, 122), Width = 88, Height = 28 };
            btnBrowse.Click += delegate
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Select DiskPulse installation folder";
                    dlg.SelectedPath = _txtPath.Text;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        string sel = dlg.SelectedPath;
                        if (!sel.EndsWith("DiskPulse", StringComparison.OrdinalIgnoreCase))
                            sel = Path.Combine(sel, "DiskPulse");
                        _txtPath.Text = sel;
                    }
                }
            };

            _lblSpace = new Label { Font = SetupTheme.FontSmall, ForeColor = SetupTheme.TextMuted, Location = new Point(0, 168), Size = new Size(440, 46) };
            UpdateSpaceInfo();
            _pLocation.Controls.AddRange(new Control[] { pTitle, pDesc, pLbl, _txtPath, btnBrowse, _lblSpace });

            // Step 3: Additional Options
            _pOptions = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody };
            var oTitle = new Label { Text = "Select Additional Tasks", Font = SetupTheme.FontTitle, ForeColor = SetupTheme.TextPrimary, Location = new Point(0, 6), AutoSize = true };
            var oDesc = new Label { Text = "Choose shortcuts and optional background behavior. Autorun and Tray monitor are OFF by default.", Font = SetupTheme.FontBody, ForeColor = SetupTheme.TextSecondary, Location = new Point(0, 38), Size = new Size(440, 42) };

            _chkDesktop = MakeOptionCheck("Create a Desktop shortcut", true, 96);
            _chkStartMenu = MakeOptionCheck("Create Start Menu shortcuts (DiskPulse + Uninstall)", true, 132);
            _chkAutorun = MakeOptionCheck("Launch DiskPulse automatically when Windows starts (optional)", false, 184);
            _chkTray = MakeOptionCheck("Enable System Tray temperature monitor on close (optional)", false, 220);

            var note = new Label
            {
                Text = "Note: DiskPulse never modifies Windows Explorer drive icons or installs hidden services.",
                Font = SetupTheme.FontSmall,
                ForeColor = SetupTheme.PulseGreen,
                Location = new Point(0, 274),
                Size = new Size(440, 36)
            };
            _pOptions.Controls.AddRange(new Control[] { oTitle, oDesc, _chkDesktop, _chkStartMenu, _chkAutorun, _chkTray, note });

            // Step 4: Installing / Complete
            _pInstall = new Panel { Dock = DockStyle.Fill, BackColor = SetupTheme.BgBody };
            var iTitle = new Label { Text = "Installing DiskPulse", Font = SetupTheme.FontTitle, ForeColor = SetupTheme.TextPrimary, Location = new Point(0, 12), AutoSize = true };
            _lblProgDetail = new Label { Text = "Preparing installation...", Font = SetupTheme.FontSmall, ForeColor = SetupTheme.TextSecondary, Location = new Point(0, 56), Size = new Size(440, 24) };
            _progBar = new WizProgressBar { Location = new Point(0, 88), Width = 440, Height = 12 };
            _chkLaunchAfter = MakeOptionCheck("Launch DiskPulse v2.2 now", true, 134);
            _chkLaunchAfter.Visible = false;
            _pInstall.Controls.AddRange(new Control[] { iTitle, _lblProgDetail, _progBar, _chkLaunchAfter });
        }

        private CheckBox MakeOptionCheck(string text, bool isChecked, int y)
        {
            return new CheckBox
            {
                Text = text,
                Checked = isChecked,
                Location = new Point(2, y),
                Size = new Size(436, 26),
                Font = SetupTheme.FontBody,
                ForeColor = SetupTheme.TextPrimary,
                BackColor = SetupTheme.BgBody,
                Cursor = Cursors.Hand
            };
        }

        private void UpdateSpaceInfo()
        {
            try
            {
                string root = Path.GetPathRoot(_txtPath.Text);
                if (!string.IsNullOrEmpty(root))
                {
                    var di = new DriveInfo(root);
                    _lblSpace.Text = string.Format("Space required: ~0.6 MB\nSpace available on {0}: {1:0.0} GB",
                        di.Name, di.AvailableFreeSpace / 1073741824.0);
                    return;
                }
            }
            catch { }
            _lblSpace.Text = "Space required: ~0.6 MB";
        }

        public void ShowStep(int step)
        {
            _step = step;
            _pWelcome.Visible = (step == 0);
            _pLicense.Visible = (step == 1);
            _pLocation.Visible = (step == 2);
            _pOptions.Visible = (step == 3);
            _pInstall.Visible = (step == 4);
            _rail.Invalidate();
            UpdateNavButtons();
        }

        private void UpdateNavButtons()
        {
            _btnBack.Visible = (_step > 0 && _step < 4);
            _btnCancel.Visible = !_installDone;
            if (_step == 1)
            {
                _btnNext.Text = "Next  ›";
                _btnNext.Enabled = _chkAccept.Checked;
            }
            else if (_step == 3)
            {
                _btnNext.Text = "Install";
                _btnNext.Enabled = true;
            }
            else if (_step == 4)
            {
                _btnNext.Text = _installDone ? "Finish" : "Installing...";
                _btnNext.Enabled = _installDone;
            }
            else
            {
                _btnNext.Text = "Next  ›";
                _btnNext.Enabled = true;
            }
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_installDone)
            {
                if (_chkLaunchAfter.Checked && File.Exists(_installedExePath))
                {
                    try { Process.Start(_installedExePath); } catch { }
                }
                Close();
                return;
            }

            if (_step < 3)
            {
                ShowStep(_step + 1);
            }
            else if (_step == 3)
            {
                ShowStep(4);
                RunInstallAsync();
            }
        }

        private void RunInstallAsync()
        {
            string targetDir = _txtPath.Text.Trim();
            bool desktop = _chkDesktop.Checked;
            bool startMenu = _chkStartMenu.Checked;
            bool autorun = _chkAutorun.Checked;
            bool tray = _chkTray.Checked;

            var t = new Thread(delegate()
            {
                try
                {
                    SetProg(10, "Stopping any running DiskPulse instance...");
                    foreach (var proc in Process.GetProcessesByName("DiskPulse"))
                    {
                        try { proc.CloseMainWindow(); if (!proc.WaitForExit(1500)) proc.Kill(); } catch { }
                    }

                    SetProg(25, "Creating installation directory...");
                    Directory.CreateDirectory(targetDir);

                    SetProg(45, "Extracting DiskPulse.exe, icon, and license...");
                    ExtractResource("DiskPulse.exe", Path.Combine(targetDir, "DiskPulse.exe"));
                    ExtractResource("DiskPulse.ico", Path.Combine(targetDir, "DiskPulse.ico"));
                    ExtractResource("LICENSE.txt", Path.Combine(targetDir, "LICENSE.txt"));

                    string uninstPath = Path.Combine(targetDir, "Uninstall.exe");
                    File.Copy(Assembly.GetExecutingAssembly().Location, uninstPath, true);
                    _installedExePath = Path.Combine(targetDir, "DiskPulse.exe");

                    SetProg(65, "Saving user preferences...");
                    string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskPulse");
                    Directory.CreateDirectory(dataDir);
                    string iniPath = Path.Combine(dataDir, "settings.ini");
                    if (!File.Exists(iniPath))
                    {
                        File.WriteAllText(iniPath,
                            "# DiskPulse Configuration\r\n" +
                            "StartWithWindows=" + (autorun ? "1" : "0") + "\r\n" +
                            "MinimizeToTray=" + (tray ? "1" : "0") + "\r\n" +
                            "AutoRefreshSeconds=0\r\n" +
                            "TempAlertEnabled=1\r\n" +
                            "TempAlertThresholdC=55\r\n" +
                            "HealthAlertEnabled=1\r\n" +
                            "HealthAlertThresholdPct=75\r\n" +
                            "PlayAlertSound=0\r\n", Encoding.UTF8);
                    }

                    using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (runKey != null)
                        {
                            if (autorun) runKey.SetValue("DiskPulse", "\"" + _installedExePath + "\" --minimized", RegistryValueKind.String);
                            else if (runKey.GetValue("DiskPulse") != null) runKey.DeleteValue("DiskPulse", false);
                        }
                    }

                    SetProg(80, "Creating Start Menu and Desktop shortcuts...");
                    string icoFile = Path.Combine(targetDir, "DiskPulse.ico");
                    if (desktop)
                    {
                        string deskLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "DiskPulse.lnk");
                        CreateShortcut(deskLnk, _installedExePath, "", targetDir, icoFile, "DiskPulse — Lightweight Disk Health Monitor");
                    }
                    if (startMenu)
                    {
                        string smDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "DiskPulse");
                        Directory.CreateDirectory(smDir);
                        CreateShortcut(Path.Combine(smDir, "DiskPulse.lnk"), _installedExePath, "", targetDir, icoFile, "DiskPulse — Lightweight Disk Health Monitor");
                        CreateShortcut(Path.Combine(smDir, "Uninstall DiskPulse.lnk"), uninstPath, "--uninstall", targetDir, icoFile, "Uninstall DiskPulse");
                    }

                    SetProg(92, "Registering in Windows Installed Apps...");
                    using (var ukey = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\DiskPulse"))
                    {
                        if (ukey != null)
                        {
                            ukey.SetValue("DisplayName", "DiskPulse", RegistryValueKind.String);
                            ukey.SetValue("DisplayVersion", "2.2.0", RegistryValueKind.String);
                            ukey.SetValue("Publisher", "DiskPulse Open Source", RegistryValueKind.String);
                            ukey.SetValue("DisplayIcon", icoFile, RegistryValueKind.String);
                            ukey.SetValue("InstallLocation", targetDir, RegistryValueKind.String);
                            ukey.SetValue("UninstallString", "\"" + uninstPath + "\" --uninstall", RegistryValueKind.String);
                            ukey.SetValue("EstimatedSize", 650, RegistryValueKind.DWord);
                            ukey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                            ukey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        }
                    }

                    SetProg(100, "DiskPulse v2.2 has been installed successfully!");
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _installDone = true;
                        _lblProgDetail.ForeColor = SetupTheme.PulseGreen;
                        _chkLaunchAfter.Visible = true;
                        _rail.Invalidate();
                        UpdateNavButtons();
                    });
                }
                catch (Exception ex)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _lblProgDetail.ForeColor = SetupTheme.Critical;
                        _lblProgDetail.Text = "Installation failed: " + ex.Message;
                        _btnCancel.Visible = true;
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void SetProg(int pct, string msg)
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke((MethodInvoker)delegate { _progBar.Percent = pct; _lblProgDetail.Text = msg; });
            Thread.Sleep(160);
        }

        private static void ExtractResource(string resName, string destPath)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) throw new Exception("Embedded resource missing: " + resName);
                using (var fs = File.Create(destPath)) s.CopyTo(fs);
            }
        }

        private static void CreateShortcut(string lnkPath, string target, string args, string workDir, string iconPath, string desc)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
            scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { args });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
    }

    internal class UninstallForm : Form
    {
        private readonly CheckBox _chkRemoveData;
        private readonly Label _lblStatus;
        private readonly WizButton _btnUninstall;
        private readonly WizButton _btnCancel;

        public UninstallForm()
        {
            Text = "Uninstall DiskPulse";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(460, 260);
            BackColor = SetupTheme.BgBody;
            ForeColor = SetupTheme.TextPrimary;
            Font = SetupTheme.FontBody;
            Icon = SetupTheme.LoadIcon();

            Paint += delegate(object s, PaintEventArgs e)
            {
                using (var p = new Pen(SetupTheme.BorderBright, 1f))
                    e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            };
            MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) NativeWin.Drag(Handle); };

            var logo = SetupTheme.LoadLogo();
            var pic = new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(42, 42), Location = new Point(24, 24), BackColor = Color.Transparent };
            var h1 = new Label { Text = "Uninstall DiskPulse v2.3", Font = SetupTheme.FontTitle, ForeColor = SetupTheme.TextPrimary, Location = new Point(78, 24), AutoSize = true };
            var desc = new Label
            {
                Text = "This will cleanly remove DiskPulse, its shortcuts, and Windows registry entries with zero leftover files.",
                Font = SetupTheme.FontSmall,
                ForeColor = SetupTheme.TextSecondary,
                Location = new Point(78, 50),
                Size = new Size(355, 38)
            };

            _chkRemoveData = new CheckBox
            {
                Text = "Also delete saved settings and temperature history logs",
                Location = new Point(26, 112),
                Size = new Size(400, 24),
                Font = SetupTheme.FontSmall,
                ForeColor = SetupTheme.TextPrimary,
                BackColor = SetupTheme.BgBody,
                Cursor = Cursors.Hand
            };

            _lblStatus = new Label { Location = new Point(26, 150), Size = new Size(405, 24), Font = SetupTheme.FontSmall, ForeColor = SetupTheme.TextMuted };

            _btnCancel = new WizButton { Text = "Cancel", Location = new Point(236, 202), Width = 92, Height = 32 };
            _btnCancel.Click += delegate { Close(); };

            _btnUninstall = new WizButton { Text = "Uninstall", Location = new Point(338, 202), Width = 98, Height = 32, Danger = true };
            _btnUninstall.Click += OnUninstall;

            Controls.AddRange(new Control[] { pic, h1, desc, _chkRemoveData, _lblStatus, _btnCancel, _btnUninstall });
            Load += delegate { NativeWin.ApplyDark(Handle); };
        }

        private void OnUninstall(object sender, EventArgs e)
        {
            _btnUninstall.Enabled = false;
            _btnCancel.Enabled = false;
            _lblStatus.Text = "Removing DiskPulse...";
            Application.DoEvents();

            try
            {
                foreach (var proc in Process.GetProcessesByName("DiskPulse"))
                {
                    try { proc.CloseMainWindow(); if (!proc.WaitForExit(1500)) proc.Kill(); } catch { }
                }

                string installDir = null;
                using (var uk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\DiskPulse", false))
                {
                    if (uk != null) installDir = uk.GetValue("InstallLocation") as string;
                }
                if (string.IsNullOrEmpty(installDir))
                    installDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

                // Remove shortcuts
                TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "DiskPulse.lnk"));
                TryDeleteDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "DiskPulse"));

                // Remove autorun & Uninstall registry entries
                using (var rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (rk != null && rk.GetValue("DiskPulse") != null) rk.DeleteValue("DiskPulse", false);

                Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\DiskPulse", false);

                // Remove files except running Uninstall.exe
                TryDeleteFile(Path.Combine(installDir, "DiskPulse.exe"));
                TryDeleteFile(Path.Combine(installDir, "DiskPulse.ico"));
                TryDeleteFile(Path.Combine(installDir, "LICENSE.txt"));

                if (_chkRemoveData.Checked)
                {
                    string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskPulse");
                    TryDeleteDir(dataDir);
                }

                // Schedule clean self-removal of Uninstall.exe + empty install folder
                string selfExe = Assembly.GetExecutingAssembly().Location;
                if (selfExe.StartsWith(installDir, StringComparison.OrdinalIgnoreCase))
                {
                    var psi = new ProcessStartInfo("cmd.exe",
                        string.Format("/c ping 127.0.0.1 -n 3 > nul & del /f /q \"{0}\" & rmdir \"{1}\"", selfExe, installDir))
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                }

                MessageBox.Show("DiskPulse has been completely uninstalled.", "DiskPulse Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                _lblStatus.ForeColor = SetupTheme.Critical;
                _lblStatus.Text = "Error: " + ex.Message;
                _btnCancel.Enabled = true;
            }
        }

        private static void TryDeleteFile(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }
        private static void TryDeleteDir(string p) { try { if (Directory.Exists(p)) Directory.Delete(p, true); } catch { } }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstall = Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location)
                .IndexOf("Uninstall", StringComparison.OrdinalIgnoreCase) >= 0;
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                }

                if (args.Length >= 2 && string.Equals(args[0], "--capture-wizard", StringComparison.OrdinalIgnoreCase))
                {
                    string outDir = args[1];
                    Directory.CreateDirectory(outDir);
                    using (var f = new SetupWizardForm())
                    {
                        f.Shown += delegate
                        {
                            Capture(f, Path.Combine(outDir, "setup_01_welcome.png"));
                            f.ShowStep(1);
                            Capture(f, Path.Combine(outDir, "setup_02_license.png"));
                            f.Close();
                        };
                        Application.Run(f);
                    }
                    return;
                }
            }

            if (uninstall) Application.Run(new UninstallForm());
            else Application.Run(new SetupWizardForm());
        }

        private static void Capture(Form f, string path)
        {
            Application.DoEvents();
            using (var b = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
                b.Save(path, ImageFormat.Png);
            }
        }
    }
}
