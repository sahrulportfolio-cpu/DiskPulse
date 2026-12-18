using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.UI.Panels
{
    // ==================== THERMAL & HEALTH TRENDS VIEW (DUAL MODE: TEMP °C + HEALTH %) ====================
    internal class TemperatureView : Panel
    {
        private RoundedCard _gaugeCard;
        private ThermalScaleControl _scale;
        private Panel _sp1;
        private RoundedCard _statsCard;
        private Label _lblStats;
        private Panel _chartBar;
        private FlowLayoutPanel _toggles;
        private Label _lblChart;
        private PulseButton _btnModeTemp;
        private PulseButton _btnModeHealth;
        private PulseButton _btnAllTime;
        private PulseButton _btnSession;
        private TempChartControl _chart;
        private bool _showAllTime = true;
        private bool _healthMode;
        private DiskInfo _disk;

        public TemperatureView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = Theme.Pad(22, 12, 22, 16);
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            _gaugeCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(114), Padding = Theme.Pad(6), FillColor = Theme.BgCard };
            _scale = new ThermalScaleControl { Dock = DockStyle.Fill };
            _gaugeCard.Controls.Add(_scale);

            _sp1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.BgWorkspace };

            _statsCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(42), Padding = Theme.Pad(14, 0, 14, 0), FillColor = Theme.BgWell };
            _lblStats = new Label { Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWell, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            _statsCard.Controls.Add(_lblStats);

            _chartBar = new Panel { Dock = DockStyle.Top, Height = Theme.S(42), BackColor = Theme.BgWorkspace, Padding = Theme.Pad(0, 8, 0, 4) };
            _lblChart = new Label { Text = Loc.T("temp.trend_hdr"), UseMnemonic = false, Dock = DockStyle.Left, AutoSize = true, Font = Theme.FontSection, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWorkspace, Padding = Theme.Pad(0, 4, 0, 0) };

            _toggles = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Theme.BgWorkspace };
            _btnModeTemp = new PulseButton { Text = Loc.T("temp.mode_temp"), Width = Theme.S(134), Height = Theme.S(28), Primary = true, Margin = Theme.Pad(0, 0, 6, 0) };
            _btnModeHealth = new PulseButton { Text = Loc.T("temp.mode_health"), Width = Theme.S(114), Height = Theme.S(28), Primary = false, Margin = Theme.Pad(0, 0, 14, 0) };
            _btnAllTime = new PulseButton { Text = Loc.T("temp.all_time"), Width = Theme.S(92), Height = Theme.S(28), Primary = true, Margin = Theme.Pad(0, 0, 6, 0) };
            _btnSession = new PulseButton { Text = Loc.T("temp.session"), Width = Theme.S(86), Height = Theme.S(28), Primary = false, Margin = new Padding(0) };

            _btnModeTemp.Click += delegate { _healthMode = false; UpdateToggleStyles(); BindChart(); };
            _btnModeHealth.Click += delegate { _healthMode = true; UpdateToggleStyles(); BindChart(); };
            _btnAllTime.Click += delegate { _showAllTime = true; UpdateToggleStyles(); BindChart(); };
            _btnSession.Click += delegate { _showAllTime = false; UpdateToggleStyles(); BindChart(); };

            _toggles.Controls.AddRange(new Control[] { _btnModeTemp, _btnModeHealth, _btnAllTime, _btnSession });
            _chartBar.Controls.Add(_lblChart);
            _chartBar.Controls.Add(_toggles);

            _chart = new TempChartControl { Dock = DockStyle.Fill };

            Controls.Add(_chart);
            Controls.Add(_chartBar);
            Controls.Add(_statsCard);
            Controls.Add(_sp1);
            Controls.Add(_gaugeCard);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.BgWorkspace;
            _gaugeCard.FillColor = Theme.BgCard;
            _gaugeCard.BorderColor = Theme.Border;
            _gaugeCard.BackColor = Theme.BgCard;
            _scale.BackColor = Theme.BgCard;

            _sp1.BackColor = Theme.BgWorkspace;
            _statsCard.FillColor = Theme.BgWell;
            _statsCard.BorderColor = Theme.Border;
            _statsCard.BackColor = Theme.BgWell;
            _lblStats.BackColor = Theme.BgWell;
            _lblStats.ForeColor = Theme.TextSecondary;

            _chartBar.BackColor = Theme.BgWorkspace;
            _lblChart.BackColor = Theme.BgWorkspace;
            _lblChart.ForeColor = Theme.TextSecondary;
            _toggles.BackColor = Theme.BgWorkspace;
            _chart.BackColor = Theme.BgWell;

            Invalidate(true);
        }

        private void UpdateToggleStyles()
        {
            _btnModeTemp.Primary = !_healthMode;
            _btnModeHealth.Primary = _healthMode;
            _btnAllTime.Primary = _showAllTime;
            _btnSession.Primary = !_showAllTime;
        }

        public void ApplyLanguage()
        {
            _lblChart.Text = Loc.T("temp.trend_hdr");
            _btnModeTemp.Text = Loc.T("temp.mode_temp");
            _btnModeHealth.Text = Loc.T("temp.mode_health");
            _btnAllTime.Text = Loc.T("temp.all_time");
            _btnSession.Text = Loc.T("temp.session");
            _scale.Invalidate();
            _chart.Invalidate();
        }

        public void Bind(DiskInfo disk)
        {
            _disk = disk;
            ApplyLanguage();
            if (disk == null) return;
            _scale.SetReading(disk.TemperatureC, disk.TempWarningC ?? 55, disk.TempCriticalC ?? 65);
            BindChart();
        }

        private void BindChart()
        {
            if (_disk == null) return;
            int warn = _disk.TempWarningC ?? 55;
            int crit = _disk.TempCriticalC ?? 65;
            var src = _showAllTime && _disk.LongTermHistory.Count > 0 ? _disk.LongTermHistory : _disk.TempHistory;
            _chart.SetData(src, warn, _healthMode);

            if (_healthMode)
            {
                int minH = 100, maxH = 0, cnt = 0;
                foreach (var s in src)
                {
                    if (s.HealthPercent < 0) continue;
                    if (s.HealthPercent < minH) minH = s.HealthPercent;
                    if (s.HealthPercent > maxH) maxH = s.HealthPercent;
                    cnt++;
                }
                _lblStats.Text = string.Format("Health: {0}%  ·  Min: {1}  ·  Max: {2}  ·  Est. Life: {3}  ·  Samples: {4}",
                    _disk.HealthPercent >= 0 ? _disk.HealthPercent.ToString() : "N/A",
                    cnt > 0 ? minH + "%" : "N/A",
                    cnt > 0 ? maxH + "%" : "N/A",
                    _disk.EstimatedRemainingLife, cnt);
            }
            else
            {
                int minT = int.MaxValue, maxT = int.MinValue;
                foreach (var s in src)
                {
                    if (s.TemperatureC < minT) minT = s.TemperatureC;
                    if (s.TemperatureC > maxT) maxT = s.TemperatureC;
                }
                _lblStats.Text = string.Format("Current: {0}  ·  Min: {1}  ·  Max: {2}  ·  Warn: {3} °C  ·  Crit: {4} °C  ·  Samples: {5}",
                    _disk.TemperatureC.HasValue ? _disk.TemperatureC.Value + " °C" : "N/A",
                    minT < int.MaxValue ? minT + " °C" : "N/A",
                    maxT > int.MinValue ? maxT + " °C" : "N/A",
                    warn, crit, src.Count);
            }
        }
    }

    // ==================== SURFACE TEST + AUTO-POLLING HARDWARE S.M.A.R.T. SELF-TEST ====================
    internal class SurfaceTestView : Panel
    {
        private readonly SurfaceTester _tester = new SurfaceTester();
        private readonly System.Windows.Forms.Timer _selfTestTimer = new System.Windows.Forms.Timer();
        private DiskInfo _disk;
        private bool _selfTestPolling;

        private RoundedCard _controlCard;
        private FlowLayoutPanel _btnRow;
        private Panel _sp1, _sp2, _stGap;
        private PulseButton _btnQuick;
        private PulseButton _btnFull;
        private PulseButton _btnRepair;
        private PulseButton _btnReinit;
        private PulseButton _btnPause;
        private PulseButton _btnStop;
        private Label _lblScanStatus;
        private SurfaceMapControl _map;

        private RoundedCard _selfTestCard;
        private Label _lblStHeader;
        private FlowLayoutPanel _stBtns;
        private MiniProgressBar _stProgress;
        private Label _lblSelfTestStatus;
        private PulseButton _btnShortSelf;
        private PulseButton _btnExtSelf;
        private PulseButton _btnPollSelf;
        private PulseButton _btnAbortSelf;

        public event EventHandler<string> SelfTestFinished;
        public event EventHandler SurfaceWriteFinished;

        public SurfaceTestView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = Theme.Pad(22, 12, 22, 16);
            DoubleBuffered = true;
            BuildUi();

            _selfTestTimer.Interval = 5000;
            _selfTestTimer.Tick += delegate { PollSelfTest(true); };
        }

        public void StopActiveScan()
        {
            _tester.Stop();
            _selfTestTimer.Stop();
            _selfTestPolling = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _selfTestTimer.Stop(); _selfTestTimer.Dispose(); }
            base.Dispose(disposing);
        }

        private void BuildUi()
        {
            _controlCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(92), Padding = Theme.Pad(14, 10, 14, 10), FillColor = Theme.BgCard };
            _btnRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Theme.S(36), WrapContents = false, BackColor = Theme.BgCard };

            _btnQuick = new PulseButton { Text = Loc.T("btn.quick_scan"), Width = Theme.S(136), Height = Theme.S(32), Primary = true, Margin = Theme.Pad(0, 0, 6, 0) };
            _btnFull = new PulseButton { Text = Loc.T("btn.deep_scan"), Width = Theme.S(134), Height = Theme.S(32), Margin = Theme.Pad(0, 0, 6, 0) };
            _btnRepair = new PulseButton { Text = Loc.T("btn.repair_weak"), Width = Theme.S(136), Height = Theme.S(32), WarningAccent = true, Margin = Theme.Pad(0, 0, 6, 0) };
            _btnReinit = new PulseButton { Text = Loc.T("btn.reinit_surf"), Width = Theme.S(146), Height = Theme.S(32), Danger = true, Margin = Theme.Pad(0, 0, 10, 0) };
            _btnPause = new PulseButton { Text = Loc.T("btn.pause"), Width = Theme.S(74), Height = Theme.S(32), Enabled = false, Margin = Theme.Pad(0, 0, 6, 0) };
            _btnStop = new PulseButton { Text = Loc.T("btn.stop"), Width = Theme.S(72), Height = Theme.S(32), Danger = true, Enabled = false, Margin = new Padding(0) };

            _btnQuick.Click += delegate { StartScan(SurfaceTestMode.QuickRead); };
            _btnFull.Click += delegate { StartScan(SurfaceTestMode.DeepRead); };
            _btnRepair.Click += delegate { ConfirmAndStartWrite(SurfaceTestMode.RepairWeakSectors); };
            _btnReinit.Click += delegate { ConfirmAndStartWrite(SurfaceTestMode.ReinitialiseSurface); };
            _btnPause.Click += delegate { _tester.TogglePause(); _btnPause.Text = _tester.IsPaused ? Loc.T("btn.resume") : Loc.T("btn.pause"); };
            _btnStop.Click += delegate { _tester.Stop(); };

            _btnRow.Controls.AddRange(new Control[] { _btnQuick, _btnFull, _btnRepair, _btnReinit, _btnPause, _btnStop });

            _lblScanStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = Theme.S(22), Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false
            };
            _controlCard.Controls.Add(_btnRow);
            _controlCard.Controls.Add(_lblScanStatus);

            _sp1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(10), BackColor = Theme.BgWorkspace };
            _sp2 = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(10), BackColor = Theme.BgWorkspace };

            // Bottom Auto-Polling Hardware S.M.A.R.T. Self-Test Card
            _selfTestCard = new RoundedCard { Dock = DockStyle.Bottom, Height = Theme.S(126), Padding = Theme.Pad(14, 10, 14, 10), FillColor = Theme.BgCard };
            _lblStHeader = new Label { Text = Loc.T("surf.st_title"), UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(24), Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };

            _stBtns = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Theme.S(38), WrapContents = false, BackColor = Theme.BgCard, Padding = Theme.Pad(0, 4, 0, 0) };
            _btnShortSelf = new PulseButton { Text = Loc.T("surf.short"), Width = Theme.S(164), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 8, 0) };
            _btnExtSelf = new PulseButton { Text = Loc.T("surf.ext"), Width = Theme.S(148), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 8, 0) };
            _btnPollSelf = new PulseButton { Text = Loc.T("surf.check"), Width = Theme.S(110), Height = Theme.S(30), Margin = Theme.Pad(0, 0, 8, 0) };
            _btnAbortSelf = new PulseButton { Text = Loc.T("surf.abort"), Width = Theme.S(82), Height = Theme.S(30), Danger = true, Margin = new Padding(0) };

            _btnShortSelf.Click += delegate { RunSelfTest(SelfTestType.Short); };
            _btnExtSelf.Click += delegate { RunSelfTest(SelfTestType.Extended); };
            _btnAbortSelf.Click += delegate { RunSelfTest(SelfTestType.Abort); };
            _btnPollSelf.Click += delegate { PollSelfTest(false); };
            _stBtns.Controls.AddRange(new Control[] { _btnShortSelf, _btnExtSelf, _btnPollSelf, _btnAbortSelf });

            _stProgress = new MiniProgressBar { Dock = DockStyle.Top, Height = Theme.S(8), Percent = 0 };
            _stGap = new Panel { Dock = DockStyle.Top, Height = Theme.S(5), BackColor = Theme.BgCard };

            _lblSelfTestStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = Theme.S(22), Font = Theme.FontMono, ForeColor = Theme.TextMuted,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false,
                Text = "Ready — trigger Short/Extended hardware self-test (auto-polls every 5s)."
            };

            _selfTestCard.Controls.Add(_lblSelfTestStatus);
            _selfTestCard.Controls.Add(_stProgress);
            _selfTestCard.Controls.Add(_stGap);
            _selfTestCard.Controls.Add(_stBtns);
            _selfTestCard.Controls.Add(_lblStHeader);

            _map = new SurfaceMapControl { Dock = DockStyle.Fill };

            Controls.Add(_map);
            Controls.Add(_sp2);
            Controls.Add(_selfTestCard);
            Controls.Add(_sp1);
            Controls.Add(_controlCard);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.BgWorkspace;
            _sp1.BackColor = Theme.BgWorkspace;
            _sp2.BackColor = Theme.BgWorkspace;

            _controlCard.FillColor = Theme.BgCard;
            _controlCard.BorderColor = Theme.Border;
            _controlCard.BackColor = Theme.BgCard;
            _btnRow.BackColor = Theme.BgCard;
            _lblScanStatus.BackColor = Theme.BgCard;
            _lblScanStatus.ForeColor = Theme.TextSecondary;

            _selfTestCard.FillColor = Theme.BgCard;
            _selfTestCard.BorderColor = Theme.Border;
            _selfTestCard.BackColor = Theme.BgCard;
            _lblStHeader.BackColor = Theme.BgCard;
            _lblStHeader.ForeColor = Theme.TextSecondary;
            _stBtns.BackColor = Theme.BgCard;
            _stGap.BackColor = Theme.BgCard;
            _stProgress.BackColor = Theme.BgCard;
            _lblSelfTestStatus.BackColor = Theme.BgCard;
            _lblSelfTestStatus.ForeColor = Theme.TextMuted;
            _map.BackColor = Theme.BgWell;

            Invalidate(true);
        }

        public void ApplyLanguage()
        {
            _btnQuick.Text = Loc.T("btn.quick_scan");
            _btnFull.Text = Loc.T("btn.deep_scan");
            _btnRepair.Text = Loc.T("btn.repair_weak");
            _btnReinit.Text = Loc.T("btn.reinit_surf");
            _btnPause.Text = _tester.IsPaused ? Loc.T("btn.resume") : Loc.T("btn.pause");
            _btnStop.Text = Loc.T("btn.stop");
            _lblStHeader.Text = Loc.T("surf.st_title");
            _btnShortSelf.Text = Loc.T("surf.short");
            _btnExtSelf.Text = Loc.T("surf.ext");
            _btnPollSelf.Text = Loc.T("surf.check");
            _btnAbortSelf.Text = Loc.T("surf.abort");
            _map.Invalidate();
        }

        public void Bind(DiskInfo disk)
        {
            ApplyLanguage();
            if (_disk != null && disk != null && _disk.DiskNumber != disk.DiskNumber && !_tester.IsRunning)
            {
                _map.Reset(400, disk.SizeBytes);
                _selfTestTimer.Stop();
                _selfTestPolling = false;
                _stProgress.Percent = 0;
            }
            else if (_disk == null && disk != null)
            {
                _map.Reset(400, disk.SizeBytes);
            }

            _disk = disk;
            if (disk != null && !_tester.IsRunning)
            {
                _lblScanStatus.Text = string.Format("Target: {0} ({1}, {2})  ·  {3}",
                    disk.Model, disk.DriveLettersShort, disk.FormattedSize,
                    Loc.IsId ? "Scan baca saja (100% aman untuk data)" : "Read-only safe surface check");
                _lblSelfTestStatus.Text = disk.LastSelfTestStatus;
            }
        }

        private void ConfirmAndStartWrite(SurfaceTestMode mode)
        {
            if (_disk == null || _tester.IsRunning) return;

            if (SurfaceTester.IsSystemOrBootDisk(_disk))
            {
                _lblScanStatus.ForeColor = Theme.Critical;
                _lblScanStatus.Text = Loc.T("surf.sys_blocked");
                using (var dlg = new SurfaceWriteConfirmDialog(_disk, mode, true))
                {
                    dlg.ShowDialog(FindForm());
                }
                return;
            }

            using (var dlg = new SurfaceWriteConfirmDialog(_disk, mode, false))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    StartScan(mode);
                }
            }
        }

        private void StartScan(SurfaceTestMode mode)
        {
            if (_disk == null || _tester.IsRunning) return;
            int blocks = mode == SurfaceTestMode.QuickRead ? 400 : 1000;
            _map.Reset(blocks, _disk.SizeBytes);
            SetScanningUi(true);

            _tester.StartSurfaceTest(_disk, mode, delegate(SurfaceScanProgress p)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!p.Finished)
                        {
                            if (p.State != SurfaceBlockState.Pending)
                                _map.SetBlock(p.BlockIndex, p.State, p.LatencyMs, p.OffsetBytes);
                            _lblScanStatus.Text = p.StatusMessage;
                        }
                        else
                        {
                            _lblScanStatus.Text = p.StatusMessage;
                            _lblScanStatus.ForeColor = p.BadCount > 0 ? Theme.Critical
                                : (p.RepairedCount > 0 ? Theme.PulsePurple
                                : (p.SlowCount > 0 ? Theme.Warning : Theme.PulseGreen));
                            SetScanningUi(false);
                            if (p.IsWriteMode && SurfaceWriteFinished != null)
                                SurfaceWriteFinished(this, EventArgs.Empty);
                        }
                    });
                }
                catch { }
            });
        }

        private void SetScanningUi(bool running)
        {
            _btnQuick.Enabled = !running;
            _btnFull.Enabled = !running;
            _btnRepair.Enabled = !running;
            _btnReinit.Enabled = !running;
            _btnPause.Enabled = running;
            _btnStop.Enabled = running;
            if (!running) _btnPause.Text = Loc.T("btn.pause");
            else _lblScanStatus.ForeColor = Theme.TextSecondary;
        }

        private void RunSelfTest(SelfTestType type)
        {
            if (_disk == null) return;
            string msg;
            bool ok = SelfTestRunner.StartSelfTest(_disk, type, out msg);
            _disk.LastSelfTestStatus = msg;
            _lblSelfTestStatus.Text = msg;
            _lblSelfTestStatus.ForeColor = ok ? Theme.PulseGreen : Theme.Warning;

            if (ok && type != SelfTestType.Abort)
            {
                _selfTestPolling = true;
                _stProgress.AccentColor = Theme.PulseGreen;
                _stProgress.Percent = 8;
                _selfTestTimer.Start();
            }
            else if (type == SelfTestType.Abort)
            {
                _selfTestPolling = false;
                _selfTestTimer.Stop();
                _stProgress.Percent = 0;
            }
        }

        private void PollSelfTest(bool fromAutoTimer)
        {
            if (_disk == null) return;
            var res = SelfTestRunner.PollSelfTestDetailed(_disk);
            _disk.LastSelfTestStatus = res.Message;
            _lblSelfTestStatus.Text = res.Message;
            _stProgress.Percent = res.ProgressPercent;
            _stProgress.AccentColor = res.Failed ? Theme.Critical : Theme.PulseGreen;
            _lblSelfTestStatus.ForeColor = res.Failed ? Theme.Critical : (res.InProgress ? Theme.PulseCyan : Theme.PulseGreen);

            if (fromAutoTimer && !res.InProgress && _selfTestPolling)
            {
                _selfTestPolling = false;
                _selfTestTimer.Stop();
                if (SelfTestFinished != null)
                    SelfTestFinished(this, string.Format("{0}: {1}", _disk.Model, res.Message));
            }
        }
    }

    // ==================== REAL-TIME PERFORMANCE & RANDOM SEEK BENCHMARK VIEW ====================
    internal class PerformanceView : Panel
    {
        private readonly LivePerfMonitor _perf = new LivePerfMonitor();
        private readonly List<LivePerfSample> _samples = new List<LivePerfSample>();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private DiskInfo _disk;
        private volatile bool _benchRunning;

        private TableLayoutPanel _topGrid;
        private readonly List<RoundedCard> _statCards = new List<RoundedCard>();
        private Panel _sp1, _sp2;
        private RoundedCard _benchCard;
        private Label _lblReadT, _lblWriteT, _lblActiveT, _lblQueueT;
        private Label _lblRead, _lblWrite, _lblActive, _lblQueue;
        private DualLineChartControl _chart;
        private PulseButton _btnBench;
        private Label _lblBenchResult;

        public PerformanceView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = Theme.Pad(22, 12, 22, 16);
            DoubleBuffered = true;
            BuildUi();
            _timer.Interval = 1000;
            _timer.Tick += delegate { TickPerf(); };
        }

        public void SetLiveActive(bool active)
        {
            if (active) { if (_disk != null) _perf.BindDisk(_disk.DiskNumber); if (!_timer.Enabled) _timer.Start(); }
            else { if (_timer.Enabled) _timer.Stop(); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _timer.Stop(); _timer.Dispose(); _perf.Dispose(); }
            base.Dispose(disposing);
        }

        private void BuildUi()
        {
            _topGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = Theme.S(94), ColumnCount = 4, RowCount = 1, BackColor = Theme.BgWorkspace, Margin = new Padding(0) };
            for (int c = 0; c < 4; c++) _topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            _lblRead = MakeStatTile(_topGrid, 0, Loc.T("perf.read"), Theme.PulseCyan, out _lblReadT);
            _lblWrite = MakeStatTile(_topGrid, 1, Loc.T("perf.write"), Theme.PulseGreen, out _lblWriteT);
            _lblActive = MakeStatTile(_topGrid, 2, Loc.T("perf.active"), Theme.TextPrimary, out _lblActiveT);
            _lblQueue = MakeStatTile(_topGrid, 3, Loc.T("perf.queue"), Theme.TextSecondary, out _lblQueueT);

            _sp1 = new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.BgWorkspace };
            _sp2 = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(12), BackColor = Theme.BgWorkspace };

            _benchCard = new RoundedCard { Dock = DockStyle.Bottom, Height = Theme.S(78), Padding = Theme.Pad(14, 12, 14, 12), FillColor = Theme.BgCard };
            _btnBench = new PulseButton { Text = Loc.T("btn.bench"), Width = Theme.S(214), Height = Theme.S(34), Primary = true, Dock = DockStyle.Left };
            _btnBench.Click += delegate { RunBenchmark(); };

            _lblBenchResult = new Label
            {
                Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard,
                Padding = Theme.Pad(14, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
                Text = "Read-only 64 MB sequential speed + 120 random 4 KB seeks access time test."
            };
            _benchCard.Controls.Add(_lblBenchResult);
            _benchCard.Controls.Add(_btnBench);

            _chart = new DualLineChartControl { Dock = DockStyle.Fill };

            Controls.Add(_chart);
            Controls.Add(_sp2);
            Controls.Add(_benchCard);
            Controls.Add(_sp1);
            Controls.Add(_topGrid);
        }

        private Label MakeStatTile(TableLayoutPanel host, int col, string title, Color accent, out Label titleLbl)
        {
            var card = new RoundedCard { Dock = DockStyle.Fill, Margin = Theme.Pad(col == 0 ? 0 : 6, 0, col == 3 ? 0 : 6, 0), Padding = Theme.Pad(12, 10, 12, 10), FillColor = Theme.BgCard };
            titleLbl = new Label { Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(20), Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard };
            var lblV = new Label { Text = "0.0 MB/s", UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontMetricLg, ForeColor = accent, BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft };
            card.Controls.Add(lblV);
            card.Controls.Add(titleLbl);
            host.Controls.Add(card, col, 0);
            _statCards.Add(card);
            return lblV;
        }

        public void ApplyTheme()
        {
            BackColor = Theme.BgWorkspace;
            _topGrid.BackColor = Theme.BgWorkspace;
            _sp1.BackColor = Theme.BgWorkspace;
            _sp2.BackColor = Theme.BgWorkspace;

            foreach (var card in _statCards)
            {
                card.FillColor = Theme.BgCard;
                card.BorderColor = Theme.Border;
                card.BackColor = Theme.BgCard;
            }
            foreach (var tl in new Label[] { _lblReadT, _lblWriteT, _lblActiveT, _lblQueueT })
            {
                tl.BackColor = Theme.BgCard;
                tl.ForeColor = Theme.TextMuted;
            }
            _lblRead.BackColor = Theme.BgCard; _lblRead.ForeColor = Theme.PulseCyan;
            _lblWrite.BackColor = Theme.BgCard; _lblWrite.ForeColor = Theme.PulseGreen;
            _lblActive.BackColor = Theme.BgCard; _lblActive.ForeColor = Theme.TextPrimary;
            _lblQueue.BackColor = Theme.BgCard; _lblQueue.ForeColor = Theme.TextSecondary;

            _benchCard.FillColor = Theme.BgCard;
            _benchCard.BorderColor = Theme.Border;
            _benchCard.BackColor = Theme.BgCard;
            _lblBenchResult.BackColor = Theme.BgCard;
            _lblBenchResult.ForeColor = Theme.TextSecondary;
            _chart.BackColor = Theme.BgWell;

            Invalidate(true);
        }

        public void ApplyLanguage()
        {
            _lblReadT.Text = Loc.T("perf.read");
            _lblWriteT.Text = Loc.T("perf.write");
            _lblActiveT.Text = Loc.T("perf.active");
            _lblQueueT.Text = Loc.T("perf.queue");
            _btnBench.Text = Loc.T("btn.bench");
            _chart.Invalidate();
        }

        public void Bind(DiskInfo disk)
        {
            ApplyLanguage();
            if (disk == null) return;
            if (_disk == null || _disk.DiskNumber != disk.DiskNumber)
            {
                _disk = disk;
                _samples.Clear();
                _perf.BindDisk(disk.DiskNumber);
                _chart.SetSamples(_samples);
                _lblRead.Text = "0.0 MB/s";
                _lblWrite.Text = "0.0 MB/s";
                _lblActive.Text = "0%";
                _lblQueue.Text = "0.0";
            }
        }

        private void TickPerf()
        {
            var s = _perf.Sample();
            _samples.Add(s);
            if (_samples.Count > 60) _samples.RemoveAt(0);
            _lblRead.Text = string.Format("{0:0.0} MB/s", s.ReadMBs);
            _lblWrite.Text = string.Format("{0:0.0} MB/s", s.WriteMBs);
            _lblActive.Text = string.Format("{0:0}%", s.ActivePercent);
            _lblQueue.Text = string.Format("{0:0.00}", s.QueueLength);
            _chart.SetSamples(_samples);
        }

        private void RunBenchmark()
        {
            if (_disk == null || _benchRunning) return;
            _benchRunning = true;
            _btnBench.Enabled = false;
            _lblBenchResult.ForeColor = Theme.TextSecondary;
            _lblBenchResult.Text = Loc.IsId ? "Menjalankan benchmark baca sekuensial & random seek..." : "Running non-destructive sequential read & random seek benchmark...";

            var target = _disk;
            var t = new Thread(delegate()
            {
                var res = SurfaceTester.RunQuickSeekAndSpeedBenchmark(target);
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _benchRunning = false;
                        _btnBench.Enabled = true;
                        if (!string.IsNullOrEmpty(res.ErrorMessage)) { _lblBenchResult.ForeColor = Theme.Warning; _lblBenchResult.Text = res.ErrorMessage; }
                        else
                        {
                            _lblBenchResult.ForeColor = Theme.PulseGreen;
                            _lblBenchResult.Text = string.Format("Seq Read: {0:0.0} MB/s  ·  Avg Random Seek: {1:0.2} ms  (Min {2:0.2} / Max {3:0.2} ms)",
                                res.SequentialReadMBs, res.AverageSeekMs, res.MinSeekMs, res.MaxSeekMs);
                        }
                    });
                }
            });
            t.IsBackground = true;
            t.Start();
        }
    }

    // ==================== SAFETY CONFIRMATION DIALOG FOR WRITE SURFACE OPERATIONS ====================
    internal class SurfaceWriteConfirmDialog : Form
    {
        private readonly string _requiredWord;
        private TextBox _txtConfirm;
        private PulseButton _btnProceed;

        public SurfaceWriteConfirmDialog(DiskInfo disk, SurfaceTestMode mode, bool isSystemBlocked)
        {
            bool isDestructive = (mode == SurfaceTestMode.ReinitialiseSurface);
            bool isSsd = (disk != null && (disk.Kind == DriveKind.SataSsd || disk.Kind == DriveKind.NvmeSsd));
            _requiredWord = isDestructive ? "ERASE" : "REPAIR";

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.BgWorkspace;
            ForeColor = Theme.TextPrimary;
            Width = Theme.S(530);
            Height = Theme.S(isSystemBlocked ? 265 : (isSsd ? 446 : 386));
            DoubleBuffered = true;

            Color accent = (isSystemBlocked || isDestructive) ? Theme.Critical : Theme.Warning;
            Color accentBg = (isSystemBlocked || isDestructive) ? Theme.CriticalBg : Theme.WarningBg;

            Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(accent, Theme.Sf(1.5f)))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            HandleCreated += delegate
            {
                NativeInterop.ApplyWindowChrome(Handle, Theme.IsLight, Theme.DwmBorderBgr);
            };

            var header = new Panel { Dock = DockStyle.Top, Height = Theme.S(50), BackColor = Theme.BgRail, Padding = Theme.Pad(18, 0, 14, 0) };
            header.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) NativeInterop.DragWindow(Handle);
            };

            string titleText = isSystemBlocked
                ? (Loc.IsId ? "Operasi Diblokir — Disk Sistem Windows" : "Operation Blocked — Active OS System Disk")
                : (isDestructive
                    ? (Loc.IsId ? "Konfirmasi Reinitialise Disk Surface (Hapus Total)" : "Confirm Reinitialise Disk Surface (Destructive)")
                    : (Loc.IsId ? "Konfirmasi Repair Weak Sectors (Mode Tulis)" : "Confirm Weak Sector Repair (Write Mode)"));

            var lblTitle = new Label
            {
                Text = titleText, UseMnemonic = false, Dock = DockStyle.Fill,
                Font = Theme.FontCardTitle, ForeColor = accent, BackColor = Theme.BgRail,
                TextAlign = ContentAlignment.MiddleLeft
            };
            lblTitle.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) NativeInterop.DragWindow(Handle);
            };
            header.Controls.Add(lblTitle);

            var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgWorkspace, Padding = Theme.Pad(20, 14, 20, 14) };

            var targetCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(60), Padding = Theme.Pad(12, 8, 12, 8), FillColor = Theme.BgCard, BorderColor = Theme.Border };
            string targetLine1 = disk != null
                ? string.Format("Disk #{0}  ·  {1}  [{2}]", disk.DiskNumber, disk.Model, disk.KindBadge)
                : "Unknown Disk";
            string targetLine2 = disk != null
                ? string.Format("Volumes: {0}  ·  Size: {1}  ·  S/N: {2}",
                    disk.DriveLettersShort, disk.FormattedSize, string.IsNullOrEmpty(disk.SerialNumber) ? "N/A" : disk.SerialNumber)
                : "";
            var lblT1 = new Label { Text = targetLine1, UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(22), Font = Theme.FontBodyBold, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard };
            var lblT2 = new Label { Text = targetLine2, UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };
            targetCard.Controls.Add(lblT2);
            targetCard.Controls.Add(lblT1);

            var spA = new Panel { Dock = DockStyle.Top, Height = Theme.S(10), BackColor = Theme.BgWorkspace };

            string warnBody;
            if (isSystemBlocked)
            {
                warnBody = Loc.IsId
                    ? "Disk ini berisi sistem operasi Windows yang sedang berjalan. Windows tidak mengizinkan raw disk write pada drive sistem untuk mencegah kerusakan OS.\n\nGunakan Quick/Deep Surface Scan (read-only) untuk drive ini, atau pindahkan drive sebagai disk sekunder."
                    : "This disk hosts the active Windows operating system. Raw surface writes are strictly blocked on the OS boot drive to prevent system corruption.\n\nUse Quick/Deep Surface Scan (read-only) here, or attach the drive as a secondary disk.";
            }
            else if (isDestructive)
            {
                warnBody = Loc.IsId
                    ? "PERINGATAN DESTRUKTIF: Reinitialise Disk Surface akan MENULIS NOL (0x00) ke seluruh permukaan fisik disk lalu memverifikasi ulang untuk memaksa firmware HDD melakukan remap weak/pending sector (0xC5).\n\nSEMUA PARTISI & DATA DI DISK INI AKAN TERHAPUS PERMANEN! Volume akan di-dismount selama proses berlangsung."
                    : "DESTRUCTIVE WARNING: Reinitialise Disk Surface writes zeros (0x00) across the entire physical LBA range and verifies every sector to force HDD firmware to remap weak/pending sectors (0xC5).\n\nALL PARTITIONS AND DATA ON THIS DISK WILL BE PERMANENTLY ERASED! Volumes will be locked & dismounted during execution.";
            }
            else
            {
                warnBody = Loc.IsId
                    ? "Repair Weak Sectors memindai seluruh disk dan menulis ulang (rewrite + verify) hanya pada sektor yang lambat (>180 ms) atau error agar firmware HDD memicu remap weak sector.\n\nMeski dirancang mempertahankan data sehat, TETAP WAJIB BACKUP DATA PENTING sebelum memulai (mati lampu mendadak dapat merusak data). Volume akan dikunci sementara."
                    : "Repair Weak Sectors scans the full surface and rewrites + verifies only slow (>180 ms) or unreadable sectors to trigger HDD firmware remapping.\n\nAlthough healthy data is untouched, ALWAYS BACK UP IMPORTANT DATA first (power loss mid-write can cause data loss). Volumes will be temporarily locked.";
            }

            var warnCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(isSystemBlocked ? 96 : 118), Padding = Theme.Pad(12, 10, 12, 10), FillColor = accentBg, BorderColor = accent };
            var lblWarn = new Label
            {
                Text = warnBody, UseMnemonic = false, Dock = DockStyle.Fill,
                Font = Theme.FontSmall, ForeColor = Theme.TextPrimary, BackColor = accentBg
            };
            warnCard.Controls.Add(lblWarn);

            RoundedCard ssdCard = null;
            Panel spSsd = null;
            if (!isSystemBlocked && isSsd)
            {
                spSsd = new Panel { Dock = DockStyle.Top, Height = Theme.S(8), BackColor = Theme.BgWorkspace };
                ssdCard = new RoundedCard { Dock = DockStyle.Top, Height = Theme.S(54), Padding = Theme.Pad(12, 8, 12, 8), FillColor = Theme.WarningBg, BorderColor = Theme.Warning };
                var lblSsd = new Label
                {
                    Text = Loc.IsId
                        ? "Catatan SSD: Fitur remap sektor ini ditujukan untuk HDD mekanik. Menulis penuh ke SSD akan mengurangi umur tulis (TBW) NAND flash."
                        : "SSD Notice: Sector remapping is intended for mechanical HDDs. Full-surface writes on an SSD consume NAND flash endurance (TBW).",
                    UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontTiny, ForeColor = Theme.Warning, BackColor = Theme.WarningBg
                };
                ssdCard.Controls.Add(lblSsd);
            }

            Panel confirmPanel = null;
            Panel spB = null;
            if (!isSystemBlocked)
            {
                spB = new Panel { Dock = DockStyle.Top, Height = Theme.S(12), BackColor = Theme.BgWorkspace };
                confirmPanel = new Panel { Dock = DockStyle.Top, Height = Theme.S(56), BackColor = Theme.BgWorkspace };

                var lblPrompt = new Label
                {
                    Text = Loc.IsId
                        ? string.Format("Ketik \"{0}\" untuk mengaktifkan tombol konfirmasi:", _requiredWord)
                        : string.Format("Type \"{0}\" below to unlock the start button:", _requiredWord),
                    UseMnemonic = false, Dock = DockStyle.Top, Height = Theme.S(22), Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWorkspace
                };

                var inputBoxHost = new RoundedCard { Dock = DockStyle.Bottom, Height = Theme.S(32), Padding = Theme.Pad(10, 5, 10, 4), FillColor = Theme.BgWell, BorderColor = Theme.BorderBright };
                _txtConfirm = new TextBox
                {
                    Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
                    BackColor = Theme.BgWell, ForeColor = Theme.TextPrimary,
                    Font = Theme.FontMonoBold, CharacterCasing = CharacterCasing.Upper
                };
                _txtConfirm.TextChanged += delegate
                {
                    if (_btnProceed != null)
                        _btnProceed.Enabled = string.Equals(_txtConfirm.Text.Trim(), _requiredWord, StringComparison.OrdinalIgnoreCase);
                };
                inputBoxHost.Controls.Add(_txtConfirm);

                confirmPanel.Controls.Add(inputBoxHost);
                confirmPanel.Controls.Add(lblPrompt);
            }

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = Theme.S(42), FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, BackColor = Theme.BgWorkspace, Padding = Theme.Pad(0, 6, 0, 0)
            };

            if (!isSystemBlocked)
            {
                _btnProceed = new PulseButton
                {
                    Text = isDestructive
                        ? (Loc.IsId ? "Mulai Reinitialise (Hapus)" : "Start Reinitialise (Erase)")
                        : (Loc.IsId ? "Mulai Repair Weak" : "Start Weak Sector Repair"),
                    Width = Theme.S(190), Height = Theme.S(32),
                    Danger = isDestructive,
                    WarningAccent = !isDestructive,
                    Enabled = false,
                    Margin = Theme.Pad(8, 0, 0, 0)
                };
                _btnProceed.Click += delegate { DialogResult = DialogResult.OK; Close(); };
                footer.Controls.Add(_btnProceed);
            }

            var btnCancel = new PulseButton
            {
                Text = isSystemBlocked ? (Loc.IsId ? "Mengerti" : "Understood") : (Loc.IsId ? "Batal" : "Cancel"),
                Width = Theme.S(104), Height = Theme.S(32),
                Primary = isSystemBlocked,
                Margin = new Padding(0)
            };
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            footer.Controls.Add(btnCancel);

            body.Controls.Add(footer);
            if (confirmPanel != null) { body.Controls.Add(confirmPanel); body.Controls.Add(spB); }
            if (ssdCard != null) { body.Controls.Add(ssdCard); body.Controls.Add(spSsd); }
            body.Controls.Add(warnCard);
            body.Controls.Add(spA);
            body.Controls.Add(targetCard);

            Controls.Add(body);
            Controls.Add(header);

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };
        }
    }
}
