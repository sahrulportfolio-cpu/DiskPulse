using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Models;

namespace DiskPulse.UI
{
    // ==================== SLEEK THEME-AWARE BUTTON ====================
    internal class PulseButton : Control
    {
        private bool _hover;
        private bool _pressed;
        private bool _primary;
        private bool _danger;
        private bool _warning;

        public bool Primary { get { return _primary; } set { _primary = value; Invalidate(); } }
        public bool Danger { get { return _danger; } set { _danger = value; Invalidate(); } }
        public bool WarningAccent { get { return _warning; } set { _warning = value; Invalidate(); } }

        public PulseButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Theme.FontSmallBold;
            Cursor = Cursors.Hand;
            Size = Theme.Sz(100, 30);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgWorkspace);

            Color bg, border, fg;
            if (!Enabled) { bg = Theme.BgWell; border = Theme.BorderSubtle; fg = Theme.TextMuted; }
            else if (_primary) { bg = _pressed ? Theme.PulseGreenPressed : (_hover ? Theme.PulseGreenHover : Theme.PulseGreen); border = bg; fg = Theme.PrimaryButtonFg; }
            else if (_danger) { bg = _pressed ? Theme.CriticalPressed : (_hover ? Theme.CriticalHover : Theme.CriticalBg); border = Theme.Critical; fg = Theme.Critical; }
            else if (_warning) { bg = _pressed ? Theme.WarningPressed : (_hover ? Theme.WarningHover : Theme.WarningBg); border = Theme.Warning; fg = Theme.Warning; }
            else { bg = _pressed ? Theme.BgWell : (_hover ? Theme.BgCardHover : Theme.BgCard); border = _hover ? Theme.BorderBright : Theme.Border; fg = Theme.TextPrimary; }

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.RoundedRect(rect, Theme.S(7)))
            using (var br = new SolidBrush(bg))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ==================== QUICK SUN / MOON THEME TOGGLE BUTTON ====================
    internal class ThemeToggleButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public ThemeToggleButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = Theme.Sz(32, 28);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgWorkspace);

            Color bg = _pressed ? Theme.BgWell : (_hover ? Theme.BgCardHover : Theme.BgCard);
            Color border = _hover ? Theme.BorderBright : Theme.Border;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Theme.RoundedRect(rect, Theme.S(7)))
            using (var br = new SolidBrush(bg))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            float iconSz = Theme.Sf(15f);
            var ir = new RectangleF((Width - iconSz) / 2f, (Height - iconSz) / 2f, iconSz, iconSz);
            // In Dark mode, show Sun (click to switch to Light); in Light mode, show Moon (click to switch to Dark)
            Color ic = _hover ? Theme.TextPrimary : Theme.TextSecondary;
            VectorIcons.DrawThemeIcon(g, !Theme.IsLight, ir, ic);
        }
    }

    // ==================== CUSTOM NUMERIC STEPPER (REPLACES WHITE WIN32 NUMERICUPDOWN) ====================
    internal class DarkStepper : Control
    {
        private int _value;
        private int _min = 0;
        private int _max = 100;
        private int _step = 1;
        private string _suffix = "";
        private int _hoverZone; // 0=none, 1=minus, 2=plus

        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; if (_value < _min) Value = _min; } }
        public int Maximum { get { return _max; } set { _max = value; if (_value > _max) Value = _max; } }
        public int Step { get { return _step; } set { _step = Math.Max(1, value); } }
        public string Suffix { get { return _suffix; } set { _suffix = value ?? ""; Invalidate(); } }

        public int Value
        {
            get { return _value; }
            set
            {
                int c = Math.Max(_min, Math.Min(_max, value));
                if (c != _value)
                {
                    _value = c;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public DarkStepper()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Size = Theme.Sz(92, 26);
            Cursor = Cursors.Hand;
        }

        private int BtnW { get { return Theme.S(22); } }
        private Rectangle MinusRect { get { return new Rectangle(1, 1, BtnW, Height - 2); } }
        private Rectangle PlusRect { get { return new Rectangle(Width - BtnW - 1, 1, BtnW, Height - 2); } }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int z = MinusRect.Contains(e.Location) ? 1 : (PlusRect.Contains(e.Location) ? 2 : 0);
            if (z != _hoverZone) { _hoverZone = z; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverZone != 0) { _hoverZone = 0; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left && Enabled)
            {
                int mult = (ModifierKeys & Keys.Shift) != 0 ? 10 : 1;
                if (MinusRect.Contains(e.Location)) Value = _value - (_step * mult);
                else if (PlusRect.Contains(e.Location)) Value = _value + (_step * mult);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Enabled)
            {
                int mult = (ModifierKeys & Keys.Shift) != 0 ? 10 : 1;
                Value = _value + (e.Delta > 0 ? _step * mult : -_step * mult);
            }
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = Theme.RoundedRect(rect, Theme.S(6)))
            using (var bg = new SolidBrush(Theme.BgWell))
            using (var pen = new Pen(_hoverZone > 0 ? Theme.BorderBright : Theme.Border, 1f))
            {
                g.FillPath(bg, p);
                g.SetClip(p);
                if (_hoverZone == 1) using (var hb = new SolidBrush(Theme.BgCardHover)) g.FillRectangle(hb, MinusRect);
                if (_hoverZone == 2) using (var hb = new SolidBrush(Theme.BgCardHover)) g.FillRectangle(hb, PlusRect);
                using (var sep = new Pen(Theme.BorderSubtle, 1f))
                {
                    g.DrawLine(sep, MinusRect.Right, Theme.S(3), MinusRect.Right, Height - Theme.S(4));
                    g.DrawLine(sep, PlusRect.Left, Theme.S(3), PlusRect.Left, Height - Theme.S(4));
                }
                g.ResetClip();
                g.DrawPath(pen, p);
            }

            TextRenderer.DrawText(g, "−", Theme.FontSmallBold, MinusRect, _hoverZone == 1 ? Theme.TextPrimary : Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "+", Theme.FontSmallBold, PlusRect, _hoverZone == 2 ? Theme.TextPrimary : Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var mid = new Rectangle(MinusRect.Right + 1, 0, Math.Max(10, Width - BtnW * 2 - 2), Height);
            string txt = string.IsNullOrEmpty(_suffix) ? _value.ToString() : (_value + _suffix);
            TextRenderer.DrawText(g, txt, Theme.FontMono, mid, Theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ==================== CUSTOM THEME-AWARE DROPDOWN (REPLACES WIN32 COMBOBOX) ====================
    internal class DarkSelect : Control
    {
        private string[] _items = new string[0];
        private int _selectedIndex;
        private bool _hover;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < _items.Length && value != _selectedIndex)
                {
                    _selectedIndex = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
                else if (value >= 0 && value < _items.Length)
                {
                    _selectedIndex = value;
                    Invalidate();
                }
            }
        }

        public DarkSelect()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Size = Theme.Sz(134, 26);
            Cursor = Cursors.Hand;
        }

        public void SetItems(string[] items, int selectedIdx)
        {
            _items = items ?? new string[0];
            _selectedIndex = Math.Max(0, Math.Min(_items.Length - 1, selectedIdx));
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _items.Length > 0)
            {
                var menu = new ContextMenuStrip();
                menu.Renderer = new DarkMenuRenderer();
                menu.BackColor = Theme.BgCard;
                menu.ForeColor = Theme.TextPrimary;
                menu.Font = Theme.FontSmall;

                for (int i = 0; i < _items.Length; i++)
                {
                    int idx = i;
                    var mi = new ToolStripMenuItem(_items[i]) { Checked = (i == _selectedIndex) };
                    mi.Click += delegate { SelectedIndex = idx; };
                    menu.Items.Add(mi);
                }
                menu.Show(this, new Point(0, Height + Theme.S(2)));
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = Theme.RoundedRect(r, Theme.S(6)))
            using (var bg = new SolidBrush(_hover ? Theme.BgCardHover : Theme.BgWell))
            using (var pen = new Pen(_hover ? Theme.BorderBright : Theme.Border, 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
            }

            string label = (_selectedIndex >= 0 && _selectedIndex < _items.Length) ? _items[_selectedIndex] : "";
            TextRenderer.DrawText(g, label, Theme.FontSmall, new Rectangle(Theme.S(10), 0, Width - Theme.S(28), Height), Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using (var cpen = new Pen(Theme.TextSecondary, Theme.Sf(1.4f)))
            {
                cpen.StartCap = LineCap.Round; cpen.EndCap = LineCap.Round;
                float cx = Width - Theme.Sf(14f), cy = Height / 2f - Theme.Sf(2f);
                float d = Theme.Sf(3.5f);
                g.DrawLine(cpen, cx - d, cy, cx, cy + d);
                g.DrawLine(cpen, cx, cy + d, cx + d, cy);
            }
        }
    }

    // ==================== MODERN TOGGLE SWITCH ====================
    internal class PulseToggle : Control
    {
        private bool _checked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public PulseToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Size = Theme.Sz(42, 22);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) Checked = !Checked;
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            var track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var tp = Theme.RoundedRect(track, (Height - 1) / 2))
            using (var tb = new SolidBrush(_checked ? Theme.PulseGreen : Theme.BgPill))
            using (var pen = new Pen(_checked ? Theme.PulseGreen : Theme.BorderBright, 1f))
            {
                g.FillPath(tb, tp);
                g.DrawPath(pen, tp);
            }

            int inset = Math.Max(2, Theme.S(3));
            int knobSize = Height - inset * 2;
            int kx = _checked ? Width - knobSize - inset : inset;
            Color knobColor = _checked ? Theme.PrimaryButtonFg : (Theme.IsLight ? Color.White : Theme.TextPrimary);
            using (var kb = new SolidBrush(knobColor))
                g.FillEllipse(kb, kx, inset, knobSize, knobSize);
        }
    }

    // ==================== SLEEK MINI PROGRESS BAR (FOR AUTO-POLLING SELF-TEST) ====================
    internal class MiniProgressBar : Control
    {
        private int _pct;
        private Color _accent = Theme.PulseGreen;

        public int Percent { get { return _pct; } set { _pct = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public Color AccentColor { get { return _accent; } set { _accent = value; Invalidate(); } }

        public MiniProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(8);
            BackColor = Theme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);
            var tr = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Math.Max(2, Theme.S(3));
            using (var tp = Theme.RoundedRect(tr, rad))
            using (var tb = new SolidBrush(Theme.BgWell))
            {
                g.FillPath(tb, tp);
                if (_pct > 0)
                {
                    int fw = Math.Max(Theme.S(6), (int)(tr.Width * (_pct / 100.0)));
                    var fr = new Rectangle(0, 0, Math.Min(fw, tr.Width), tr.Height);
                    using (var fp = Theme.RoundedRect(fr, rad))
                    using (var grad = new LinearGradientBrush(fr, Theme.PulseCyan, _accent, LinearGradientMode.Horizontal))
                        g.FillPath(grad, fp);
                }
            }
        }
    }

    // ==================== NEXTMOVE-INSPIRED SIDEBAR NAVIGATION ====================
    internal class SidebarNav : Control
    {
        private struct NavEntry
        {
            public string Key;
            public NavIconKind Icon;
            public NavEntry(string key, NavIconKind icon) { Key = key; Icon = icon; }
        }

        private readonly NavEntry[] _items = new NavEntry[]
        {
            new NavEntry("nav.overview", NavIconKind.Overview),
            new NavEntry("nav.smart", NavIconKind.Smart),
            new NavEntry("nav.temp", NavIconKind.Temperature),
            new NavEntry("nav.surface", NavIconKind.Surface),
            new NavEntry("nav.perf", NavIconKind.Performance),
            new NavEntry("nav.info", NavIconKind.Info),
            new NavEntry("nav.settings", NavIconKind.Settings)
        };

        private int _selectedNav;
        private int _hoverNav = -1;
        private bool _hoverSelector;

        private List<DiskInfo> _disks = new List<DiskInfo>();
        private int _selectedDiskIndex = -1;
        private string _footerHealth = "Scanning...";
        private string _footerRam = "";

        public event EventHandler SelectedNavChanged;
        public event EventHandler<int> DrivePicked;
        public event EventHandler DragRequested;

        public int SelectedNavIndex
        {
            get { return _selectedNav; }
            set
            {
                if (value >= 0 && value < _items.Length && value != _selectedNav)
                {
                    _selectedNav = value;
                    Invalidate();
                    if (SelectedNavChanged != null) SelectedNavChanged(this, EventArgs.Empty);
                }
            }
        }

        public SidebarNav()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgRail;
            Width = Theme.S(250);
        }

        public void UpdateData(List<DiskInfo> disks, int selectedDiskIdx, string footerHealth, string footerRam)
        {
            _disks = disks ?? new List<DiskInfo>();
            _selectedDiskIndex = selectedDiskIdx;
            _footerHealth = footerHealth ?? "";
            _footerRam = footerRam ?? "";
            Invalidate();
        }

        private Rectangle GetSelectorRect() { return new Rectangle(Theme.S(14), Theme.S(64), Width - Theme.S(28), Theme.S(52)); }
        private Rectangle GetNavRect(int i) { return new Rectangle(Theme.S(14), Theme.S(132) + i * Theme.S(44), Width - Theme.S(28), Theme.S(38)); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hs = GetSelectorRect().Contains(e.Location);
            int hn = -1;
            for (int i = 0; i < _items.Length; i++)
            {
                if (GetNavRect(i).Contains(e.Location)) { hn = i; break; }
            }
            if (hs != _hoverSelector || hn != _hoverNav)
            {
                _hoverSelector = hs;
                _hoverNav = hn;
                Cursor = (hs || hn >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverSelector = false; _hoverNav = -1; Cursor = Cursors.Default; Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (GetSelectorRect().Contains(e.Location)) { ShowDrivePopupMenu(); return; }
                for (int i = 0; i < _items.Length; i++)
                {
                    if (GetNavRect(i).Contains(e.Location)) { SelectedNavIndex = i; return; }
                }
                if (e.Y < Theme.S(58) && DragRequested != null) DragRequested(this, EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }

        private void ShowDrivePopupMenu()
        {
            if (_disks.Count == 0) return;
            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer(), BackColor = Theme.BgCard, ForeColor = Theme.TextPrimary, Font = Theme.FontSmall };
            for (int i = 0; i < _disks.Count; i++)
            {
                int idx = i;
                var d = _disks[i];
                string text = string.Format("[{0}]  {1}   ({2}% · {3})",
                    d.DriveLettersShort, d.Model,
                    d.HealthPercent >= 0 ? d.HealthPercent.ToString() : "N/A",
                    d.TemperatureC.HasValue ? d.TemperatureC.Value + "°C" : "--");
                var item = new ToolStripMenuItem(text) { Checked = (i == _selectedDiskIndex) };
                item.Click += delegate { if (DrivePicked != null) DrivePicked(this, idx); };
                menu.Items.Add(item);
            }
            var r = GetSelectorRect();
            menu.Show(this, new Point(r.X, r.Bottom + Theme.S(4)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.BgRail);

            var logo = Theme.LoadBrandLogo();
            if (logo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, new Rectangle(Theme.S(16), Theme.S(17), Theme.S(26), Theme.S(26)));
            }
            TextRenderer.DrawText(g, "DiskPulse", Theme.FontBrand, new Rectangle(Theme.S(49), Theme.S(15), Theme.S(126), Theme.S(30)), Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var verRect = new Rectangle(Width - Theme.S(58), Theme.S(20), Theme.S(44), Theme.S(22));
            using (var vp = Theme.RoundedRect(verRect, Theme.S(5)))
            using (var vb = new SolidBrush(Theme.BgCard))
            using (var vpen = new Pen(Theme.Border, 1f))
            {
                g.FillPath(vb, vp);
                g.DrawPath(vpen, vp);
            }
            TextRenderer.DrawText(g, "v2.3", Theme.FontTiny, verRect, Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var selRect = GetSelectorRect();
            using (var sp = Theme.RoundedRect(selRect, Theme.S(9)))
            using (var sb = new SolidBrush(_hoverSelector ? Theme.BgCardHover : Theme.BgCard))
            using (var spen = new Pen(_hoverSelector ? Theme.BorderBright : Theme.Border, 1f))
            {
                g.FillPath(sb, sp);
                g.DrawPath(spen, sp);
            }

            DiskInfo active = (_selectedDiskIndex >= 0 && _selectedDiskIndex < _disks.Count) ? _disks[_selectedDiskIndex] : null;
            string badgeTxt = active != null ? (active.Volumes.Count > 0 ? active.Volumes[0].DriveLetter : "#" + active.DiskNumber) : "—";
            Color badgeAccent = active != null ? Theme.GetHealthColor(active.HealthPercent, active.HealthLevel) : Theme.TextMuted;

            int sqSz = Theme.S(28);
            var sqRect = new Rectangle(selRect.X + Theme.S(9), selRect.Y + (selRect.Height - sqSz) / 2, sqSz, sqSz);
            using (var sqp = Theme.RoundedRect(sqRect, Theme.S(6)))
            using (var sqb = new SolidBrush(Theme.BgPill)) g.FillPath(sqb, sqp);
            TextRenderer.DrawText(g, badgeTxt, Theme.FontMonoBold, sqRect, badgeAccent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string modelTxt = active != null ? active.Model : "No drives";
            string subTxt = active != null
                ? string.Format("{0}% · {1}", active.HealthPercent >= 0 ? active.HealthPercent.ToString() : "N/A",
                    active.TemperatureC.HasValue ? active.TemperatureC.Value + "°C" : "--")
                : "Click refresh";

            int txtX = sqRect.Right + Theme.S(9);
            int txtW = Math.Max(Theme.S(40), selRect.Right - txtX - Theme.S(24));
            int halfH = selRect.Height / 2;
            TextRenderer.DrawText(g, modelTxt, Theme.FontSmallBold, new Rectangle(txtX, selRect.Y + Theme.S(4), txtW, halfH - Theme.S(2)),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, subTxt, Theme.FontTiny, new Rectangle(txtX, selRect.Y + halfH, txtW, halfH - Theme.S(4)),
                Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using (var cpen = new Pen(Theme.TextSecondary, Theme.Sf(1.5f)))
            {
                cpen.StartCap = LineCap.Round; cpen.EndCap = LineCap.Round;
                float cx = selRect.Right - Theme.Sf(15f), cy = selRect.Y + selRect.Height / 2f - Theme.Sf(2f);
                float d = Theme.Sf(4f);
                g.DrawLine(cpen, cx - d, cy, cx, cy + d);
                g.DrawLine(cpen, cx, cy + d, cx + d, cy);
            }

            for (int i = 0; i < _items.Length; i++)
            {
                var nr = GetNavRect(i);
                bool isSel = (i == _selectedNav);
                bool isHov = (i == _hoverNav);

                if (isSel)
                {
                    using (var np = Theme.RoundedRect(nr, Theme.S(9)))
                    using (var nb = new SolidBrush(Theme.BgCard))
                    {
                        g.FillPath(nb, np);
                        g.SetClip(np);
                        int a1 = Theme.IsLight ? 16 : 26;
                        int a2 = Theme.IsLight ? 42 : 72;
                        using (var glowBrush = new LinearGradientBrush(nr, Color.Transparent, Color.FromArgb(a2, Theme.PulseGreen), LinearGradientMode.Horizontal))
                        {
                            var cb = new ColorBlend();
                            cb.Positions = new float[] { 0.0f, 0.42f, 0.80f, 1.0f };
                            cb.Colors = new Color[]
                            {
                                Color.FromArgb(0, Theme.PulseGreen),
                                Color.FromArgb(0, Theme.PulseGreen),
                                Color.FromArgb(a1, Theme.PulseGreen),
                                Color.FromArgb(a2, Theme.PulseGreen)
                            };
                            glowBrush.InterpolationColors = cb;
                            g.FillRectangle(glowBrush, nr);
                        }
                        int barW = Math.Max(2, Theme.S(3));
                        using (var barPath = Theme.RoundedRect(new Rectangle(nr.Right - barW - 1, nr.Y + Theme.S(6), barW, nr.Height - Theme.S(12)), Math.Max(1, Theme.S(2))))
                        using (var barBrush = new SolidBrush(Theme.PulseGreen)) g.FillPath(barBrush, barPath);
                        g.ResetClip();
                        using (var npen = new Pen(Theme.NavSelectedBorder, 1f)) g.DrawPath(npen, np);
                    }
                }
                else if (isHov)
                {
                    using (var np = Theme.RoundedRect(nr, Theme.S(9)))
                    using (var nb = new SolidBrush(Theme.BgNavHover)) g.FillPath(nb, np);
                }

                Color iconCol = isSel ? Theme.TextPrimary : (isHov ? Theme.TextPrimary : Theme.TextMuted);
                Color textCol = isSel ? Theme.TextPrimary : (isHov ? Theme.TextPrimary : Theme.TextSecondary);
                float iconSz = Theme.Sf(17f);
                VectorIcons.DrawNavIcon(g, _items[i].Icon, new RectangleF(nr.X + Theme.Sf(12f), nr.Y + (nr.Height - iconSz) / 2f, iconSz, iconSz), iconCol);
                TextRenderer.DrawText(g, Loc.T(_items[i].Key), isSel ? Theme.FontNavActive : Theme.FontNav,
                    new Rectangle(nr.X + Theme.S(39), nr.Y, nr.Width - Theme.S(50), nr.Height), textCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int footY = Height - Theme.S(72);
            using (var divPen = new Pen(Theme.BorderSubtle, 1f)) g.DrawLine(divPen, Theme.S(16), footY, Width - Theme.S(16), footY);
            TextRenderer.DrawText(g, _footerHealth, Theme.FontSmall, new Rectangle(Theme.S(16), footY + Theme.S(10), Width - Theme.S(32), Theme.S(24)), Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _footerRam, Theme.FontTiny, new Rectangle(Theme.S(16), footY + Theme.S(36), Width - Theme.S(32), Theme.S(22)), Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Theme.TextPrimary;
            base.OnRenderItemText(e);
        }
    }

    internal class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.BorderBright; } }
        public override Color MenuItemBorder { get { return Theme.BorderBright; } }
        public override Color MenuItemSelected { get { return Theme.BgCardHover; } }
        public override Color ToolStripDropDownBackground { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgCard; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgCard; } }
    }

    // ==================== AROUND-INSPIRED DRIVE CARD STRIP (SUPPORTS > 4 DRIVES WITH SCROLL) ====================
    internal class DriveCardStrip : Control
    {
        private List<DiskInfo> _disks = new List<DiskInfo>();
        private int _selectedIndex = -1;
        private int _hoverIndex = -1;
        private int _scrollIndex; // horizontal paging when > 4 drives

        public event EventHandler<int> DriveSelected;

        public DriveCardStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(124);
            BackColor = Theme.BgWorkspace;
            Cursor = Cursors.Hand;
        }

        public void SetDisks(List<DiskInfo> disks, int selectedIndex)
        {
            _disks = disks ?? new List<DiskInfo>();
            _selectedIndex = selectedIndex;
            int maxScroll = Math.Max(0, _disks.Count - 4);
            if (_scrollIndex > maxScroll) _scrollIndex = maxScroll;
            if (_selectedIndex >= 0 && _selectedIndex < _scrollIndex) _scrollIndex = _selectedIndex;
            if (_selectedIndex >= _scrollIndex + 4) _scrollIndex = Math.Min(maxScroll, _selectedIndex - 3);
            Invalidate();
        }

        private bool NeedsArrows { get { return _disks.Count > 4; } }
        private Rectangle LeftArrowRect { get { return new Rectangle(0, Theme.S(36), Theme.S(22), Theme.S(40)); } }
        private Rectangle RightArrowRect { get { return new Rectangle(Width - Theme.S(22), Theme.S(36), Theme.S(22), Theme.S(40)); } }

        private Rectangle GetCardRect(int visibleSlot)
        {
            int inset = NeedsArrows ? Theme.S(26) : 0;
            int availW = Width - inset * 2;
            int visibleCols = Math.Max(1, Math.Min(_disks.Count, 4));
            int gap = Theme.S(12);
            int cardW = Math.Max(Theme.S(140), (availW - gap * (visibleCols - 1)) / visibleCols);
            return new Rectangle(inset + visibleSlot * (cardW + gap), 0, cardW, Height - Theme.S(2));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (NeedsArrows)
            {
                int maxScroll = Math.Max(0, _disks.Count - 4);
                _scrollIndex = Math.Max(0, Math.Min(maxScroll, _scrollIndex + (e.Delta < 0 ? 1 : -1)));
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hit = -1;
            int visibleCount = Math.Min(_disks.Count - _scrollIndex, 4);
            for (int s = 0; s < visibleCount; s++)
            {
                if (GetCardRect(s).Contains(e.Location)) { hit = _scrollIndex + s; break; }
            }
            if (hit != _hoverIndex) { _hoverIndex = hit; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (NeedsArrows && LeftArrowRect.Contains(e.Location) && _scrollIndex > 0)
                {
                    _scrollIndex--; Invalidate(); return;
                }
                if (NeedsArrows && RightArrowRect.Contains(e.Location) && _scrollIndex < _disks.Count - 4)
                {
                    _scrollIndex++; Invalidate(); return;
                }
                int visibleCount = Math.Min(_disks.Count - _scrollIndex, 4);
                for (int s = 0; s < visibleCount; s++)
                {
                    if (GetCardRect(s).Contains(e.Location))
                    {
                        if (DriveSelected != null) DriveSelected(this, _scrollIndex + s);
                        return;
                    }
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.BgWorkspace);

            int visibleCount = Math.Min(_disks.Count - _scrollIndex, 4);
            for (int s = 0; s < visibleCount; s++)
            {
                int i = _scrollIndex + s;
                var d = _disks[i];
                var r = GetCardRect(s);
                bool sel = (i == _selectedIndex);
                bool hov = (i == _hoverIndex);

                Color hCol = Theme.GetHealthColor(d.HealthPercent, d.HealthLevel);
                Color cardBg = sel ? Theme.BgCardSelected : (hov ? Theme.BgCardHover : Theme.BgCard);
                Color border = sel ? Theme.BorderBright : Theme.Border;

                using (var path = Theme.RoundedRect(r, Theme.S(10)))
                using (var br = new SolidBrush(cardBg))
                using (var pen = new Pen(border, 1f))
                {
                    g.FillPath(br, path);
                    if (sel)
                    {
                        g.SetClip(path);
                        Color startCol = d.HealthLevel == HealthSeverity.Critical ? Theme.Critical
                            : (d.HealthLevel == HealthSeverity.Warning ? Theme.Warning : Theme.PulseCyan);
                        int barH = Math.Max(3, Theme.S(3));
                        var lineRect = new Rectangle(r.X, r.Bottom - barH, r.Width, barH);
                        using (var grad = new LinearGradientBrush(lineRect, startCol, hCol, LinearGradientMode.Horizontal))
                            g.FillRectangle(grad, lineRect);
                        g.ResetClip();
                    }
                    g.DrawPath(pen, path);
                }

                string badge = d.KindBadge;
                int bw = Math.Max(Theme.S(42), TextRenderer.MeasureText(badge, Theme.FontTiny).Width + Theme.S(12));
                var badgeRect = new Rectangle(r.Right - bw - Theme.S(12), r.Y + Theme.S(12), bw, Theme.S(22));
                using (var bp = Theme.RoundedRect(badgeRect, Theme.S(5)))
                using (var bb = new SolidBrush(Theme.BgPill)) g.FillPath(bb, bp);
                TextRenderer.DrawText(g, badge, Theme.FontTiny, badgeRect, Theme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, d.Model, Theme.FontCardTitle, new Rectangle(r.X + Theme.S(14), r.Y + Theme.S(11), Math.Max(Theme.S(40), r.Width - bw - Theme.S(32)), Theme.S(26)),
                    Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string sub = string.Format("{0}  ·  {1}", d.DriveLettersShort, d.FormattedSize);
                TextRenderer.DrawText(g, sub, Theme.FontSmall, new Rectangle(r.X + Theme.S(14), r.Y + Theme.S(39), r.Width - Theme.S(28), Theme.S(22)),
                    Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string hStr = d.HealthPercent >= 0 ? string.Format("{0}%", d.HealthPercent) : "N/A";
                TextRenderer.DrawText(g, hStr, Theme.FontMetricLg, new Rectangle(r.X + Theme.S(14), r.Bottom - Theme.S(44), Theme.S(104), Theme.S(34)),
                    hCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                string tStr = d.TemperatureC.HasValue ? string.Format("{0} °C", d.TemperatureC.Value) : "-- °C";
                Color tCol = Theme.GetTempColor(d.TemperatureC, d.TempWarningC ?? 55, d.TempCriticalC ?? 65);
                int tw = Math.Max(Theme.S(60), TextRenderer.MeasureText(tStr, Theme.FontMonoBold).Width + Theme.S(14));
                var tRect = new Rectangle(r.Right - tw - Theme.S(12), r.Bottom - Theme.S(40), tw, Theme.S(26));
                using (var tp = Theme.RoundedRect(tRect, Theme.S(5)))
                using (var tb = new SolidBrush(Theme.BgWell)) g.FillPath(tb, tp);
                TextRenderer.DrawText(g, tStr, Theme.FontMonoBold, tRect, tCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            if (NeedsArrows)
            {
                DrawScrollArrow(g, LeftArrowRect, "‹", _scrollIndex > 0);
                DrawScrollArrow(g, RightArrowRect, "›", _scrollIndex < _disks.Count - 4);
            }
        }

        private static void DrawScrollArrow(Graphics g, Rectangle r, string glyph, bool active)
        {
            using (var p = Theme.RoundedRect(r, Theme.S(6)))
            using (var b = new SolidBrush(active ? Theme.BgCard : Theme.BgWell))
            using (var pen = new Pen(active ? Theme.BorderBright : Theme.BorderSubtle, 1f))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, glyph, Theme.FontPageTitle, r, active ? Theme.TextPrimary : Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ==================== PRECISION HEALTH / PERFORMANCE GAUGE BAR ====================
    internal class PulseGaugeBar : Control
    {
        private string _label = "Health";
        private string _sub = "";
        private int _val = 100;
        private Color _startCol = Theme.PulseCyan;
        private Color _endCol = Theme.PulseGreen;

        public string LabelText { get { return _label; } set { _label = value; Invalidate(); } }
        public string SubText { get { return _sub; } set { _sub = value; Invalidate(); } }
        public int PercentValue { get { return _val; } set { _val = value; Invalidate(); } }
        public void SetColors(Color start, Color end) { _startCol = start; _endCol = end; Invalidate(); }

        public PulseGaugeBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(44);
            BackColor = Theme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            // Dynamically measure label & percentage widths so bar NEVER overlaps text at any DPI or language
            int measLbl = TextRenderer.MeasureText(g, _label ?? "", Theme.FontBodyBold, Size.Empty, TextFormatFlags.NoPrefix).Width;
            int measSub = string.IsNullOrEmpty(_sub) ? 0 : TextRenderer.MeasureText(g, _sub, Theme.FontTiny, Size.Empty, TextFormatFlags.NoPrefix).Width;
            int lblW = Math.Max(Theme.S(122), Math.Max(measLbl, measSub) + Theme.S(14));

            string pct = _val >= 0 ? string.Format("{0}%", _val) : "N/A";
            int measPct = TextRenderer.MeasureText(g, "100%", Theme.FontMetricLg, Size.Empty, TextFormatFlags.NoPrefix).Width;
            int pctW = Math.Max(Theme.S(74), measPct + Theme.S(8));

            int trackX = lblW;
            int trackW = Math.Max(Theme.S(60), Width - lblW - pctW - Theme.S(12));
            int trackH = Theme.S(14);
            int trackY = (Height - trackH) / 2;

            int topH = Height / 2;
            TextRenderer.DrawText(g, _label, Theme.FontBodyBold, new Rectangle(0, Theme.S(2), lblW - Theme.S(8), topH),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(_sub))
                TextRenderer.DrawText(g, _sub, Theme.FontTiny, new Rectangle(0, topH, lblW - Theme.S(8), Height - topH - Theme.S(2)),
                    Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var tr = new Rectangle(trackX, trackY, trackW, trackH);
            int rad = Math.Max(4, trackH / 2);
            using (var tp = Theme.RoundedRect(tr, rad))
            using (var tb = new SolidBrush(Theme.BgWell))
            {
                g.FillPath(tb, tp);
                if (_val > 0)
                {
                    int fw = Math.Max(Theme.S(10), (int)Math.Round(trackW * (Math.Max(0, Math.Min(100, _val)) / 100.0)));
                    var fr = new Rectangle(trackX, trackY, Math.Min(fw, trackW), trackH);
                    using (var fp = Theme.RoundedRect(fr, rad))
                    using (var grad = new LinearGradientBrush(fr, _startCol, _endCol, LinearGradientMode.Horizontal)) g.FillPath(grad, fp);
                }
                Color tickCol = Theme.IsLight ? Color.FromArgb(45, 255, 255, 255) : Color.FromArgb(40, 16, 16, 18);
                using (var tickPen = new Pen(tickCol, 1f))
                {
                    for (int i = 1; i < 10; i++)
                    {
                        int x = trackX + (int)(trackW * (i / 10.0));
                        g.DrawLine(tickPen, x, trackY + 1, x, trackY + trackH - 1);
                    }
                }
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, tp);
            }

            TextRenderer.DrawText(g, pct, Theme.FontMetricLg, new Rectangle(trackX + trackW + Theme.S(8), 0, pctW, Height),
                _val >= 0 ? _endCol : Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ==================== SURFACE TEST BLOCK MAP WITH INTERACTIVE HOVER INSPECTOR ====================
    internal class SurfaceMapControl : Control
    {
        private SurfaceBlockState[] _blocks = new SurfaceBlockState[400];
        private double[] _latencies = new double[400];
        private long[] _offsets = new long[400];
        private ulong _diskSizeBytes;
        private int _activeIndex = -1;
        private int _hoverIndex = -1;

        public SurfaceMapControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgWell;
        }

        public void Reset(int count, ulong diskSizeBytes)
        {
            int n = Math.Max(100, count);
            _blocks = new SurfaceBlockState[n];
            _latencies = new double[n];
            _offsets = new long[n];
            _diskSizeBytes = diskSizeBytes;
            _activeIndex = -1;
            _hoverIndex = -1;
            Invalidate();
        }

        public void SetBlock(int index, SurfaceBlockState state, double latencyMs, long offsetBytes)
        {
            if (index >= 0 && index < _blocks.Length)
            {
                _blocks[index] = state;
                _latencies[index] = latencyMs;
                _offsets[index] = offsetBytes;
                _activeIndex = index;
                Invalidate();
            }
        }

        private void ComputeGrid(out int cols, out int rows, out int cellW, out int cellH, out int gap, out int startX, out int startY)
        {
            int pad = Theme.S(12);
            int hudH = Theme.S(26);
            int availW = Math.Max(Theme.S(40), Width - pad * 2);
            int availH = Math.Max(Theme.S(40), Height - pad * 2 - hudH);
            int count = _blocks.Length;

            cols = count >= 800 ? 40 : 25;
            rows = (int)Math.Ceiling((double)count / cols);
            gap = Math.Max(2, Theme.S(2));
            cellW = Math.Max(4, (availW - gap * (cols - 1)) / cols);
            cellH = Math.Max(4, (availH - gap * (rows - 1)) / rows);
            int totalW = cols * cellW + (cols - 1) * gap;
            startX = (Width - totalW) / 2;
            startY = pad;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int cols, rows, cellW, cellH, gap, startX, startY;
            ComputeGrid(out cols, out rows, out cellW, out cellH, out gap, out startX, out startY);

            int hit = -1;
            int rx = e.X - startX;
            int ry = e.Y - startY;
            if (rx >= 0 && ry >= 0)
            {
                int c = rx / (cellW + gap);
                int r = ry / (cellH + gap);
                if (c >= 0 && c < cols && r >= 0 && r < rows)
                {
                    int idx = r * cols + c;
                    if (idx < _blocks.Length) hit = idx;
                }
            }
            if (hit != _hoverIndex) { _hoverIndex = hit; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.BgWell);
            using (var border = new Pen(Theme.Border, 1f)) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            int cols, rows, cellW, cellH, gap, startX, startY;
            ComputeGrid(out cols, out rows, out cellW, out cellH, out gap, out startX, out startY);

            using (var bPending = new SolidBrush(Theme.BgPendingCell))
            using (var bFast = new SolidBrush(Theme.PulseGreen))
            using (var bNorm = new SolidBrush(Theme.PulseCyan))
            using (var bSlow = new SolidBrush(Theme.Warning))
            using (var bBad = new SolidBrush(Theme.Critical))
            using (var bRepaired = new SolidBrush(Theme.PulsePurple))
            using (var pAct = new Pen(Theme.TextPrimary, Theme.Sf(1.2f)))
            {
                for (int i = 0; i < _blocks.Length; i++)
                {
                    int r = i / cols, c = i % cols;
                    int x = startX + c * (cellW + gap), y = startY + r * (cellH + gap);
                    Brush br;
                    switch (_blocks[i])
                    {
                        case SurfaceBlockState.GoodFast: br = bFast; break;
                        case SurfaceBlockState.GoodNormal: br = bNorm; break;
                        case SurfaceBlockState.SlowWeak: br = bSlow; break;
                        case SurfaceBlockState.BadError: br = bBad; break;
                        case SurfaceBlockState.Repaired: br = bRepaired; break;
                        default: br = bPending; break;
                    }
                    g.FillRectangle(br, x, y, cellW, cellH);
                    if (i == _activeIndex || i == _hoverIndex)
                        g.DrawRectangle(pAct, x, y, cellW - 1, cellH - 1);
                }
            }

            // Bottom HUD bar showing live hovered block telemetry or legend
            var hudRect = new Rectangle(Theme.S(12), Height - Theme.S(26), Width - Theme.S(24), Theme.S(22));
            if (_hoverIndex >= 0 && _hoverIndex < _blocks.Length)
            {
                var st = _blocks[_hoverIndex];
                double gb = _offsets[_hoverIndex] > 0
                    ? _offsets[_hoverIndex] / 1073741824.0
                    : (_diskSizeBytes > 0 ? (_diskSizeBytes / 1073741824.0) * ((double)_hoverIndex / _blocks.Length) : 0);
                string stLabel = st == SurfaceBlockState.Pending ? "Not scanned yet"
                    : (st == SurfaceBlockState.BadError ? "BAD SECTOR (I/O Error)"
                    : (st == SurfaceBlockState.Repaired ? string.Format("{0:0.1} ms (Remapped / Repaired)", _latencies[_hoverIndex])
                    : string.Format("{0:0.1} ms ({1})", _latencies[_hoverIndex],
                        st == SurfaceBlockState.SlowWeak ? "Slow / Weak" : (st == SurfaceBlockState.GoodNormal ? "Normal" : "Fast"))));
                string hud = string.Format("Block #{0} / {1}  ·  Offset: {2:0.1} GB  ·  {3}",
                    _hoverIndex + 1, _blocks.Length, gb, stLabel);
                Color col = st == SurfaceBlockState.BadError ? Theme.Critical
                    : (st == SurfaceBlockState.Repaired ? Theme.PulsePurple
                    : (st == SurfaceBlockState.SlowWeak ? Theme.Warning : (st == SurfaceBlockState.Pending ? Theme.TextMuted : Theme.PulseGreen)));
                TextRenderer.DrawText(g, hud, Theme.FontMono, hudRect, col, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                string legend = Loc.IsId
                    ? "Hover blok untuk detail  ·  ■ Cepat (<45ms)  ■ Normal  ■ Lambat (>180ms)  ■ Remapped  ■ Rusak"
                    : "Hover block for details  ·  ■ Fast (<45ms)  ■ Normal  ■ Slow (>180ms)  ■ Remapped  ■ Bad";
                TextRenderer.DrawText(g, legend, Theme.FontTiny, hudRect, Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    // ==================== REAL-TIME DUAL-LINE PERFORMANCE CHART ====================
    internal class DualLineChartControl : Control
    {
        private List<LivePerfSample> _samples = new List<LivePerfSample>();

        public DualLineChartControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgWell;
        }

        public void SetSamples(List<LivePerfSample> samples) { _samples = samples ?? new List<LivePerfSample>(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.BgWell);
            using (var bp = new Pen(Theme.Border, 1f)) g.DrawRectangle(bp, 0, 0, Width - 1, Height - 1);

            int left = Theme.S(60), top = Theme.S(18), right = Width - Theme.S(16), bottom = Height - Theme.S(28);
            int pw = Math.Max(Theme.S(40), right - left), ph = Math.Max(Theme.S(40), bottom - top);

            double maxVal = 50.0;
            foreach (var s in _samples)
            {
                if (s.ReadMBs > maxVal) maxVal = s.ReadMBs;
                if (s.WriteMBs > maxVal) maxVal = s.WriteMBs;
            }
            maxVal = Math.Ceiling(maxVal / 50.0) * 50.0;

            using (var gp = new Pen(Theme.BorderSubtle, 1f))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = bottom - (int)(ph * (i / 4.0));
                    g.DrawLine(gp, left, y, right, y);
                    TextRenderer.DrawText(g, string.Format("{0:0} MB/s", maxVal * (i / 4.0)), Theme.FontTiny,
                        new Rectangle(Theme.S(2), y - Theme.S(9), left - Theme.S(8), Theme.S(18)), Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            if (_samples.Count < 2)
            {
                TextRenderer.DrawText(g, Loc.IsId ? "Mengambil data kecepatan I/O disk real-time..." : "Sampling real-time disk I/O throughput...",
                    Theme.FontSmall, new Rectangle(left, top, pw, ph), Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int maxPoints = 60, offset = Math.Max(0, maxPoints - _samples.Count);
            var rPts = new List<PointF>();
            var wPts = new List<PointF>();
            for (int i = 0; i < _samples.Count; i++)
            {
                float x = left + pw * ((float)(offset + i) / (maxPoints - 1));
                rPts.Add(new PointF(x, bottom - ph * (float)Math.Min(1.0, _samples[i].ReadMBs / maxVal)));
                wPts.Add(new PointF(x, bottom - ph * (float)Math.Min(1.0, _samples[i].WriteMBs / maxVal)));
            }

            DrawSeries(g, rPts, Theme.PulseCyan, bottom);
            DrawSeries(g, wPts, Theme.PulseGreen, bottom);

            TextRenderer.DrawText(g, "● Read MB/s", Theme.FontTiny, new Rectangle(left, bottom + Theme.S(5), Theme.S(96), Theme.S(18)), Theme.PulseCyan, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "● Write MB/s", Theme.FontTiny, new Rectangle(left + Theme.S(98), bottom + Theme.S(5), Theme.S(96), Theme.S(18)), Theme.PulseGreen, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "60s rolling window", Theme.FontTiny, new Rectangle(right - Theme.S(140), bottom + Theme.S(5), Theme.S(140), Theme.S(18)), Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private static void DrawSeries(Graphics g, List<PointF> pts, Color col, int bottom)
        {
            var poly = new List<PointF>(pts);
            poly.Add(new PointF(pts[pts.Count - 1].X, bottom));
            poly.Add(new PointF(pts[0].X, bottom));
            using (var fill = new SolidBrush(Color.FromArgb(Theme.IsLight ? 36 : 26, col))) g.FillPolygon(fill, poly.ToArray());
            using (var pen = new Pen(col, Theme.Sf(1.8f))) { pen.LineJoin = LineJoin.Round; g.DrawLines(pen, pts.ToArray()); }
        }
    }

    // ==================== THERMAL SCALE + DUAL-MODE TREND CHART (TEMP °C & HEALTH %) ====================
    internal class ThermalScaleControl : Control
    {
        private int? _tempC;
        private int _warnC = 55;
        private int _critC = 65;

        public void SetReading(int? tempC, int warnC, int critC) { _tempC = tempC; _warnC = warnC; _critC = critC; Invalidate(); }

        public ThermalScaleControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(94);
            BackColor = Theme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            Color tc = Theme.GetTempColor(_tempC, _warnC, _critC);
            string big = _tempC.HasValue ? string.Format("{0} °C", _tempC.Value) : "N/A";
            TextRenderer.DrawText(g, big, Theme.FontMetricHero, new Rectangle(Theme.S(14), Theme.S(6), Theme.S(185), Theme.S(56)), tc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string desc = !_tempC.HasValue ? (Loc.IsId ? "Tidak ada sensor suhu" : "No thermal sensor")
                : (_tempC.Value >= _critC ? (Loc.IsId ? "Kritis — suhu terlalu tinggi" : "Critical — high heat")
                : (_tempC.Value >= _warnC ? (Loc.IsId ? "Hangat — periksa sirkulasi" : "Warm — check airflow")
                : (_tempC.Value <= 38 ? (Loc.IsId ? "Dingin & optimal" : "Cool & optimal") : (Loc.IsId ? "Suhu operasi normal" : "Normal operating range"))));
            TextRenderer.DrawText(g, desc, Theme.FontSmall, new Rectangle(Theme.S(16), Theme.S(64), Theme.S(204), Theme.S(24)), Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int bx = Theme.S(216), bw = Math.Max(Theme.S(140), Width - bx - Theme.S(18)), by = Theme.S(34), bh = Theme.S(14);
            const double maxS = 80.0;
            var tr = new Rectangle(bx, by, bw, bh);
            int rad = Math.Max(4, bh / 2);
            using (var tp = Theme.RoundedRect(tr, rad))
            using (var tb = new SolidBrush(Theme.BgWell))
            {
                g.FillPath(tb, tp);
                g.SetClip(tp);
                int wx = bx + (int)(bw * (_warnC / maxS));
                int cx = bx + (int)(bw * (_critC / maxS));
                using (var z1 = new SolidBrush(Color.FromArgb(32, Theme.PulseGreen)))
                using (var z2 = new SolidBrush(Color.FromArgb(40, Theme.Warning)))
                using (var z3 = new SolidBrush(Color.FromArgb(48, Theme.Critical)))
                {
                    g.FillRectangle(z1, bx, by, Math.Max(0, wx - bx), bh);
                    g.FillRectangle(z2, wx, by, Math.Max(0, cx - wx), bh);
                    g.FillRectangle(z3, cx, by, Math.Max(0, bx + bw - cx), bh);
                }
                if (_tempC.HasValue)
                {
                    int fw = Math.Max(Theme.S(10), (int)(bw * Math.Max(0, Math.Min(1.0, _tempC.Value / maxS))));
                    var fr = new Rectangle(bx, by, Math.Min(fw, bw), bh);
                    using (var fp = Theme.RoundedRect(fr, rad))
                    using (var grad = new LinearGradientBrush(fr, Theme.PulseCyan, tc, LinearGradientMode.Horizontal)) g.FillPath(grad, fp);
                }
                g.ResetClip();
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, tp);
            }

            foreach (int m in new int[] { 0, 20, 40, _warnC, _critC, 80 })
            {
                int x = bx + (int)(bw * (m / maxS));
                Color mc = m == _critC ? Theme.Critical : (m == _warnC ? Theme.Warning : Theme.TextMuted);
                TextRenderer.DrawText(g, m + "°", Theme.FontTiny, new Rectangle(x - Theme.S(17), by + bh + Theme.S(6), Theme.S(36), Theme.S(18)), mc,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal class TempChartControl : Control
    {
        private List<TempSample> _samples = new List<TempSample>();
        private int _warnC = 55;
        private bool _healthMode;

        public void SetData(List<TempSample> samples, int warnC, bool healthMode)
        {
            _samples = samples ?? new List<TempSample>();
            _warnC = warnC;
            _healthMode = healthMode;
            Invalidate();
        }

        public TempChartControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgWell;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.BgWell);
            using (var bp = new Pen(Theme.Border, 1f)) g.DrawRectangle(bp, 0, 0, Width - 1, Height - 1);

            int left = Theme.S(52), top = Theme.S(16), right = Width - Theme.S(16), bottom = Height - Theme.S(30);
            int pw = Math.Max(Theme.S(40), right - left), ph = Math.Max(Theme.S(40), bottom - top);

            int minV = _healthMode ? 0 : 15;
            int maxV = _healthMode ? 100 : 75;
            int stepV = _healthMode ? 20 : 10;

            using (var gp = new Pen(Theme.BorderSubtle, 1f))
            {
                for (int v = _healthMode ? 0 : 20; v <= maxV; v += stepV)
                {
                    int y = bottom - (int)Math.Round(ph * ((double)(v - minV) / (maxV - minV)));
                    g.DrawLine(gp, left, y, right, y);
                    string lbl = _healthMode ? (v + "%") : (v + "°C");
                    TextRenderer.DrawText(g, lbl, Theme.FontTiny, new Rectangle(Theme.S(4), y - Theme.S(9), left - Theme.S(10), Theme.S(18)), Theme.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            // Threshold dashed line (Warning °C or 80% Good Health)
            int guideV = _healthMode ? 80 : _warnC;
            if (guideV >= minV && guideV <= maxV)
            {
                int gy = bottom - (int)Math.Round(ph * ((double)(guideV - minV) / (maxV - minV)));
                Color gc = _healthMode ? Color.FromArgb(120, Theme.PulseGreen) : Color.FromArgb(145, Theme.Warning);
                using (var wp = new Pen(gc, 1f)) { wp.DashStyle = DashStyle.Dash; g.DrawLine(wp, left, gy, right, gy); }
            }

            // Filter valid samples
            var valid = new List<TempSample>();
            foreach (var s in _samples)
            {
                if (_healthMode && s.HealthPercent >= 0) valid.Add(s);
                else if (!_healthMode) valid.Add(s);
            }

            if (valid.Count == 0)
            {
                TextRenderer.DrawText(g, Loc.IsId ? "Belum ada data riwayat tersimpan" : "No trend readings recorded yet", Theme.FontSmall,
                    new Rectangle(left, top, pw, ph), Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            var display = valid;
            if (valid.Count > 80)
            {
                display = new List<TempSample>(80);
                double step = (double)(valid.Count - 1) / 79.0;
                for (int i = 0; i < 80; i++) display.Add(valid[(int)Math.Round(i * step)]);
            }

            var pts = new List<PointF>();
            for (int i = 0; i < display.Count; i++)
            {
                float x = display.Count == 1 ? left + pw / 2f : left + pw * ((float)i / (display.Count - 1));
                float rawVal = _healthMode ? display[i].HealthPercent : display[i].TemperatureC;
                float clamped = Math.Max(minV, Math.Min(maxV, rawVal));
                float y = bottom - ph * ((clamped - minV) / (maxV - minV));
                pts.Add(new PointF(x, y));
            }

            Color lineCol = _healthMode ? Theme.PulseGreen : Theme.PulseCyan;
            if (pts.Count >= 2)
            {
                var poly = new List<PointF>(pts);
                poly.Add(new PointF(pts[pts.Count - 1].X, bottom));
                poly.Add(new PointF(pts[0].X, bottom));
                using (var area = new SolidBrush(Color.FromArgb(Theme.IsLight ? 40 : 30, lineCol))) g.FillPolygon(area, poly.ToArray());
                using (var lp = new Pen(lineCol, Theme.Sf(2f))) { lp.LineJoin = LineJoin.Round; g.DrawLines(lp, pts.ToArray()); }
            }

            float dotR = Theme.Sf(3.5f);
            for (int i = 0; i < pts.Count; i++)
            {
                if (pts.Count > 30 && i != 0 && i != pts.Count - 1 && i % 4 != 0) continue;
                Color dc = _healthMode
                    ? Theme.GetHealthColor(display[i].HealthPercent, HealthSeverity.Good)
                    : Theme.GetTempColor(display[i].TemperatureC, _warnC, _warnC + 10);
                using (var db = new SolidBrush(dc)) g.FillEllipse(db, pts[i].X - dotR, pts[i].Y - dotR, dotR * 2f, dotR * 2f);
            }

            TextRenderer.DrawText(g, display[0].Timestamp.ToString("MMM dd HH:mm"), Theme.FontTiny, new Rectangle(left, bottom + Theme.S(6), Theme.S(120), Theme.S(18)), Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            if (display.Count > 1)
                TextRenderer.DrawText(g, display[display.Count - 1].Timestamp.ToString("MMM dd HH:mm"), Theme.FontTiny, new Rectangle(right - Theme.S(120), bottom + Theme.S(6), Theme.S(120), Theme.S(18)), Theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    // ==================== VOLUME BAR & ROUNDED CARD ====================
    internal class VolumeBarControl : Control
    {
        private readonly VolumeInfo _vol;

        public VolumeBarControl(VolumeInfo vol)
        {
            _vol = vol;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(48);
            BackColor = Theme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgCard);

            string title = string.IsNullOrEmpty(_vol.Label)
                ? string.Format("{0} ({1})", _vol.DriveLetter, _vol.FileSystem)
                : string.Format("{0}  {1}  ({2})", _vol.DriveLetter, _vol.Label, _vol.FileSystem);
            string right = string.Format("{0:0.0} GB free of {1:0.0} GB ({2:0.#}%)",
                _vol.FreeBytes / 1073741824.0, _vol.TotalBytes / 1073741824.0, _vol.UsedPercent);

            TextRenderer.DrawText(g, title, Theme.FontSmallBold, new Rectangle(0, Theme.S(2), Width / 2, Theme.S(20)), Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, right, Theme.FontSmall, new Rectangle(Width / 2, Theme.S(2), Width / 2, Theme.S(20)), Theme.TextSecondary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int barY = Theme.S(28), barH = Theme.S(9), rad = Math.Max(3, Theme.S(4));
            var tr = new Rectangle(0, barY, Width - 1, barH);
            using (var tp = Theme.RoundedRect(tr, rad))
            using (var tb = new SolidBrush(Theme.BgWell)) g.FillPath(tb, tp);

            Color c = _vol.UsedPercent >= 90 ? Theme.Critical : (_vol.UsedPercent >= 80 ? Theme.Warning : Theme.PulseCyan);
            int fw = Math.Max(Theme.S(6), (int)(tr.Width * (_vol.UsedPercent / 100.0)));
            using (var fp = Theme.RoundedRect(new Rectangle(0, barY, Math.Min(fw, tr.Width), barH), rad))
            using (var fb = new SolidBrush(c)) g.FillPath(fb, fp);
        }
    }

    internal class RoundedCard : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }
        public Color FillColor { get; set; }

        public RoundedCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            CornerRadius = Theme.S(10);
            BorderColor = Theme.Border;
            FillColor = Theme.BgCard;
            BackColor = Theme.BgCard;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgWorkspace);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = Theme.RoundedRect(r, CornerRadius))
            using (var b = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, 1f))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
        }
    }
}
