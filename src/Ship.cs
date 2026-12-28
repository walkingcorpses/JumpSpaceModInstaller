// The turning hologram ship: an own model made of simple shapes, drawn with the renderer of Holo Glass HUD.
using System;
using System.Collections.Generic;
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
        const int W = 520, H = 300, Steps = 90;
        readonly BitmapSource[] _frames = new BitmapSource[Steps]; // each angle is drawn once and kept, so the ship costs nothing later
        readonly Vector3[] _model = Model();
        readonly HoloWork _work = new HoloWork();
        readonly DispatcherTimer _timer;
        int _at; bool _busy;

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

        // ---- the model: nose along +Z, up along +Y ----

        static Vector3[] Model()
        {
            var t = new List<Vector3>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { t.AddRange(new[] { a, b, c, a, c, d }); }
            // A tube through rings along Z: place, half width, half height, height of the middle, sideways shift.
            void Hull(int sides, float turn, params float[][] rings)
            {
                Vector3 P(float[] r, int i) { double a = 2 * Math.PI * i / sides + turn; return new Vector3(r[4] + r[1] * (float)Math.Cos(a), r[3] + r[2] * (float)Math.Sin(a), r[0]); }
                for (int k = 0; k + 1 < rings.Length; k++) for (int i = 0; i < sides; i++) Quad(P(rings[k], i), P(rings[k], i + 1), P(rings[k + 1], i + 1), P(rings[k + 1], i));
                foreach (var r in new[] { rings[0], rings[rings.Length - 1] }) for (int i = 1; i + 1 < sides; i++) t.AddRange(new[] { P(r, 0), P(r, i), P(r, i + 1) });
            }
            float[] R(float z, float w, float h, float y = 0, float x = 0) => new[] { z, w, h, y, x };
            void Wing(float s, float z0, float z1, float tip0, float tip1, float reach, float drop, float thick)
            {
                Vector3 a = new Vector3(s * .9f, 0, z0), b = new Vector3(s * .9f, 0, z1), c = new Vector3(s * reach, drop, tip1), d = new Vector3(s * reach, drop, tip0), up = new Vector3(0, thick, 0);
                Quad(a + up, b + up, c + up * .5f, d + up * .5f); Quad(a - up, b - up, c - up * .5f, d - up * .5f);
                Quad(b + up, c + up * .5f, c - up * .5f, b - up); Quad(a + up, d + up * .5f, d - up * .5f, a - up); Quad(d + up * .5f, c + up * .5f, c - up * .5f, d - up * .5f);
            }
            Hull(8, .3927f, R(-4.2f, .9f, .6f), R(-3.6f, 1.35f, .85f), R(-1, 1.45f, .9f), R(1.2f, 1.2f, .75f), R(3.4f, .75f, .5f, -.1f), R(4.8f, .35f, .22f, -.2f)); // body
            Hull(6, 0, R(.3f, .5f, .3f, .85f), R(1.1f, .55f, .42f, .8f), R(2.4f, .35f, .25f, .5f)); // cockpit
            Hull(4, .7854f, R(-3.2f, .5f, .35f, 1), R(-1.2f, .6f, .4f, 1.05f), R(-.6f, .35f, .2f, .95f)); // deck on top
            foreach (float s in new[] { -1f, 1f })
            {
                Wing(s, -3, .8f, -3.4f, -1.4f, 3.7f, -.45f, .16f);
                Wing(s, 2.4f, 3.4f, 2.1f, 2.7f, 1.9f, -.25f, .08f);
                Hull(8, .3927f, R(-4.6f, .42f, .42f, -.4f, s * 3.8f), R(-4.1f, .62f, .62f, -.4f, s * 3.8f), R(-1.6f, .62f, .62f, -.4f, s * 3.8f), R(-.7f, .4f, .4f, -.4f, s * 3.8f)); // engine
                Hull(6, 0, R(-1, .16f, .16f, -.4f, s * 3.8f), R(1.5f, .1f, .1f, -.4f, s * 3.8f)); // gun
                Hull(6, 0, R(-4.7f, .32f, .32f, .05f, s * .5f), R(-4.1f, .4f, .4f, .05f, s * .5f)); // main engine
            }
            Hull(8, .3927f, R(-2.6f, .5f, .25f, 1.55f), R(-1.7f, .5f, .25f, 1.55f)); // turret and its two barrels
            foreach (float s in new[] { -.2f, .2f }) Hull(6, 0, R(-1.8f, .07f, .07f, 1.6f, s), R(-.2f, .06f, .06f, 1.65f, s));
            return t.ToArray();
        }
    }
}
