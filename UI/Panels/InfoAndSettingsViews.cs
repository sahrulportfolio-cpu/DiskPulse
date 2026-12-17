using System;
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
        private DataGridView _infoGrid;
        private RoundedCard _volCard;
        private Panel _volHost;
        private RoundedCard _powerCard;
        private Label _lblPowerInfo;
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
            Padding = new Padding(22, 12, 22, 16);
            AutoScroll = true;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            var lblHw = new Label { Text = "Hardware Specification & Optimization", UseMnemonic = false, Dock = DockStyle.Top, Height = 24, Font = Theme.FontSection, ForeColor = Theme.TextSecondary };

            _infoGrid = SmartView.CreateDarkDataGrid();
            _infoGrid.Dock = DockStyle.Top;
            _infoGrid.Height = 282;
            _infoGrid.ColumnHeadersVisible = false;
            _infoGrid.ScrollBars = ScrollBars.None;
            _infoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Prop", Width = 185 });
            _infoGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Val", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _infoGrid.Columns["Prop"].DefaultCellStyle.ForeColor = Theme.TextSecondary;
            _infoGrid.Columns["Val"].DefaultCellStyle.Font = Theme.FontMono;

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _volCard = new RoundedCard { Dock = DockStyle.Top, Height = 92, Padding = new Padding(14, 10, 14, 10), FillColor = Theme.BgCard };
            var lblVol = new Label { Text = "Mounted Logical Volumes", UseMnemonic = false, Dock = DockStyle.Top, Height = 22, Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _volHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard };
            _volCard.Controls.Add(_volHost);
            _volCard.Controls.Add(lblVol);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _powerCard = new RoundedCard { Dock = DockStyle.Top, Height = 132, Padding = new Padding(14, 10, 14, 10), FillColor = Theme.BgCard };
            var lblPwrTitle = new Label { Text = "Acoustic & Power Management (ATA APM / AAM)", UseMnemonic = false, Dock = DockStyle.Top, Height = 20, Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _lblPowerInfo = new Label { Dock = DockStyle.Top, Height = 20, Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard, UseMnemonic = false };

            var apmRow = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Theme.BgCard };
            var lApm = new Label { Text = "APM Level:", Location = new Point(0, 8), Width = 78, Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _trkApm = new TrackBar { Location = new Point(80, 2), Width = 220, Minimum = 1, Maximum = 254, Value = 254, TickStyle = TickStyle.None, BackColor = Theme.BgCard };
            _lblApmVal = new Label { Text = "254 (Max Perf)", Location = new Point(308, 8), Width = 120, Font = Theme.FontMono, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            _btnApplyApm = new PulseButton { Text = "Apply APM", Location = new Point(436, 4), Width = 88, Height = 26 };
            _trkApm.ValueChanged += delegate { _lblApmVal.Text = _trkApm.Value >= 254 ? "254 (Max Perf)" : (_trkApm.Value <= 127 ? _trkApm.Value + " (Power Save)" : _trkApm.Value + " (Balanced)"); };
            _btnApplyApm.Click += delegate { string m; bool ok = ApmAamController.SetApmLevel(_disk, _trkApm.Value, out m); _lblPowerInfo.Text = m; _lblPowerInfo.ForeColor = ok ? Theme.PulseGreen : Theme.Warning; };
            apmRow.Controls.AddRange(new Control[] { lApm, _trkApm, _lblApmVal, _btnApplyApm });

            var aamRow = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Theme.BgCard };
            var lAam = new Label { Text = "AAM Quiet:", Location = new Point(0, 8), Width = 78, Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            _trkAam = new TrackBar { Location = new Point(80, 2), Width = 220, Minimum = 128, Maximum = 254, Value = 254, TickStyle = TickStyle.None, BackColor = Theme.BgCard };
            _lblAamVal = new Label { Text = "254 (Fast Seek)", Location = new Point(308, 8), Width = 120, Font = Theme.FontMono, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            _btnApplyAam = new PulseButton { Text = "Apply AAM", Location = new Point(436, 4), Width = 88, Height = 26 };
            _trkAam.ValueChanged += delegate { _lblAamVal.Text = _trkAam.Value <= 140 ? _trkAam.Value + " (Quiet)" : (_trkAam.Value >= 250 ? "254 (Fast Seek)" : _trkAam.Value + " (Medium)"); };
            _btnApplyAam.Click += delegate { string m; bool ok = ApmAamController.SetAamLevel(_disk, _trkAam.Value, out m); _lblPowerInfo.Text = m; _lblPowerInfo.ForeColor = ok ? Theme.PulseGreen : Theme.Warning; };
            aamRow.Controls.AddRange(new Control[] { lAam, _trkAam, _lblAamVal, _btnApplyAam });

            _powerCard.Controls.Add(aamRow);
            _powerCard.Controls.Add(apmRow);
            _powerCard.Controls.Add(_lblPowerInfo);
            _powerCard.Controls.Add(lblPwrTitle);

            Controls.Add(_powerCard);
            Controls.Add(sp2);
            Controls.Add(_volCard);
            Controls.Add(sp1);
            Controls.Add(_infoGrid);
            Controls.Add(lblHw);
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
            _volCard.Height = Math.Max(78, 38 + Math.Max(1, volCount) * 48);
            if (volCount == 0)
            {
                _volHost.Controls.Add(new Label { Text = "No mounted logical drive letters.", Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard, Dock = DockStyle.Top, Height = 24 });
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

    // ==================== PURE DARK SETTINGS, ALERTS, LANGUAGE, REPORTS & UPDATES ====================
    internal class SettingsView : Panel
    {
        private AppConfig _config;
        private bool _suppress;

        private Label _hdrBehavior, _hdrAlerts, _hdrExport;
        private Label _lblLangT, _lblLangD, _lblAutoT, _lblAutoD, _lblTrayT, _lblTrayD, _lblRefT, _lblRefD;
        private Label _lblTempT, _lblTempD, _lblHealthT, _lblHealthD, _lblSoundT, _lblSoundD;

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
        public event EventHandler<string> ExportRequested;
        public event EventHandler TestAlertRequested;

        public SettingsView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = new Padding(22, 12, 22, 16);
            AutoScroll = true;
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            // 1. General, Language & Startup Card (ZERO white controls!)
            var cBehavior = new RoundedCard { Dock = DockStyle.Top, Height = 190, Padding = new Padding(16, 12, 16, 12), FillColor = Theme.BgCard };
            _hdrBehavior = AddCardHeader(cBehavior, Loc.T("set.behavior"));

            _selLang = new DarkSelect { Size = new Size(146, 26) };
            _selLang.SetItems(new[] { "English (EN)", "Bahasa Indonesia (ID)" }, 0);
            _togAutorun = new PulseToggle();
            _togTray = new PulseToggle();
            _selRefresh = new DarkSelect { Size = new Size(146, 26) };
            _selRefresh.SetItems(new[] { "Manual (Off)", "Every 10 sec", "Every 30 sec", "Every 60 sec" }, 0);

            _selLang.SelectedIndexChanged += delegate { EmitChange(true); };
            _togAutorun.CheckedChanged += delegate { EmitChange(false); };
            _togTray.CheckedChanged += delegate { EmitChange(false); };
            _selRefresh.SelectedIndexChanged += delegate { EmitChange(false); };

            var r4 = MakeSettingRow(Loc.T("set.autoref"), Loc.T("set.autoref_desc"), _selRefresh, out _lblRefT, out _lblRefD);
            var r3 = MakeSettingRow(Loc.T("set.tray"), Loc.T("set.tray_desc"), _togTray, out _lblTrayT, out _lblTrayD);
            var r2 = MakeSettingRow(Loc.T("set.autorun"), Loc.T("set.autorun_desc"), _togAutorun, out _lblAutoT, out _lblAutoD);
            var r1 = MakeSettingRow(Loc.T("set.lang"), Loc.T("set.lang_desc"), _selLang, out _lblLangT, out _lblLangD);

            cBehavior.Controls.AddRange(new Control[] { r4, r3, r2, r1 });
            cBehavior.Controls.SetChildIndex(_hdrBehavior, cBehavior.Controls.Count - 1);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Theme.BgWorkspace };

            // 2. Alerts Card (Pure Dark Steppers + Toggles!)
            var cAlerts = new RoundedCard { Dock = DockStyle.Top, Height = 154, Padding = new Padding(16, 12, 16, 12), FillColor = Theme.BgCard };
            _hdrAlerts = AddCardHeader(cAlerts, Loc.T("set.alerts"));

            _stepTempThresh = new DarkStepper { Minimum = 35, Maximum = 85, Value = 55, Suffix = " °C", Size = new Size(92, 26) };
            _togTempAlert = new PulseToggle();
            _stepHealthThresh = new DarkStepper { Minimum = 10, Maximum = 99, Value = 75, Suffix = " %", Size = new Size(92, 26) };
            _togHealthAlert = new PulseToggle();
            _togSound = new PulseToggle();

            _togTempAlert.CheckedChanged += delegate { EmitChange(false); };
            _stepTempThresh.ValueChanged += delegate { EmitChange(false); };
            _togHealthAlert.CheckedChanged += delegate { EmitChange(false); };
            _stepHealthThresh.ValueChanged += delegate { EmitChange(false); };
            _togSound.CheckedChanged += delegate { EmitChange(false); };

            var tempRight = new Panel { Size = new Size(146, 26), BackColor = Theme.BgCard };
            _stepTempThresh.Location = new Point(0, 0);
            _togTempAlert.Location = new Point(102, 2);
            tempRight.Controls.AddRange(new Control[] { _stepTempThresh, _togTempAlert });

            var healthRight = new Panel { Size = new Size(146, 26), BackColor = Theme.BgCard };
            _stepHealthThresh.Location = new Point(0, 0);
            _togHealthAlert.Location = new Point(102, 2);
            healthRight.Controls.AddRange(new Control[] { _stepHealthThresh, _togHealthAlert });

            var soundRight = new Panel { Size = new Size(146, 26), BackColor = Theme.BgCard };
            var btnTest = new PulseButton { Text = "Test Alert", Location = new Point(8, 1), Width = 84, Height = 24 };
            btnTest.Click += delegate { if (TestAlertRequested != null) TestAlertRequested(this, EventArgs.Empty); };
            _togSound.Location = new Point(102, 2);
            soundRight.Controls.AddRange(new Control[] { btnTest, _togSound });

            var ar3 = MakeSettingRow(Loc.T("set.sound"), Loc.T("set.sound_desc"), soundRight, out _lblSoundT, out _lblSoundD);
            var ar2 = MakeSettingRow(Loc.T("set.health_warn"), Loc.T("set.health_desc"), healthRight, out _lblHealthT, out _lblHealthD);
            var ar1 = MakeSettingRow(Loc.T("set.temp_warn"), Loc.T("set.temp_desc"), tempRight, out _lblTempT, out _lblTempD);

            cAlerts.Controls.AddRange(new Control[] { ar3, ar2, ar1 });
            cAlerts.Controls.SetChildIndex(_hdrAlerts, cAlerts.Controls.Count - 1);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Theme.BgWorkspace };

            // 3. Export Reports, Data Folder & Check for Updates Card
            var cExp = new RoundedCard { Dock = DockStyle.Top, Height = 112, Padding = new Padding(16, 12, 16, 10), FillColor = Theme.BgCard };
            _hdrExport = AddCardHeader(cExp, Loc.T("set.export_hdr"));

            var expFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Theme.BgCard, Padding = new Padding(0, 5, 0, 0) };
            var bHtml = new PulseButton { Text = "Export HTML", Width = 104, Height = 28, Primary = true, Margin = new Padding(0, 0, 6, 0) };
            var bTxt = new PulseButton { Text = "TXT", Width = 58, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            var bJson = new PulseButton { Text = "JSON", Width = 64, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            var bDir = new PulseButton { Text = "Data Folder", Width = 92, Height = 28, Margin = new Padding(0, 0, 6, 0) };
            _btnCheckUpdate = new PulseButton { Text = "Check Updates", Width = 112, Height = 28, Margin = new Padding(0) };

            bHtml.Click += delegate { if (ExportRequested != null) ExportRequested(this, "html"); };
            bTxt.Click += delegate { if (ExportRequested != null) ExportRequested(this, "txt"); };
            bJson.Click += delegate { if (ExportRequested != null) ExportRequested(this, "json"); };
            bDir.Click += delegate { try { System.IO.Directory.CreateDirectory(AppConfig.DataDir); Process.Start("explorer.exe", AppConfig.DataDir); } catch { } };
            _btnCheckUpdate.Click += delegate { CheckForUpdatesAsync(); };

            expFlow.Controls.AddRange(new Control[] { bHtml, bTxt, bJson, bDir, _btnCheckUpdate });

            _lblUpdateStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = 22, Font = Theme.FontTiny, ForeColor = Theme.TextMuted,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false,
                Text = "DiskPulse v2.1.0 Freeware (MIT) · 100% local native Win32 telemetry · Zero ads, zero Explorer icon hooks."
            };

            cExp.Controls.Add(_lblUpdateStatus);
            cExp.Controls.Add(expFlow);
            cExp.Controls.SetChildIndex(_hdrExport, cExp.Controls.Count - 1);

            Controls.Add(cExp);
            Controls.Add(sp2);
            Controls.Add(cAlerts);
            Controls.Add(sp1);
            Controls.Add(cBehavior);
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

        private static Label AddCardHeader(Panel card, string title)
        {
            var l = new Label
            {
                Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = 22,
                Font = Theme.FontSmallBold, ForeColor = Theme.TextPrimary,
                BackColor = card is RoundedCard ? ((RoundedCard)card).FillColor : Theme.BgCard
            };
            card.Controls.Add(l);
            return l;
        }

        private static Panel MakeSettingRow(string title, string desc, Control rightCtrl, out Label lblTitle, out Label lblDesc)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Theme.BgCard };
            var left = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard };
            lblDesc = new Label { Text = desc, UseMnemonic = false, Dock = DockStyle.Bottom, Height = 16, Font = Theme.FontTiny, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard };
            lblTitle = new Label { Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = 18, Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            left.Controls.Add(lblDesc);
            left.Controls.Add(lblTitle);

            int rw = Math.Max(152, rightCtrl.Width + 6);
            var rightWrap = new Panel { Dock = DockStyle.Right, Size = new Size(rw, 36), BackColor = Theme.BgCard };
            rightCtrl.Location = new Point(rw - rightCtrl.Width, Math.Max(2, (36 - rightCtrl.Height) / 2));
            rightCtrl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            rightWrap.Controls.Add(rightCtrl);

            p.Controls.Add(left);
            p.Controls.Add(rightWrap);
            return p;
        }

        public void ApplyLanguage()
        {
            _hdrBehavior.Text = Loc.T("set.behavior");
            _hdrAlerts.Text = Loc.T("set.alerts");
            _hdrExport.Text = Loc.T("set.export_hdr");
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

        private void EmitChange(bool langChanged)
        {
            if (_suppress || _config == null) return;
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

            if (SettingsChanged != null) SettingsChanged(this, EventArgs.Empty);
            if (langChanged && LanguageChanged != null) LanguageChanged(this, EventArgs.Empty);
        }
    }
}
