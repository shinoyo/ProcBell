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
        public Color CardBg;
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
            CardBg = Color.FromArgb(243, 246, 249),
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
            CardBg = Color.FromArgb(36, 43, 53),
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

        internal static GraphicsPath RoundedBox(int width, int height, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(width - d, 0, d, d, 270, 90);
            path.AddArc(width - d, height - d, d, d, 0, 90);
            path.AddArc(0, height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected static void RoundCorners(Control control, int radius = 0)
        {
            Action update = delegate
            {
                using (GraphicsPath path = RoundedBox(control.Width, control.Height, radius > 0 ? radius : Body.Height / 2))
                    control.Region = new Region(path);
            };
            control.SizeChanged += delegate { update(); };
            update();
        }

        internal static void PaintCorners(Control control, Graphics g, Color border, int radius = 8)
        {
            int w = control.Width, h = control.Height;
            int r = Math.Min(Math.Min(w, h) / 2, radius * Body.Height / 19);
            if (r < 1 || control.Parent == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedBox(w - 1, h - 1, r))
            {
                if (!border.IsEmpty)
                    using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
                path.AddRectangle(new Rectangle(-1, -1, w + 2, h + 2));
                using (Brush bg = new SolidBrush(control.Parent.BackColor)) g.FillPath(bg, path);
            }
        }

        protected static void Soften(Control control, int radius = 12)
        {
            control.SizeChanged += delegate { control.Invalidate(); };
            control.Paint += delegate(object sender, PaintEventArgs e)
            {
                PaintCorners(control, e.Graphics, Color.Empty, radius);
            };
        }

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

        protected sealed class ActionBtn : Button
        {
            public Symbol Icon;
            public bool Sidebar;
            public bool Primary;
            public bool Selected;
            private ToolTip _hint;

            public ActionBtn()
            {
                DoubleBuffered = true;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                UseVisualStyleBackColor = false;
                Cursor = Cursors.Hand;
                Font = Body;
            }

            public void SetIcon(Symbol icon, string name)
            {
                Icon = icon;
                AccessibleName = name;
                if (_hint == null) _hint = new ToolTip();
                _hint.SetToolTip(this, name);
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && _hint != null) _hint.Dispose();
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                ThemePalette p = Pal;
                Graphics g = e.Graphics;
                bool hot = Enabled && ClientRectangle.Contains(PointToClient(Cursor.Position));
                bool iconOnly = Text.Length == 0 || (Sidebar && Width <= Height * 2);
                bool footer = Icon == Symbol.Tray || Icon == Symbol.Power;
                bool danger = Icon == Symbol.Power || Icon == Symbol.Delete;
                Color fill = Primary ? p.Accent : Selected ? p.NavActiveBg :
                    footer ? p.Surface : Sidebar || iconOnly ? Parent.BackColor : p.Surface;
                if (!Enabled) fill = p.Surface;
                else if (hot) fill = Primary ? p.AccentHover : Capture || Selected ? p.NavActiveBg : p.SurfaceHover;
                Color text = !Enabled ? p.Muted : Primary ? Color.White : Selected ? p.AccentText : p.Ink;
                Color ink = !Enabled || (Sidebar && iconOnly && !Selected && !hot) ? p.Muted : danger ? p.Warning : Primary ? Color.White :
                    Selected ? p.AccentText : Sidebar ? p.Muted : iconOnly ? p.AccentText : p.Ink;
                float scale = Height / (float)(footer ? 48 : iconOnly && Primary ? UiDrawing.AddSize : UiDrawing.ButtonHeight);
                int radius = iconOnly && !Sidebar ? (Height - 1) / 2 : UiDrawing.Px(UiDrawing.Inset, scale);
                g.Clear(footer ? p.SidebarBg : Parent.BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int offset = Icon == Symbol.Power ? -radius : 0;
                using (GraphicsPath path = RoundedBox(Width - 1, Height - 1 + (footer ? radius : 0), radius))
                using (Brush brush = new SolidBrush(fill))
                {
                    g.TranslateTransform(0, offset);
                    g.FillPath(brush, path);
                    g.TranslateTransform(0, -offset);
                    if (Focused && ShowFocusCues)
                        using (Pen ring = new Pen(Primary ? p.Ink : p.Accent, 2))
                        using (GraphicsPath focus = RoundedBox(Width - 1, Height - 1, radius)) g.DrawPath(ring, focus);
                }
                int side = UiDrawing.Px(iconOnly && Primary ? 24 : UiDrawing.IconSize, scale);
                int gap = UiDrawing.Px(UiDrawing.Gap, scale);
                int inset = UiDrawing.Px(UiDrawing.Inset, scale);
                int lead = Icon == Symbol.None ? 0 : side + gap;
                int trailing = footer ? side + gap : 0;
                int maxText = Math.Max(0, Width - lead - trailing - 2 * (Sidebar ? inset : gap));
                int label = iconOnly ? 0 : Math.Min(maxText, TextRenderer.MeasureText(g, Text, Font,
                    new Size(int.MaxValue, Height), UiDrawing.LabelFlags & ~TextFormatFlags.EndEllipsis).Width);
                int x = Sidebar ? inset : (Width - lead - label) / 2;
                UiDrawing.Draw(g, Icon, new Rectangle(iconOnly ? (Width - side) / 2 : x, (Height - side) / 2, side, side), ink);
                if (!iconOnly)
                    TextRenderer.DrawText(g, Text, Font, new Rectangle(x + lead, 0, Width - x - lead - trailing, Height), text, UiDrawing.LabelFlags);
                if (footer && !iconOnly)
                    UiDrawing.Draw(g, Symbol.Chevron, new Rectangle(Width - inset - side, (Height - side) / 2, side, side), p.Muted);
            }
        }

        protected static ActionBtn ActionButton(Control parent, string text, int x, int y, int w, Action click, bool primary = false, int height = UiDrawing.ButtonHeight, Symbol icon = Symbol.None)
        {
            ActionBtn b = new ActionBtn
            {
                Text = text,
                Bounds = new Rectangle(x, y, w, height),
                Primary = primary,
                Icon = icon
            };
            b.Click += delegate { click(); };
            parent.Controls.Add(b);
            return b;
        }

        protected static ActionBtn IconButton(Control parent, string name, Symbol icon, int x, int y, Action click, bool primary = false)
        {
            int size = primary ? UiDrawing.AddSize : UiDrawing.ButtonHeight;
            ActionBtn b = ActionButton(parent, "", x, y, size, click, primary, size);
            b.SetIcon(icon, name);
            return b;
        }

        protected static Button PreviewButton(Control parent, int x, int y, Action<Action> play)
        {
            bool playing = false;
            ActionBtn button = null;
            button = ActionButton(parent, "試聴", x, y, 88, delegate
            {
                if (playing)
                {
                    SoundHelper.StopPreview();
                    return;
                }
                playing = true;
                button.Icon = Symbol.Stop;
                button.Text = "停止";
                play(delegate
                {
                    playing = false;
                    if (button.IsDisposed) return;
                    button.Icon = Symbol.Play;
                    button.Text = "試聴";
                });
            }, icon: Symbol.Play);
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

        internal static void CenterInput(Control frame, TextBox input)
        {
            // Single-line WinForms text boxes pick their own height from the font.
            frame.Layout += delegate { input.Top = Math.Max(0, (frame.ClientSize.Height - input.Height) / 2); };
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
                PaintCorners(frame, e.Graphics, Pal.Border);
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
            CenterInput(frame, box);
            frame.Controls.Add(box);
            parent.Controls.Add(frame);
            return box;
        }

        protected static ChoiceBox ThemedComboBox(Control parent, int x, int y, int w)
        {
            ChoiceBox box = new ChoiceBox
            {
                Bounds = new Rectangle(x, y, w, 32),
                Font = Body
            };
            parent.Controls.Add(box);
            return box;
        }

        internal sealed class FlatBtn : Button
        {
            protected override bool ShowFocusCues { get { return false; } }
            public override void NotifyDefault(bool value) { base.NotifyDefault(false); }
        }

        // Paint the entire field in one buffered pass, including its hover/focus border.
        protected sealed class ChoiceBox : Button
        {
            public readonly System.Collections.ArrayList Items = new System.Collections.ArrayList();
            private readonly ContextMenuStrip _popup;
            private int _index = -1;
            private bool _hot;
            public event EventHandler SelectedIndexChanged;
            public object SelectedItem { get { return _index < 0 ? null : Items[_index]; } }

            public int SelectedIndex
            {
                get { return _index; }
                set
                {
                    if (_index == value || value < 0 || value >= Items.Count) return;
                    _index = value;
                    Text = SelectedItem.ToString();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }

            public ChoiceBox()
            {
                DoubleBuffered = true;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                UseMnemonic = false;
                AccessibleRole = AccessibleRole.ComboBox;
                Cursor = Cursors.Hand;
                _popup = new ContextMenuStrip();
                StyleMenu(_popup);
                _popup.Closed += delegate { Invalidate(); };
                MouseEnter += delegate { _hot = true; Invalidate(); };
                MouseLeave += delegate { _hot = false; Invalidate(); };
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _popup.Dispose();
                base.Dispose(disposing);
            }

            protected override void OnClick(EventArgs e)
            {
                if (_popup.Visible || Items.Count == 0) return;
                _popup.SuspendLayout();
                _popup.MinimumSize = new Size(Width, 0);
                _popup.MaximumSize = new Size(Width, 0);
                while (_popup.Items.Count < Items.Count)
                {
                    int index = _popup.Items.Count;
                    var item = new ToolStripMenuItem(Items[index].ToString().Replace("&", "&&"));
                    item.AutoSize = false;
                    item.Click += delegate { SelectedIndex = index; };
                    _popup.Items.Add(item);
                }
                for (int i = 0; i < _popup.Items.Count; i++)
                {
                    _popup.Items[i].Size = new Size(Width, MenuHeight);
                    ((ToolStripMenuItem)_popup.Items[i]).Checked = i == _index;
                }
                _popup.ResumeLayout();
                _popup.Show(this, new Point(0, Height + 4));
                if (_index >= 0) _popup.Items[_index].Select();
                Invalidate();
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
            {
                switch (keyData)
                {
                    case Keys.F4:
                    case Keys.Alt | Keys.Down:
                    case Keys.Enter: PerformClick(); return true;
                    case Keys.Down: SelectedIndex++; return true;
                    case Keys.Up: SelectedIndex--; return true;
                    case Keys.Home: SelectedIndex = 0; return true;
                    case Keys.End: SelectedIndex = Items.Count - 1; return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                ThemePalette p = Pal;
                g.Clear(p.InputBg);
                PaintCorners(this, g, Focused || _popup.Visible ? p.Accent : _hot ? p.Muted : p.Border);
                int pad = Height / 3;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(pad, 0, Width - pad - Height, Height),
                    p.Ink, UiDrawing.LabelFlags);
                float x = Width - Height / 2f, y = Height / 2f, d = Height / 8f;
                using (Pen pen = new Pen(p.Muted, Height / 20f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[] { new PointF(x-d, y-d/2), new PointF(x, y+d/2), new PointF(x+d, y-d/2) });
                }
            }

        }

        private static int MenuHeight { get { return Math.Max(36, Body.Height * 2); } }

        internal static void StyleMenu(ToolStripDropDownMenu menu, int width = 0)
        {
            menu.Font = Body;
            menu.ShowImageMargin = false;
            menu.Renderer = MenuRenderer.Instance;
            menu.BackColor = Pal.InputBg;
            menu.Opening += delegate { menu.BackColor = Pal.InputBg; };
            RoundCorners(menu);
            if (width == 0) return; // ChoiceBox sizes its rows to the field on open.
            int pixels = UiDrawing.Px(width, MenuHeight / 36f);
            menu.Opening += delegate
            {
                // Tray commands change with playback and pause state. Size the whole
                // row, including our custom icon and submenu arrow, before painting.
                int required = pixels;
                foreach (ToolStripMenuItem item in menu.Items.OfType<ToolStripMenuItem>())
                {
                    int text = TextRenderer.MeasureText(item.Text, item.Font, Size.Empty,
                        UiDrawing.LabelFlags & ~TextFormatFlags.EndEllipsis).Width;
                    required = Math.Max(required, text + MenuRenderer.TextInset(item) + MenuRenderer.RightInset(item));
                }
                if (menu.MinimumSize.Width == required) return;
                menu.MinimumSize = menu.MaximumSize = new Size(required, 0);
                foreach (ToolStripMenuItem item in menu.Items.OfType<ToolStripMenuItem>()) item.Width = required;
            };
            menu.MinimumSize = menu.MaximumSize = new Size(pixels, 0);
            foreach (ToolStripMenuItem item in menu.Items.OfType<ToolStripMenuItem>())
            {
                item.AutoSize = false;
                item.Size = new Size(pixels, MenuHeight);
                if (item.HasDropDownItems) StyleMenu((ToolStripDropDownMenu)item.DropDown, width);
            }
        }

        private sealed class MenuRenderer : ToolStripRenderer
        {
                internal static int TextInset(ToolStripItem item)
                {
                    return UiDrawing.Px(item.Tag is Symbol ? 16 + UiDrawing.IconSize + UiDrawing.Gap : 16, MenuHeight / 36f);
                }

                internal static int RightInset(ToolStripMenuItem item)
                {
                    return item.HasDropDownItems ? MenuHeight : UiDrawing.Px(12, MenuHeight / 36f);
                }

                internal static readonly MenuRenderer Instance = new MenuRenderer();

                protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath path = RoundedBox(e.ToolStrip.Width - 1, e.ToolStrip.Height - 1, Body.Height / 2))
                    using (Pen pen = new Pen(Pal.Border)) e.Graphics.DrawPath(pen, path);
                }

                protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
                {
                    bool current = ((ToolStripMenuItem)e.Item).Checked;
                    if (!current && !e.Item.Selected) return;
                    Graphics g = e.Graphics;
                    GraphicsState state = g.Save();
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float scale = e.Item.Height / 36f;
                    g.ScaleTransform(scale, scale);
                    g.TranslateTransform(4, 2);
                    using (GraphicsPath path = RoundedBox((int)(e.ToolStrip.Width / scale) - 8, 32, 6))
                    using (Brush b = new SolidBrush(e.Item.Selected ? Pal.SurfaceHover : Pal.Surface)) g.FillPath(b, path);
                    if (current)
                    {
                        using (Pen pen = new Pen(Pal.IsDark ? Pal.AccentText : Pal.Accent, 3))
                        {
                            pen.StartCap = pen.EndCap = LineCap.Round;
                            g.DrawLine(pen, 3, 8, 3, 24);
                        }
                    }
                    g.Restore(state);
                }

                protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
                {
                    int h = e.Item.Height;
                    float scale = h / 36f;
                    int x = TextInset(e.Item);
                    Symbol icon = e.Item.Tag is Symbol ? (Symbol)e.Item.Tag : Symbol.None;
                    Color color = icon == Symbol.Delete || icon == Symbol.Power ? Pal.Warning : Pal.Ink;
                    if (icon != Symbol.None)
                    {
                        int side = UiDrawing.Px(UiDrawing.IconSize, scale);
                        UiDrawing.Draw(e.Graphics, icon, new Rectangle(UiDrawing.Px(16, scale), (h - side) / 2, side, side), color);
                    }
                    bool submenu = ((ToolStripMenuItem)e.Item).HasDropDownItems;
                    int right = RightInset((ToolStripMenuItem)e.Item);
                    if (submenu)
                        UiDrawing.Draw(e.Graphics, Symbol.Chevron,
                            new Rectangle(e.ToolStrip.Width - h * 3 / 4, h / 4, h / 2, h / 2), Pal.Muted);
                    TextRenderer.DrawText(e.Graphics, e.Item.Text.Replace("&&", "&"), e.Item.Font,
                        new Rectangle(x, 0, e.ToolStrip.Width - x - right, h), color, UiDrawing.LabelFlags);
                }

                protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { }

                protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
                {
                    int y = e.Item.Height / 2;
                    int inset = MenuHeight / 3;
                    using (Pen pen = new Pen(Pal.Border))
                        e.Graphics.DrawLine(pen, inset, y, e.ToolStrip.Width - inset, y);
                }
        }
    }

    internal sealed class TrayMenu : ContextMenuStrip
    {
        private Point _anchor;
        private Rectangle _work;
        private int _submenuWidth;

        protected override void OnOpening(System.ComponentModel.CancelEventArgs e)
        {
            _anchor = Cursor.Position;
            _work = Screen.FromPoint(_anchor).WorkingArea;
            base.OnOpening(e);
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            // NotifyIcon re-applies the previous location even after Opened when
            // commands disappear. Anchor every layout pass to the same click.
            if (!_work.IsEmpty)
            {
                int left = _anchor.X + width <= _work.Right ? _anchor.X : _anchor.X - width;
                int top = _anchor.Y - height >= _work.Top ? _anchor.Y - height : _anchor.Y;
                // On a narrow portrait display leave a full column for the submenu.
                if (width + _submenuWidth <= _work.Width &&
                    left - _work.Left < _submenuWidth && _work.Right - left - width < _submenuWidth)
                {
                    int roomOnLeft = _work.Left + _submenuWidth;
                    int roomOnRight = _work.Right - width - _submenuWidth;
                    left = roomOnLeft - left < left - roomOnRight ? roomOnLeft : roomOnRight;
                }
                Point location = Fit(left, top, new Size(width, height));
                x = location.X;
                y = location.Y;
                specified |= BoundsSpecified.Location;
            }
            base.SetBoundsCore(x, y, width, height, specified);
        }

        protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
        {
            _work = Rectangle.Empty;
            base.OnClosed(e);
        }

        internal void AttachSubmenu(ToolStripMenuItem item)
        {
            Opening += delegate { _submenuWidth = item.DropDown.MinimumSize.Width; };
            Closing += delegate { item.HideDropDown(); };
            item.DropDownOpening += delegate
            {
                item.DropDownDirection = Right + item.DropDown.Width <= _work.Right
                    ? ToolStripDropDownDirection.Right : ToolStripDropDownDirection.Left;
            };
            item.DropDownOpened += delegate
            {
                ToolStripDropDown sub = item.DropDown;
                int x = Right + sub.Width <= _work.Right ? Right : Left - sub.Width;
                sub.Location = Fit(x, Top + item.Bounds.Top, sub.Size);
            };
        }

        private Point Fit(int x, int y, Size size)
        {
            return new Point(Math.Max(_work.Left, Math.Min(x, _work.Right - size.Width)),
                Math.Max(_work.Top, Math.Min(y, _work.Bottom - size.Height)));
        }
    }

    internal sealed partial class SettingsForm : BellWindow
    {
        private readonly AppConfig _config;
        private readonly Action _onSave;
        private readonly Action _onExit;
        private readonly Func<string> _pauseStatus;
        private readonly Panel _sidebar = new Panel();
        private readonly Panel _divider = new Panel();
        private readonly Panel _page = new Panel();
        private readonly Panel _brandLogo = new Panel();
        private readonly Label _brandTitle = new Label();
        private readonly Label _sidebarStatus = new Label();
        private readonly Panel _footer = new Panel();
        private AlertForm _testCard;
        private readonly ActionBtn[] _tabs = new ActionBtn[4];
        private readonly System.Windows.Forms.Timer _appStatusTimer = new System.Windows.Forms.Timer();
        private readonly System.Collections.Generic.List<Action<System.Collections.Generic.HashSet<string>>> _appStatusUpdaters =
            new System.Collections.Generic.List<Action<System.Collections.Generic.HashSet<string>>>();
        private readonly System.Collections.Generic.List<Action> _soundStatusUpdaters =
            new System.Collections.Generic.List<Action>();
        private int _section;
        private readonly float _scale;
        private Size _normalSize;
        private bool _maximized;
        private const AnchorStyles Stretch = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        private const AnchorStyles RightEdge = AnchorStyles.Top | AnchorStyles.Right;

        public SettingsForm(AppConfig config, Icon appIcon, Action onSave, Action onExit = null, Func<string> pauseStatus = null) : base("ProcBell", 792, 520)
        {
            _config = config;
            _onSave = onSave;
            _onExit = onExit;
            _pauseStatus = pauseStatus;
            Theme.Mode = _config.ThemeMode;
            Icon = appIcon;
            Activated += delegate
            {
                foreach (Action update in _soundStatusUpdaters) update();
            };
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            ClientSize = new Size(792, 520);

            // Left sidebar
            _sidebar.Bounds = new Rectangle(0, 0, 192, 520);
            Controls.Add(_sidebar);

            _brandLogo.Bounds = new Rectangle(22, 22, 24, 24);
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
            Symbol[] icons = { Symbol.Clock, Symbol.Window, Symbol.Sound, Symbol.Settings };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                _tabs[i] = ActionButton(_sidebar, names[i], 12, 76 + i * 44, 168, delegate
                {
                    SoundHelper.StopPreview();
                    _tabs[index].Focus();
                    _section = index;
                    RefreshUI();
                }, icon: icons[i]);
                _tabs[i].Sidebar = true;
            }

            _sidebarStatus.Bounds = new Rectangle(20, 368, 152, 32);
            _sidebarStatus.Font = Small;
            _sidebarStatus.TextAlign = ContentAlignment.MiddleLeft;
            _sidebarStatus.BackColor = Color.Transparent;
            _sidebarStatus.AutoEllipsis = true;
            _sidebar.Controls.Add(_sidebarStatus);

            _footer.Bounds = new Rectangle(12, 407, 168, 97);
            _sidebar.Controls.Add(_footer);
            ActionBtn hide = ActionButton(_footer, "トレイにしまう", 0, 0, 168, Close, height: 48, icon: Symbol.Tray);
            ActionBtn exit = ActionButton(_footer, "終了", 0, 49, 168,
                delegate { if (_onExit != null) _onExit(); else Close(); }, height: 48, icon: Symbol.Power);
            hide.Sidebar = exit.Sidebar = true;
            hide.Font = exit.Font = Small;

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
                if (_testCard != null) _testCard.Close();
                _appStatusTimer.Stop();
                _appStatusTimer.Dispose();
            };

            ResumeLayout(true);
            _scale = _sidebar.Width / 192f;
            MinimumSize = SizeFromClientSize(new Size(UiDrawing.Px(664, _scale), UiDrawing.Px(420, _scale)));
            Size work = Screen.FromPoint(Cursor.Position).WorkingArea.Size;
            Size frame = Size - ClientSize;
            ClientSize = new Size(Math.Min(work.Width - frame.Width, UiDrawing.Px(config.WindowWidth, _scale)),
                Math.Min(work.Height - frame.Height, UiDrawing.Px(config.WindowHeight, _scale)));
            ClientSizeChanged += delegate { LayoutWindow(); };
            LayoutWindow();
            RefreshUI();
            if (config.WindowMaximized) WindowState = FormWindowState.Maximized;
            FormClosing += delegate
            {
                if (config.WindowWidth == _normalSize.Width && config.WindowHeight == _normalSize.Height &&
                    config.WindowMaximized == _maximized) return;
                config.WindowWidth = _normalSize.Width;
                config.WindowHeight = _normalSize.Height;
                config.WindowMaximized = _maximized;
                if (_onSave != null) _onSave();
            };
        }

        private void LayoutWindow()
        {
            if (WindowState == FormWindowState.Minimized) return;
            _maximized = WindowState == FormWindowState.Maximized;
            if (!_maximized)
                _normalSize = new Size((int)Math.Round(ClientSize.Width / _scale), (int)Math.Round(ClientSize.Height / _scale));
            bool compact = ClientSize.Width < UiDrawing.Px(792, _scale);
            int width = UiDrawing.Px(compact ? 64 : 192, _scale);
            int height = ClientSize.Height;
            _sidebar.Size = new Size(width, height);
            _brandLogo.Left = UiDrawing.Px(compact ? 20 : 22, _scale);
            _brandTitle.Visible = _sidebarStatus.Visible = !compact;
            _sidebarStatus.Top = height - UiDrawing.Px(152, _scale);
            _footer.Top = height - UiDrawing.Px(113, _scale);
            _footer.Width = width - 2 * _footer.Left;
            foreach (ActionBtn button in _tabs) FitNavigation(button, compact);
            foreach (ActionBtn button in _footer.Controls) FitNavigation(button, compact);
            _divider.SetBounds(width, 0, _divider.Width, height);
            _page.SetBounds(_divider.Right, 0, ClientSize.Width - _divider.Right, height);
            LayoutPage();
        }

        private void FitNavigation(ActionBtn button, bool compact)
        {
            if (button.Width == _footer.Width) return;
            button.Width = _footer.Width;
            button.SetIcon(button.Icon, compact ? button.Text : null);
        }

        private void LayoutPage()
        {
            if (_page.Controls.Count == 0) return;
            int width = Math.Min(_page.Width, UiDrawing.Px(1056, _scale));
            _page.Controls[0].SetBounds((_page.Width - width) / 2, 0, width, _page.Height);
        }

        public void RefreshStatus()
        {
            ThemePalette p = Pal;
            string status = _pauseStatus == null ? null : _pauseStatus();
            if (status != null)
            {
                _sidebarStatus.ForeColor = p.Dot;
                _sidebarStatus.Text = status;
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

            _footer.BackColor = p.Border;
            _footer.Invalidate(true);

            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].Selected = i == _section;
                _tabs[i].Invalidate();
            }

            _appStatusTimer.Stop();
            _appStatusUpdaters.Clear();
            _soundStatusUpdaters.Clear();

            _page.SuspendLayout();
            while (_page.Controls.Count > 0) _page.Controls[0].Dispose();

            Panel content = new Panel { Size = new Size(599, 520), BackColor = p.Bg };
            Panel viewport = new Panel
            {
                Bounds = new Rectangle(28, 82, 546, 418),
                AutoScroll = true,
                BackColor = p.Bg
            };
            ScrollRail.Attach(content, viewport);
            // Keep horizontal anchors independent of the native scroll range.
            Panel list = new Panel { Width = 528, BackColor = p.Bg };

            if (_section == 0) Alarms(content, list);
            else if (_section == 1) Apps(content, list);
            else if (_section == 2) Sounds(content, list);
            else Settings(content, list);

            if (_section == 1 && _appStatusUpdaters.Count > 0) _appStatusTimer.Start();

            foreach (Control child in content.Controls)
                if (child is ActionBtn) child.Anchor = RightEdge;
            list.Height = list.Controls.Cast<Control>().Max(c => c.Bottom);
            viewport.Controls.Add(list);
            if (Math.Abs(_scale - 1f) > 0.001f) content.Scale(new SizeF(_scale, _scale));
            Panel clip = (Panel)viewport.Parent;
            clip.SizeChanged += delegate { list.Width = clip.Width; };
            list.Width = clip.Width;
            _page.Controls.Add(content);
            LayoutPage();
            _page.ResumeLayout(true);
        }

        private static Panel Row(Panel list, int height)
        {
            Panel row = new Panel
            {
                Bounds = new Rectangle(0, list.Controls.Count * height, 522, height),
                Anchor = Stretch,
                BackColor = Pal.Bg
            };
            row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Pal.Border });
            list.Controls.Add(row);
            return row;
        }

        private void Alarms(Panel content, Panel list)
        {
            bool needsApp = _config.RegisteredApps.Count == 0;
            Caption(content, "アラーム", 28, 22, 112, 40, Heading);
            Label count = Caption(content, needsApp ? "" :
                _config.Alarms.Count(a => a.Enabled) + " 件がオン", 148, 26, 240, 32);
            if (needsApp)
                ActionButton(content, "対象アプリを登録", 380, 24, 170, delegate { _tabs[1].PerformClick(); }, true, icon: Symbol.Add);
            else
                IconButton(content, "アラームを追加", Symbol.Add, 510, 22, delegate { Edit(new AlarmItem()); }, true);

            if (_config.Alarms.Count == 0)
            {
                Dial(list, 216, 58);
                Caption(list, needsApp ? "作業中だけ、時刻をお知らせ" : "最初のアラームを設定しましょう",
                    0, 174, 528, 38, Heading).TextAlign = ContentAlignment.MiddleCenter;
                Caption(list, needsApp ? "まずは、作業に使うアプリを選んでください。" :
                    "登録したアプリが起動しているときだけ鳴ります。", 0, 218, 528, 30).TextAlign = ContentAlignment.MiddleCenter;
                foreach (Control child in list.Controls)
                    child.Anchor = child is Label ? Stretch : AnchorStyles.Top;
                return;
            }

            foreach (AlarmItem alarm in _config.Alarms.OrderBy(a => a.Hour).ThenBy(a => a.Minute))
            {
                Panel row = Row(list, 80);
                Label clock = Caption(row, string.Format("{0:00}:{1:00}", alarm.Hour, alarm.Minute),
                    0, 4, 104, row.Height - 8, Clock, alarm.Enabled ? Pal.Ink : Pal.Muted);
                string target = RunningAppPickerForm.Summary(alarm.GetTargets());
                Caption(row, alarm.GetDaysText() + "　" + target, 108, 14, 292, 24, Body).Anchor = Stretch;
                string soundInfo = SoundHelper.GetDisplayLabel(_config, alarm.SoundType, alarm.SoundValue);
                if (alarm.Volume >= 0) soundInfo += " (" + alarm.Volume + "%)";
                if (alarm.PlaybackMode == "Manual") soundInfo = "停止までループ　" + soundInfo;
                if (alarm.PlaybackMode == "Timed") soundInfo = alarm.CardSeconds + "秒ループ　" + soundInfo;
                Label info = Caption(row, soundInfo + (string.IsNullOrWhiteSpace(alarm.Label) ? "" : "　" + alarm.Label),
                    108, 42, 292, 24, Small, Pal.Muted);
                TrackSound(info, alarm.SoundType, alarm.SoundValue);
                info.Anchor = Stretch;

                ToggleSwitch(row, 414, (row.Height - 32) / 2, alarm.Enabled, clock.Text + " のアラーム", delegate(bool on)
                {
                    alarm.Enabled = on;
                    clock.ForeColor = on ? Pal.Ink : Pal.Muted;
                    int enabledCount = _config.Alarms.Count(a => a.Enabled);
                    if (!needsApp) count.Text = enabledCount + " 件がオン";
                    RefreshStatus();
                    if (_onSave != null) _onSave();
                }).Anchor = RightEdge;

                ContextMenuStrip menu = new ContextMenuStrip { ShowImageMargin = false, Font = Body };
                menu.Items.Add("編集", null, delegate { Edit(alarm); }).Tag = Symbol.Edit;
                menu.Items.Add("複製", null, delegate { Edit(alarm.Duplicate()); }).Tag = Symbol.Copy;
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("削除", null, delegate
                {
                    if (!Confirm("このアラームを削除しますか？")) return;
                    _config.Alarms.Remove(alarm);
                    SaveAndRefresh();
                }).Tag = Symbol.Delete;
                StyleMenu(menu, 136);
                Control more = new Control
                {
                    Bounds = new Rectangle(476, (row.Height - 36) / 2, 44, 36),
                    Anchor = RightEdge,
                    Cursor = Cursors.Hand,
                    AccessibleName = clock.Text + " のアラームの操作",
                    AccessibleRole = AccessibleRole.ButtonMenu,
                    ContextMenuStrip = menu,
                    TabStop = true
                };
                more.Paint += delegate(object sender, PaintEventArgs e)
                {
                    bool active = more.Focused || more.ClientRectangle.Contains(more.PointToClient(Cursor.Position));
                    int size = more.Height * 2 / 3;
                    UiDrawing.Draw(e.Graphics, Symbol.More, new Rectangle((more.Width - size) / 2,
                        (more.Height - size) / 2, size, size), active ? Pal.AccentText : Pal.Ink);
                };
                more.MouseEnter += delegate { more.Invalidate(); };
                more.MouseLeave += delegate { more.Invalidate(); };
                more.GotFocus += delegate { more.Invalidate(); };
                more.LostFocus += delegate { more.Invalidate(); };
                Action showMenu = delegate
                {
                    menu.Show(more, new Point(more.Width, more.Height), ToolStripDropDownDirection.BelowLeft);
                };
                more.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) showMenu(); };
                more.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space) return;
                    e.SuppressKeyPress = true;
                    showMenu();
                };
                more.Disposed += delegate { menu.Dispose(); };
                row.Controls.Add(more);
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
            Caption(content, "対象アプリ", 28, 22, 144, 40, Heading);
            ActionButton(content, "ファイルから追加", 182, 24, 156, AddAppFromExe, icon: Symbol.Folder);
            ActionButton(content, "起動中のアプリから追加", 346, 24, 204, AddAppFromRunning, true, icon: Symbol.Add);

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

                Caption(row, appName, 24, 10, 326, 40, Body).Anchor = Stretch;
                Label stateLabel = Caption(row, isRunning ? "起動中" : "未起動", 356, 10, 108, 40,
                    Small, isRunning ? Pal.AccentText : Pal.Muted);
                stateLabel.TextAlign = ContentAlignment.MiddleRight;
                stateLabel.Anchor = RightEdge;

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

                IconButton(row, appName + " を削除", Symbol.Delete, 480, 12, delegate
                {
                    if (Confirm(appName + " を削除しますか？\nこのアプリ専用のアラームは「登録アプリのいずれか」に変わります。"))
                        RemoveApp(appName);
                }).Anchor = RightEdge;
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
            Caption(content, "サウンド", 28, 22, 160, 40, Heading);
            IconButton(content, "音声を追加", Symbol.Add, 510, 22, AddRegisteredWav, true);

            // Section 1: Volume
            Caption(list, "全体音量", 2, 0, 200, 26, SubHeading);
            Panel volCard = new Panel
            {
                Bounds = new Rectangle(2, 36, 518, 64),
                Anchor = Stretch,
                BackColor = p.CardBg
            };
            Soften(volCard);
            VolumeControl globalVol = new VolumeControl(_config.Volume, 390, p.CardBg)
            {
                Location = new Point(16, 16), Anchor = Stretch
            };
            globalVol.ValueChanged += delegate(int v) { _config.Volume = v; };
            globalVol.ValueCommitted += delegate(int v)
            {
                _config.Volume = v;
                if (_onSave != null) _onSave();
            };
            volCard.Controls.Add(globalVol);
            PreviewButton(volCard, 414, 14,
                done => SoundHelper.TestSound("Preset", Chimes.Default, _config.Volume, done)).Anchor = RightEdge;
            list.Controls.Add(volCard);

            // Section 2: Sound sources
            Caption(list, "音源", 2, 120, 200, 26, SubHeading);

            int rowY = 152;
            foreach (var preset in Chimes.Presets)
            {
                Panel row = new Panel { Bounds = new Rectangle(2, rowY, 518, 64), BackColor = p.Bg };
                row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = p.Border });
                row.Anchor = Stretch;
                Caption(row, preset.Name, 4, 16, 408, 32, BodyBold, p.Ink).Anchor = Stretch;
                PreviewButton(row, 426, 14, done => SoundHelper.TestSound("Preset", preset.Key, _config.Volume, done)).Anchor = RightEdge;
                list.Controls.Add(row);
                rowY += row.Height;
            }

            foreach (SoundItem sound in _config.RegisteredSounds)
            {
                Panel row = new Panel { Bounds = new Rectangle(2, rowY, 518, 64), BackColor = p.Bg };
                row.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = p.Border });
                Label name = Caption(row, sound.Name, 4, 8, 322, 24, Body);
                row.Anchor = name.Anchor = Stretch;
                Caption(row, sound.FilePath, 4, 32, 322, 24, Small, p.Muted).Anchor = Stretch;
                Button preview = PreviewButton(row, 338, 14, done => SoundHelper.TestSound("Wav", sound.FilePath, _config.Volume, done));
                TrackSound(name, "Wav", sound.FilePath, preview);
                preview.Anchor = RightEdge;
                IconButton(row, "再設定", Symbol.Folder, 434, 14, delegate { RelinkSound(sound); }).Anchor = RightEdge;
                IconButton(row, sound.Name + " を削除", Symbol.Delete, 478, 14, delegate
                {
                    if (!Confirm(sound.Name + " を削除しますか？\nこの音を使っているアラームは「デフォルト」に戻ります。")) return;
                    RemoveSound(sound);
                }).Anchor = RightEdge;
                list.Controls.Add(row);
                rowY += 64;
            }
        }

        private static Panel SettingRow(Panel list, int y, Symbol icon, string title, int labelWidth = 158)
        {
            Panel row = new Panel { Bounds = new Rectangle(2, y, 518, 60), BackColor = Pal.CardBg };
            row.Anchor = Stretch;
            Soften(row, 8);
            row.Paint += delegate(object sender, PaintEventArgs e)
            {
                float scale = row.Height / 60f;
                int size = UiDrawing.Px(UiDrawing.IconSize, scale);
                UiDrawing.Draw(e.Graphics, icon, new Rectangle(UiDrawing.Px(16, scale),
                    (row.Height - size) / 2, size, size), Pal.Ink);
            };
            Caption(row, title, 44, 14, labelWidth, 32, BodyBold, Pal.Ink);
            list.Controls.Add(row);
            return row;
        }

        private void ShowTestCard()
        {
            if (_testCard != null) _testCard.Close();
            DateTime now = DateTime.Now;
            var sample = new AlarmItem { Hour = now.Hour, Minute = now.Minute, Label = "通知カードのテスト" };
            _testCard = new AlertForm(sample, Icon, _config, silent: true);
            _testCard.FormClosed += delegate { _testCard = null; };
            _testCard.Show();
        }

        private void Settings(Panel content, Panel list)
        {
            ThemePalette p = Pal;
            Caption(content, "設定", 28, 22, 160, 40, Heading);

            // Section 1: Theme
            Caption(list, "外観テーマ", 2, 4, 300, 28, SubHeading);

            string[] modes = { "System", "Light", "Dark" };
            string[] titles = { "システム設定", "ライト", "ダーク" };

            Panel[] themes = new Panel[modes.Length];
            for (int i = 0; i < modes.Length; i++)
            {
                string mode = modes[i];
                string title = titles[i];
                bool selected = string.Equals(_config.ThemeMode, mode, StringComparison.OrdinalIgnoreCase);

                Panel card = new Panel
                {
                    Bounds = new Rectangle(2 + i * 174, 40, 170, 60),
                    BackColor = selected ? p.NavActiveBg : p.CardBg,
                    Cursor = Cursors.Hand
                };
                themes[i] = card;
                card.SizeChanged += delegate { card.Invalidate(); };
                card.Paint += delegate(object sender, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    PaintCorners(card, g, selected ? p.Accent : Color.Empty, 8);
                    Symbol icon = mode == "System" ? Symbol.Monitor : mode == "Light" ? Symbol.Sun : Symbol.Moon;
                    float scale = card.Height / 60f;
                    int side = UiDrawing.Px(UiDrawing.IconSize, scale);
                    int inset = UiDrawing.Px(UiDrawing.Inset, scale);
                    UiDrawing.Draw(g, icon, new Rectangle(inset, (card.Height - side) / 2, side, side), selected ? p.AccentText : p.Ink);

                    if (selected)
                    {
                        int d = UiDrawing.Px(16, scale);
                        Rectangle badge = new Rectangle(card.Width - inset - d, (card.Height - d) / 2, d, d);
                        using (Brush ab = new SolidBrush(p.Accent)) g.FillEllipse(ab, badge);
                        badge.Inflate(-d / 8, -d / 8);
                        UiDrawing.Draw(g, Symbol.Check, badge, Color.White);
                    }
                };

                Action selectMode = delegate
                {
                    if (string.Equals(_config.ThemeMode, mode, StringComparison.OrdinalIgnoreCase)) return;
                    _config.ThemeMode = mode;
                    Theme.Mode = mode;
                    SaveAndRefresh();
                };

                Label lTitle = Caption(card, title, 38, 14, 102, 32, BodyBold, selected ? p.AccentText : p.Ink);
                lTitle.Cursor = Cursors.Hand;
                card.Click += delegate { selectMode(); };
                lTitle.Click += delegate { selectMode(); };
                list.Controls.Add(card);
            }
            Panel timeRow = SettingRow(list, 156, Symbol.Clock, "表示時間");
            timeRow.SizeChanged += delegate
            {
                int gap = UiDrawing.Px(4, timeRow.Height / 60f);
                int span = timeRow.Width + gap;
                for (int i = 0; i < themes.Length; i++)
                {
                    int x = span * i / themes.Length;
                    themes[i].SetBounds(timeRow.Left + x, themes[i].Top,
                        span * (i + 1) / themes.Length - x - gap, themes[i].Height);
                }
            };

            Caption(list, "通知カード", 2, 114, 300, 28, SubHeading);
            ActionButton(list, "テスト表示", 396, 110, 124, ShowTestCard, icon: Symbol.Position).Anchor = RightEdge;
            Panel audioRow = SettingRow(list, 220, Symbol.Sound, "自動消去時のサウンド");
            Panel screenRow = SettingRow(list, 284, Symbol.Monitor, "表示モニター");
            Panel positionRow = SettingRow(list, 348, Symbol.Position, "表示位置");
            var duration = ThemedComboBox(timeRow, 206, 14, 184);
            duration.Items.AddRange(new[] { "音源の長さに合わせる", "時間を指定する" });
            duration.SelectedIndex = _config.UseFixedCardDuration ? 1 : 0;

            SecondsStepper secondsBox = new SecondsStepper(_config.CardSeconds, 76, 32)
            {
                Location = new Point(398, 14)
            };
            secondsBox.ValueChanged += delegate(int value)
            {
                if (_config.CardSeconds != value)
                {
                    _config.CardSeconds = value;
                    if (_onSave != null) _onSave();
                }
            };
            timeRow.Controls.Add(secondsBox);

            Label unit = Caption(timeRow, "秒", 478, 14, 24, 32, Body);
            Label automatic = Caption(audioRow, "最後まで再生", 216, 14, 286, 32, Body, p.Muted);
            var soundEnd = ThemedComboBox(audioRow, 206, 14, 296);
            duration.Anchor = secondsBox.Anchor = unit.Anchor = automatic.Anchor = soundEnd.Anchor = RightEdge;
            soundEnd.Items.AddRange(new[] { "再生を停止", "最後まで再生" });
            soundEnd.SelectedIndex = _config.ContinueSoundAfterCard ? 1 : 0;
            Action showDurationOptions = delegate
            {
                bool timed = duration.SelectedIndex == 1;
                automatic.Visible = !timed;
                secondsBox.Visible = unit.Visible = soundEnd.Visible = timed;
                duration.Width = timed ? secondsBox.Left - UiDrawing.Px(8, timeRow.Height / 60f) - duration.Left : soundEnd.Width;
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

            var monitorBox = ThemedComboBox(screenRow, 206, 14, 296);
            monitorBox.Anchor = RightEdge;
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

            var cornerBox = ThemedComboBox(positionRow, 206, 14, 296);
            cornerBox.Anchor = RightEdge;
            cornerBox.Items.AddRange(new[] { "右下", "左下", "右上", "左上" });
            cornerBox.SelectedIndex = Array.IndexOf(AppConfig.AlertCorners, _config.AlertCorner);
            cornerBox.SelectedIndexChanged += delegate
            {
                if (cornerBox.SelectedIndex < 0) return;
                _config.AlertCorner = AppConfig.AlertCorners[cornerBox.SelectedIndex];
                if (_onSave != null) _onSave();
            };

            Caption(list, "スタートアップ", 2, 428, 300, 28, SubHeading);
            Panel startCard = SettingRow(list, 464, Symbol.Power, "Windows 起動時に自動起動する", 396);
            ToggleSwitch(startCard, 448, 14, ConfigStore.IsStartupEnabled(),
                "Windows 起動時に自動起動する", delegate(bool enabled)
                {
                    ConfigStore.SetStartup(enabled);
                }).Anchor = RightEdge;

            // Divider & About
            list.Controls.Add(new Panel { Bounds = new Rectangle(2, 544, 518, 1), BackColor = p.Border, Anchor = Stretch });
            Version ver = typeof(Program).Assembly.GetName().Version;
            Caption(list, "ProcBell v" + ver.ToString(3), 2, 556, 518, 24, Small, p.Muted);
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

            float scale = Height / 32f;
            float pad = 10f * scale;
            float trackW = Math.Max(1f, Width - pad * 2);
            float cy = Height / 2f;
            float knobX = pad + trackW * (_value / 100f);

            float r = 8.5f * scale;
            Color activeColor = Enabled ? p.Accent : p.ToggleOff;
            Color trackColor = Enabled ? p.ToggleOff : p.Border;

            using (Pen bgTrack = new Pen(trackColor, 6f * scale))
            {
                bgTrack.StartCap = bgTrack.EndCap = LineCap.Round;
                g.DrawLine(bgTrack, pad, cy, pad + trackW, cy);
            }
            if (_value > 0)
            {
                using (Pen activeTrack = new Pen(activeColor, 6f * scale))
                {
                    activeTrack.StartCap = activeTrack.EndCap = LineCap.Round;
                    g.DrawLine(activeTrack, pad, cy, knobX, cy);
                }
            }

            using (Brush knobFill = new SolidBrush(Enabled ? Color.White : p.Surface))
            using (Pen ring = new Pen(activeColor, 2f * scale))
            {
                g.FillEllipse(knobFill, knobX - r, cy - r, r * 2, r * 2);
                g.DrawEllipse(ring, knobX - r, cy - r, r * 2, r * 2);
            }
        }

        private void SetFromX(int x)
        {
            float pad = 10f * Height / 32f;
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
            int gap = UiDrawing.Gap;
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
                BellWindow.PaintCorners(_boxFrame, e.Graphics, Theme.Current.Border);
            };

            _numBox = new TextBox
            {
                Text = Math.Max(0, Math.Min(100, initial)).ToString(),
                BorderStyle = BorderStyle.None,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Font = BellWindow.Body,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 3,
                Bounds = new Rectangle(6, 5, boxW - 12, 20)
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
            BellWindow.CenterInput(_boxFrame, _numBox);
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
            _slider.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            _boxFrame.Anchor = _pctLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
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

        public TimeStepper(int hour, int minute, Font clockFont)
        {
            Hour = Math.Max(0, Math.Min(23, hour));
            Minute = Math.Max(0, Math.Min(59, minute));
            ThemePalette p = Theme.Current;
            BackColor = p.InputBg;
            Size = new Size(194, 86);

            Paint += delegate(object sender, PaintEventArgs e)
            {
                BellWindow.PaintCorners(this, e.Graphics, Theme.Current.Border, 10);
                float d = Width / 48f;
                using (Brush brush = new SolidBrush(Theme.Current.Muted))
                {
                    e.Graphics.FillEllipse(brush, (Width - d) / 2, Height / 2f - 2 * d, d, d);
                    e.Graphics.FillEllipse(brush, (Width - d) / 2, Height / 2f + d, d, d);
                }
            };

            _hourBox = BuildColumn(8, clockFont, true);
            _minuteBox = BuildColumn(108, clockFont, false);
            UpdateBoxes();
            _hourBox.Select(0, 0);
        }

        private TextBox BuildColumn(int x, Font clockFont, bool isHour)
        {
            ThemePalette p = Theme.Current;
            Button up = StepBtn(x, isHour, true);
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
            Button down = StepBtn(x, isHour, false);
            BellWindow.CenterInput(this, val);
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

        private Button StepBtn(int x, bool isHour, bool up)
        {
            ThemePalette p = Theme.Current;
            BellWindow.FlatBtn b = new BellWindow.FlatBtn
            {
                AccessibleName = (isHour ? "時" : "分") + (up ? "を増やす" : "を減らす"),
                Bounds = new Rectangle(x, up ? 3 : 64, 78, 19),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabStop = false,
                BackColor = p.InputBg,
                ForeColor = p.Muted
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = p.InputBg;
            b.FlatAppearance.MouseDownBackColor = p.InputBg;
            b.MouseEnter += delegate { b.Invalidate(); };
            b.MouseLeave += delegate { b.Invalidate(); };
            b.Paint += delegate(object sender, PaintEventArgs e)
            {
                ThemePalette palette = Theme.Current;
                bool hot = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int h = b.ClientSize.Height;
                int w = h * 2;
                g.TranslateTransform((b.ClientSize.Width - w) / 2f, 0);
                if (hot)
                {
                    using (GraphicsPath path = BellWindow.RoundedBox(w - 1, h - 1, (h - 1) / 2))
                    using (Brush fill = new SolidBrush(b.Capture ? palette.NavActiveBg : palette.SurfaceHover))
                        g.FillPath(fill, path);
                }
                g.TranslateTransform((w - 1) / 2f, (h - 1) / 2f);
                g.RotateTransform(up ? -90 : 90);
                int side = h / 2 * 2;
                UiDrawing.Draw(g, Symbol.Chevron, new Rectangle(-side / 2, -side / 2, side, side),
                    hot ? palette.AccentText : palette.Muted);
            };
            b.Click += delegate { Step(isHour, up ? 1 : -1); };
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
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 4,
                AccessibleName = "通知カードの表示秒数",
                Bounds = new Rectangle(4, Math.Max(4, (height - 20) / 2), btnX - 8, 20)
            };
            _up = MakeStepButton(new Rectangle(btnX, 2, btnW - 4, halfH - 1), "表示秒数を増やす", true);
            _down = MakeStepButton(new Rectangle(btnX, 1 + halfH, btnW - 4, height - 3 - halfH), "表示秒数を減らす", false);

            Paint += delegate(object sender, PaintEventArgs e)
            {
                ThemePalette cur = Theme.Current;
                using (Pen border = new Pen(cur.Border, 1))
                {
                    BellWindow.PaintCorners(this, e.Graphics, cur.Border);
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

            BellWindow.CenterInput(this, _input);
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
        private sealed class DayButton : CheckBox
        {
            public DayButton()
            {
                Appearance = Appearance.Button;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Cursor = Cursors.Hand;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                ThemePalette p = Theme.Current;
                bool hot = ClientRectangle.Contains(PointToClient(Cursor.Position));
                Color fill = Checked ? (hot ? p.AccentHover : p.Accent) : (hot ? p.SurfaceHover : p.Surface);
                Graphics g = e.Graphics;
                g.Clear(Parent.BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                Rectangle circle = new Rectangle(1, 1, Width - 2, Height - 2);
                using (Brush b = new SolidBrush(fill)) g.FillEllipse(b, circle);
                if (Focused && ShowFocusCues)
                    using (Pen pen = new Pen(p.Ink)) g.DrawEllipse(pen, circle);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, Checked ? Color.White : p.Ink,
                    UiDrawing.LabelFlags | TextFormatFlags.HorizontalCenter);
            }
        }

        public AlarmEditForm(AlarmItem alarm, AppConfig config) : base("アラームの設定", 492, 662)
        {
            ThemePalette p = Pal;
            MinimizeBox = false;
            ShowIcon = false;

            Caption(this, "時刻", 26, 18, 88, 86);
            TimeStepper time = new TimeStepper(alarm.Hour, alarm.Minute, Clock);
            time.Location = new Point(120, 18);
            Controls.Add(time);

            Caption(this, "繰り返し", 26, 120, 92, 42);
            CheckBox[] days = new CheckBox[7];
            for (int i = 0; i < days.Length; i++)
            {
                CheckBox day = new DayButton
                {
                    Text = "日月火水木金土"[i].ToString(),
                    Checked = alarm.Days[i],
                    Bounds = new Rectangle(120 + i * (42 + UiDrawing.Gap), 120, 42, 42)
                };
                Controls.Add(day);
                days[i] = day;
            }

            Caption(this, "対象アプリ", 26, 182, 90, 36);
            string[] targets = alarm.GetTargets();
            Label target = Caption(this, RunningAppPickerForm.Summary(targets), 120, 182, 240, 36, Body);
            ActionButton(this, "選択", 368, 182, 94, delegate
            {
                using (var picker = new RunningAppPickerForm(config.RegisteredApps, null, targets))
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    targets = picker.SelectedProcesses;
                    target.Text = RunningAppPickerForm.Summary(targets);
                }
            }, icon: Symbol.List);

            Caption(this, "メッセージ", 26, 236, 94, 34);
            TextBox memo = ThemedTextBox(this, alarm.Label, 120, 236, 342);

            Caption(this, "サウンド", 26, 290, 90, 34);
            var sound = ThemedComboBox(this, 120, 290, 342);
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

            Button preview = PreviewButton(this, 120, 336, done => SoundHelper.TestSound(type(), value(), effectiveVolume(), done));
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
            ActionButton(this, "音声ファイルを選択", 290, 336, 172, delegate
            {
                using (OpenFileDialog dialog = new OpenFileDialog { Filter = SoundHelper.FileFilter })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    string path = dialog.FileName;
                    sound.SelectedIndex = sound.Items.Add(new SoundItem(Path.GetFileNameWithoutExtension(path), path));
                }
            }, icon: Symbol.Folder);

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

            Caption(this, "再生方法", 26, 476, 90, 32);
            var playback = ThemedComboBox(this, 120, 476, 342);
            playback.Items.AddRange(new[] { "1回だけ", "指定時間ループ", "停止するまでループ" });
            playback.SelectedIndex = alarm.PlaybackMode == "Manual" ? 2 : alarm.PlaybackMode == "Timed" ? 1 : 0;
            Label cardLabel = Caption(this, "通知カード", 26, 518, 90, 32);
            var cardMode = ThemedComboBox(this, 120, 518, 342);
            cardMode.Items.AddRange(new[]
            {
                "全体設定に合わせる",
                "音源の長さに合わせる",
                "時間を指定する"
            });
            bool isCardAuto = string.Equals(alarm.CardMode, "Auto", StringComparison.OrdinalIgnoreCase);
            bool isCardFixed = string.Equals(alarm.CardMode, "Fixed", StringComparison.OrdinalIgnoreCase);
            cardMode.SelectedIndex = isCardAuto ? 1 : (isCardFixed ? 2 : 0);

            int initialCardSec = isCardFixed || playback.SelectedIndex == 1 ? alarm.CardSeconds : config.CardSeconds;
            bool initialContinue = isCardFixed ? alarm.ContinueSoundAfterCard : config.ContinueSoundAfterCard;

            SecondsStepper cardSeconds = new SecondsStepper(initialCardSec, 90, 32)
            {
                Location = new Point(120, 560)
            };
            Controls.Add(cardSeconds);
            Label cardUnit = Caption(this, "秒", 216, 560, 24, 32, Body);
            var cardSoundEnd = ThemedComboBox(this, 244, 560, 218);
            cardSoundEnd.Items.AddRange(new[] { "再生を停止", "最後まで再生" });
            cardSoundEnd.SelectedIndex = initialContinue ? 1 : 0;

            Label cardHint = Caption(this, "停止するまで表示", 120, 518, 342, 32, Body, p.Muted);
            Action syncCardState = delegate
            {
                bool timedLoop = playback.SelectedIndex == 1;
                bool fixedCard = playback.SelectedIndex == 0 && cardMode.SelectedIndex == 2;
                cardLabel.Text = timedLoop ? "再生時間" : "通知カード";
                cardMode.Visible = playback.SelectedIndex == 0;
                cardHint.Visible = playback.SelectedIndex == 2;
                cardSeconds.Top = cardUnit.Top = timedLoop ? cardMode.Top : cardSoundEnd.Top;
                cardSeconds.Visible = cardUnit.Visible = timedLoop || fixedCard;
                cardSoundEnd.Visible = fixedCard;
            };
            playback.SelectedIndexChanged += delegate { syncCardState(); };
            cardMode.SelectedIndexChanged += delegate { syncCardState(); };
            syncCardState();

            CancelButton = ActionButton(this, "キャンセル", 198, 606, 128, Close, icon: Symbol.Close);
            AcceptButton = ActionButton(this, "保存", 334, 606, 128, delegate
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
                alarm.PlaybackMode = playback.SelectedIndex == 2 ? "Manual" : playback.SelectedIndex == 1 ? "Timed" : "Once";
                alarm.CardMode = cardMode.SelectedIndex == 1 ? "Auto" : (cardMode.SelectedIndex == 2 ? "Fixed" : "Default");
                if (cardMode.SelectedIndex == 2 || playback.SelectedIndex == 1)
                {
                    alarm.CardSeconds = cardSeconds.Value;
                    alarm.ContinueSoundAfterCard = cardSoundEnd.SelectedIndex == 1;
                }
                if (alarm.SoundType == "Wav" && !config.RegisteredSounds.Any(s =>
                    string.Equals(s.FilePath, alarm.SoundValue, StringComparison.OrdinalIgnoreCase)))
                    config.RegisteredSounds.Add((SoundItem)sound.SelectedItem);
                DialogResult = DialogResult.OK;
            }, true, icon: Symbol.Check);

            FormClosed += delegate { SoundHelper.StopPreview(); };
            ResumeLayout(true);
        }

        protected override void OnLoad(EventArgs e)
        {
            // On short displays scroll the fields, keeping Save and Cancel in view.
            Rectangle work = Screen.FromControl(Owner ?? this).WorkingArea;
            Control save = (Control)AcceptButton, cancel = (Control)CancelButton;
            int gap = save.Height / 2;
            int available = work.Height - (Height - ClientSize.Height) - gap;
            if (save.Bottom + gap > available)
            {
                SuspendLayout();
                ClientSize = new Size(ClientSize.Width, available);
                save.Top = cancel.Top = available - gap - save.Height;
                var fields = new Panel
                {
                    Size = new Size(ClientSize.Width, save.Top - gap / 2),
                    AutoScroll = true, BackColor = BackColor, TabIndex = 0
                };
                foreach (Control child in Controls.Cast<Control>().ToArray())
                    if (child != save && child != cancel) fields.Controls.Add(child);
                ScrollRail.Attach(this, fields);
                cancel.TabIndex = 1;
                save.TabIndex = 2;
                ResumeLayout(true);
                Top = work.Top + (work.Height - Height) / 2;
            }
            base.OnLoad(e);
        }
    }

    internal sealed class RunningAppPickerForm : BellWindow
    {
        private sealed class AppList : ListBox
        {
            protected override void WndProc(ref Message m)
            {
                // The native multi-select list maps blank space to the last item.
                const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONDBLCLK = 0x203;
                if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
                {
                    Point point = new Point(m.LParam.ToInt32());
                    int index = IndexFromPoint(point);
                    if (index < 0 || !GetItemRectangle(index).Contains(point)) return;
                }
                base.WndProc(ref m);
            }
        }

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

            const int visibleRows = 9;
            const int rowHeight = 32;
            Panel frame = new Panel
            {
                Bounds = new Rectangle(20, 46, 460, visibleRows * rowHeight + 10),
                BackColor = p.InputBg
            };
            frame.Paint += delegate(object sender, PaintEventArgs e)
            {
                PaintCorners(frame, e.Graphics, Pal.Border, 10);
            };

            ListBox lb = new AppList
            {
                SelectionMode = SelectionMode.MultiSimple,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = rowHeight,
                Font = Body,
                BackColor = p.InputBg,
                ForeColor = p.Ink,
                Bounds = new Rectangle(5, 5, 450, visibleRows * rowHeight),
                IntegralHeight = false
            };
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
                float scale = e.Bounds.Height / 32f;
                int side = UiDrawing.Px(UiDrawing.IconSize, scale);
                UiDrawing.Draw(e.Graphics, sel ? Symbol.SelectedCircle : Symbol.Circle,
                    new Rectangle(e.Bounds.X + UiDrawing.Px(8, scale), e.Bounds.Y + (e.Bounds.Height - side) / 2, side, side),
                    sel ? cur.AccentText : cur.Muted);
                TextRenderer.DrawText(e.Graphics, k, BodyBold,
                    new Rectangle(e.Bounds.X + UiDrawing.Px(34, scale), e.Bounds.Y,
                        editing ? e.Bounds.Width - UiDrawing.Px(44, scale) : UiDrawing.Px(150, scale), e.Bounds.Height),
                    sel ? (cur.IsDark ? Color.White : cur.AccentText) : cur.Ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (!editing) TextRenderer.DrawText(e.Graphics, map[k], Small,
                    new Rectangle(e.Bounds.X + UiDrawing.Px(190, scale), e.Bounds.Y,
                        e.Bounds.Width - UiDrawing.Px(200, scale), e.Bounds.Height),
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
            if (keys.Count > visibleRows) ScrollRail.Attach(frame, lb);
            else frame.Controls.Add(lb);
            if (keys.Count == 0)
                Caption(frame, editing ? "登録済みのアプリがありません。" : "追加できるアプリがありません。",
                    12, 10, 430, 30).BringToFront();
            Controls.Add(frame);

            if (editing) ActionButton(this, "登録アプリのいずれか", 20, 354, 194, delegate
            {
                SelectedProcesses = new string[0];
                DialogResult = DialogResult.OK;
            });
            CancelButton = ActionButton(this, "キャンセル", 232, 354, 120, Close, icon: Symbol.Close);
            Button apply = ActionButton(this, editing ? "決定" : "追加", 360, 354, 120, delegate
            {
                if (lb.SelectedItems.Count == 0) return;
                SelectedProcesses = lb.SelectedItems.Cast<string>().ToArray();
                DialogResult = DialogResult.OK;
            }, true, icon: editing ? Symbol.Check : Symbol.Add);
            apply.Enabled = lb.SelectedItems.Count > 0;
            lb.SelectedIndexChanged += delegate { apply.Enabled = lb.SelectedItems.Count > 0; };
            AcceptButton = apply;

            // The scroll viewport finishes its DPI layout when the form loads.
            Load += delegate { lb.ItemHeight = lb.ClientSize.Height / visibleRows; };
            ResumeLayout(true);
        }
    }
}
