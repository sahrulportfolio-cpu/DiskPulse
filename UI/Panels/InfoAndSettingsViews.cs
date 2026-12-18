using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.UI.Panels
{
    // ==================== DRIVE INFO + TRIM / WRITE CACHE + LOGICAL VOLUMES + APM / AAM ====================
    internal class InfoView : Panel
    {
        private Label _lblHw;
        private DataGridView _infoGrid;
        private Panel _sp1, _sp2;
        private RoundedCard _volCard;
        private Label _lblVol;
        private Panel _volHost;
        private RoundedCard _powerCard;
        private Label _lblPwrTitle;
        private Label _lblPowerInfo;
        private Panel _apmRow, _aamRow;
        private Label _lApm, _lAam;
        private TrackBar _trkApm;
        private Label _lblApmVal;
        private PulseButton _btnApplyApm;
        private TrackBar _trkAam;
        private Label _lblAamVal;
        private PulseButton _btnApplyAam;
        private DiskInfo _disk;

        public InfoView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = Theme.Pad(22, 12, 22, 16);
            AutoScroll = true;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            _lblHw = new Label { Text = "Hardware Specification & Optimization", UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(26), Font = Theme.FontSection, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWorkspace };

            _infoGrid = SmartView.CreateDarkDataGrid();
            _infoGrid.Dock = DockStyle.Top;
            _infoGrid.Height = Theme.S(334);
            _infoGrid.ColumnHeadersVisible = false;
            _infoGrid.ScrollBars = ScrollBars.None;
            _infoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Prop", Width = Theme.S(215) });
            _infoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Val", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _infoGrid.Columns["Prop"].DefaultCellStyle.ForeColor = Theme.TextSecondary;
            _infoGrid.Columns["Val"].DefaultCellStyle.Font = Theme.FontMono;

            _sp1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.BgWorkspace };

            _volCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(96), Padding = Theme.Pad(14, 10, 14, 10), FillColor = Theme.BgCard };
            _lblVol = new Label { Text = "Mounted Logical Volumes", UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(24), Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _volHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard };
            _volCard.Controls.Add(_volHost);
            _volCard.Controls.Add(_lblVol);

            _sp2 = new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.BgWorkspace };

            _powerCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(154), Padding = Theme.Pad(14, 10, 14, 10), FillColor = Theme.BgCard };
            _lblPwrTitle = new Label { Text = "Acoustic & Power Management (ATA APM / AAM)", UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(24), Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _lblPowerInfo = new Label { Dock = DockStyle.Top, Height = Theme.S(24), Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard, UseMnemonic = false };

            _apmRow = new Panel { Dock = DockStyle.Top, Height = Theme.S(40), BackColor = Theme.BgCard };
            _lApm = new Label { Text = "APM Level:", Location = Theme.Pt(0, 9), Size = Theme.Sz(92, 24), Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _trkApm = new TrackBar { Location = Theme.Pt(94, 3), Width = Theme.S(220), Minimum = 1, Maximum = 254, Value = 254, TickStyle = TickStyle.None, BackColor = Theme.BgCard };
            _lblApmVal = new Label { Text = "254 (Max Perf)", Location = Theme.Pt(322, 9), Size = Theme.Sz(140, 24), Font = Theme.FontMono, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            _btnApplyApm = new PulseButton { Text = "Apply APM", Location = Theme.Pt(468, 5), Size = Theme.Sz(100, 28) };
            _trkApm.ValueChanged += delegate { _lblApmVal.Text = _trkApm.Value >= 254 ? "254 (Max Perf)" : (_trkApm.Value <= 127 ? _trkApm.Value + " (Power Save)" : _trkApm.Value + " (Balanced)"); };
            _btnApplyApm.Click += delegate { string m; bool ok = ApmAamController.SetApmLevel(_disk, _trkApm.Value, out m); _lblPowerInfo.Text = m; _lblPowerInfo.ForeColor = ok ? Theme.PulseGreen : Theme.Warning; };
            _apmRow.Controls.AddRange(new Control[] { _lApm, _trkApm, _lblApmVal, _btnApplyApm });

            _aamRow = new Panel { Dock = DockStyle.Top, Height = Theme.S(40), BackColor = Theme.BgCard };
            _lAam = new Label { Text = "AAM Quiet:", Location = Theme.Pt(0, 9), Size = Theme.Sz(92, 24), Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _trkAam = new TrackBar { Location = Theme.Pt(94, 3), Width = Theme.S(220), Minimum = 128, Maximum = 254, Value = 254, TickStyle = TickStyle.None, BackColor = Theme.BgCard };
            _lblAamVal = new Label { Text = "254 (Fast Seek)", Location = Theme.Pt(322, 9), Size = Theme.Sz(140, 24), Font = Theme.FontMono, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            _btnApplyAam = new PulseButton { Text = "Apply AAM", Location = Theme.Pt(468, 5), Size = Theme.Sz(100, 28) };
            _trkAam.ValueChanged += delegate { _lblAamVal.Text = _trkAam.Value <= 140 ? _trkAam.Value + " (Quiet)" : (_trkAam.Value >= 250 ? "254 (Fast Seek)" : _trkAam.Value + " (Medium)"); };
            _btnApplyAam.Click += delegate { string m; bool ok = ApmAamController.SetAamLevel(_disk, _trkAam.Value, out m); _lblPowerInfo.Text = m; _lblPowerInfo.ForeColor = ok ? Theme.PulseGreen : Theme.Warning; };
            _aamRow.Controls.AddRange(new Control[] { _lAam, _trkAam, _lblAamVal, _btnApplyAam });

            _powerCard.Controls.Add(_aamRow);
            _powerCard.Controls.Add(_apmRow);
            _powerCard.Controls.Add(_lblPowerInfo);
            _powerCard.Controls.Add(_lblPwrTitle);

            Controls.Add(_powerCard);
            Controls.Add(_sp2);
            Controls.Add(_volCard);
            Controls.Add(_sp1);
            Controls.Add(_infoGrid);
            Controls.Add(_lblHw);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.BgWorkspace;
            _lblHw.BackColor = Theme.BgWorkspace;
            _lblHw.ForeColor = Theme.TextSecondary;
            _sp1.BackColor = Theme.BgWorkspace;
            _sp2.BackColor = Theme.BgWorkspace;

            SmartView.ApplyGridTheme(_infoGrid);
            _infoGrid.Columns["Prop"].DefaultCellStyle.ForeColor = Theme.TextSecondary;
            _infoGrid.Columns["Val"].DefaultCellStyle.Font = Theme.FontMono;

            _volCard.FillColor = Theme.BgCard;
            _volCard.BorderColor = Theme.Border;
            _volCard.BackColor = Theme.BgCard;
            _lblVol.BackColor = Theme.BgCard;
            _lblVol.ForeColor = Theme.TextSecondary;
            _volHost.BackColor = Theme.BgCard;
            foreach (Control c in _volHost.Controls)
            {
                c.BackColor = Theme.BgCard;
                if (c is Label) c.ForeColor = Theme.TextMuted;
            }

            _powerCard.FillColor = Theme.BgCard;
            _powerCard.BorderColor = Theme.Border;
            _powerCard.BackColor = Theme.BgCard;
            _lblPwrTitle.BackColor = Theme.BgCard;
            _lblPwrTitle.ForeColor = Theme.TextSecondary;
            _lblPowerInfo.BackColor = Theme.BgCard;
            _lblPowerInfo.ForeColor = Theme.TextMuted;

            _apmRow.BackColor = Theme.BgCard;
            _lApm.BackColor = Theme.BgCard; _lApm.ForeColor = Theme.TextSecondary;
            _trkApm.BackColor = Theme.BgCard;
            _lblApmVal.BackColor = Theme.BgCard; _lblApmVal.ForeColor = Theme.TextPrimary;

            _aamRow.BackColor = Theme.BgCard;
            _lAam.BackColor = Theme.BgCard; _lAam.ForeColor = Theme.TextSecondary;
            _trkAam.BackColor = Theme.BgCard;
            _lblAamVal.BackColor = Theme.BgCard; _lblAamVal.ForeColor = Theme.TextPrimary;

            if (IsHandleCreated) NativeInterop.ApplyScrollbarTheme(Handle, Theme.IsLight);
            Invalidate(true);
        }

        public void Bind(DiskInfo d)
        {
            _disk = d;
            if (d == null) return;

            _infoGrid.Rows.Clear();
            string driveTypeDesc = d.Kind == DriveKind.NvmeSsd
                ? "Solid State Drive (NVMe)"
                : (d.Kind == DriveKind.SataSsd ? "Solid State Drive (SATA)" : "Hard Disk Drive (Mechanical)");
            _infoGrid.Rows.Add("Model", d.Model);
            _infoGrid.Rows.Add("Serial Number", string.IsNullOrEmpty(d.SerialNumber) ? "N/A" : d.SerialNumber);
            _infoGrid.Rows.Add("Firmware Revision", string.IsNullOrEmpty(d.FirmwareVersion) ? "N/A" : d.FirmwareVersion);
            _infoGrid.Rows.Add("Drive Type", driveTypeDesc);
            _infoGrid.Rows.Add("Bus / Interface", string.Format("{0} / {1}{2}", d.BusType, d.InterfaceType, d.IsUsbBridge ? " (USB Bridge)" : ""));
            _infoGrid.Rows.Add("Total Capacity", string.Format("{0}  ({1:N0} bytes)", d.FormattedSize, d.SizeBytes));
            _infoGrid.Rows.Add("Partition Style", string.IsNullOrEmpty(d.PartitionStyle) ? "Unknown" : d.PartitionStyle);
            _infoGrid.Rows.Add("SSD TRIM Optimization", string.IsNullOrEmpty(d.TrimStatus) ? "Unknown" : d.TrimStatus);
            _infoGrid.Rows.Add("Disk Write Cache", string.IsNullOrEmpty(d.WriteCacheStatus) ? "Unknown" : d.WriteCacheStatus);
            _infoGrid.Rows.Add("Device Path", d.DevicePath);
            _infoGrid.Rows.Add("S.M.A.R.T. Protocol", d.SmartSource);
            _infoGrid.ClearSelection();

            _volHost.Controls.Clear();
            int volCount = d.Volumes.Count;
            _volCard.Height = Math.Max(Theme.S(82), Theme.S(42) + Math.Max(1, volCount) * Theme.S(50));
            if (volCount == 0)
            {
                _volHost.Controls.Add(new Label { Text = "No mounted logical drive letters.", Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard, Dock = DockStyle.Top, Height = Theme.S(24) });
            }
            else
            {
                for (int i = volCount - 1; i >= 0; i--)
                    _volHost.Controls.Add(new VolumeBarControl(d.Volumes[i]) { Dock = DockStyle.Top });
            }

            var pc = d.PowerControl ?? new ApmAamInfo();
            _trkApm.Enabled = pc.ApmSupported; _btnApplyApm.Enabled = pc.ApmSupported;
            _trkAam.Enabled = pc.AamSupported; _btnApplyAam.Enabled = pc.AamSupported;
            if (pc.ApmSupported && pc.ApmLevel >= 1 && pc.ApmLevel <= 254) _trkApm.Value = pc.ApmLevel;
            if (pc.AamSupported && pc.AamCurrent >= 128 && pc.AamCurrent <= 254) _trkAam.Value = pc.AamCurrent;

            _lblPowerInfo.ForeColor = Theme.TextMuted;
            if (d.Kind == DriveKind.NvmeSsd)
                _lblPowerInfo.Text = "NVMe drives manage power states autonomously via PCIe ASPM / NVMe APST.";
            else if (!pc.ApmSupported && !pc.AamSupported)
                _lblPowerInfo.Text = "APM and AAM controls are not supported by this drive's firmware.";
            else
                _lblPowerInfo.Text = string.Format("APM: {0}  ·  AAM: {1}",
                    pc.ApmSupported ? (pc.ApmEnabled ? "Enabled (" + pc.ApmLevel + ")" : "Supported (Off)") : "Unsupported",
                    pc.AamSupported ? (pc.AamEnabled ? "Enabled (" + pc.AamCurrent + ")" : "Supported (Off)") : "Unsupported");
        }
    }

    // ==================== THEME-AWARE SETTINGS, ALERTS, LANGUAGE, REPORTS & UPDATES ====================
    internal class SettingsView : Panel
    {
        private AppConfig _config;
        private bool _suppress;

        private readonly List<RoundedCard> _cards = new List<RoundedCard>();
        private readonly List<Panel> _spacers = new List<Panel>();
        private readonly List<Panel> _cardInnerPanels = new List<Panel>();
        private readonly List<Label> _titleLabels = new List<Label>();
        private readonly List<Label> _descLabels = new List<Label>();

        private Label _hdrBehavior, _hdrAlerts, _hdrExport;
        private Label _lblThemeT, _lblThemeD;
        private Label _lblLangT, _lblLangD, _lblAutoT, _lblAutoD, _lblTrayT, _lblTrayD, _lblRefT, _lblRefD;
        private Label _lblTempT, _lblTempD, _lblHealthT, _lblHealthD, _lblSoundT, _lblSoundD;

        private DarkSelect _selTheme;
        private DarkSelect _selLang;
        private PulseToggle _togAutorun;
        private PulseToggle _togTray;
        private DarkSelect _selRefresh;

        private PulseToggle _togTempAlert;
        private DarkStepper _stepTempThresh;
        private PulseToggle _togHealthAlert;
        private DarkStepper _stepHealthThresh;
        private PulseToggle _togSound;

        private PulseButton _btnCheckUpdate;
        private Label _lblUpdateStatus;

        public event EventHandler SettingsChanged;
        public event EventHandler LanguageChanged;
        public event EventHandler ThemeChanged;
        public event EventHandler<string> ExportRequested;
        public event EventHandler TestAlertRequested;

        public SettingsView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = Theme.Pad(22, 12, 22, 16);
            AutoScroll = true;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            // 1. General, Appearance, Language & Startup Card
            var cBehavior = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(270), Padding = Theme.Pad(16, 12, 16, 12), FillColor = Theme.BgCard };
            _cards.Add(cBehavior);
            _hdrBehavior = AddCardHeader(cBehavior, Loc.T("set.behavior"));

            _selTheme = new DarkSelect { Size = Theme.Sz(172, 28) };
            _selTheme.SetItems(new[] { Loc.T("set.theme_dark"), Loc.T("set.theme_light") }, 0);
            _selLang = new DarkSelect { Size = Theme.Sz(172, 28) };
            _selLang.SetItems(new[] { "English (EN)", "Bahasa Indonesia (ID)" }, 0);
            _togAutorun = new PulseToggle();
            _togTray = new PulseToggle();
            _selRefresh = new DarkSelect { Size = Theme.Sz(172, 28) };
            _selRefresh.SetItems(new[] { "Manual (Off)", "Every 10 sec", "Every 30 sec", "Every 60 sec" }, 0);

            _selTheme.SelectedIndexChanged += delegate { EmitChange(false, true); };
            _selLang.SelectedIndexChanged += delegate { EmitChange(true, false); };
            _togAutorun.CheckedChanged += delegate { EmitChange(false, false); };
            _togTray.CheckedChanged += delegate { EmitChange(false, false); };
            _selRefresh.SelectedIndexChanged += delegate { EmitChange(false, false); };

            var r5 = MakeSettingRow(Loc.T("set.autoref"), Loc.T("set.autoref_desc"), _selRefresh, out _lblRefT, out _lblRefD);
            var r4 = MakeSettingRow(Loc.T("set.tray"), Loc.T("set.tray_desc"), _togTray, out _lblTrayT, out _lblTrayD);
            var r3 = MakeSettingRow(Loc.T("set.autorun"), Loc.T("set.autorun_desc"), _togAutorun, out _lblAutoT, out _lblAutoD);
            var r2 = MakeSettingRow(Loc.T("set.lang"), Loc.T("set.lang_desc"), _selLang, out _lblLangT, out _lblLangD);
            var r1 = MakeSettingRow(Loc.T("set.theme"), Loc.T("set.theme_desc"), _selTheme, out _lblThemeT, out _lblThemeD);

            cBehavior.Controls.AddRange(new Control[] { r5, r4, r3, r2, r1 });
            cBehavior.Controls.SetChildIndex(_hdrBehavior, cBehavior.Controls.Count - 1);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(10), BackColor = Theme.BgWorkspace };
            _spacers.Add(sp1);

            // 2. Alerts Card
            var cAlerts = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(184), Padding = Theme.Pad(16, 12, 16, 12), FillColor = Theme.BgCard };
            _cards.Add(cAlerts);
            _hdrAlerts = AddCardHeader(cAlerts, Loc.T("set.alerts"));

            _stepTempThresh = new DarkStepper { Minimum = 35, Maximum = 85, Value = 55, Suffix = " °C", Size = Theme.Sz(106, 28) };
            _togTempAlert = new PulseToggle();
            _stepHealthThresh = new DarkStepper { Minimum = 10, Maximum = 99, Value = 75, Suffix = " %", Size = Theme.Sz(106, 28) };
            _togHealthAlert = new PulseToggle();
            _togSound = new PulseToggle();

            _togTempAlert.CheckedChanged += delegate { EmitChange(false, false); };
            _stepTempThresh.ValueChanged += delegate { EmitChange(false, false); };
            _togHealthAlert.CheckedChanged += delegate { EmitChange(false, false); };
            _stepHealthThresh.ValueChanged += delegate { EmitChange(false, false); };
            _togSound.CheckedChanged += delegate { EmitChange(false, false); };

            var tempRight = new Panel { Size = Theme.Sz(172, 28), BackColor = Theme.BgCard };
            _cardInnerPanels.Add(tempRight);
            _stepTempThresh.Location = new Point(0, 0);
            _togTempAlert.Location = Theme.Pt(122, 3);
            tempRight.Controls.AddRange(new Control[] { _stepTempThresh, _togTempAlert });

            var healthRight = new Panel { Size = Theme.Sz(172, 28), BackColor = Theme.BgCard };
            _cardInnerPanels.Add(healthRight);
            _stepHealthThresh.Location = new Point(0, 0);
            _togHealthAlert.Location = Theme.Pt(122, 3);
            healthRight.Controls.AddRange(new Control[] { _stepHealthThresh, _togHealthAlert });

            var soundRight = new Panel { Size = Theme.Sz(172, 28), BackColor = Theme.BgCard };
            _cardInnerPanels.Add(soundRight);
            var btnTest = new PulseButton { Text = "Test Alert", Location = Theme.Pt(12, 1), Size = Theme.Sz(96, 26) };
            btnTest.Click += delegate { if (TestAlertRequested != null) TestAlertRequested(this, EventArgs.Empty); };
            _togSound.Location = Theme.Pt(122, 3);
            soundRight.Controls.AddRange(new Control[] { btnTest, _togSound });

            var ar3 = MakeSettingRow(Loc.T("set.sound"), Loc.T("set.sound_desc"), soundRight, out _lblSoundT, out _lblSoundD);
            var ar2 = MakeSettingRow(Loc.T("set.health_warn"), Loc.T("set.health_desc"), healthRight, out _lblHealthT, out _lblHealthD);
            var ar1 = MakeSettingRow(Loc.T("set.temp_warn"), Loc.T("set.temp_desc"), tempRight, out _lblTempT, out _lblTempD);

            cAlerts.Controls.AddRange(new Control[] { ar3, ar2, ar1 });
            cAlerts.Controls.SetChildIndex(_hdrAlerts, cAlerts.Controls.Count - 1);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = Theme.S(10), BackColor = Theme.BgWorkspace };
            _spacers.Add(sp2);

            // 3. Export Reports, Data Folder & Check for Updates Card
            var cExp = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(128), Padding = Theme.Pad(16, 12, 16, 10), FillColor = Theme.BgCard };
            _cards.Add(cExp);
            _hdrExport = AddCardHeader(cExp, Loc.T("set.export_hdr"));

            var expFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Theme.S(40), WrapContents = false, BackColor = Theme.BgCard, Padding = Theme.Pad(0, 5, 0, 0) };
            _cardInnerPanels.Add(expFlow);
            var bHtml = new PulseButton { Text = "Export HTML", Width = Theme.S(118), Height = Theme.S(30), Primary = true, Margin = Theme.Pad(0, 0, 6, 0) };
            var bTxt = new PulseButton { Text = "TXT", Width = Theme.S(66), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 6, 0) };
            var bJson = new PulseButton { Text = "JSON", Width = Theme.S(72), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 6, 0) };
            var bDir = new PulseButton { Text = "Data Folder", Width = Theme.S(108), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 6, 0) };
            _btnCheckUpdate = new PulseButton { Text = "Check Updates", Width = Theme.S(130), Height = Theme.S(30), Margin = new Padding(0) };

            bHtml.Click += delegate { if (ExportRequested != null) ExportRequested(this, "html"); };
            bTxt.Click += delegate { if (ExportRequested != null) ExportRequested(this, "txt"); };
            bJson.Click += delegate { if (ExportRequested != null) ExportRequested(this, "json"); };
            bDir.Click += delegate { try { System.IO.Directory.CreateDirectory(AppConfig.DataDir); Process.Start("explorer.exe", AppConfig.DataDir); } catch { } };
            _btnCheckUpdate.Click += delegate { CheckForUpdatesAsync(); };

            expFlow.Controls.AddRange(new Control[] { bHtml, bTxt, bJson, bDir, _btnCheckUpdate });

            _lblUpdateStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = Theme.S(22), Font = Theme.FontTiny, ForeColor = Theme.TextMuted,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false,
                Text = "DiskPulse v2.3.0 Freeware (MIT) · 100% local native Win32 telemetry · Zero ads, zero Explorer icon hooks."
            };
            _descLabels.Add(_lblUpdateStatus);

            cExp.Controls.Add(_lblUpdateStatus);
            cExp.Controls.Add(expFlow);
            cExp.Controls.SetChildIndex(_hdrExport, cExp.Controls.Count - 1);

            Controls.Add(cExp);
            Controls.Add(sp2);
            Controls.Add(cAlerts);
            Controls.Add(sp1);
            Controls.Add(cBehavior);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.BgWorkspace;
            foreach (var sp in _spacers) sp.BackColor = Theme.BgWorkspace;
            foreach (var c in _cards)
            {
                c.FillColor = Theme.BgCard;
                c.BorderColor = Theme.Border;
                c.BackColor = Theme.BgCard;
            }
            foreach (var p in _cardInnerPanels) p.BackColor = Theme.BgCard;
            foreach (var l in _titleLabels) { l.BackColor = Theme.BgCard; l.ForeColor = Theme.TextPrimary; }
            foreach (var l in _descLabels) { l.BackColor = Theme.BgCard; l.ForeColor = Theme.TextMuted; }

            SyncThemeSelection();
            if (IsHandleCreated) NativeInterop.ApplyScrollbarTheme(Handle, Theme.IsLight);
            Invalidate(true);
        }

        public void SyncThemeSelection()
        {
            _suppress = true;
            if (_selTheme != null)
                _selTheme.SetItems(new[] { Loc.T("set.theme_dark"), Loc.T("set.theme_light") }, Theme.IsLight ? 1 : 0);
            _suppress = false;
        }

        private void CheckForUpdatesAsync()
        {
            _btnCheckUpdate.Enabled = false;
            _lblUpdateStatus.ForeColor = Theme.TextSecondary;
            _lblUpdateStatus.Text = Loc.IsId ? "Memeriksa pembaruan..." : "Checking for updates...";
            string repo = _config != null ? _config.UpdateRepo : "";

            var t = new Thread(delegate()
            {
                var res = UpdateChecker.CheckNow(repo);
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _btnCheckUpdate.Enabled = true;
                        _lblUpdateStatus.ForeColor = res.UpdateAvailable ? Theme.PulseGreen : (res.Success ? Theme.TextSecondary : Theme.Warning);
                        _lblUpdateStatus.Text = res.Message;
                        if (res.UpdateAvailable && !string.IsNullOrEmpty(res.ReleaseUrl))
                        {
                            if (MessageBox.Show(res.Message + "\n\nOpen release page in browser?", "DiskPulse Update",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            {
                                try { Process.Start(res.ReleaseUrl); } catch { }
                            }
                        }
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private Label AddCardHeader(Panel card, string title)
        {
            var l = new Label
            {
                Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(24),
                Font = Theme.FontSmallBold, ForeColor = Theme.TextPrimary,
                BackColor = card is RoundedCard ? ((RoundedCard)card).FillColor : Theme.BgCard
            };
            _titleLabels.Add(l);
            card.Controls.Add(l);
            return l;
        }

        private Panel MakeSettingRow(string title, string desc, Control rightCtrl, out Label lblTitle, out Label lblDesc)
        {
            int rowH = Theme.S(44);
            var p = new Panel { Dock = DockStyle.Top, Height = rowH, BackColor = Theme.BgCard };
            var left = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard };
            lblDesc = new Label { Text = desc, UseMnemonic = false, Dock = DockStyle.Bottom, Height = Theme.S(19), Font = Theme.FontTiny, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard };
            lblTitle = new Label { Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(23), Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            left.Controls.Add(lblDesc);
            left.Controls.Add(lblTitle);

            int rw = Math.Max(Theme.S(178), rightCtrl.Width + Theme.S(6));
            var rightWrap = new Panel { Dock = DockStyle.Right, Size = new Size(rw, rowH), BackColor = Theme.BgCard };
            rightCtrl.Location = new Point(rw - rightCtrl.Width, Math.Max(2, (rowH - rightCtrl.Height) / 2));
            rightCtrl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            rightWrap.Controls.Add(rightCtrl);

            _cardInnerPanels.Add(p);
            _cardInnerPanels.Add(left);
            _cardInnerPanels.Add(rightWrap);
            _titleLabels.Add(lblTitle);
            _descLabels.Add(lblDesc);

            p.Controls.Add(left);
            p.Controls.Add(rightWrap);
            return p;
        }

        public void ApplyLanguage()
        {
            _hdrBehavior.Text = Loc.T("set.behavior");
            _hdrAlerts.Text = Loc.T("set.alerts");
            _hdrExport.Text = Loc.T("set.export_hdr");
            _lblThemeT.Text = Loc.T("set.theme"); _lblThemeD.Text = Loc.T("set.theme_desc");
            SyncThemeSelection();
            _lblLangT.Text = Loc.T("set.lang"); _lblLangD.Text = Loc.T("set.lang_desc");
            _lblAutoT.Text = Loc.T("set.autorun"); _lblAutoD.Text = Loc.T("set.autorun_desc");
            _lblTrayT.Text = Loc.T("set.tray"); _lblTrayD.Text = Loc.T("set.tray_desc");
            _lblRefT.Text = Loc.T("set.autoref"); _lblRefD.Text = Loc.T("set.autoref_desc");
            _lblTempT.Text = Loc.T("set.temp_warn"); _lblTempD.Text = Loc.T("set.temp_desc");
            _lblHealthT.Text = Loc.T("set.health_warn"); _lblHealthD.Text = Loc.T("set.health_desc");
            _lblSoundT.Text = Loc.T("set.sound"); _lblSoundD.Text = Loc.T("set.sound_desc");
        }

        public void Bind(AppConfig config)
        {
            _config = config;
            _suppress = true;
            _selTheme.SelectedIndex = string.Equals(config.ThemeMode, "light", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _selLang.SelectedIndex = config.Language == "id" ? 1 : 0;
            _togAutorun.Checked = config.StartWithWindows;
            _togTray.Checked = config.MinimizeToTray;
            _selRefresh.SelectedIndex = config.AutoRefreshSeconds == 10 ? 1 : (config.AutoRefreshSeconds == 30 ? 2 : (config.AutoRefreshSeconds == 60 ? 3 : 0));
            _togTempAlert.Checked = config.TempAlertEnabled;
            _stepTempThresh.Value = config.TempAlertThresholdC;
            _togHealthAlert.Checked = config.HealthAlertEnabled;
            _stepHealthThresh.Value = config.HealthAlertThresholdPct;
            _togSound.Checked = config.PlayAlertSound;
            _suppress = false;
            ApplyLanguage();
        }

        private void EmitChange(bool langChanged, bool themeChanged)
        {
            if (_suppress || _config == null) return;
            _config.ThemeMode = _selTheme.SelectedIndex == 1 ? "light" : "dark";
            _config.Language = _selLang.SelectedIndex == 1 ? "id" : "en";
            _config.StartWithWindows = _togAutorun.Checked;
            _config.MinimizeToTray = _togTray.Checked;
            int[] secs = new int[] { 0, 10, 30, 60 };
            _config.AutoRefreshSeconds = _selRefresh.SelectedIndex >= 0 ? secs[_selRefresh.SelectedIndex] : 0;
            _config.TempAlertEnabled = _togTempAlert.Checked;
            _config.TempAlertThresholdC = _stepTempThresh.Value;
            _config.HealthAlertEnabled = _togHealthAlert.Checked;
            _config.HealthAlertThresholdPct = _stepHealthThresh.Value;
            _config.PlayAlertSound = _togSound.Checked;

            if (themeChanged && ThemeChanged != null) ThemeChanged(this, EventArgs.Empty);
            if (SettingsChanged != null) SettingsChanged(this, EventArgs.Empty);
            if (langChanged && LanguageChanged != null) LanguageChanged(this, EventArgs.Empty);
        }
    }
}
