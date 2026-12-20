using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProcBell
{
    // Keep native keyboard, wheel and focus scrolling, but clip the system scrollbar
    // outside the viewport. The rail shares the control's actual scroll position.
    internal sealed class ScrollRail : Control
    {
        private readonly Func<int> _page, _total, _position;
        private readonly Action<int> _move;
        private int _grab;
        private bool _hot;

        private ScrollRail(Func<int> page, Func<int> total, Func<int> position, Action<int> move)
        {
            _page = page;
            _total = total;
            _position = position;
            _move = move;
            DoubleBuffered = true;
            TabStop = false;
            AccessibleRole = AccessibleRole.ScrollBar;
            AccessibleName = "縦スクロール";
            SetStyle(ControlStyles.Selectable, false);
        }

        internal static void Attach(Control parent, Panel page)
        {
            var rail = new ScrollRail(() => page.ClientSize.Height, () => page.DisplayRectangle.Height,
                () => -page.AutoScrollPosition.Y, value => page.AutoScrollPosition = new Point(0, value));
            page.Scroll += delegate { rail.Invalidate(); };
            page.Layout += delegate { rail.Invalidate(); };
            page.Paint += delegate { rail.Invalidate(); };
            rail.Mount(parent, page);
            page.Parent.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rail.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
        }

        internal static void Attach(Control parent, ListBox list)
        {
            var rail = new ScrollRail(() => list.ClientSize.Height / list.ItemHeight, () => list.Items.Count,
                () => list.TopIndex, value => list.TopIndex = value);
            list.SelectedIndexChanged += delegate { rail.Invalidate(); };
            list.KeyUp += delegate { rail.Invalidate(); };
            rail.Mount(parent, list);
        }

        private void Mount(Control parent, Control view)
        {
            Rectangle area = view.Bounds;
            var clip = new Panel { Bounds = new Rectangle(area.X, area.Y, area.Width - 18, area.Height) };
            Bounds = new Rectangle(clip.Right, area.Y, 18, area.Height);
            BackColor = clip.BackColor = view.BackColor;
            view.Location = Point.Empty;
            clip.Controls.Add(view);
            clip.Layout += delegate
            {
                view.Size = new Size(clip.Width + SystemInformation.VerticalScrollBarWidth, clip.Height);
            };
            view.MouseWheel += delegate { Invalidate(); };
            parent.Controls.Add(clip);
            parent.Controls.Add(this);
            clip.PerformLayout();
        }

        private int Range { get { return Math.Max(0, _total() - _page()); } }
        private int Length { get { return Math.Max(24, Height * _page() / Math.Max(1, _total())); } }
        private int Travel { get { return Math.Max(1, Height - Length); } }
        private int Offset { get { return (int)Math.Round(Travel * (double)_position() / Math.Max(1, Range)); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Range == 0) return;
            ThemePalette p = Theme.Current;
            int thickness = Math.Max(4, Width * (_hot || Capture ? 3 : 2) / 8);
            float x = Width / 2f, start = Offset + thickness / 2f;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(_hot || Capture ? p.Muted : p.ToggleOff, thickness))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                e.Graphics.DrawLine(pen, x, start, x, start + Length - thickness);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { _hot = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || Range == 0) return;
            _grab = e.Y >= Offset && e.Y < Offset + Length ? e.Y - Offset : Length / 2;
            Capture = true;
            OnMouseMove(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!Capture || e.Button != MouseButtons.Left) return;
            int y = Math.Max(0, Math.Min(Travel, e.Y - _grab));
            _move((int)Math.Round(y * (double)Range / Travel));
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e) { Capture = false; Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int delta = Math.Sign(e.Delta) * Math.Max(1, _page() / 6);
            _move(Math.Max(0, Math.Min(Range, _position() - delta)));
            Invalidate();
        }
    }

    internal enum Symbol
    {
        None, Add, Close, Check, Play, Pause, Stop, Folder, List, Edit, Copy, Delete,
        Monitor, Sun, Moon, Circle, SelectedCircle, Tray, Power, Clock, Window, Sound, Settings, More, Chevron, Position
    }

    internal static class UiDrawing
    {
        internal const int Gap = 8;
        internal const int Inset = 12;
        internal const int IconSize = 20;
        internal const int ButtonHeight = 36;
        internal const int AddSize = 40;
        internal const TextFormatFlags LabelFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

        internal static int Px(int value, float scale)
        {
            return (int)Math.Round(value * scale);
        }

        internal static void Draw(Graphics g, Symbol symbol, Rectangle bounds, Color color)
        {
            if (symbol == Symbol.None || bounds.Width < 1 || bounds.Height < 1) return;
            GraphicsState saved = g.Save();
            float scale = Math.Min(bounds.Width, bounds.Height) / 24f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TranslateTransform(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(-12, -12);
            using (Pen pen = new Pen(color, 2))
            using (Brush ink = new SolidBrush(color))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                switch (symbol)
                {
                    case Symbol.Add:
                        g.DrawLine(pen, 4, 12, 20, 12);
                        g.DrawLine(pen, 12, 4, 12, 20);
                        break;
                    case Symbol.Close:
                        g.DrawLine(pen, 5, 5, 19, 19);
                        g.DrawLine(pen, 19, 5, 5, 19);
                        break;
                    case Symbol.Check:
                        g.DrawLines(pen, new[] { new Point(3, 12), new Point(9, 18), new Point(21, 6) });
                        break;
                    case Symbol.Play:
                        g.FillPolygon(ink, new[] { new Point(7, 3), new Point(21, 12), new Point(7, 21) });
                        break;
                    case Symbol.Pause:
                        g.DrawLine(pen, 8, 5, 8, 19);
                        g.DrawLine(pen, 16, 5, 16, 19);
                        break;
                    case Symbol.Stop:
                        g.FillRectangle(ink, 5, 5, 14, 14);
                        break;
                    case Symbol.Folder:
                        g.DrawPolygon(pen, new[] { new Point(2, 4), new Point(9, 4), new Point(12, 7),
                            new Point(22, 7), new Point(22, 20), new Point(2, 20) });
                        g.DrawLine(pen, 2, 10, 22, 10);
                        break;
                    case Symbol.List:
                        for (int y = 5; y <= 19; y += 7)
                        {
                            g.FillEllipse(ink, 2, y - 1.5f, 3, 3);
                            g.DrawLine(pen, 9, y, 21, y);
                        }
                        break;
                    case Symbol.Edit:
                        g.DrawPolygon(pen, new[] { new Point(3, 21), new Point(4, 16), new Point(17, 3),
                            new Point(21, 7), new Point(8, 20) });
                        g.DrawLine(pen, 14, 6, 18, 10);
                        break;
                    case Symbol.Copy:
                        g.DrawRectangle(pen, 8, 8, 13, 13);
                        g.DrawLines(pen, new[] { new Point(5, 16), new Point(3, 16), new Point(3, 3),
                            new Point(16, 3), new Point(16, 5) });
                        break;
                    case Symbol.Delete:
                        g.DrawLine(pen, 3, 6, 21, 6);
                        g.DrawLine(pen, 9, 3, 15, 3);
                        g.DrawLines(pen, new[] { new Point(5, 6), new Point(6, 21), new Point(18, 21), new Point(19, 6) });
                        g.DrawLine(pen, 10, 10, 10, 17);
                        g.DrawLine(pen, 14, 10, 14, 17);
                        break;
                    case Symbol.Monitor:
                        g.DrawRectangle(pen, 2, 4, 20, 13);
                        g.DrawLine(pen, 12, 17, 12, 21);
                        g.DrawLine(pen, 8, 21, 16, 21);
                        break;
                    case Symbol.Sun:
                        g.DrawEllipse(pen, 7, 7, 10, 10);
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            float x = (float)Math.Cos(a), y = (float)Math.Sin(a);
                            g.DrawLine(pen, 12 + 8*x, 12 + 8*y, 12 + 10*x, 12 + 10*y);
                        }
                        break;
                    case Symbol.Moon:
                        g.DrawBezier(pen, 13, 3, 9, 11, 15, 16, 21, 15);
                        g.DrawBezier(pen, 21, 15, 17, 26, 3, 21, 3, 12);
                        g.DrawBezier(pen, 3, 12, 3, 7, 7, 3, 13, 3);
                        break;
                    case Symbol.Circle:
                    case Symbol.SelectedCircle:
                    case Symbol.Clock:
                        g.DrawEllipse(pen, 3, 3, 18, 18);
                        if (symbol == Symbol.SelectedCircle) g.FillEllipse(ink, 7, 7, 10, 10);
                        if (symbol == Symbol.Clock)
                            g.DrawLines(pen, new[] { new Point(12, 6), new Point(12, 12), new Point(16, 15) });
                        break;
                    case Symbol.Tray:
                        g.DrawLine(pen, 12, 3, 12, 14);
                        g.DrawLines(pen, new[] { new Point(7, 9), new Point(12, 14), new Point(17, 9) });
                        g.DrawLines(pen, new[] { new Point(3, 15), new Point(3, 20), new Point(21, 20), new Point(21, 15) });
                        break;
                    case Symbol.Power:
                        g.DrawArc(pen, 4, 5, 16, 16, -52, 284);
                        g.DrawLine(pen, 12, 3, 12, 12);
                        break;
                    case Symbol.Window:
                        g.DrawRectangle(pen, 2, 4, 20, 16);
                        g.DrawLine(pen, 2, 9, 22, 9);
                        break;
                    case Symbol.Sound:
                        g.DrawPolygon(pen, new[] { new Point(2, 9), new Point(6, 9), new Point(11, 5),
                            new Point(11, 19), new Point(6, 15), new Point(2, 15) });
                        g.DrawArc(pen, 9, 7, 8, 10, -45, 90);
                        g.DrawArc(pen, 7, 3, 15, 18, -45, 90);
                        break;
                    case Symbol.Settings:
                        g.DrawLine(pen, 2, 7, 5, 7);
                        g.DrawLine(pen, 11, 7, 22, 7);
                        g.DrawEllipse(pen, 5, 4, 6, 6);
                        g.DrawLine(pen, 2, 17, 13, 17);
                        g.DrawLine(pen, 19, 17, 22, 17);
                        g.DrawEllipse(pen, 13, 14, 6, 6);
                        break;
                    case Symbol.More:
                        for (int x = 4; x <= 20; x += 8) g.FillEllipse(ink, x - 2, 10, 4, 4);
                        break;
                    case Symbol.Chevron:
                        g.DrawLines(pen, new[] { new Point(9, 5), new Point(16, 12), new Point(9, 19) });
                        break;
                    case Symbol.Position:
                        g.DrawRectangle(pen, 2, 4, 20, 16);
                        g.FillRectangle(ink, 11, 12, 8, 5);
                        break;
                }
            }
            g.Restore(saved);
        }
    }
}
