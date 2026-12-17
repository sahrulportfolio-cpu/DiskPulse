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
        private RoundedCard _statsCard;
        private Label _lblStats;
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
            Padding = new Padding(22, 12, 22, 16);
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            _gaugeCard = new RoundedCard { Dock = DockStyle.Top, Height = 104, Padding = new Padding(6), FillColor = Theme.BgCard };
            _scale = new ThermalScaleControl { Dock = DockStyle.Fill };
            _gaugeCard.Controls.Add(_scale);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _statsCard = new RoundedCard { Dock = DockStyle.Top, Height = 42, Padding = new Padding(14, 0, 14, 0), FillColor = Theme.BgWell };
            _lblStats = new Label { Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWell, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            _statsCard.Controls.Add(_lblStats);

            var chartBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Theme.BgWorkspace, Padding = new Padding(0, 8, 0, 4) };
            _lblChart = new Label { Text = Loc.T("temp.trend_hdr"), UseMnemonic = false, Dock = DockStyle.Left, AutoSize = true, Font = Theme.FontSection, ForeColor = Theme.TextSecondary, Padding = new Padding(0, 4, 0, 0) };

            var toggles = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Theme.BgWorkspace };
            _btnModeTemp = new PulseButton { Text = Loc.T("temp.mode_temp"), Width = 112, Height = 26, Primary = true, Margin = new Padding(0, 0, 6, 0) };
            _btnModeHealth = new PulseButton { Text = Loc.T("temp.mode_health"), Width = 96, Height = 26, Primary = false, Margin = new Padding(0, 0, 14, 0) };
            _btnAllTime = new PulseButton { Text = Loc.T("temp.all_time"), Width = 78, Height = 26, Primary = true, Margin = new Padding(0, 0, 6, 0) };
            _btnSession = new PulseButton { Text = Loc.T("temp.session"), Width = 74, Height = 26, Primary = false, Margin = new Padding(0) };

            _btnModeTemp.Click += delegate { _healthMode = false; UpdateToggleStyles(); BindChart(); };
            _btnModeHealth.Click += delegate { _healthMode = true; UpdateToggleStyles(); BindChart(); };
            _btnAllTime.Click += delegate { _showAllTime = true; UpdateToggleStyles(); BindChart(); };
            _btnSession.Click += delegate { _showAllTime = false; UpdateToggleStyles(); BindChart(); };

            toggles.Controls.AddRange(new Control[] { _btnModeTemp, _btnModeHealth, _btnAllTime, _btnSession });
            chartBar.Controls.Add(_lblChart);
            chartBar.Controls.Add(toggles);

            _chart = new TempChartControl { Dock = DockStyle.Fill };

            Controls.Add(_chart);
            Controls.Add(chartBar);
            Controls.Add(_statsCard);
            Controls.Add(sp1);
            Controls.Add(_gaugeCard);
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
        private PulseButton _btnQuick;
        private PulseButton _btnFull;
        private PulseButton _btnPause;
        private PulseButton _btnStop;
        private Label _lblScanStatus;
        private SurfaceMapControl _map;

        private RoundedCard _selfTestCard;
        private Label _lblStHeader;
        private MiniProgressBar _stProgress;
        private Label _lblSelfTestStatus;
        private PulseButton _btnShortSelf;
        private PulseButton _btnExtSelf;
        private PulseButton _btnPollSelf;
        private PulseButton _btnAbortSelf;

        public event EventHandler<string> SelfTestFinished;

        public SurfaceTestView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = new Padding(22, 12, 22, 16);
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
            _controlCard = new RoundedCard { Dock = DockStyle.Top, Height = 82, Padding = new Padding(14, 10, 14, 10), FillColor = Theme.BgCard };
            var btnRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false, BackColor = Theme.BgCard };

            _btnQuick = new PulseButton { Text = Loc.T("btn.quick_scan"), Width = 148, Height = 30, Primary = true, Margin = new Padding(0, 0, 8, 0) };
            _btnFull = new PulseButton { Text = Loc.T("btn.deep_scan"), Width = 148, Height = 30, Margin = new Padding(0, 0, 8, 0) };
            _btnPause = new PulseButton { Text = Loc.T("btn.pause"), Width = 74, Height = 30, Enabled = false, Margin = new Padding(0, 0, 8, 0) };
            _btnStop = new PulseButton { Text = Loc.T("btn.stop"), Width = 72, Height = 30, Danger = true, Enabled = false, Margin = new Padding(0) };

            _btnQuick.Click += delegate { StartScan(false); };
            _btnFull.Click += delegate { StartScan(true); };
            _btnPause.Click += delegate { _tester.TogglePause(); _btnPause.Text = _tester.IsPaused ? Loc.T("btn.resume") : Loc.T("btn.pause"); };
            _btnStop.Click += delegate { _tester.Stop(); };

            btnRow.Controls.AddRange(new Control[] { _btnQuick, _btnFull, _btnPause, _btnStop });

            _lblScanStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = 22, Font = Theme.FontMono, ForeColor = Theme.TextSecondary,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false
            };
            _controlCard.Controls.Add(btnRow);
            _controlCard.Controls.Add(_lblScanStatus);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Theme.BgWorkspace };
            var sp2 = new Panel { Dock = DockStyle.Bottom, Height = 10, BackColor = Theme.BgWorkspace };

            // Bottom Auto-Polling Hardware S.M.A.R.T. Self-Test Card
            _selfTestCard = new RoundedCard { Dock = DockStyle.Bottom, Height = 112, Padding = new Padding(14, 10, 14, 10), FillColor = Theme.BgCard };
            _lblStHeader = new Label { Text = Loc.T("surf.st_title"), UseMnemonic = false, Dock = DockStyle.Top, Height = 20, Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard };

            var stBtns = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false, BackColor = Theme.BgCard, Padding = new Padding(0, 4, 0, 0) };
            _btnShortSelf = new PulseButton { Text = Loc.T("surf.short"), Width = 148, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            _btnExtSelf = new PulseButton { Text = Loc.T("surf.ext"), Width = 132, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            _btnPollSelf = new PulseButton { Text = Loc.T("surf.check"), Width = 98, Height = 28, Margin = new Padding(0, 0, 8, 0) };
            _btnAbortSelf = new PulseButton { Text = Loc.T("surf.abort"), Width = 72, Height = 28, Danger = true, Margin = new Padding(0) };

            _btnShortSelf.Click += delegate { RunSelfTest(SelfTestType.Short); };
            _btnExtSelf.Click += delegate { RunSelfTest(SelfTestType.Extended); };
            _btnAbortSelf.Click += delegate { RunSelfTest(SelfTestType.Abort); };
            _btnPollSelf.Click += delegate { PollSelfTest(false); };
            stBtns.Controls.AddRange(new Control[] { _btnShortSelf, _btnExtSelf, _btnPollSelf, _btnAbortSelf });

            _stProgress = new MiniProgressBar { Dock = DockStyle.Top, Height = 8, Percent = 0 };
            var stGap = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Theme.BgCard };

            _lblSelfTestStatus = new Label
            {
                Dock = DockStyle.Bottom, Height = 20, Font = Theme.FontMono, ForeColor = Theme.TextMuted,
                BackColor = Theme.BgCard, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false,
                Text = "Ready — trigger Short/Extended hardware self-test (auto-polls every 5s)."
            };

            _selfTestCard.Controls.Add(_lblSelfTestStatus);
            _selfTestCard.Controls.Add(_stProgress);
            _selfTestCard.Controls.Add(stGap);
            _selfTestCard.Controls.Add(stBtns);
            _selfTestCard.Controls.Add(_lblStHeader);

            _map = new SurfaceMapControl { Dock = DockStyle.Fill };

            Controls.Add(_map);
            Controls.Add(sp2);
            Controls.Add(_selfTestCard);
            Controls.Add(sp1);
            Controls.Add(_controlCard);
        }

        public void ApplyLanguage()
        {
            _btnQuick.Text = Loc.T("btn.quick_scan");
            _btnFull.Text = Loc.T("btn.deep_scan");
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

        private void StartScan(bool full)
        {
            if (_disk == null || _tester.IsRunning) return;
            _map.Reset(full ? 1000 : 400, _disk.SizeBytes);
            SetScanningUi(true);

            _tester.StartSurfaceReadScan(_disk, full, delegate(SurfaceScanProgress p)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!p.Finished)
                        {
                            _map.SetBlock(p.BlockIndex, p.State, p.LatencyMs, p.OffsetBytes);
                            _lblScanStatus.Text = p.StatusMessage;
                        }
                        else
                        {
                            _lblScanStatus.Text = p.StatusMessage;
                            _lblScanStatus.ForeColor = p.BadCount > 0 ? Theme.Critical : (p.SlowCount > 0 ? Theme.Warning : Theme.PulseGreen);
                            SetScanningUi(false);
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

        private Label _lblReadT, _lblWriteT, _lblActiveT, _lblQueueT;
        private Label _lblRead, _lblWrite, _lblActive, _lblQueue;
        private DualLineChartControl _chart;
        private PulseButton _btnBench;
        private Label _lblBenchResult;

        public PerformanceView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = new Padding(22, 12, 22, 16);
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
            var topGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 82, ColumnCount = 4, RowCount = 1, BackColor = Theme.BgWorkspace, Margin = new Padding(0) };
            for (int c = 0; c < 4; c++) topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            _lblRead = MakeStatTile(topGrid, 0, Loc.T("perf.read"), Theme.PulseCyan, out _lblReadT);
            _lblWrite = MakeStatTile(topGrid, 1, Loc.T("perf.write"), Theme.PulseGreen, out _lblWriteT);
            _lblActive = MakeStatTile(topGrid, 2, Loc.T("perf.active"), Theme.TextPrimary, out _lblActiveT);
            _lblQueue = MakeStatTile(topGrid, 3, Loc.T("perf.queue"), Theme.TextSecondary, out _lblQueueT);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };
            var sp2 = new Panel { Dock = DockStyle.Bottom, Height = 12, BackColor = Theme.BgWorkspace };

            var benchCard = new RoundedCard { Dock = DockStyle.Bottom, Height = 76, Padding = new Padding(14, 12, 14, 12), FillColor = Theme.BgCard };
            _btnBench = new PulseButton { Text = Loc.T("btn.bench"), Width = 186, Height = 32, Primary = true, Dock = DockStyle.Left };
            _btnBench.Click += delegate { RunBenchmark(); };

            _lblBenchResult = new Label
            {
                Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextSecondary, BackColor = Theme.BgCard,
                Padding = new Padding(14, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
                Text = "Read-only 64 MB sequential speed + 120 random 4 KB seeks access time test."
            };
            benchCard.Controls.Add(_lblBenchResult);
            benchCard.Controls.Add(_btnBench);

            _chart = new DualLineChartControl { Dock = DockStyle.Fill };

            Controls.Add(_chart);
            Controls.Add(sp2);
            Controls.Add(benchCard);
            Controls.Add(sp1);
            Controls.Add(topGrid);
        }

        private static Label MakeStatTile(TableLayoutPanel host, int col, string title, Color accent, out Label titleLbl)
        {
            var card = new RoundedCard { Dock = DockStyle.Fill, Margin = new Padding(col == 0 ? 0 : 6, 0, col == 3 ? 0 : 6, 0), Padding = new Padding(12, 10, 12, 10), FillColor = Theme.BgCard };
            titleLbl = new Label { Text = title, UseMnemonic = false, Dock = DockStyle.Top, Height = 18, Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard };
            var lblV = new Label { Text = "0.0 MB/s", UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontMetricLg, ForeColor = accent, BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft };
            card.Controls.Add(lblV);
            card.Controls.Add(titleLbl);
            host.Controls.Add(card, col, 0);
            return lblV;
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
}
