using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ProcBell
{
    internal sealed class ThemePalette
    {
        public bool IsDark;
        public Color Bg;
        public Color SidebarBg;
        public Color Surface;
        public Color SurfaceHover;
        public Color NavActiveBg;
        public Color Border;
        public Color Ink;
        public Color Muted;
        public Color Warning;
        public Color Accent;
        public Color AccentHover;
        public Color AccentText;
        public Color AccentSoft;
        public Color InputBg;
        public Color ToggleOff;
        public Color Dot;
    }

    internal static class Theme
    {
        public static readonly ThemePalette Light = new ThemePalette
        {
            IsDark = false,
            Bg = Color.FromArgb(255, 255, 255),
            SidebarBg = Color.FromArgb(234, 239, 244),
            Surface = Color.FromArgb(222, 230, 238),
            SurfaceHover = Color.FromArgb(207, 230, 230),
            NavActiveBg = Color.FromArgb(184, 232, 222),
            Border = Color.FromArgb(189, 203, 216),
            Ink = Color.FromArgb(24, 41, 58),
            Muted = Color.FromArgb(55, 76, 96),
            Warning = Color.FromArgb(174, 59, 22),
            Accent = Color.FromArgb(0, 118, 112),
            AccentHover = Color.FromArgb(0, 95, 90),
            AccentText = Color.FromArgb(0, 79, 76),
            AccentSoft = Color.FromArgb(219, 244, 237),
            InputBg = Color.FromArgb(255, 255, 255),
            ToggleOff = Color.FromArgb(96, 116, 135),
            Dot = Color.FromArgb(240, 113, 84)
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            IsDark = true,
            Bg = Color.FromArgb(26, 31, 38),
            SidebarBg = Color.FromArgb(20, 24, 30),
            Surface = Color.FromArgb(36, 43, 53),
            SurfaceHover = Color.FromArgb(47, 57, 70),
            NavActiveBg = Color.FromArgb(24, 56, 55),
            Border = Color.FromArgb(48, 57, 70),
            Ink = Color.FromArgb(237, 242, 247),
            Muted = Color.FromArgb(154, 167, 184),
            Warning = Color.FromArgb(255, 166, 128),
            Accent = Color.FromArgb(17, 134, 127),
            AccentHover = Color.FromArgb(22, 158, 150),
            AccentText = Color.FromArgb(77, 212, 200),
            AccentSoft = Color.FromArgb(24, 58, 56),
            InputBg = Color.FromArgb(34, 41, 51),
            ToggleOff = Color.FromArgb(74, 86, 102),
            Dot = Color.FromArgb(246, 135, 104)
        };

        public static string Mode = "System";

        public static bool IsDark
        {
            get
            {
                if (string.Equals(Mode, "Dark", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(Mode, "Light", StringComparison.OrdinalIgnoreCase)) return false;
                return NativeMethods.IsWindowsDarkMode();
            }
        }

        public static ThemePalette Current
        {
            get { return IsDark ? Dark : Light; }
        }

        public static void ApplyMenuTheme(ContextMenuStrip menu)
        {
            ThemePalette p = Current;
            menu.BackColor = p.Bg;
            menu.ForeColor = p.Ink;
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors(p));
            foreach (ToolStripItem item in menu.Items)
            {
                item.ForeColor = p.Ink;
                item.BackColor = p.Bg;
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            private readonly ThemePalette _p;
            public MenuColors(ThemePalette p) { _p = p; UseSystemColors = false; }
            public override Color ToolStripDropDownBackground { get { return _p.Bg; } }
            public override Color ImageMarginGradientBegin { get { return _p.Bg; } }
            public override Color ImageMarginGradientMiddle { get { return _p.Bg; } }
            public override Color ImageMarginGradientEnd { get { return _p.Bg; } }
            public override Color MenuBorder { get { return _p.Border; } }
            public override Color MenuItemBorder { get { return _p.NavActiveBg; } }
            public override Color MenuItemSelected { get { return _p.NavActiveBg; } }
            public override Color SeparatorDark { get { return _p.Border; } }
            public override Color SeparatorLight { get { return _p.Bg; } }
        }
    }

    internal class BellWindow : Form
    {
        private const int WM_SETTINGCHANGE = 0x001A;
        private const string UiFont = "Yu Gothic UI";
        protected static readonly Font Brand = new Font("Segoe UI Semibold", 15.5f);
        internal static readonly Font Body = new Font(UiFont, 10.5f);
        internal static readonly Font BodyBold = new Font("Yu Gothic UI Semibold", 10.5f);
        internal static readonly Font Small = new Font(UiFont, 9.75f);
        protected static readonly Font Heading = new Font("Yu Gothic UI Semibold", 16f);
        protected static readonly Font SubHeading = new Font("Yu Gothic UI Semibold", 12f);
        protected static readonly Font Clock = new Font("Segoe UI Semibold", 22f);

        private bool _appliedDark;

        protected static ThemePalette Pal { get { return Theme.Current; } }

        protected BellWindow(string title, int width, int height)
        {
            SuspendLayout();
            DoubleBuffered = true;
            Text = title;
            Font = Body;
            ForeColor = Pal.Ink;
            BackColor = Pal.Bg;
            ClientSize = new Size(width, height);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        protected void ApplyTitleBarTheme()
        {
            ThemePalette palette = Pal;
            _appliedDark = palette.IsDark;
            if (IsHandleCreated)
            {
                NativeMethods.TrySetTitleBarTheme(Handle, palette);
            }
        }

        protected virtual void OnSystemThemeChanged()
        {
            ApplyTitleBarTheme();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_SETTINGCHANGE &&
                string.Equals(Theme.Mode, "System", StringComparison.OrdinalIgnoreCase))
            {
                bool nowDark = Theme.IsDark;
                if (nowDark != _appliedDark)
                {
                    OnSystemThemeChanged();
                }
            }
        }

        protected static Label Caption(Control parent, string text, int x, int y, int w, int h, Font font = null, Color? color = null)
        {
            Label label = new Label
            {
                Text = text,
                Bounds = new Rectangle(x, y, w, h),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false,
                BackColor = Color.Transparent,
                Font = font ?? Body,
                ForeColor = color ?? (font == null ? Pal.Muted : Pal.Ink)
            };
            parent.Controls.Add(label);
            return label;
        }

        protected static Button ActionButton(Control parent, string text, int x, int y, int w, Action click, bool primary = false, int height = 36)
        {
            ThemePalette p = Pal;
            FlatBtn b = new FlatBtn
            {
                Text = text,
                Bounds = new Rectangle(x, y, w, height),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Font = Body,
                BackColor = primary ? p.Accent : p.Surface,
                ForeColor = primary ? Color.White : p.Ink
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = primary ? p.AccentHover : p.SurfaceHover;
            b.FlatAppearance.MouseDownBackColor = primary ? p.AccentHover : p.NavActiveBg;
            b.Click += delegate { click(); };
            parent.Controls.Add(b);
            return b;
        }

        protected static Button PreviewButton(Control parent, int x, int y, int width, Action<Action> play)
        {
            const string idle = "▶  試聴";
            bool playing = false;
            Button button = null;
            button = ActionButton(parent, idle, x, y, width, delegate
            {
                if (playing)
                {
                    SoundHelper.StopPreview();
                    return;
                }
                playing = true;
                button.Text = "■  停止";
                play(delegate
                {
                    playing = false;
                    if (!button.IsDisposed) button.Text = idle;
                });
            });
            button.Disposed += delegate { if (playing) SoundHelper.StopPreview(); };
            return button;
        }

        protected static CheckBox ToggleSwitch(Control parent, int x, int y, bool initial, string accessibleName, Action<bool> onChanged)
        {
            CheckBox toggle = new CheckBox
            {
                Checked = initial,
                Cursor = Cursors.Hand,
                Bounds = new Rectangle(x, y, 54, 32),
                AccessibleName = accessibleName
            };
            toggle.Paint += delegate(object sender, PaintEventArgs e)
            {
                ThemePalette p = Pal;
                Graphics g = e.Graphics;
                g.Clear(toggle.Parent != null ? toggle.Parent.BackColor : p.Bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(toggle.Width / 54f, toggle.Height / 32f);
                using (Pen track = new Pen(toggle.Checked ? p.Accent : p.ToggleOff, 22))
                {
                    track.StartCap = track.EndCap = LineCap.Round;
                    g.DrawLine(track, 16, 16, 38, 16);
                }
                g.FillEllipse(Brushes.White, toggle.Checked ? 29 : 8, 7.5f, 17, 17);
                if (toggle.Focused) ControlPaint.DrawFocusRectangle(g, new Rectangle(1, 1, 52, 30));
            };
            toggle.CheckedChanged += delegate { onChanged(toggle.Checked); };
            parent.Controls.Add(toggle);
            return toggle;
        }

        protected static void Dial(Control parent, int x, int y)
        {
            Panel dial = new Panel { Bounds = new Rectangle(x, y, 96, 96), BackColor = Color.Transparent };
            dial.Paint += delegate(object sender, PaintEventArgs e)
            {
                ThemePalette p = Pal;
                Graphics g = e.Graphics;
                g.ScaleTransform(dial.Width / 96f, dial.Height / 96f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Brush brush = new SolidBrush(p.AccentSoft))
                using (Brush dot = new SolidBrush(p.Dot))
                using (Pen hand = new Pen(p.IsDark ? p.AccentText : p.Accent, 5))
                {
                    hand.StartCap = hand.EndCap = LineCap.Round;
                    g.FillEllipse(brush, 4, 4, 88, 88);
                    g.DrawArc(hand, 16, 16, 64, 64, -55, 290);
                    g.DrawLines(hand, new[] { new Point(48, 29), new Point(48, 49), new Point(62, 57) });
                    g.FillEllipse(dot, 42, 10, 12, 12);
                }
            };
            parent.Controls.Add(dial);
        }

        protected static TextBox ThemedTextBox(Control parent, string text, int x, int y, int w, int h = 34)
        {
            ThemePalette p = Pal;
            Panel frame = new Panel
            {
                Bounds = new Rectangle(x, y, w, h),
                BackColor = p.InputBg
            };
            frame.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Pal.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1);
                }
            };
            TextBox box = new TextBox
            {
                Text = text,
                BorderStyle = BorderStyle.None,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Font = Body,
                Bounds = new Rectangle(10, 7, w - 20, h - 14),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            frame.Controls.Add(box);
            parent.Controls.Add(frame);
            return box;
        }

        protected static ComboBox ThemedComboBox(Control parent, int x, int y, int w)
        {
            ThemePalette p = Pal;
            ModernComboBox box = new ModernComboBox
            {
                Bounds = new Rectangle(x, y, w, 34),
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                FlatStyle = FlatStyle.Flat,
                ItemHeight = 26,
                Font = Body,
                BackColor = p.InputBg,
                ForeColor = p.Ink
            };
            box.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                ThemePalette cur = Pal;
                bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
                Color bg = selected ? cur.NavActiveBg : cur.InputBg;
                Color fg = selected ? (cur.IsDark ? Color.White : cur.AccentText) : cur.Ink;
                using (Brush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
                string txt = box.GetItemText(box.Items[e.Index]);
                TextRenderer.DrawText(e.Graphics, txt, box.Font,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                    fg, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            parent.Controls.Add(box);
            return box;
        }

        internal sealed class FlatBtn : Button
        {
            protected override bool ShowFocusCues { get { return false; } }
            public override void NotifyDefault(bool value) { base.NotifyDefault(false); }
        }

        private sealed class ModernComboBox : ComboBox
        {
            private const int WM_PAINT = 0x000F;
            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT)
                {
                    ThemePalette p = Theme.Current;
                    using (Graphics g = Graphics.FromHwnd(Handle))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        int btnW = 28;
                        Rectangle arrowRect = new Rectangle(Width - btnW, 1, btnW - 1, Height - 2);
                        using (Brush bg = new SolidBrush(p.InputBg))
                        {
                            g.FillRectangle(bg, arrowRect);
                        }
                        // Cover native inner frame lines
                        using (Pen inner = new Pen(p.InputBg, 2))
                        {
                            g.DrawRectangle(inner, 1, 1, Width - 3, Height - 3);
                        }
                        using (Pen border = new Pen(p.Border, 1))
                        {
                            g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                        }
                        float cx = Width - btnW / 2f;
                        float cy = Height / 2f + 1f;
                        using (Pen chevron = new Pen(p.Muted, 1.6f))
                        {
                            chevron.StartCap = chevron.EndCap = LineCap.Round;
                            chevron.LineJoin = LineJoin.Round;
                            g.DrawLines(chevron, new[] {
                                new PointF(cx - 4.5f, cy - 2.5f),
                                new PointF(cx, cy + 2f),
                                new PointF(cx + 4.5f, cy - 2.5f)
                            });
                        }
                    }
                }
            }
        }
    }

    internal sealed partial class SettingsForm : BellWindow
    {
        private readonly AppConfig _config;
        private readonly Action _onSave;
        private readonly Action _onExit;
        private readonly Func<bool> _isPaused;
        private readonly Panel _sidebar = new Panel();
        private readonly Panel _divider = new Panel();
        private readonly Panel _page = new Panel();
        private readonly Panel _brandLogo = new Panel();
        private readonly Label _brandTitle = new Label();
        private readonly Label _sidebarStatus = new Label();
        private readonly FlatBtn _hideButton = new FlatBtn();
        private readonly FlatBtn _exitButton = new FlatBtn();
        private readonly Button[] _tabs = new Button[4];
        private readonly System.Windows.Forms.Timer _appStatusTimer = new System.Windows.Forms.Timer();
        private readonly System.Collections.Generic.List<Action<System.Collections.Generic.HashSet<string>>> _appStatusUpdaters =
            new System.Collections.Generic.List<Action<System.Collections.Generic.HashSet<string>>>();
        private readonly System.Collections.Generic.List<Action> _soundStatusUpdaters =
            new System.Collections.Generic.List<Action>();
        private int _section;

        public SettingsForm(AppConfig config, Icon appIcon, Action onSave, Action onExit = null, Func<bool> isPaused = null) : base("ProcBell", 792, 520)
        {
            _config = config;
            _onSave = onSave;
            _onExit = onExit;
            _isPaused = isPaused;
            Theme.Mode = _config.ThemeMode;
            Icon = appIcon;
            Activated += delegate
            {
                foreach (Action update in _soundStatusUpdaters) update();
            };
            StartPosition = FormStartPosition.CenterScreen;

            // Left sidebar
            _sidebar.Bounds = new Rectangle(0, 0, 192, 520);
            Controls.Add(_sidebar);

            _brandLogo.Bounds = new Rectangle(18, 22, 26, 26);
            _brandLogo.BackColor = Color.Transparent;
            _brandLogo.Paint += PaintBrandBadge;
            _sidebar.Controls.Add(_brandLogo);

            _brandTitle.Text = "ProcBell";
            _brandTitle.Font = Brand;
            _brandTitle.Bounds = new Rectangle(52, 16, 128, 36);
            _brandTitle.TextAlign = ContentAlignment.MiddleLeft;
            _brandTitle.BackColor = Color.Transparent;
            _sidebar.Controls.Add(_brandTitle);

            string[] names = { "アラーム", "対象アプリ", "サウンド", "設定" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                FlatBtn tab = new FlatBtn
                {
                    Text = names[i],
                    Bounds = new Rectangle(12, 76 + i * 44, 168, 38),
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(38, 0, 8, 0),
                    Font = Body
                };
                tab.FlatAppearance.BorderSize = 0;
                tab.Paint += delegate(object sender, PaintEventArgs e) { PaintNavTab(tab, index, e.Graphics); };
                tab.Click += delegate
                {
                    SoundHelper.StopPreview();
                    _section = index;
                    RefreshUI();
                };
                _sidebar.Controls.Add(tab);
                _tabs[i] = tab;
            }

            _sidebarStatus.Bounds = new Rectangle(18, 390, 158, 30);
            _sidebarStatus.Font = Small;
            _sidebarStatus.TextAlign = ContentAlignment.MiddleLeft;
            _sidebarStatus.BackColor = Color.Transparent;
            _sidebarStatus.AutoEllipsis = true;
            _sidebar.Controls.Add(_sidebarStatus);

            _hideButton.Text = "トレイにしまう";
            _hideButton.Bounds = new Rectangle(12, 424, 168, 36);
            _hideButton.Cursor = Cursors.Hand;
            _hideButton.FlatStyle = FlatStyle.Flat;
            _hideButton.FlatAppearance.BorderSize = 0;
            _hideButton.UseVisualStyleBackColor = false;
            _hideButton.TextAlign = ContentAlignment.MiddleLeft;
            _hideButton.Padding = new Padding(38, 0, 8, 0);
            _hideButton.Font = Small;
            _hideButton.Paint += PaintHideButton;
            _hideButton.Click += delegate { Close(); };
            _sidebar.Controls.Add(_hideButton);

            _exitButton.Text = "終了";
            _exitButton.Bounds = new Rectangle(12, 466, 168, 36);
            _exitButton.Cursor = Cursors.Hand;
            _exitButton.FlatStyle = FlatStyle.Flat;
            _exitButton.FlatAppearance.BorderSize = 0;
            _exitButton.UseVisualStyleBackColor = false;
            _exitButton.TextAlign = ContentAlignment.MiddleLeft;
            _exitButton.Padding = new Padding(38, 0, 8, 0);
            _exitButton.Font = Small;
            _exitButton.Paint += PaintExitButton;
            _exitButton.Click += delegate { if (_onExit != null) _onExit(); else Close(); };
            _sidebar.Controls.Add(_exitButton);

            _divider.Bounds = new Rectangle(192, 0, 1, 520);
            Controls.Add(_divider);

            _page.Bounds = new Rectangle(193, 0, 599, 520);
            Controls.Add(_page);

            _appStatusTimer.Interval = 3000;
            _appStatusTimer.Tick += delegate
            {
                if (_section != 1 || _appStatusUpdaters.Count == 0 || IsDisposed) return;
                System.Collections.Generic.HashSet<string> running = NativeMethods.GetRunningProcessNames();
                for (int i = 0; i < _appStatusUpdaters.Count; i++)
                {
                    _appStatusUpdaters[i](running);
                }
            };
            FormClosed += delegate
            {
                _appStatusTimer.Stop();
                _appStatusTimer.Dispose();
            };

            ResumeLayout(true);
            RefreshUI();
        }

        public void RefreshStatus()
        {
            ThemePalette p = Pal;
            bool paused = _isPaused != null && _isPaused();
            if (paused)
            {
                _sidebarStatus.ForeColor = p.Dot;
                _sidebarStatus.Text = "一時停止中";
            }
            else
            {
                int enabledCount = _config.Alarms.Count(a => a.Enabled);
                _sidebarStatus.ForeColor = p.Muted;
                _sidebarStatus.Text = enabledCount > 0
                    ? string.Format("有効アラーム {0} 件", enabledCount)
                    : "有効アラーム なし";
            }
        }

        protected override void OnSystemThemeChanged()
        {
            base.OnSystemThemeChanged();
            RefreshUI();
        }

        private void PaintBrandBadge(object sender, PaintEventArgs e)
        {
            e.Graphics.DrawIcon(Icon, _brandLogo.ClientRectangle);
        }

        private void PaintHideButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(_hideButton.Width / 168f, _hideButton.Height / 36f);
            using (Pen pen = new Pen(_hideButton.ForeColor, 1.6f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                // Downward arrow into tray
                g.DrawLine(pen, 23, 10, 23, 20);
                g.DrawLines(pen, new[] { new PointF(19.5f, 16.5f), new PointF(23, 20), new PointF(26.5f, 16.5f) });
                g.DrawLines(pen, new[] { new PointF(16, 20), new PointF(16, 24), new PointF(30, 24), new PointF(30, 20) });
            }
        }

        private void PaintExitButton(object sender, PaintEventArgs e)
        {
            ThemePalette p = Pal;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(_exitButton.Width / 168f, _exitButton.Height / 36f);
            using (Pen pen = new Pen(p.Dot, 1.6f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                // Power symbol
                g.DrawArc(pen, 16.5f, 12.5f, 13f, 13f, -55, 290);
                g.DrawLine(pen, 23, 10, 23, 18);
            }
        }

        private void PaintNavTab(Button tab, int index, Graphics g)
        {
            ThemePalette p = Pal;
            bool active = index == _section;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sx = tab.Width / 168f;
            float sy = tab.Height / 38f;
            g.ScaleTransform(sx, sy);

            if (active)
            {
                using (Brush bar = new SolidBrush(p.Accent))
                {
                    g.FillRectangle(bar, 0, 8, 3.5f, 22);
                }
            }

            Color iconColor = active ? p.AccentText : p.Muted;
            using (Pen pen = new Pen(iconColor, 1.7f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (index == 0)
                {
                    // Clock icon
                    g.DrawEllipse(pen, 15, 11, 16, 16);
                    g.DrawLines(pen, new[] { new PointF(23, 15), new PointF(23, 19.5f), new PointF(26.5f, 21.5f) });
                }
                else if (index == 1)
                {
                    // App window icon
                    g.DrawRectangle(pen, 15, 12, 16, 14);
                    g.DrawLine(pen, 15, 16.5f, 31, 16.5f);
                }
                else if (index == 2)
                {
                    // Sound wave / speaker icon
                    g.DrawPolygon(pen, new[] {
                        new PointF(15.5f, 17f), new PointF(18.5f, 17f),
                        new PointF(22.5f, 13.5f), new PointF(22.5f, 24.5f),
                        new PointF(18.5f, 21f), new PointF(15.5f, 21f)
                    });
                    g.DrawArc(pen, 23.5f, 15.5f, 5f, 7f, -55, 110);
                    g.DrawArc(pen, 25f, 13f, 6.5f, 12f, -55, 110);
                }
                else
                {
                    // Sliders / settings icon
                    g.DrawLine(pen, 15, 15, 31, 15);
                    g.DrawLine(pen, 15, 23, 31, 23);
                    using (Brush fill = new SolidBrush(active ? p.NavActiveBg : p.SidebarBg))
                    {
                        g.FillEllipse(fill, 18, 12.5f, 5, 5);
                        g.DrawEllipse(pen, 18, 12.5f, 5, 5);
                        g.FillEllipse(fill, 23.5f, 20.5f, 5, 5);
                        g.DrawEllipse(pen, 23.5f, 20.5f, 5, 5);
                    }
                }
            }
        }

        private void RefreshUI()
        {
            Theme.Mode = _config.ThemeMode;
            ApplyTitleBarTheme();
            ThemePalette p = Pal;

            BackColor = p.Bg;
            ForeColor = p.Ink;
            _sidebar.BackColor = p.SidebarBg;
            _brandTitle.ForeColor = p.Ink;
            _brandLogo.Invalidate();
            _divider.BackColor = p.Border;
            _page.BackColor = p.Bg;

            RefreshStatus();

            foreach (Button button in new[] { _hideButton, _exitButton })
            {
                button.BackColor = p.Surface;
                button.ForeColor = p.IsDark ? p.Muted : p.Ink;
                button.FlatAppearance.MouseOverBackColor = p.SurfaceHover;
                button.FlatAppearance.MouseDownBackColor = p.NavActiveBg;
                button.Invalidate();
            }

            for (int i = 0; i < _tabs.Length; i++)
            {
                bool active = i == _section;
                _tabs[i].BackColor = active ? p.NavActiveBg : p.SidebarBg;
                _tabs[i].ForeColor = p.Ink;
                _tabs[i].FlatAppearance.MouseOverBackColor = active ? p.NavActiveBg : p.SurfaceHover;
                _tabs[i].FlatAppearance.MouseDownBackColor = p.NavActiveBg;
                _tabs[i].Invalidate();
            }

            _appStatusTimer.Stop();
            _appStatusUpdaters.Clear();
            _soundStatusUpdaters.Clear();

            _page.SuspendLayout();
            while (_page.Controls.Count > 0) _page.Controls[0].Dispose();

            Panel content = new Panel { Size = new Size(599, 520), BackColor = p.Bg };
            Panel list = new Panel
            {
                Bounds = new Rectangle(28, 82, 546, 418),
                AutoScroll = true,
                BackColor = p.Bg
            };
            list.HandleCreated += delegate { NativeMethods.TrySetDarkScrollbar(list.Handle, p.IsDark); };
            content.Controls.Add(list);

            if (_section == 0) Alarms(content, list);
            else if (_section == 1) Apps(content, list);
            else if (_section == 2) Sounds(content, list);
            else Settings(content, list);

            if (_section == 1 && _appStatusUpdaters.Count > 0) _appStatusTimer.Start();

            float scale = _page.Width / 599f;
            if (Math.Abs(scale - 1f) > 0.001f)
            {
                content.Scale(new SizeF(scale, scale));
            }
            _page.Controls.Add(content);
            _page.ResumeLayout(true);
        }

        private static Panel Row(Panel list, int height)
        {
            Panel row = new Panel
            {
                Bounds = new Rectangle(0, list.Controls.Count * height, 522, height),
                BackColor = Pal.Bg
            };
            row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Pal.Border });
            list.Controls.Add(row);
            return row;
        }

        private void Alarms(Panel content, Panel list)
        {
            bool needsApp = _config.RegisteredApps.Count == 0;
            Caption(content, "アラーム", 28, 22, 112, 38, Heading);
            Label count = Caption(content, needsApp ? "" :
                _config.Alarms.Count(a => a.Enabled) + " 件がオン", 148, 26, 240, 32);
            ActionButton(content, needsApp ? "対象アプリを登録" : "＋  追加",
                needsApp ? 408 : 458, 24, needsApp ? 162 : 112, delegate
                {
                    if (needsApp) _tabs[1].PerformClick();
                    else Edit(new AlarmItem());
                }, true);

            if (_config.Alarms.Count == 0)
            {
                Dial(list, 225, 58);
                Caption(list, needsApp ? "作業中だけ、時刻をお知らせ" : "最初のアラームを設定しましょう",
                    0, 174, 546, 38, Heading).TextAlign = ContentAlignment.MiddleCenter;
                Caption(list, needsApp ? "まずは、作業に使うアプリを選んでください。" :
                    "登録したアプリが起動しているときだけ鳴ります。", 0, 218, 546, 30).TextAlign = ContentAlignment.MiddleCenter;
                return;
            }

            foreach (AlarmItem alarm in _config.Alarms.OrderBy(a => a.Hour).ThenBy(a => a.Minute))
            {
                Panel row = Row(list, 82);
                Label clock = Caption(row, string.Format("{0:00}:{1:00}", alarm.Hour, alarm.Minute),
                    0, 10, 104, 58, Clock, alarm.Enabled ? Pal.Ink : Pal.Muted);
                string target = RunningAppPickerForm.Summary(alarm.GetTargets());
                Caption(row, alarm.GetDaysText() + "　" + target, 108, 13, 214, 26, Body);
                string soundInfo = SoundHelper.GetDisplayLabel(_config, alarm.SoundType, alarm.SoundValue);
                if (alarm.Volume >= 0) soundInfo += " (" + alarm.Volume + "%)";
                Label info = Caption(row, soundInfo + (string.IsNullOrWhiteSpace(alarm.Label) ? "" : "　" + alarm.Label),
                    108, 41, 214, 24, Small, Pal.Muted);
                TrackSound(info, alarm.SoundType, alarm.SoundValue);

                ToggleSwitch(row, 328, 24, alarm.Enabled, clock.Text + " のアラーム", delegate(bool on)
                {
                    alarm.Enabled = on;
                    clock.ForeColor = on ? Pal.Ink : Pal.Muted;
                    int enabledCount = _config.Alarms.Count(a => a.Enabled);
                    if (!needsApp) count.Text = enabledCount + " 件がオン";
                    RefreshStatus();
                    if (_onSave != null) _onSave();
                });

                ActionButton(row, "編集", 392, 22, 60, delegate { Edit(alarm); });
                ActionButton(row, "削除", 460, 22, 60, delegate
                {
                    if (!Confirm("このアラームを削除しますか？")) return;
                    _config.Alarms.Remove(alarm);
                    SaveAndRefresh();
                });
            }
        }

        private bool Confirm(string message)
        {
            return MessageBox.Show(this, message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private void Edit(AlarmItem alarm)
        {
            using (AlarmEditForm editor = new AlarmEditForm(alarm, _config))
            {
                if (editor.ShowDialog(this) != DialogResult.OK) return;
                if (!_config.Alarms.Contains(alarm)) _config.Alarms.Add(alarm);
                SaveAndRefresh();
            }
        }

        private void Apps(Panel content, Panel list)
        {
            Caption(content, "対象アプリ", 28, 22, 160, 38, Heading);
            ActionButton(content, "ファイルから追加", 242, 24, 132, AddAppFromExe);
            ActionButton(content, "起動中のアプリから追加", 382, 24, 188, AddAppFromRunning, true);

            if (_config.RegisteredApps.Count == 0)
            {
                Caption(list, "監視するアプリがまだ登録されていません。", 4, 36, 514, 30, SubHeading);
                Caption(list, "作業に使うアプリを起動して、右上のボタンから追加してください。", 4, 70, 514, 28);
                return;
            }

            System.Collections.Generic.HashSet<string> running = NativeMethods.GetRunningProcessNames();
            foreach (string app in _config.RegisteredApps)
            {
                string appName = app;
                bool isRunning = running.Contains(appName);
                Panel row = Row(list, 60);

                Panel dot = new Panel { Bounds = new Rectangle(6, 25, 10, 10), BackColor = Color.Transparent };
                dot.Tag = isRunning;
                dot.Paint += delegate(object sender, PaintEventArgs e)
                {
                    ThemePalette cur = Pal;
                    bool on = (bool)dot.Tag;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Brush b = new SolidBrush(on ? (cur.IsDark ? cur.AccentText : cur.Accent) : cur.ToggleOff))
                    {
                        e.Graphics.FillEllipse(b, 0.5f, 0.5f, dot.Width - 1.5f, dot.Height - 1.5f);
                    }
                };
                row.Controls.Add(dot);

                Caption(row, appName, 24, 10, 326, 40, Body);
                Label stateLabel = Caption(row, isRunning ? "起動中" : "未起動", 356, 10, 74, 40,
                    Small, isRunning ? Pal.AccentText : Pal.Muted);
                stateLabel.TextAlign = ContentAlignment.MiddleRight;

                _appStatusUpdaters.Add(delegate(System.Collections.Generic.HashSet<string> nowRunning)
                {
                    if (dot.IsDisposed || stateLabel.IsDisposed) return;
                    bool nowOn = nowRunning.Contains(appName);
                    if ((bool)dot.Tag == nowOn) return;
                    dot.Tag = nowOn;
                    dot.Invalidate();
                    stateLabel.Text = nowOn ? "起動中" : "未起動";
                    stateLabel.ForeColor = nowOn ? Pal.AccentText : Pal.Muted;
                });

                ActionButton(row, "削除", 442, 12, 78, delegate
                {
                    if (Confirm(appName + " を削除しますか？\nこのアプリ専用のアラームは「登録アプリのいずれか」に変わります。"))
                        RemoveApp(appName);
                });
            }
        }

        private void TrackSound(Label label, string type, string path, Button preview = null)
        {
            string text = label.Text;
            Color color = label.ForeColor;
            Action update = delegate
            {
                bool missing = SoundHelper.IsMissing(type, path);
                label.Text = missing ? "音源が見つかりません" : text;
                label.ForeColor = missing ? Pal.Warning : color;
                if (preview != null) preview.Visible = !missing;
            };
            _soundStatusUpdaters.Add(update);
            update();
        }

        private void Sounds(Panel content, Panel list)
        {
            ThemePalette p = Pal;
            Caption(content, "サウンド", 28, 22, 160, 38, Heading);
            ActionButton(content, "＋  音声を追加", 420, 24, 150, AddRegisteredWav, true);

            // Section 1: Volume
            Caption(list, "音量", 2, 2, 200, 26, SubHeading);
            Panel volCard = new Panel
            {
                Bounds = new Rectangle(2, 34, 518, 62),
                BackColor = p.Surface
            };
            VolumeControl globalVol = new VolumeControl(_config.Volume, 378, p.Surface)
            {
                Location = new Point(16, 15)
            };
            globalVol.ValueChanged += delegate(int v) { _config.Volume = v; };
            globalVol.ValueCommitted += delegate(int v)
            {
                _config.Volume = v;
                if (_onSave != null) _onSave();
            };
            volCard.Controls.Add(globalVol);
            Button testBtn = PreviewButton(volCard, 410, 13, 92,
                done => SoundHelper.TestSound("Preset", Chimes.Default, _config.Volume, done));
            testBtn.BackColor = p.Bg;
            list.Controls.Add(volCard);

            // Divider
            list.Controls.Add(new Panel { Bounds = new Rectangle(2, 110, 518, 1), BackColor = p.Border });

            // Section 2: Sound sources
            Caption(list, "音源", 2, 124, 200, 26, SubHeading);

            int rowY = 156;
            for (int i = 0; i < Chimes.Presets.Length; i++)
            {
                string key = Chimes.Presets[i].Key;
                Panel row = new Panel { Bounds = new Rectangle(2, rowY, 518, 62), BackColor = p.Bg };
                row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = p.Border });
                Caption(row, Chimes.Presets[i].Name, 4, 11, 132, 40, BodyBold, p.AccentText);
                PreviewButton(row, 424, 13, 94, done => SoundHelper.TestSound("Preset", key, _config.Volume, done));
                list.Controls.Add(row);
                rowY += 62;
            }

            foreach (SoundItem sound in _config.RegisteredSounds)
            {
                Panel row = new Panel { Bounds = new Rectangle(2, rowY, 518, 64), BackColor = p.Bg };
                row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = p.Border });
                Label name = Caption(row, sound.Name, 4, 6, 248, 24, Body);
                Caption(row, sound.FilePath, 4, 32, 248, 24, Small, p.Muted);
                Button preview = PreviewButton(row, 262, 14, 84, done => SoundHelper.TestSound("Wav", sound.FilePath, _config.Volume, done));
                TrackSound(name, "Wav", sound.FilePath, preview);
                ActionButton(row, "再設定", 354, 14, 76, delegate { RelinkSound(sound); });
                ActionButton(row, "削除", 438, 14, 80, delegate
                {
                    if (!Confirm(sound.Name + " を削除しますか？\nこの音を使っているアラームは「デフォルト」に戻ります。")) return;
                    RemoveSound(sound);
                });
                list.Controls.Add(row);
                rowY += 64;
            }
        }

        private void Settings(Panel content, Panel list)
        {
            ThemePalette p = Pal;
            Caption(content, "設定", 28, 22, 160, 38, Heading);

            // Section 1: Theme
            Caption(list, "外観テーマ", 2, 4, 300, 28, SubHeading);
            Caption(list, "Windows のライト／ダーク設定に連動するか、好みの表示に固定できます。", 2, 32, 518, 24, Small, p.Muted);

            string[] modes = { "System", "Light", "Dark" };
            string[] titles = { "システム設定", "ライト", "ダーク" };
            string[] descs = { "Windows に連動", "常に明るく表示", "常に暗く表示" };

            for (int i = 0; i < modes.Length; i++)
            {
                string mode = modes[i];
                string title = titles[i];
                string desc = descs[i];
                bool selected = string.Equals(_config.ThemeMode, mode, StringComparison.OrdinalIgnoreCase);

                Panel card = new Panel
                {
                    Bounds = new Rectangle(2 + i * 176, 68, 166, 84),
                    BackColor = selected ? p.NavActiveBg : p.Surface,
                    Cursor = Cursors.Hand
                };
                card.Paint += delegate(object sender, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color borderColor = selected ? p.Accent : p.Border;
                    float borderWidth = selected ? 2f : 1f;
                    using (Pen pen = new Pen(borderColor, borderWidth))
                    {
                        g.DrawRectangle(pen, borderWidth / 2f, borderWidth / 2f,
                            card.Width - borderWidth, card.Height - borderWidth);
                    }

                    // Mini theme preview swatch
                    int sw = 28, sh = 18, sx = 14, sy = 14;
                    if (mode == "System")
                    {
                        using (Brush lb = new SolidBrush(Theme.Light.Bg))
                        using (Brush db = new SolidBrush(Theme.Dark.Bg))
                        using (Pen bp = new Pen(p.Border))
                        {
                            g.FillRectangle(lb, sx, sy, sw / 2, sh);
                            g.FillRectangle(db, sx + sw / 2, sy, sw / 2, sh);
                            g.DrawRectangle(bp, sx, sy, sw, sh);
                        }
                    }
                    else
                    {
                        ThemePalette target = mode == "Dark" ? Theme.Dark : Theme.Light;
                        using (Brush sb = new SolidBrush(target.SidebarBg))
                        using (Brush mb = new SolidBrush(target.Bg))
                        using (Pen bp = new Pen(target.Border))
                        {
                            g.FillRectangle(sb, sx, sy, 9, sh);
                            g.FillRectangle(mb, sx + 9, sy, sw - 9, sh);
                            g.DrawRectangle(bp, sx, sy, sw, sh);
                        }
                    }

                    if (selected)
                    {
                        using (Brush ab = new SolidBrush(p.Accent))
                        {
                            g.FillEllipse(ab, card.Width - 24, 14, 12, 12);
                        }
                        using (Pen wp = new Pen(Color.White, 1.8f))
                        {
                            wp.StartCap = wp.EndCap = LineCap.Round;
                            g.DrawLines(wp, new[] {
                                new PointF(card.Width - 21f, 20f),
                                new PointF(card.Width - 18.8f, 22.2f),
                                new PointF(card.Width - 15f, 17.8f)
                            });
                        }
                    }
                };

                Action selectMode = delegate
                {
                    if (string.Equals(_config.ThemeMode, mode, StringComparison.OrdinalIgnoreCase)) return;
                    _config.ThemeMode = mode;
                    Theme.Mode = mode;
                    SaveAndRefresh();
                };

                Label lTitle = Caption(card, title, 12, 38, 142, 22, BodyBold, selected ? p.AccentText : p.Ink);
                Label lDesc = Caption(card, desc, 12, 58, 142, 18, Small, p.Muted);
                lTitle.Cursor = lDesc.Cursor = Cursors.Hand;
                card.Click += delegate { selectMode(); };
                lTitle.Click += delegate { selectMode(); };
                lDesc.Click += delegate { selectMode(); };
                list.Controls.Add(card);
            }

            Caption(list, "通知カード", 2, 164, 300, 28, SubHeading);
            Panel cardOptions = new Panel
            {
                Bounds = new Rectangle(2, 196, 518, 142),
                BackColor = p.Surface
            };
            list.Controls.Add(cardOptions);
            Caption(cardOptions, "表示時間", 16, 10, 100, 32, BodyBold);
            ComboBox duration = ThemedComboBox(cardOptions, 126, 10, 216);
            duration.Items.AddRange(new[] { "音源の長さに合わせる", "時間を指定する" });
            duration.SelectedIndex = _config.UseFixedCardDuration ? 1 : 0;

            SecondsStepper secondsBox = new SecondsStepper(_config.CardSeconds, 102, 32)
            {
                Location = new Point(356, 10)
            };
            secondsBox.ValueChanged += delegate(int value)
            {
                if (_config.CardSeconds != value)
                {
                    _config.CardSeconds = value;
                    if (_onSave != null) _onSave();
                }
            };
            cardOptions.Controls.Add(secondsBox);

            Label unit = Caption(cardOptions, "秒", 466, 10, 36, 32, Body);
            Label automatic = Caption(cardOptions, "音源の長さに1.5秒を加えた時間、最低でも10秒間表示します。",
                16, 52, 486, 32, Small, p.Muted);
            Label soundLabel = Caption(cardOptions, "自動で消えたら", 16, 52, 108, 32, Body);
            ComboBox soundEnd = ThemedComboBox(cardOptions, 126, 52, 376);
            soundEnd.Items.AddRange(new[] { "音も一緒に停止する", "音は最後まで再生する" });
            soundEnd.SelectedIndex = _config.ContinueSoundAfterCard ? 1 : 0;
            Action showDurationOptions = delegate
            {
                bool timed = duration.SelectedIndex == 1;
                automatic.Visible = !timed;
                secondsBox.Visible = unit.Visible = soundLabel.Visible = soundEnd.Visible = timed;
            };
            showDurationOptions();
            duration.SelectedIndexChanged += delegate
            {
                _config.UseFixedCardDuration = duration.SelectedIndex == 1;
                showDurationOptions();
                if (_onSave != null) _onSave();
            };
            soundEnd.SelectedIndexChanged += delegate
            {
                _config.ContinueSoundAfterCard = soundEnd.SelectedIndex == 1;
                if (_onSave != null) _onSave();
            };

            Caption(cardOptions, "表示モニター", 16, 96, 108, 32, BodyBold);
            ComboBox monitorBox = ThemedComboBox(cardOptions, 126, 96, 376);
            Screen[] screens = AlertForm.GetOrderedScreens();
            System.Collections.Generic.List<string> screenValues = new System.Collections.Generic.List<string>();
            int selectedMonitor = 0;
            bool matchedScreen = string.IsNullOrEmpty(_config.AlertScreen);
            for (int i = 0; i < screens.Length; i++)
            {
                monitorBox.Items.Add(AlertForm.FormatScreenLabel(screens[i], i));
                string stored = screens[i].Primary ? string.Empty : screens[i].DeviceName;
                screenValues.Add(stored);
                if (!matchedScreen && string.Equals(screens[i].DeviceName, _config.AlertScreen, StringComparison.OrdinalIgnoreCase))
                {
                    selectedMonitor = i;
                    matchedScreen = true;
                }
            }
            if (!matchedScreen)
            {
                monitorBox.Items.Add("未接続のディスプレイ（メインに表示）");
                screenValues.Add(_config.AlertScreen);
                selectedMonitor = screenValues.Count - 1;
            }
            monitorBox.SelectedIndex = selectedMonitor;
            monitorBox.SelectedIndexChanged += delegate
            {
                int idx = monitorBox.SelectedIndex;
                if (idx < 0 || idx >= screenValues.Count) return;
                _config.AlertScreen = screenValues[idx];
                if (_onSave != null) _onSave();
            };

            Caption(list, "スタートアップ", 2, 352, 300, 28, SubHeading);
            Panel startCard = new Panel
            {
                Bounds = new Rectangle(2, 384, 518, 68),
                BackColor = p.Surface
            };
            Caption(startCard, "Windows 起動時に自動起動する", 16, 10, 420, 24, BodyBold, p.Ink);
            Caption(startCard, "ログイン時に ProcBell をタスクトレイへ静かに常駐させます。", 16, 36, 420, 22, Small, p.Muted);
            ToggleSwitch(startCard, 448, 18, ConfigStore.IsStartupEnabled(),
                "Windows 起動時に自動起動する", delegate(bool enabled)
                {
                    ConfigStore.SetStartup(enabled);
                });
            list.Controls.Add(startCard);

            // Divider & About
            list.Controls.Add(new Panel { Bounds = new Rectangle(2, 468, 518, 1), BackColor = p.Border });
            Version ver = typeof(Program).Assembly.GetName().Version;
            string sysState = NativeMethods.IsWindowsDarkMode() ? "ダーク" : "ライト";
            Caption(list, string.Format("ProcBell v{0}.{1}.{2}   ・   現在の Windows テーマ: {3}",
                ver.Major, ver.Minor, ver.Build, sysState), 2, 480, 518, 24, Small, p.Muted);
        }
    }

    internal sealed class VolumeSlider : Control
    {
        private int _value;
        private bool _dragging;

        public event Action<int> ValueChanged;
        public event Action<int> ValueCommitted;

        public int Value
        {
            get { return _value; }
            set
            {
                int next = Math.Max(0, Math.Min(100, value));
                if (next == _value) return;
                _value = next;
                Invalidate();
                if (ValueChanged != null) ValueChanged(_value);
            }
        }

        public void SetValueSilent(int value)
        {
            _value = Math.Max(0, Math.Min(100, value));
            Invalidate();
        }

        public VolumeSlider(int initial)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            _value = Math.Max(0, Math.Min(100, initial));
            Cursor = Cursors.Hand;
            AccessibleName = "アラーム音量";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemePalette p = Theme.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float pad = 10f;
            float trackW = Math.Max(1f, Width - pad * 2);
            float cy = Height / 2f;
            float knobX = pad + trackW * (_value / 100f);

            float r = 8.5f;
            Color activeColor = Enabled ? p.Accent : p.ToggleOff;
            Color trackColor = Enabled ? p.ToggleOff : p.Border;

            using (Pen bgTrack = new Pen(trackColor, 6f))
            {
                bgTrack.StartCap = bgTrack.EndCap = LineCap.Round;
                g.DrawLine(bgTrack, pad, cy, pad + trackW, cy);
            }
            if (_value > 0)
            {
                using (Pen activeTrack = new Pen(activeColor, 6f))
                {
                    activeTrack.StartCap = activeTrack.EndCap = LineCap.Round;
                    g.DrawLine(activeTrack, pad, cy, knobX, cy);
                }
            }

            using (Brush knobFill = new SolidBrush(Enabled ? Color.White : p.Surface))
            using (Pen ring = new Pen(activeColor, 2f))
            {
                g.FillEllipse(knobFill, knobX - r, cy - r, r * 2, r * 2);
                g.DrawEllipse(ring, knobX - r, cy - r, r * 2, r * 2);
            }
        }

        private void SetFromX(int x)
        {
            float pad = 10f;
            float trackW = Math.Max(1f, Width - pad * 2);
            float ratio = (x - pad) / trackW;
            Value = (int)Math.Round(Math.Max(0f, Math.Min(1f, ratio)) * 100f);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                _dragging = true;
                SetFromX(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) SetFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                if (ValueCommitted != null) ValueCommitted(_value);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Value += e.Delta > 0 ? 5 : -5;
            if (ValueCommitted != null) ValueCommitted(_value);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) { Value -= 5; if (ValueCommitted != null) ValueCommitted(_value); e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { Value += 5; if (ValueCommitted != null) ValueCommitted(_value); e.Handled = true; }
        }
    }

    internal sealed class VolumeControl : Panel
    {
        private readonly VolumeSlider _slider;
        private readonly Panel _boxFrame;
        private readonly TextBox _numBox;
        private readonly Label _pctLabel;
        private bool _syncing;

        public event Action<int> ValueChanged;
        public event Action<int> ValueCommitted;

        public int Value
        {
            get { return _slider.Value; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                _syncing = true;
                _slider.SetValueSilent(clamped);
                _numBox.Text = clamped.ToString();
                _syncing = false;
            }
        }

        public VolumeControl(int initial, int width, Color bgColor)
        {
            ThemePalette p = Theme.Current;
            Size = new Size(width, 32);
            BackColor = bgColor;

            int boxW = 54;
            int pctW = 20;
            int gap = 10;
            int sliderW = Math.Max(80, width - boxW - pctW - gap - 4);

            _slider = new VolumeSlider(initial)
            {
                Bounds = new Rectangle(0, 0, sliderW, 32)
            };
            _slider.ValueChanged += delegate(int v)
            {
                if (_syncing) return;
                _syncing = true;
                _numBox.Text = v.ToString();
                _syncing = false;
                if (ValueChanged != null) ValueChanged(v);
            };
            _slider.ValueCommitted += delegate(int v)
            {
                if (ValueCommitted != null) ValueCommitted(v);
            };
            Controls.Add(_slider);

            _boxFrame = new Panel
            {
                Bounds = new Rectangle(sliderW + gap, 1, boxW, 30),
                BackColor = p.InputBg
            };
            _boxFrame.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Current.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, _boxFrame.Width - 1, _boxFrame.Height - 1);
                }
            };

            _numBox = new TextBox
            {
                Text = Math.Max(0, Math.Min(100, initial)).ToString(),
                BorderStyle = BorderStyle.None,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Font = BellWindow.Body,
                TextAlign = HorizontalAlignment.Right,
                MaxLength = 3,
                Bounds = new Rectangle(6, 6, boxW - 12, 18)
            };
            _numBox.KeyPress += delegate(object sender, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            _numBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up) { StepAndCommit(1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down) { StepAndCommit(-1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Enter) { CommitText(); e.Handled = true; e.SuppressKeyPress = true; }
            };
            _numBox.TextChanged += delegate
            {
                if (_syncing) return;
                int num;
                if (int.TryParse(_numBox.Text, out num))
                {
                    int clamped = Math.Max(0, Math.Min(100, num));
                    _syncing = true;
                    _slider.SetValueSilent(clamped);
                    _syncing = false;
                    if (ValueChanged != null) ValueChanged(clamped);
                }
            };
            _numBox.Leave += delegate { CommitText(); };
            _boxFrame.Controls.Add(_numBox);
            Controls.Add(_boxFrame);

            _pctLabel = new Label
            {
                Text = "%",
                Font = BellWindow.Small,
                ForeColor = p.Muted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(sliderW + gap + boxW + 4, 0, pctW, 32)
            };
            Controls.Add(_pctLabel);
        }

        private void StepAndCommit(int delta)
        {
            int next = Math.Max(0, Math.Min(100, _slider.Value + delta));
            Value = next;
            if (ValueChanged != null) ValueChanged(next);
            if (ValueCommitted != null) ValueCommitted(next);
        }

        private void CommitText()
        {
            int num;
            int next = int.TryParse(_numBox.Text, out num) ? Math.Max(0, Math.Min(100, num)) : _slider.Value;
            Value = next;
            if (ValueChanged != null) ValueChanged(next);
            if (ValueCommitted != null) ValueCommitted(next);
        }

        public void SetEditable(bool editable)
        {
            ThemePalette p = Theme.Current;
            _slider.Enabled = editable;
            _numBox.ReadOnly = !editable;
            _numBox.TabStop = editable;
            _numBox.Cursor = editable ? Cursors.IBeam : Cursors.Default;
            _numBox.BackColor = editable ? p.InputBg : p.Surface;
            _boxFrame.BackColor = editable ? p.InputBg : p.Surface;
            _numBox.ForeColor = editable ? p.Ink : p.Muted;
            _pctLabel.ForeColor = editable ? p.Muted : p.ToggleOff;
            _boxFrame.Invalidate();
        }
    }

    internal sealed class TimeStepper : Panel
    {
        public int Hour { get; private set; }
        public int Minute { get; private set; }
        private readonly TextBox _hourBox;
        private readonly TextBox _minuteBox;

        public TimeStepper(int hour, int minute, Font clockFont, Font smallFont)
        {
            Hour = Math.Max(0, Math.Min(23, hour));
            Minute = Math.Max(0, Math.Min(59, minute));
            ThemePalette p = Theme.Current;
            BackColor = p.InputBg;
            Size = new Size(194, 86);

            Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Current.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            };

            _hourBox = BuildColumn(8, smallFont, clockFont, true);
            Label colon = new Label
            {
                Text = ":",
                Font = clockFont,
                ForeColor = p.Muted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(87, 18, 20, 48)
            };
            Controls.Add(colon);
            _minuteBox = BuildColumn(108, smallFont, clockFont, false);
            UpdateBoxes();
        }

        private TextBox BuildColumn(int x, Font smallFont, Font clockFont, bool isHour)
        {
            ThemePalette p = Theme.Current;
            Button up = StepBtn("▲", x, 3, smallFont, delegate { Step(isHour, 1); });
            TextBox val = new TextBox
            {
                Font = clockFont,
                ForeColor = p.Ink,
                BackColor = p.InputBg,
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 2,
                Bounds = new Rectangle(x, 23, 78, 38)
            };
            val.KeyPress += delegate(object sender, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            val.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up) { Step(isHour, 1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down) { Step(isHour, -1); e.Handled = true; e.SuppressKeyPress = true; }
            };
            val.MouseWheel += delegate(object sender, MouseEventArgs e) { Step(isHour, e.Delta > 0 ? 1 : -1); };
            val.Leave += delegate { CommitBox(val, isHour); };
            val.TextChanged += delegate
            {
                int num;
                if (int.TryParse(val.Text, out num))
                {
                    if (isHour && num >= 0 && num <= 23) Hour = num;
                    else if (!isHour && num >= 0 && num <= 59) Minute = num;
                }
            };
            Button down = StepBtn("▼", x, 64, smallFont, delegate { Step(isHour, -1); });
            Controls.Add(up);
            Controls.Add(val);
            Controls.Add(down);
            return val;
        }

        private void CommitBox(TextBox box, bool isHour)
        {
            int num;
            if (int.TryParse(box.Text, out num))
            {
                if (isHour) Hour = Math.Max(0, Math.Min(23, num));
                else Minute = Math.Max(0, Math.Min(59, num));
            }
            UpdateBoxes();
        }

        private static Button StepBtn(string text, int x, int y, Font font, Action click)
        {
            ThemePalette p = Theme.Current;
            BellWindow.FlatBtn b = new BellWindow.FlatBtn
            {
                Text = text,
                Font = font,
                Bounds = new Rectangle(x, y, 78, 19),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabStop = false,
                BackColor = p.InputBg,
                ForeColor = p.Muted
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = p.SurfaceHover;
            b.Click += delegate { click(); };
            return b;
        }

        private void Step(bool isHour, int delta)
        {
            if (isHour) Hour = (Hour + delta + 24) % 24;
            else Minute = (Minute + delta + 60) % 60;
            UpdateBoxes();
        }

        private void UpdateBoxes()
        {
            _hourBox.Text = Hour.ToString("00");
            _minuteBox.Text = Minute.ToString("00");
        }
    }

    internal sealed class SecondsStepper : Panel
    {
        private readonly TextBox _input;
        private readonly BellWindow.FlatBtn _up;
        private readonly BellWindow.FlatBtn _down;
        private int _value;
        private bool _syncing;

        public event Action<int> ValueChanged;

        public int Value
        {
            get { return _value; }
            set { SetValue(value, false); }
        }

        public SecondsStepper(int initial, int width, int height = 32)
        {
            _value = Math.Max(1, Math.Min(AppConfig.MaxCardSeconds, initial));
            ThemePalette p = Theme.Current;
            BackColor = p.InputBg;
            Size = new Size(width, height);

            int btnW = 24;
            int btnX = width - btnW - 1;
            int halfH = (height - 2) / 2;

            _input = new TextBox
            {
                Text = _value.ToString(),
                BorderStyle = BorderStyle.None,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Font = BellWindow.Body,
                TextAlign = HorizontalAlignment.Right,
                MaxLength = 4,
                AccessibleName = "通知カードの表示秒数",
                Bounds = new Rectangle(8, Math.Max(4, (height - 20) / 2), btnX - 12, 20)
            };
            _up = MakeStepButton(new Rectangle(btnX, 1, btnW, halfH), "表示秒数を増やす", true);
            _down = MakeStepButton(new Rectangle(btnX, 1 + halfH, btnW, height - 2 - halfH), "表示秒数を減らす", false);

            Paint += delegate(object sender, PaintEventArgs e)
            {
                ThemePalette cur = Theme.Current;
                using (Pen border = new Pen(cur.Border, 1))
                {
                    e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                    e.Graphics.DrawLine(border, _up.Left - 1, 1, _up.Left - 1, Height - 2);
                }
            };

            _input.KeyPress += delegate(object sender, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            _input.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up) { Step(1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Down) { Step(-1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Enter) { Commit(); e.Handled = true; e.SuppressKeyPress = true; }
            };
            _input.MouseWheel += delegate(object sender, MouseEventArgs e) { Step(e.Delta > 0 ? 1 : -1); };
            _input.TextChanged += delegate
            {
                if (_syncing) return;
                int parsed;
                if (int.TryParse(_input.Text, out parsed) && parsed >= 1 && parsed <= AppConfig.MaxCardSeconds)
                {
                    if (_value != parsed)
                    {
                        _value = parsed;
                        if (ValueChanged != null) ValueChanged(_value);
                    }
                }
            };
            _input.Leave += delegate { Commit(); };
            _up.Click += delegate { Step(1); };
            _down.Click += delegate { Step(-1); };

            Controls.Add(_input);
            Controls.Add(_up);
            Controls.Add(_down);
        }

        private static BellWindow.FlatBtn MakeStepButton(Rectangle bounds, string accessibleName, bool up)
        {
            ThemePalette p = Theme.Current;
            BellWindow.FlatBtn btn = new BellWindow.FlatBtn
            {
                Bounds = bounds,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabStop = false,
                BackColor = p.InputBg,
                AccessibleName = accessibleName
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = p.SurfaceHover;
            btn.FlatAppearance.MouseDownBackColor = p.NavActiveBg;
            btn.Paint += delegate(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float cx = btn.Width / 2f;
                float cy = btn.Height / 2f;
                float s = Math.Max(0.75f, btn.Height / 15f);
                float dx = 3.2f * s;
                float dy = 1.8f * s;
                using (Pen pen = new Pen(Theme.Current.Muted, Math.Max(1.3f, 1.5f * s)))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, up
                        ? new[] { new PointF(cx - dx, cy + dy), new PointF(cx, cy - dy), new PointF(cx + dx, cy + dy) }
                        : new[] { new PointF(cx - dx, cy - dy), new PointF(cx, cy + dy), new PointF(cx + dx, cy - dy) });
                }
            };
            return btn;
        }

        public void Commit()
        {
            int parsed;
            SetValue(int.TryParse(_input.Text, out parsed) ? parsed : _value, true);
        }

        private void Step(int delta)
        {
            int parsed;
            int current = int.TryParse(_input.Text, out parsed) ? parsed : _value;
            SetValue(current + delta, true);
        }

        private void SetValue(int value, bool notify)
        {
            int clamped = Math.Max(1, Math.Min(AppConfig.MaxCardSeconds, value));
            bool changed = _value != clamped;
            _value = clamped;
            string text = clamped.ToString();
            if (!string.Equals(_input.Text, text, StringComparison.Ordinal))
            {
                _syncing = true;
                _input.Text = text;
                _input.SelectionStart = text.Length;
                _syncing = false;
            }
            if (notify && changed && ValueChanged != null) ValueChanged(_value);
        }
    }

    internal sealed class AlarmEditForm : BellWindow
    {
        public AlarmEditForm(AlarmItem alarm, AppConfig config) : base("アラームの設定", 492, 662)
        {
            ThemePalette p = Pal;
            MinimizeBox = false;
            ShowIcon = false;

            Caption(this, "時刻", 26, 36, 88, 32);
            TimeStepper time = new TimeStepper(alarm.Hour, alarm.Minute, Clock, Small);
            time.Location = new Point(120, 18);
            Controls.Add(time);

            Caption(this, "繰り返し", 26, 122, 92, 38);
            CheckBox[] days = new CheckBox[7];
            for (int i = 0; i < days.Length; i++)
            {
                CheckBox day = new CheckBox
                {
                    Text = "日月火水木金土"[i].ToString(),
                    Appearance = Appearance.Button,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand,
                    Bounds = new Rectangle(120 + i * 49, 122, 44, 38)
                };
                day.FlatAppearance.BorderSize = 0;
                day.FlatAppearance.CheckedBackColor = p.Accent;
                day.BackColor = p.Surface;
                Action syncDay = delegate
                {
                    day.ForeColor = day.Checked ? Color.White : p.Ink;
                    day.FlatAppearance.MouseOverBackColor = day.Checked ? p.AccentHover : p.SurfaceHover;
                };
                day.CheckedChanged += delegate { syncDay(); };
                day.Checked = alarm.Days[i];
                syncDay();
                Controls.Add(day);
                days[i] = day;
            }

            Caption(this, "対象アプリ", 26, 182, 90, 34);
            string[] targets = alarm.GetTargets();
            Label target = Caption(this, RunningAppPickerForm.Summary(targets), 120, 182, 240, 34, Body);
            ActionButton(this, "選択…", 368, 182, 94, delegate
            {
                using (var picker = new RunningAppPickerForm(config.RegisteredApps, null, targets))
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    targets = picker.SelectedProcesses;
                    target.Text = RunningAppPickerForm.Summary(targets);
                }
            });

            Caption(this, "メッセージ", 26, 236, 94, 34);
            TextBox memo = ThemedTextBox(this, alarm.Label, 120, 236, 342);

            Caption(this, "サウンド", 26, 290, 90, 34);
            ComboBox sound = ThemedComboBox(this, 120, 290, 342);
            bool preset = string.Equals(alarm.SoundType, "Preset", StringComparison.OrdinalIgnoreCase);
            foreach (var chime in Chimes.Presets) sound.Items.Add(new SoundItem(chime.Name, chime.Key));
            int wavStart = sound.Items.Count;
            foreach (SoundItem item in config.RegisteredSounds) sound.Items.Add(item);
            sound.SelectedIndex = 0;
            for (int i = 0; i < sound.Items.Count; i++)
                if (preset == (i < wavStart) && string.Equals(((SoundItem)sound.Items[i]).FilePath, alarm.SoundValue, StringComparison.OrdinalIgnoreCase))
                    sound.SelectedIndex = i;
            if (!preset && sound.SelectedIndex < wavStart)
                sound.SelectedIndex = sound.Items.Add(new SoundItem(Path.GetFileName(alarm.SoundValue), alarm.SoundValue));

            Func<string> type = delegate { return sound.SelectedIndex < wavStart ? "Preset" : "Wav"; };
            Func<string> value = delegate { return ((SoundItem)sound.SelectedItem).FilePath; };

            int customVolume = alarm.Volume >= 0 ? alarm.Volume : config.Volume;
            bool useGlobal = alarm.Volume < 0;
            Func<int> effectiveVolume = delegate { return useGlobal ? config.Volume : customVolume; };

            Button preview = PreviewButton(this, 120, 336, 98, done => SoundHelper.TestSound(type(), value(), effectiveVolume(), done));
            Label warning = Caption(this, "音源が見つかりません", 120, 336, 186, 36, Small, p.Warning);
            Action checkSound = delegate
            {
                bool missing = SoundHelper.IsMissing(type(), value());
                warning.Visible = missing;
                preview.Visible = !missing;
            };
            checkSound();
            Activated += delegate { checkSound(); };
            sound.SelectedIndexChanged += delegate { SoundHelper.StopPreview(); checkSound(); };
            ActionButton(this, "音声ファイルを選択", 312, 336, 150, delegate
            {
                using (OpenFileDialog dialog = new OpenFileDialog { Filter = SoundHelper.FileFilter })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    string path = dialog.FileName;
                    sound.SelectedIndex = sound.Items.Add(new SoundItem(Path.GetFileNameWithoutExtension(path), path));
                }
            });

            Caption(this, "音量", 26, 390, 88, 28);
            CheckBox useGlobalCheck = new CheckBox
            {
                Text = "全体音量に合わせる (" + config.Volume + "%)",
                Checked = useGlobal,
                Cursor = Cursors.Hand,
                Font = Body,
                ForeColor = p.Ink,
                BackColor = Color.Transparent,
                Bounds = new Rectangle(120, 390, 342, 28)
            };
            Controls.Add(useGlobalCheck);

            VolumeControl volControl = new VolumeControl(effectiveVolume(), 342, p.Bg)
            {
                Location = new Point(120, 426)
            };
            volControl.ValueChanged += delegate(int v)
            {
                if (!useGlobal) customVolume = v;
            };
            Controls.Add(volControl);

            Action syncVolState = delegate
            {
                useGlobal = useGlobalCheck.Checked;
                volControl.Value = useGlobal ? config.Volume : customVolume;
                volControl.SetEditable(!useGlobal);
            };
            useGlobalCheck.CheckedChanged += delegate { syncVolState(); };
            syncVolState();

            Caption(this, "通知カード", 26, 476, 90, 32);
            ComboBox cardMode = ThemedComboBox(this, 120, 476, 342);
            cardMode.Items.AddRange(new[]
            {
                "全体設定に合わせる (" + config.GetCardSummary() + ")",
                "音源の長さに合わせる",
                "時間を指定する"
            });
            bool isCardAuto = string.Equals(alarm.CardMode, "Auto", StringComparison.OrdinalIgnoreCase);
            bool isCardFixed = string.Equals(alarm.CardMode, "Fixed", StringComparison.OrdinalIgnoreCase);
            cardMode.SelectedIndex = isCardAuto ? 1 : (isCardFixed ? 2 : 0);

            int initialCardSec = isCardFixed ? alarm.CardSeconds : config.CardSeconds;
            bool initialContinue = isCardFixed ? alarm.ContinueSoundAfterCard : config.ContinueSoundAfterCard;

            SecondsStepper cardSeconds = new SecondsStepper(initialCardSec, 90, 32)
            {
                Location = new Point(120, 518)
            };
            Controls.Add(cardSeconds);
            Label cardUnit = Caption(this, "秒", 216, 518, 24, 32, Body);
            ComboBox cardSoundEnd = ThemedComboBox(this, 244, 518, 218);
            cardSoundEnd.Items.AddRange(new[] { "音も一緒に停止する", "音は最後まで再生する" });
            cardSoundEnd.SelectedIndex = initialContinue ? 1 : 0;

            Label cardHint = Caption(this, "", 120, 518, 342, 32, Small, p.Muted);
            Action syncCardState = delegate
            {
                int idx = cardMode.SelectedIndex;
                bool timed = idx == 2;
                cardSeconds.Visible = cardUnit.Visible = cardSoundEnd.Visible = timed;
                cardHint.Visible = !timed;
                if (idx == 0)
                {
                    cardHint.Text = config.UseFixedCardDuration
                        ? string.Format("全体設定：{0}秒後に消去（{1}）",
                            config.CardSeconds, config.ContinueSoundAfterCard ? "音は最後まで再生" : "音も一緒に停止")
                        : "全体設定：音源の長さ＋1.5秒（最低10秒）表示";
                }
                else if (idx == 1)
                {
                    cardHint.Text = "音源の長さ＋1.5秒（最低10秒）表示します。";
                }
            };
            cardMode.SelectedIndexChanged += delegate { syncCardState(); };
            syncCardState();

            CancelButton = ActionButton(this, "キャンセル", 200, 594, 126, Close);
            AcceptButton = ActionButton(this, "保存", 336, 594, 126, delegate
            {
                if (!days.Any(d => d.Checked))
                {
                    MessageBox.Show(this, "曜日を1つ以上選んでください。");
                    return;
                }
                cardSeconds.Commit();
                alarm.Hour = time.Hour;
                alarm.Minute = time.Minute;
                alarm.Days = days.Select(d => d.Checked).ToArray();
                alarm.SetTargets(targets);
                alarm.Label = memo.Text.Trim();
                alarm.SoundType = type();
                alarm.SoundValue = value();
                alarm.Volume = useGlobal ? -1 : volControl.Value;
                alarm.CardMode = cardMode.SelectedIndex == 1 ? "Auto" : (cardMode.SelectedIndex == 2 ? "Fixed" : "Default");
                if (cardMode.SelectedIndex == 2)
                {
                    alarm.CardSeconds = cardSeconds.Value;
                    alarm.ContinueSoundAfterCard = cardSoundEnd.SelectedIndex == 1;
                }
                if (alarm.SoundType == "Wav" && !config.RegisteredSounds.Any(s =>
                    string.Equals(s.FilePath, alarm.SoundValue, StringComparison.OrdinalIgnoreCase)))
                    config.RegisteredSounds.Add((SoundItem)sound.SelectedItem);
                DialogResult = DialogResult.OK;
            }, true);

            FormClosed += delegate { SoundHelper.StopPreview(); };
            ResumeLayout(true);
        }
    }

    internal sealed class RunningAppPickerForm : BellWindow
    {
        public string[] SelectedProcesses { get; private set; }

        public static string Summary(string[] names)
        {
            if (names.Length == 0) return "登録アプリのいずれか";
            return names.Length == 1 ? names[0] : names.Length + " 件のいずれか";
        }

        public RunningAppPickerForm(System.Collections.Generic.List<string> keys,
            System.Collections.Generic.Dictionary<string, string> map, string[] selected = null)
            : base(map == null ? "対象アプリを選択" : "起動中のアプリから選択", 500, 412)
        {
            ThemePalette p = Pal;
            MinimizeBox = false;
            ShowIcon = false;

            bool editing = map == null;
            Caption(this, editing ? "選んだアプリのいずれかが起動中に鳴ります（複数選択可）。" :
                "監視対象に追加するアプリを選んでください（複数選択可）。", 20, 14, 460, 26, Small, p.Muted);

            Panel frame = new Panel
            {
                Bounds = new Rectangle(20, 46, 460, 290),
                BackColor = p.InputBg
            };
            frame.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Pal.Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1);
                }
            };

            ListBox lb = new ListBox
            {
                SelectionMode = SelectionMode.MultiSimple,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 32,
                Font = Body,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Bounds = new Rectangle(1, 1, 458, 288)
            };
            lb.HandleCreated += delegate { NativeMethods.TrySetDarkScrollbar(lb.Handle, p.IsDark); };
            lb.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                ThemePalette cur = Pal;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (Brush b = new SolidBrush(sel ? cur.NavActiveBg : cur.InputBg))
                {
                    e.Graphics.FillRectangle(b, e.Bounds);
                }
                string k = keys[e.Index];
                TextRenderer.DrawText(e.Graphics, sel ? "☑" : "☐", Body,
                    new Rectangle(e.Bounds.X + 6, e.Bounds.Y, 26, e.Bounds.Height),
                    sel ? cur.AccentText : cur.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(e.Graphics, k, BodyBold,
                    new Rectangle(e.Bounds.X + 34, e.Bounds.Y, editing ? e.Bounds.Width - 44 : 150, e.Bounds.Height),
                    sel ? (cur.IsDark ? Color.White : cur.AccentText) : cur.Ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (!editing) TextRenderer.DrawText(e.Graphics, map[k], Small,
                    new Rectangle(e.Bounds.X + 190, e.Bounds.Y, e.Bounds.Width - 200, e.Bounds.Height),
                    cur.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.DrawFocusRectangle();
            };
            foreach (string key in keys)
            {
                int index = lb.Items.Add(key);
                if (selected != null && selected.Contains(key, StringComparer.OrdinalIgnoreCase))
                    lb.SetSelected(index, true);
            }
            frame.Controls.Add(lb);
            if (keys.Count == 0)
                Caption(frame, editing ? "登録済みのアプリがありません。" : "追加できるアプリがありません。",
                    12, 10, 430, 30).BringToFront();
            Controls.Add(frame);

            if (editing) ActionButton(this, "登録アプリのいずれか", 20, 354, 194, delegate
            {
                SelectedProcesses = new string[0];
                DialogResult = DialogResult.OK;
            });
            CancelButton = ActionButton(this, "キャンセル", 242, 354, 114, Close);
            Button apply = ActionButton(this, editing ? "決定" : "追加", 366, 354, 114, delegate
            {
                if (lb.SelectedItems.Count == 0) return;
                SelectedProcesses = lb.SelectedItems.Cast<string>().ToArray();
                DialogResult = DialogResult.OK;
            }, true);
            apply.Enabled = lb.SelectedItems.Count > 0;
            lb.SelectedIndexChanged += delegate { apply.Enabled = lb.SelectedItems.Count > 0; };
            AcceptButton = apply;

            ResumeLayout(true);
        }
    }
}
