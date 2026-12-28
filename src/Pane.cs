// The glass of the window: a pane with a cut corner and a rim that is bright at the top left, like the panels in the game.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ModInstaller
{
    public sealed class Pane : Decorator
    {
        static DependencyProperty Own<T>(string name, T start) => DependencyProperty.Register(name, typeof(T), typeof(Pane), new FrameworkPropertyMetadata(start, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty FillProperty = Own<Brush>("Fill", null), RimProperty = Own<Brush>("Rim", null), CutProperty = Own("Cut", 14.0),
            RoundProperty = Own("Round", 0.0), BarProperty = Own<Brush>("Bar", null), HeadProperty = Own("Head", 0.0), HeadFillProperty = Own<Brush>("HeadFill", null);
        public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public Brush Rim { get => (Brush)GetValue(RimProperty); set => SetValue(RimProperty, value); }
        public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }        // cut corner, bottom right
        public double Round { get => (double)GetValue(RoundProperty); set => SetValue(RoundProperty, value); }  // round corner, top right
        public Brush Bar { get => (Brush)GetValue(BarProperty); set => SetValue(BarProperty, value); }          // bright bar along the left edge
        public double Head { get => (double)GetValue(HeadProperty); set => SetValue(HeadProperty, value); }     // height of the header strip
        public Brush HeadFill { get => (Brush)GetValue(HeadFillProperty); set => SetValue(HeadFillProperty, value); }

        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight, c = Math.Min(Cut, h / 2), r = Math.Min(Round, h / 2);
            if (w < 4 || h < 4) return;
            StreamGeometry Shape(double i)
            {
                var g = new StreamGeometry();
                using (var p = g.Open())
                {
                    p.BeginFigure(new Point(i, i), true, true); p.LineTo(new Point(w - i - r, i), true, true);
                    if (r > 0) p.ArcTo(new Point(w - i, i + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true);
                    p.LineTo(new Point(w - i, h - i - c), true, true); p.LineTo(new Point(w - i - c, h - i), true, true); p.LineTo(new Point(i, h - i), true, true);
                }
                g.Freeze(); return g;
            }
            var shape = Shape(.75);
            d.DrawGeometry(Fill, null, shape);
            d.PushClip(shape);
            if (Head > 0) { d.DrawRectangle(HeadFill, null, new Rect(0, 0, w, Head)); d.DrawRectangle(Rim, null, new Rect(0, Head, w, 1)); }
            if (Bar != null) d.DrawRectangle(Bar, null, new Rect(0, 0, 4, h));
            d.Pop();
            if (Rim != null) d.DrawGeometry(null, new Pen(Rim, 1.5), shape);
        }
    }

    // The space behind the panes: dark, with soft coloured clouds and stars. Always the same picture, made from fixed random numbers.
    public sealed class Space : FrameworkElement
    {
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight;
            d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(6, 13, 20), Color.FromRgb(9, 24, 33), 60), null, new Rect(0, 0, w, h));
            void Cloud(double x, double y, double size, Color c) => d.DrawEllipse(new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B)), null, new Point(x * w, y * h), size * w, size * w * .7);
            Cloud(.74, .5, .42, Color.FromArgb(90, 20, 95, 125)); Cloud(.12, .9, .3, Color.FromArgb(70, 120, 60, 25)); Cloud(.95, .05, .3, Color.FromArgb(60, 75, 40, 110)); Cloud(.3, .1, .3, Color.FromArgb(50, 15, 90, 100));
            var random = new Random(7);
            for (int i = 0; i < 170; i++)
            {
                double size = .4 + random.NextDouble() * random.NextDouble() * 1.4;
                d.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(50 + random.Next(150)), 190, 230, 245)), null, new Point(random.NextDouble() * w, random.NextDouble() * h), size, size);
            }
        }
    }
}
