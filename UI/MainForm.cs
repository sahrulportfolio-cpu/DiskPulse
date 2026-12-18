using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Hardware;
using DiskPulse.Models;
using DiskPulse.UI.Panels;

namespace DiskPulse.UI
{
    internal class MainForm : Form
    {
        private readonly DiskScanner _scanner = new DiskScanner();
        private readonly AppConfig _config;
        private readonly Dictionary<string, DateTime> _alertCooldown = new Dictionary<string, DateTime>();
        private List<DiskInfo> _disks = new List<DiskInfo>();
        private int _selectedDiskIndex = -1;
        private bool _forceExit;

        private SidebarNav _sidebar;
        private Panel _rightOuter;
        private RoundedCard _workspaceFrame;
        private Panel _headerBar;
        private FlowLayoutPanel _rightControls;
        private Label _lblPageTitle;
        private ThemeToggleButton _btnTheme;
        private PulseButton _btnRefresh;
        private PulseButton _btnExport;
        private ToolTip _headerTip;
        private Control _contentHost;

        // 7 Views
        private OverviewView _overviewView;
        private SmartView _smartView;
        private TemperatureView _tempView;
        private SurfaceTestView _surfaceView;
        private PerformanceView _perfView;
        private InfoView _infoView;
        private SettingsView _settingsView;

        private readonly string[] _pageTitleKeys = new string[]
        {
            "page.overview",
            "page.smart",
            "page.temp",
            "page.surface",
            "page.perf",
            "page.info",
            "page.settings"
        };

        private Timer _autoTimer;
        private Timer _hotPlugTimer;
        private NotifyIcon _trayIcon;
        private Icon _currentTrayIcon;

        public MainForm(bool startMinimized)
        {
            _config = AppConfig.Load();
            Theme.SetLightMode(string.Equals(_config.ThemeMode, "light", StringComparison.OrdinalIgnoreCase));

            Text = "DiskPulse";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int targetW = Math.Min(Theme.S(1120), Math.Max(680, wa.Width - 24));
            int targetH = Math.Min(Theme.S(740), Math.Max(500, wa.Height - 24));
            int minW = Math.Min(Theme.S(960), targetW);
            int minH = Math.Min(Theme.S(640), targetH);
            Size = new Size(targetW, targetH);
            MinimumSize = new Size(minW, minH);

            BackColor = Theme.BgRail;
            ForeColor = Theme.TextPrimary;
            Font = Theme.FontBody;
            KeyPreview = true;
            DoubleBuffered = true;
            Icon = Theme.LoadAppIcon();

            BuildShell();
            InitTray();

            _autoTimer = new Timer();
            _autoTimer.Tick += delegate { RefreshDisks(false); };
            ApplyTimerSetting();

            // Debounced USB hot-plug rescan timer
            _hotPlugTimer = new Timer { Interval = 1200 };
            _hotPlugTimer.Tick += delegate
            {
                _hotPlugTimer.Stop();
                RefreshDisks(false);
            };

            Load += delegate
            {
                NativeInterop.ApplyWindowChrome(Handle, Theme.IsLight, Theme.DwmBorderBgr);
                _smartView.ApplyDarkThemeHandles();
                NativeInterop.ApplyScrollbarTheme(_infoView.Handle, Theme.IsLight);
                NativeInterop.ApplyScrollbarTheme(_settingsView.Handle, Theme.IsLight);
                RefreshDisks(true);

                if (startMinimized && _config.MinimizeToTray)
                {
                    WindowState = FormWindowState.Minimized;
                    Hide();
                }
            };

            KeyDown += OnKeyShortcut;
            FormClosing += OnFormClosing;
        }

        // Smooth native resize handles + USB Hot-Plug Auto-Detect (WM_DEVICECHANGE)
        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int WM_DEVICECHANGE = 0x0219;
            const int DBT_DEVICEARRIVAL = 0x8000;
            const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
            const int DBT_DEVNODES_CHANGED = 0x0007;

