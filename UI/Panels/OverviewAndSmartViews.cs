using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.UI.Panels
{
    // ==================== OVERVIEW VIEW (AROUND CARDS + HD SENTINEL DIAGNOSTICS) ====================
    internal class OverviewView : Panel
    {
        private DriveCardStrip _driveCards;
        private RoundedCard _gaugeCard;
        private PulseGaugeBar _barPerf;
        private PulseGaugeBar _barHealth;
        private RoundedCard _diagCard;
        private Panel _diagStripe;
        private Label _lblDiagTitle;
        private Label _lblDiagBody;
        private Label _lblDiagRec;
        private RoundedCard _telemetryCard;
        private TableLayoutPanel _metricsGrid;
        private readonly Dictionary<string, Label> _metricLabels = new Dictionary<string, Label>();
        private readonly Dictionary<string, Label> _metricValues = new Dictionary<string, Label>();

        public event EventHandler<int> DriveCardClicked;

        public OverviewView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = new Padding(22, 12, 22, 16);
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            _driveCards = new DriveCardStrip { Dock = DockStyle.Top, Height = 110 };
            _driveCards.DriveSelected += delegate(object s, int idx)
            {
                if (DriveCardClicked != null) DriveCardClicked(this, idx);
            };

            var sp1 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _gaugeCard = new RoundedCard { Dock = DockStyle.Top, Height = 104, Padding = new Padding(16, 10, 16, 10), FillColor = Theme.BgCard };
            _barPerf = new PulseGaugeBar { Dock = DockStyle.Top, Height = 40, LabelText = "Performance", SubText = "Interface & I/O", PercentValue = 100, BackColor = Theme.BgCard };
            _barPerf.SetColors(Theme.PulseCyan, Theme.PulseGreen);
            _barHealth = new PulseGaugeBar { Dock = DockStyle.Top, Height = 42, LabelText = "Health", SubText = "S.M.A.R.T. status", PercentValue = 100, BackColor = Theme.BgCard };
            _barHealth.SetColors(Theme.PulseCyan, Theme.PulseGreen);
            _gaugeCard.Controls.Add(_barHealth);
            _gaugeCard.Controls.Add(_barPerf);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _diagCard = new RoundedCard { Dock = DockStyle.Top, Height = 112, Padding = new Padding(18, 12, 16, 10), FillColor = Theme.BgWell, BorderColor = Theme.Border };
            _diagStripe = new Panel { Width = 3, BackColor = Theme.PulseGreen, Location = new Point(1, 12), Height = 88, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left };
            _lblDiagTitle = new Label { Text = "Diagnostic Assessment", UseMnemonic = false, Dock = DockStyle.Top, Height = 20, Font = Theme.FontSmallBold, ForeColor = Theme.TextSecondary, BackColor = Theme.BgWell };
            _lblDiagBody = new Label { UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontBody, ForeColor = Theme.TextPrimary, BackColor = Theme.BgWell, Padding = new Padding(0, 4, 0, 0) };
            _lblDiagRec = new Label { UseMnemonic = false, Dock = DockStyle.Bottom, Height = 22, Font = Theme.FontSmallBold, ForeColor = Theme.PulseGreen, BackColor = Theme.BgWell, TextAlign = ContentAlignment.BottomLeft };
            _diagCard.Controls.Add(_lblDiagBody);
            _diagCard.Controls.Add(_lblDiagTitle);
            _diagCard.Controls.Add(_lblDiagRec);
            _diagCard.Controls.Add(_diagStripe);

            var sp3 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.BgWorkspace };

            _telemetryCard = new RoundedCard { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 14, 10), FillColor = Theme.BgCard };
            _metricsGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4, BackColor = Theme.BgCard, Margin = new Padding(0) };
            _metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21f));
            _metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29f));
            _metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21f));
            _metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29f));
            for (int r = 0; r < 4; r++) _metricsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            AddMetric(0, 0, "ov.power_on", "PowerOnTime");
            AddMetric(0, 2, "ov.temp", "Temperature");
            AddMetric(1, 0, "ov.est_life", "EstLifetime");
            AddMetric(1, 2, "ov.cycles", "PowerCycles");
            AddMetric(2, 0, "ov.written", "TotalWritten");
            AddMetric(2, 2, "ov.read", "TotalRead");
            AddMetric(3, 0, "ov.bad", "BadSectors");
            AddMetric(3, 2, "ov.wear_src", "WearSource");

            _telemetryCard.Controls.Add(_metricsGrid);

            Controls.Add(_telemetryCard);
            Controls.Add(sp3);
            Controls.Add(_diagCard);
            Controls.Add(sp2);
            Controls.Add(_gaugeCard);
            Controls.Add(sp1);
            Controls.Add(_driveCards);
        }

        private void AddMetric(int row, int col, string locKey, string key)
        {
            var l = new Label { Text = Loc.T(locKey), Tag = locKey, UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontSmall, ForeColor = Theme.TextMuted, BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft };
            var v = new Label { Text = "—", UseMnemonic = false, Dock = DockStyle.Fill, Font = Theme.FontMono, ForeColor = Theme.TextPrimary, BackColor = Theme.BgCard, TextAlign = ContentAlignment.MiddleLeft };
            _metricsGrid.Controls.Add(l, col, row);
            _metricsGrid.Controls.Add(v, col + 1, row);
            _metricLabels[key] = l;
            _metricValues[key] = v;
        }

        public void ApplyLanguage()
        {
            _barPerf.LabelText = Loc.T("ov.perf");
            _barPerf.SubText = Loc.T("ov.perf_sub");
            _barHealth.LabelText = Loc.T("ov.health");
            _barHealth.SubText = Loc.T("ov.health_sub");
            foreach (var kv in _metricLabels)
                kv.Value.Text = Loc.T(kv.Value.Tag as string);
        }

        public void Bind(List<DiskInfo> allDisks, int selectedIndex)
        {
            ApplyLanguage();
            _driveCards.SetDisks(allDisks, selectedIndex);
            if (allDisks == null || selectedIndex < 0 || selectedIndex >= allDisks.Count) return;

            var d = allDisks[selectedIndex];
            Color hCol = Theme.GetHealthColor(d.HealthPercent, d.HealthLevel);
            Color startCol = d.HealthLevel == HealthSeverity.Critical ? Theme.Critical
                : (d.HealthLevel == HealthSeverity.Warning ? Theme.Warning : Theme.PulseCyan);

            _barPerf.PercentValue = d.PerformancePercent;
            _barPerf.SetColors(Theme.PulseCyan, d.PerformancePercent >= 80 ? Theme.PulseGreen : Theme.Warning);

            _barHealth.PercentValue = d.HealthPercent;
            _barHealth.SetColors(startCol, hCol);

            _diagStripe.BackColor = hCol;
            _lblDiagTitle.Text = string.Format("{0}  ·  {1} ({2})", Loc.T("ov.diag_title"), d.Model, d.DriveLettersShort);
            _lblDiagBody.Text = d.StatusSummary;
            _lblDiagRec.Text = d.Recommendation;
            _lblDiagRec.ForeColor = hCol;

            _metricValues["PowerOnTime"].Text = HealthCalculator.FormatPowerOnTime(d.PowerOnHours);
            _metricValues["Temperature"].Text = d.TemperatureC.HasValue
                ? string.Format("{0} °C  (Limit {1} °C)", d.TemperatureC.Value, d.TempWarningC ?? 55)
                : "N/A";
            _metricValues["Temperature"].ForeColor = Theme.GetTempColor(d.TemperatureC, d.TempWarningC ?? 55, d.TempCriticalC ?? 65);
            _metricValues["EstLifetime"].Text = d.EstimatedRemainingLife;
            _metricValues["PowerCycles"].Text = d.PowerCycleCount.HasValue ? string.Format("{0:N0}", d.PowerCycleCount.Value) : "N/A";
            _metricValues["TotalWritten"].Text = HealthCalculator.FormatDataVolume(d.TotalWrittenGB);
            _metricValues["TotalRead"].Text = HealthCalculator.FormatDataVolume(d.TotalReadGB);

            ulong errSum = d.EffectiveReallocated + d.EffectivePending + d.EffectiveUncorrectable + d.MediaErrors;
            _metricValues["BadSectors"].Text = errSum == 0 ? Loc.T("ov.clean") : string.Format("{0} error(s)", errSum);
            _metricValues["BadSectors"].ForeColor = errSum == 0 ? Theme.PulseGreen : Theme.Critical;

            _metricValues["WearSource"].Text = d.WearPercentUsed.HasValue
                ? string.Format("{0}% · {1}", d.WearPercentUsed.Value, ShortSource(d.SmartSource))
                : ShortSource(d.SmartSource);
        }

        private static string ShortSource(string src)
        {
            if (string.IsNullOrEmpty(src)) return "None";
            if (src.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0) return "NVMe Log 02h";
            if (src.IndexOf("SAT", StringComparison.OrdinalIgnoreCase) >= 0) return "USB SAT";
            if (src.IndexOf("ATA", StringComparison.OrdinalIgnoreCase) >= 0) return "ATA S.M.A.R.T.";
            return src;
        }
    }

    // ==================== S.M.A.R.T. VIEW + ATTRIBUTE INSPECTOR + PURE DARK OFFSET STEPPERS ====================
    internal class SmartView : Panel
    {
        private Label _lblMeta;
        private DataGridView _grid;

        private RoundedCard _inspectorCard;
        private Label _lblInspTitle;
        private Label _lblInspBody;

        private RoundedCard _offsetCard;
        private Label _lblOffTitle;
        private DarkStepper _stepRealloc;
        private DarkStepper _stepPending;
        private DarkStepper _stepUncorr;
        private DarkStepper _stepCrc;
        private PulseButton _btnApplyOffset;
        private PulseButton _btnResetOffset;
        private DiskInfo _currentDisk;

        public event EventHandler<SmartOffset> OffsetSaved;

        public SmartView()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.BgWorkspace;
            Padding = new Padding(22, 10, 22, 16);
            DoubleBuffered = true;
            BuildUi();
        }

        private void BuildUi()
        {
            _lblMeta = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            // Bottom 1: Pure Dark Offset Calibration Bar (zero Win32 white spinners!)
            _offsetCard = new RoundedCard
            {
                Dock = DockStyle.Bottom,
                Height = 68,
                Padding = new Padding(14, 9, 14, 9),
                FillColor = Theme.BgCard
            };

            _lblOffTitle = new Label
            {
                Text = Loc.T("smart.offset_hdr"),
                UseMnemonic = false,
                Dock = DockStyle.Top,
                Height = 18,
                Font = Theme.FontTiny,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.BgCard
            };

            var row = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgCard,
                WrapContents = false,
                Padding = new Padding(0, 5, 0, 0)
            };

            _stepRealloc = MakeOffsetStepper();
            _stepPending = MakeOffsetStepper();
            _stepUncorr = MakeOffsetStepper();
            _stepCrc = MakeOffsetStepper();

            row.Controls.Add(MakeOffsetLabel("Realloc:")); row.Controls.Add(_stepRealloc);
            row.Controls.Add(MakeOffsetLabel("Pending:")); row.Controls.Add(_stepPending);
            row.Controls.Add(MakeOffsetLabel("Uncorr:")); row.Controls.Add(_stepUncorr);
            row.Controls.Add(MakeOffsetLabel("CRC:")); row.Controls.Add(_stepCrc);

            _btnApplyOffset = new PulseButton { Text = Loc.T("btn.apply"), Width = 88, Height = 26, Primary = true, Margin = new Padding(8, 0, 6, 0) };
            _btnApplyOffset.Click += delegate
            {
                if (_currentDisk == null || OffsetSaved == null) return;
                OffsetSaved(this, new SmartOffset
                {
                    ReallocatedOffset = _stepRealloc.Value,
                    PendingOffset = _stepPending.Value,
                    UncorrectableOffset = _stepUncorr.Value,
                    CrcOffset = _stepCrc.Value
                });
            };

            _btnResetOffset = new PulseButton { Text = Loc.T("btn.reset"), Width = 58, Height = 26, Margin = new Padding(0) };
            _btnResetOffset.Click += delegate
            {
                _stepRealloc.Value = 0; _stepPending.Value = 0; _stepUncorr.Value = 0; _stepCrc.Value = 0;
                if (_currentDisk != null && OffsetSaved != null) OffsetSaved(this, new SmartOffset());
            };

            row.Controls.Add(_btnApplyOffset);
            row.Controls.Add(_btnResetOffset);
            _offsetCard.Controls.Add(row);
            _offsetCard.Controls.Add(_lblOffTitle);

            var sp1 = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Theme.BgWorkspace };

            // Bottom 2: S.M.A.R.T. Attribute Inspector Panel (explains clicked row!)
            _inspectorCard = new RoundedCard
            {
                Dock = DockStyle.Bottom,
                Height = 62,
                Padding = new Padding(14, 8, 14, 8),
                FillColor = Theme.BgWell,
                BorderColor = Theme.Border
            };
            _lblInspTitle = new Label
            {
                Text = "Attribute Inspector",
                UseMnemonic = false,
                Dock = DockStyle.Top,
                Height = 18,
                Font = Theme.FontSmallBold,
                ForeColor = Theme.PulseCyan,
                BackColor = Theme.BgWell
            };
            _lblInspBody = new Label
            {
                Text = Loc.T("smart.select_hint"),
                UseMnemonic = false,
                Dock = DockStyle.Fill,
                Font = Theme.FontSmall,
                ForeColor = Theme.TextSecondary,
                BackColor = Theme.BgWell
            };
            _inspectorCard.Controls.Add(_lblInspBody);
            _inspectorCard.Controls.Add(_lblInspTitle);

            var sp2 = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Theme.BgWorkspace };

            // S.M.A.R.T. Grid
            _grid = CreateDarkDataGrid();
            _grid.ScrollBars = ScrollBars.Vertical;
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", Width = 70, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ID", HeaderText = "ID", Width = 52, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Attribute", HeaderText = "Attribute", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 170, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Thresh", HeaderText = "Thresh", Width = 62, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Value", HeaderText = "Value", Width = 54, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Worst", HeaderText = "Worst", Width = 56, SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Raw", HeaderText = "Raw / Decoded Value", Width = 220, SortMode = DataGridViewColumnSortMode.NotSortable });

            _grid.Columns["ID"].DefaultCellStyle.Font = Theme.FontMonoBold;
            _grid.Columns["Thresh"].DefaultCellStyle.Font = Theme.FontMono;
            _grid.Columns["Value"].DefaultCellStyle.Font = Theme.FontMono;
            _grid.Columns["Worst"].DefaultCellStyle.Font = Theme.FontMono;
            _grid.Columns["Raw"].DefaultCellStyle.Font = Theme.FontMono;
            _grid.Columns["Thresh"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Value"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Worst"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex < 0) return;
                var attr = _grid.Rows[e.RowIndex].Tag as SmartAttribute;
                var sev = attr != null ? attr.Severity : HealthSeverity.Good;
                if (sev == HealthSeverity.Critical) { e.CellStyle.BackColor = Theme.CriticalBg; if (e.ColumnIndex == 0) e.CellStyle.ForeColor = Theme.Critical; }
                else if (sev == HealthSeverity.Warning) { e.CellStyle.BackColor = Theme.WarningBg; if (e.ColumnIndex == 0) e.CellStyle.ForeColor = Theme.Warning; }
                else if (e.ColumnIndex == 0) { e.CellStyle.ForeColor = Theme.PulseGreen; }
            };

            _grid.SelectionChanged += delegate { UpdateInspectorFromSelection(); };

            Controls.Add(_grid);
            Controls.Add(sp2);
            Controls.Add(_inspectorCard);
            Controls.Add(sp1);
            Controls.Add(_offsetCard);
            Controls.Add(_lblMeta);
        }

        private void UpdateInspectorFromSelection()
        {
            if (_currentDisk == null || _grid.SelectedRows.Count == 0)
            {
                _lblInspTitle.Text = Loc.IsId ? "Penjelasan Atribut S.M.A.R.T." : "S.M.A.R.T. Attribute Inspector";
                _lblInspBody.Text = Loc.T("smart.select_hint");
                return;
            }
            var attr = _grid.SelectedRows[0].Tag as SmartAttribute;
            if (attr == null) return;
            _lblInspTitle.Text = string.Format("[{0}] {1}  —  {2}", attr.CodeLabel, attr.Name, attr.DisplayRaw);
            _lblInspTitle.ForeColor = attr.Severity == HealthSeverity.Critical ? Theme.Critical
                : (attr.Severity == HealthSeverity.Warning ? Theme.Warning : Theme.PulseCyan);
            _lblInspBody.Text = Loc.GetAttributeDescription(attr, _currentDisk.Kind);
        }

        private static Label MakeOffsetLabel(string text)
        {
            return new Label
            {
                Text = text, AutoSize = true, Font = Theme.FontTiny, ForeColor = Theme.TextSecondary,
                BackColor = Theme.BgCard, Padding = new Padding(0, 5, 2, 0), Margin = new Padding(2, 0, 0, 0)
            };
        }

        private static DarkStepper MakeOffsetStepper()
        {
            return new DarkStepper { Minimum = -50000, Maximum = 50000, Size = new Size(80, 26), Margin = new Padding(1, 0, 6, 0) };
        }

        public static DataGridView CreateDarkDataGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, BackgroundColor = Theme.BgWell, BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = Theme.BorderSubtle,
                RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 28, RowTemplate = { Height = 25 }
            };
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.BgCard, ForeColor = Theme.TextSecondary, Font = Theme.FontSmallBold,
                SelectionBackColor = Theme.BgCard, SelectionForeColor = Theme.TextSecondary, Padding = new Padding(6, 0, 6, 0)
            };
            g.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.BgWell, ForeColor = Theme.TextPrimary, Font = Theme.FontSmall,
                SelectionBackColor = Color.FromArgb(30, 42, 52), SelectionForeColor = Theme.TextPrimary, Padding = new Padding(6, 0, 6, 0)
            };
            g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.BgRowAlt, ForeColor = Theme.TextPrimary,
                SelectionBackColor = Color.FromArgb(30, 42, 52), SelectionForeColor = Theme.TextPrimary
            };
            try
            {
                typeof(DataGridView).InvokeMember("DoubleBuffered",
                    BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty,
                    null, g, new object[] { true });
            }
            catch { }
            return g;
        }

        public void ApplyDarkThemeHandles()
        {
            NativeInterop.EnableDarkScrollbars(_grid.Handle);
            foreach (Control c in _grid.Controls) NativeInterop.EnableDarkScrollbars(c.Handle);
        }

        public void ApplyLanguage()
        {
            _lblOffTitle.Text = Loc.T("smart.offset_hdr");
            _btnApplyOffset.Text = Loc.T("btn.apply");
            _btnResetOffset.Text = Loc.T("btn.reset");
            UpdateInspectorFromSelection();
        }

        public void Bind(DiskInfo disk)
        {
            _currentDisk = disk;
            ApplyLanguage();
            if (disk == null) return;

            _lblMeta.Text = string.Format("{0} ({1})  ·  Protocol: {2}  ·  {3} attribute(s)",
                disk.Model, disk.DriveLettersShort, disk.SmartSource, disk.Attributes.Count);

            _grid.Rows.Clear();
            foreach (var a in disk.Attributes)
            {
                string dot = a.Severity == HealthSeverity.Critical ? "● CRIT" : (a.Severity == HealthSeverity.Warning ? "▲ WARN" : "● OK");
                int r = _grid.Rows.Add(
                    dot, a.CodeLabel, a.Name,
                    a.IsNvmeField ? "—" : a.Threshold.ToString(),
                    a.IsNvmeField ? "—" : a.Current.ToString(),
                    a.IsNvmeField ? "—" : a.Worst.ToString(),
                    a.DisplayRaw);
                _grid.Rows[r].Tag = a;
            }
            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
                UpdateInspectorFromSelection();
            }

            var off = disk.AppliedOffset ?? new SmartOffset();
            _stepRealloc.Value = off.ReallocatedOffset;
            _stepPending.Value = off.PendingOffset;
            _stepUncorr.Value = off.UncorrectableOffset;
            _stepCrc.Value = off.CrcOffset;
        }
    }
}
