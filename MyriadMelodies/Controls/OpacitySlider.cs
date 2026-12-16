using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MyriadMelodies.Controls
{
    public sealed class OpacitySlider : Control
    {
        private int value = 96;
        public const int Minimum = 75, Maximum = 100;
        public event EventHandler ValueChanged;

        public OpacitySlider()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
        }

        [DefaultValue(96)]
        public int Value
        {
            get => value;
            set
            {
                int next = Math.Clamp(value, Minimum, Maximum);
                if (this.value == next) return;
                this.value = next;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }

        private int Radius => Math.Max(2, Height / 5);
        private int Travel => Math.Max(1, Width - 2 * Radius - 4);
        private void MoveThumb(int x) =>
            Value = Minimum + (int)Math.Round((x - Radius - 2) * (double)(Maximum - Minimum) / Travel);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int r = Radius, y = Height / 2, left = r + 2;
            float x = left + Travel * (Value - Minimum) / (float)(Maximum - Minimum);
            using var track = new Pen(Color.FromArgb(95,109,130), Math.Max(2, Height / 8))
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(track, left, y, left + Travel, y);
            track.Color = Color.FromArgb(153,214,198);
            g.DrawLine(track, left, y, x, y);
            using var thumb = new SolidBrush(OverlayComboBox.Cream);
            g.FillEllipse(thumb, x-r, y-r, 2*r, 2*r);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { Focus(); Capture = true; MoveThumb(e.X); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Capture && e.Button == MouseButtons.Left) MoveThumb(e.X);
        }
        protected override bool IsInputKey(Keys key) =>
            key is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(key);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: Value--; break;
                case Keys.Right: case Keys.Up: Value++; break;
                case Keys.Home: Value = Minimum; break;
                case Keys.End: Value = Maximum; break;
                default: return;
            }
            e.Handled = true;
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override AccessibleObject CreateAccessibilityInstance() => new SliderAccessibility(this);
        private sealed class SliderAccessibility(OpacitySlider slider) : ControlAccessibleObject(slider)
        {
            public override string Value { get => slider.Value + "%"; set { } }
        }
    }
}