            if (m.Msg == WM_DEVICECHANGE)
            {
                int w = m.WParam.ToInt32();
                if ((w == DBT_DEVICEARRIVAL || w == DBT_DEVICEREMOVECOMPLETE || w == DBT_DEVNODES_CHANGED) && _hotPlugTimer != null)
                {
                    _hotPlugTimer.Stop();
                    _hotPlugTimer.Start();
                }
            }

            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                Point pt = PointToClient(new Point(m.LParam.ToInt32()));
                int grip = 7;
                bool l = pt.X < grip, r = pt.X > Width - grip;
                bool t = pt.Y < grip, b = pt.Y > Height - grip;
                if (t && l) { m.Result = (IntPtr)13; return; }
                if (t && r) { m.Result = (IntPtr)14; return; }
                if (b && l) { m.Result = (IntPtr)16; return; }
                if (b && r) { m.Result = (IntPtr)17; return; }
                if (l) { m.Result = (IntPtr)10; return; }
                if (r) { m.Result = (IntPtr)11; return; }
                if (t) { m.Result = (IntPtr)12; return; }
                if (b) { m.Result = (IntPtr)15; return; }
            }
            base.WndProc(ref m);
        }

        private void BuildShell()
        {
            // Left Nextmove-inspired rail
            _sidebar = new SidebarNav
            {
                Dock = DockStyle.Left,
                Width = Theme.S(250)
            };
            _sidebar.SelectedNavChanged += delegate { SwitchPage(_sidebar.SelectedNavIndex); };
            _sidebar.DrivePicked += delegate(object s, int idx) { SelectDisk(idx); };
            _sidebar.DragRequested += delegate { NativeInterop.DragWindow(Handle); };

            // Right floating rounded workspace container
            _rightOuter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgRail,
                Padding = Theme.Pad(0, 8, 8, 8)
            };

            _workspaceFrame = new RoundedCard
            {
                Dock = DockStyle.Fill,
                CornerRadius = Theme.S(12),
                FillColor = Theme.BgWorkspace,
                BorderColor = Theme.Border,
                Padding = new Padding(1)
            };

            // Integrated frameless workspace header bar
            _headerBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = Theme.S(56),
                BackColor = Theme.BgWorkspace,
                Padding = Theme.Pad(22, 0, 12, 0)
            };
            _headerBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var p = new Pen(Theme.BorderSubtle, 1f))
                    e.Graphics.DrawLine(p, 0, _headerBar.Height - 1, _headerBar.Width, _headerBar.Height - 1);
            };
            _headerBar.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (e.Clicks == 2) ToggleMaximize();
                    else NativeInterop.DragWindow(Handle);
                }
            };

            _lblPageTitle = new Label
            {
                Text = "Overview",
                UseMnemonic = false,
                Font = Theme.FontPageTitle,
                ForeColor = Theme.TextPrimary,
                BackColor = Theme.BgWorkspace,
                AutoSize = true,
                Location = Theme.Pt(22, 13)
            };
            _lblPageTitle.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) NativeInterop.DragWindow(Handle);
            };

            _rightControls = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                BackColor = Theme.BgWorkspace,
                Padding = Theme.Pad(0, 11, 0, 0)
            };

            _headerTip = new ToolTip();
            _btnTheme = new ThemeToggleButton { Size = Theme.Sz(34, 30), Margin = Theme.Pad(0, 0, 6, 0) };
            _btnTheme.Click += delegate { ToggleThemeQuick(); };
            UpdateThemeTooltip();

            _btnRefresh = new PulseButton { Text = "Refresh", Width = Theme.S(88), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 6, 0) };
            _btnRefresh.Click += delegate { RefreshDisks(true); };

            _btnExport = new PulseButton { Text = "Export", Width = Theme.S(84), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 14, 0) };
            _btnExport.Click += delegate { ShowExportDialog("html"); };

            var btnMin = new CaptionButton("—", false);
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            var btnMax = new CaptionButton("□", false);
            btnMax.Click += delegate { ToggleMaximize(); };
            var btnClose = new CaptionButton("×", true);
            btnClose.Click += delegate { Close(); };

            _rightControls.Controls.Add(_btnTheme);
            _rightControls.Controls.Add(_btnRefresh);
            _rightControls.Controls.Add(_btnExport);
            _rightControls.Controls.Add(btnMin);
            _rightControls.Controls.Add(btnMax);
            _rightControls.Controls.Add(btnClose);

            _headerBar.Controls.Add(_lblPageTitle);
            _headerBar.Controls.Add(_rightControls);

            // Views Container
            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgWorkspace
            };

            _overviewView = new OverviewView();
            _overviewView.DriveCardClicked += delegate(object s, int idx) { SelectDisk(idx); };

            _smartView = new SmartView();
            _smartView.OffsetSaved += OnOffsetSaved;

            _tempView = new TemperatureView();
            _surfaceView = new SurfaceTestView();
            _surfaceView.SurfaceWriteFinished += delegate { RefreshDisks(true); };
            _surfaceView.SelfTestFinished += delegate(object s, string msg)
            {
                ShowAlert("S.M.A.R.T. Self-Test Complete", msg, ToolTipIcon.Info);
            };
            _perfView = new PerformanceView();
            _infoView = new InfoView();

            _settingsView = new SettingsView();
            _settingsView.Bind(_config);
            _settingsView.SettingsChanged += OnSettingsChanged;
            _settingsView.LanguageChanged += OnLanguageChanged;
            _settingsView.ThemeChanged += OnThemeChanged;
            _settingsView.ExportRequested += delegate(object s, string fmt) { ShowExportDialog(fmt); };
            _settingsView.TestAlertRequested += delegate { ShowAlert("DiskPulse Test Alert", "Thermal and health notifications are working properly.", ToolTipIcon.Info); };

            _contentHost.Controls.Add(_overviewView);
            _contentHost.Controls.Add(_smartView);
            _contentHost.Controls.Add(_tempView);
            _contentHost.Controls.Add(_surfaceView);
            _contentHost.Controls.Add(_perfView);
            _contentHost.Controls.Add(_infoView);
            _contentHost.Controls.Add(_settingsView);

            _workspaceFrame.Controls.Add(_contentHost);
            _workspaceFrame.Controls.Add(_headerBar);
            _rightOuter.Controls.Add(_workspaceFrame);

            Controls.Add(_rightOuter);
            Controls.Add(_sidebar);

            SwitchPage(0);
        }

        private void InitTray()
        {
            _trayIcon = new NotifyIcon
            {
                Text = "DiskPulse — Disk Health Monitor",
                Icon = Theme.LoadAppIcon(),
                Visible = _config.MinimizeToTray
            };

            var menu = new ContextMenuStrip();
            menu.Renderer = new DarkMenuRenderer();
            menu.BackColor = Theme.BgCard;
            menu.ForeColor = Theme.TextPrimary;
            menu.Items.Add("Open DiskPulse", null, delegate { RestoreFromTray(); });
            menu.Items.Add("Refresh Telemetry", null, delegate { RefreshDisks(true); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit DiskPulse", null, delegate { _forceExit = true; Close(); });
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private void OnKeyShortcut(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5) { RefreshDisks(true); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.S) { ShowExportDialog("html"); e.Handled = true; }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_forceExit && _config.MinimizeToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                _perfView.SetLiveActive(false);
                _trayIcon.Visible = true;
                Hide();
                return;
            }

            _surfaceView.StopActiveScan();
            _perfView.SetLiveActive(false);
            if (_autoTimer != null) _autoTimer.Stop();
            if (_hotPlugTimer != null) _hotPlugTimer.Stop();
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            if (_currentTrayIcon != null) _currentTrayIcon.Dispose();
        }

        private void SwitchPage(int index)
        {
            _lblPageTitle.Text = (index >= 0 && index < _pageTitleKeys.Length) ? Loc.T(_pageTitleKeys[index]) : "DiskPulse";
            _overviewView.Visible = (index == 0);
            _smartView.Visible = (index == 1);
            _tempView.Visible = (index == 2);
            _surfaceView.Visible = (index == 3);
            _perfView.Visible = (index == 4);
            _infoView.Visible = (index == 5);
            _settingsView.Visible = (index == 6);
            _perfView.SetLiveActive(index == 4);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            Loc.Lang = _config.Language;
            _btnRefresh.Text = Loc.T("btn.refresh");
            _btnExport.Text = Loc.T("btn.export");
            _lblPageTitle.Text = Loc.T(_pageTitleKeys[_sidebar.SelectedNavIndex]);
            UpdateThemeTooltip();
            foreach (var d in _disks) HealthCalculator.Evaluate(d);
            _settingsView.ApplyLanguage();
            BindAllViews();
            _sidebar.Invalidate();
        }

        private void ToggleThemeQuick()
        {
            bool nextLight = !Theme.IsLight;
            _config.ThemeMode = nextLight ? "light" : "dark";
            _config.Save(Assembly.GetExecutingAssembly().Location);
            ApplyTheme(nextLight);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            bool nextLight = string.Equals(_config.ThemeMode, "light", StringComparison.OrdinalIgnoreCase);
            ApplyTheme(nextLight);
        }

        public void SetThemeForCapture(bool light)
        {
            ApplyTheme(light);
        }

        private void UpdateThemeTooltip()
        {
            if (_headerTip == null || _btnTheme == null) return;
            string tip = Theme.IsLight
                ? (Loc.IsId ? "Ganti ke Dark Mode" : "Switch to Dark Mode")
                : (Loc.IsId ? "Ganti ke Light Mode" : "Switch to Light Mode");
            _headerTip.SetToolTip(_btnTheme, tip);
        }

        private void ApplyTheme(bool light)
        {
            Theme.SetLightMode(light);
            SuspendLayout();
            BackColor = Theme.BgRail;
            ForeColor = Theme.TextPrimary;
            _sidebar.BackColor = Theme.BgRail;
            _rightOuter.BackColor = Theme.BgRail;
            _workspaceFrame.FillColor = Theme.BgWorkspace;
            _workspaceFrame.BorderColor = Theme.Border;
            _workspaceFrame.BackColor = Theme.BgWorkspace;
            _headerBar.BackColor = Theme.BgWorkspace;
            _rightControls.BackColor = Theme.BgWorkspace;
            _lblPageTitle.BackColor = Theme.BgWorkspace;
            _lblPageTitle.ForeColor = Theme.TextPrimary;
            _contentHost.BackColor = Theme.BgWorkspace;
            UpdateThemeTooltip();

            _overviewView.ApplyTheme();
            _smartView.ApplyTheme();
            _tempView.ApplyTheme();
            _surfaceView.ApplyTheme();
            _perfView.ApplyTheme();
            _infoView.ApplyTheme();
            _settingsView.ApplyTheme();

            if (_trayIcon != null && _trayIcon.ContextMenuStrip != null)
            {
                _trayIcon.ContextMenuStrip.Renderer = new DarkMenuRenderer();
                _trayIcon.ContextMenuStrip.BackColor = Theme.BgCard;
                _trayIcon.ContextMenuStrip.ForeColor = Theme.TextPrimary;
            }

            if (IsHandleCreated)
                NativeInterop.ApplyWindowChrome(Handle, Theme.IsLight, Theme.DwmBorderBgr);

            ResumeLayout(true);
            Invalidate(true);
        }

        private void SelectDisk(int index)
        {
            if (index < 0 || index >= _disks.Count) return;
            _selectedDiskIndex = index;
            BindAllViews();
        }

        public void RefreshDisks(bool logHistory)
        {
            int prevNum = (_selectedDiskIndex >= 0 && _selectedDiskIndex < _disks.Count)
                ? _disks[_selectedDiskIndex].DiskNumber : -1;

            Cursor = Cursors.WaitCursor;
            try
            {
                var scanned = _scanner.ScanAllDisks(_config);
                if (logHistory) HistoryStore.AppendSnapshot(scanned);

                _disks = scanned;
                _selectedDiskIndex = _disks.Count > 0 ? 0 : -1;
                if (prevNum >= 0)
                {
                    for (int i = 0; i < _disks.Count; i++)
                    {
                        if (_disks[i].DiskNumber == prevNum) { _selectedDiskIndex = i; break; }
                    }
                }

                CheckAlerts();
                UpdateTrayVisuals();
                BindAllViews();
                NativeInterop.TrimMemory();
                UpdateSidebarFooter();
            }
            catch { }
            finally { Cursor = Cursors.Default; }
        }

        private void BindAllViews()
        {
            UpdateSidebarFooter();
            _overviewView.Bind(_disks, _selectedDiskIndex);
            var active = (_selectedDiskIndex >= 0 && _selectedDiskIndex < _disks.Count) ? _disks[_selectedDiskIndex] : null;
            _smartView.Bind(active);
            _tempView.Bind(active);
            _surfaceView.Bind(active);
            _perfView.Bind(active);
            _infoView.Bind(active);
        }

        private void UpdateSidebarFooter()
        {
            int ok = 0;
            foreach (var d in _disks) if (d.HealthLevel == HealthSeverity.Good) ok++;
            string healthTxt = string.Format("{0} drives · {1} healthy", _disks.Count, ok);

            double ramMb = 0;
            try
            {
                using (var p = Process.GetCurrentProcess()) { p.Refresh(); ramMb = p.WorkingSet64 / (1024.0 * 1024.0); }
            }
            catch { }

            string modeTxt = _config.MinimizeToTray ? "Tray On" : "No Autorun";
            string ramTxt = string.Format("RAM {0:0.0} MB · {1}", ramMb, modeTxt);
            _sidebar.UpdateData(_disks, _selectedDiskIndex, healthTxt, ramTxt);
        }

        private void UpdateTrayVisuals()
        {
            if (_trayIcon == null) return;
            _trayIcon.Visible = _config.MinimizeToTray;
            if (!_config.MinimizeToTray) return;

            int? maxTemp = null;
            HealthSeverity worst = HealthSeverity.Good;
            var tips = new List<string>();
            foreach (var d in _disks)
            {
                if (d.TemperatureC.HasValue && (!maxTemp.HasValue || d.TemperatureC.Value > maxTemp.Value))
                    maxTemp = d.TemperatureC.Value;
                if (d.HealthLevel == HealthSeverity.Critical) worst = HealthSeverity.Critical;
                else if (d.HealthLevel == HealthSeverity.Warning && worst != HealthSeverity.Critical) worst = HealthSeverity.Warning;
                tips.Add(string.Format("{0} {1}% {2}°", d.DriveLettersShort, d.HealthPercent, d.TemperatureC.HasValue ? d.TemperatureC.Value.ToString() : "-"));
            }

            string tip = "DiskPulse: " + string.Join(" | ", tips.ToArray());
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            try
            {
                var nextIco = Theme.CreateTrayTempIcon(maxTemp, worst);
                var old = _currentTrayIcon;
                _currentTrayIcon = nextIco;
                _trayIcon.Icon = nextIco;
                if (old != null) old.Dispose();
            }
            catch { }
        }

        private void CheckAlerts()
        {
            foreach (var d in _disks)
            {
                DateTime last;
                if (_alertCooldown.TryGetValue(d.StableKey, out last) && (DateTime.Now - last).TotalMinutes < 15)
                    continue;

                if (_config.TempAlertEnabled && d.TemperatureC.HasValue && d.TemperatureC.Value >= _config.TempAlertThresholdC)
                {
                    _alertCooldown[d.StableKey] = DateTime.Now;
                    ShowAlert("High Drive Temperature",
                        string.Format("{0} ({1}) reached {2} °C (limit {3} °C).", d.Model, d.DriveLettersShort, d.TemperatureC.Value, _config.TempAlertThresholdC),
                        ToolTipIcon.Warning);
                }
                else if (_config.HealthAlertEnabled && d.HealthPercent >= 0 && d.HealthPercent < _config.HealthAlertThresholdPct)
                {
                    _alertCooldown[d.StableKey] = DateTime.Now;
                    ShowAlert("Drive Health Warning",
                        string.Format("{0} ({1}) health is {2}% (below {3}%).", d.Model, d.DriveLettersShort, d.HealthPercent, _config.HealthAlertThresholdPct),
                        ToolTipIcon.Error);
                }
            }
        }

        private void ShowAlert(string title, string body, ToolTipIcon icon)
        {
            if (_config.PlayAlertSound)
            {
                try { SystemSounds.Exclamation.Play(); } catch { }
            }
            bool wasVisible = _trayIcon.Visible;
            _trayIcon.Visible = true;
            _trayIcon.ShowBalloonTip(4500, title, body, icon);
            if (!wasVisible && !_config.MinimizeToTray)
            {
                var hideT = new Timer { Interval = 5500 };
                hideT.Tick += delegate { hideT.Stop(); hideT.Dispose(); if (!_config.MinimizeToTray && _trayIcon != null) _trayIcon.Visible = false; };
                hideT.Start();
            }
        }

        private void OnOffsetSaved(object sender, SmartOffset offset)
        {
            if (_selectedDiskIndex < 0 || _selectedDiskIndex >= _disks.Count) return;
            var d = _disks[_selectedDiskIndex];
            _config.SetOffset(d.StableKey, offset);
            _config.Save(Assembly.GetExecutingAssembly().Location);
            d.AppliedOffset = offset;
            HealthCalculator.Evaluate(d);
            BindAllViews();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            _config.Save(Assembly.GetExecutingAssembly().Location);
            ApplyTimerSetting();
            UpdateTrayVisuals();
            UpdateSidebarFooter();
        }

        private void ApplyTimerSetting()
        {
            if (_config.AutoRefreshSeconds > 0)
            {
                _autoTimer.Interval = _config.AutoRefreshSeconds * 1000;
                if (!_autoTimer.Enabled) _autoTimer.Start();
            }
            else
            {
                _autoTimer.Stop();
            }
        }

        private void ShowExportDialog(string defaultFmt)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "Export DiskPulse Diagnostic Report";
                dlg.Filter = "HTML Dark Report (*.html)|*.html|Text Report (*.txt)|*.txt|JSON Data (*.json)|*.json";
                dlg.FilterIndex = defaultFmt == "txt" ? 2 : (defaultFmt == "json" ? 3 : 1);
                string ext = defaultFmt == "txt" ? "txt" : (defaultFmt == "json" ? "json" : "html");
                dlg.FileName = string.Format("DiskPulse_Report_{0}.{1}", DateTime.Now.ToString("yyyyMMdd_HHmmss"), ext);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string chosenExt = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                string content = chosenExt == ".json"
                    ? ReportExporter.BuildJsonReport(_disks)
                    : (chosenExt == ".txt" ? ReportExporter.BuildTextReport(_disks) : ReportExporter.BuildHtmlReport(_disks));
                File.WriteAllText(dlg.FileName, content, Encoding.UTF8);
            }
        }

        public void SelectForCapture(int navIndex, int diskIndex)
        {
            if (diskIndex >= 0 && diskIndex < _disks.Count) SelectDisk(diskIndex);
            _sidebar.SelectedNavIndex = navIndex;
            Application.DoEvents();
        }
    }

    internal class CaptionButton : Control
    {
        private readonly bool _isClose;
        private bool _hover;

        public CaptionButton(string glyph, bool isClose)
        {
            Text = glyph;
            _isClose = isClose;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Size = Theme.Sz(32, 28);
            Margin = Theme.Pad(2, 0, 0, 0);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.BgWorkspace);
            if (_hover)
            {
                using (var p = Theme.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(6)))
                using (var b = new SolidBrush(_isClose ? Theme.Critical : Theme.BgCardHover))
                    g.FillPath(b, p);
            }
            Color fg = _hover ? (_isClose ? Color.White : Theme.TextPrimary) : Theme.TextSecondary;
            TextRenderer.DrawText(g, Text, Theme.FontBody, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
