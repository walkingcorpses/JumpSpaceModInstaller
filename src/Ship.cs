// The turning hologram ship (ShipModel.cs), drawn with the renderer of Holo Glass HUD.
using System;
using System.Numerics;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HoloHud;

namespace ModInstaller
{
    public sealed class Ship : Image
    {
        const int W = 640, H = 370, Steps = 90;
        readonly BitmapSource[] _frames = new BitmapSource[Steps]; // each angle is drawn once and kept, so the ship costs nothing later
        readonly Vector3[] _model = ShipModel.Build();
        readonly HoloWork _work = new HoloWork();
        readonly DispatcherTimer _timer;
        int _at = 50; bool _busy; // starts with a view from the front and the side

        public Ship()
        {
            Stretch = Stretch.Uniform;
            _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(70), DispatcherPriority.Background, (s, e) => Next(), Dispatcher);
            IsVisibleChanged += (s, e) => _timer.IsEnabled = IsVisible;
        }

        async void Next()
        {
            if (_busy) return;
            _busy = true;
            int at = _at;
            if (_frames[at] == null) _frames[at] = await Task.Run(() => Draw(at));
            Source = _frames[at]; _at = (at + 1) % Steps; _busy = false;
        }

        BitmapSource Draw(int step)
        {
            var from = HoloRaster.Turn(_model, W, H, (float)(step * 2 * Math.PI / Steps), _work).Rgba;
            var to = new byte[from.Length];
            // Rows come bottom first in RGBA; Windows wants them top first in BGRA.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int a = ((H - 1 - y) * W + x) * 4, b = (y * W + x) * 4;
                    to[b] = from[a + 2]; to[b + 1] = from[a + 1]; to[b + 2] = from[a]; to[b + 3] = from[a + 3];
                }
            var picture = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, to, W * 4);
            picture.Freeze();
            return picture;
        }
    }
}
