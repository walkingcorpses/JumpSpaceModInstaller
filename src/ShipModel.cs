// The starter ship of the game, the C-3 Catamaran, as our own simple model for the hologram.
// Built by hand from measurements. It holds nothing from the game's files. Metres, nose along +Z, up along +Y.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace ModInstaller
{
    public sealed class ShipModel
    {
        readonly List<Vector3> _t = new List<Vector3>();
        bool _both; // also build the mirrored part on the left side

        public static Vector3[] Build() { var m = new ShipModel(); m.Middle(); m._both = true; m.Side(); return m._t.ToArray(); }

        // ---- shapes ----

        void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            _t.Add(a); _t.Add(b); _t.Add(c);
            if (_both) foreach (var p in new[] { a, c, b }) _t.Add(new Vector3(-p.X, p.Y, p.Z));
        }

        // A closed skin over rings with the same number of points; first and last ring get a lid.
        void Skin(params Vector3[][] rings)
        {
            int n = rings[0].Length;
            for (int k = 0; k + 1 < rings.Length; k++)
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; Triangle(rings[k][i], rings[k][j], rings[k + 1][j]); Triangle(rings[k][i], rings[k + 1][j], rings[k + 1][i]); }
            foreach (var r in new[] { rings[0], rings[rings.Length - 1] }) for (int i = 1; i + 1 < n; i++) Triangle(r[0], r[i], r[i + 1]);
        }

        static Vector3[] Pairs(float[] p, Func<float, float, Vector3> at) => Enumerable.Range(0, p.Length / 2).Select(i => at(p[2 * i], p[2 * i + 1])).ToArray();
        static Vector3[] AtZ(float z, params float[] xy) => Pairs(xy, (x, y) => new Vector3(x, y, z));   // cut across the ship
        static Vector3[] AtY(float y, params float[] xz) => Pairs(xz, (x, z) => new Vector3(x, y, z));   // seen from above
        static Vector3[] AtX(float x, params float[] zy) => Pairs(zy, (z, y) => new Vector3(x, y, z));   // seen from the side

        void Box(float x0, float x1, float y0, float y1, float z0, float z1) => Skin(AtZ(z0, x0, y0, x1, y0, x1, y1, x0, y1), AtZ(z1, x0, y0, x1, y0, x1, y1, x0, y1));

        static Vector3[] Ring(int n, float r, Func<float, float, Vector3> at) => Enumerable.Range(0, n).Select(i => { double a = 2 * Math.PI * (i + .5) / n; return at(r * (float)Math.Cos(a), r * (float)Math.Sin(a)); }).ToArray();
        void Rod(float x, float y, float r, params float[] z) => Skin(z.Select((q, i) => Ring(6, i == 0 || z.Length == 2 ? r : r * .6f, (a, b) => new Vector3(x + a, y + b, q))).ToArray());
        void Disc(float x, float z, float r, float y0, float y1, int n = 24) => Skin(Ring(n, r, (a, b) => new Vector3(x + a, y0, z + b)), Ring(n, r, (a, b) => new Vector3(x + a, y1, z + b)));

        // An engine: thick eight-sided collar, hollow at the back, with a smaller cone inside.
        void Engine(float x, float y, float r, float z0, float z1)
        {
            Vector3[] R(float s, float z) => Ring(8, r * s, (a, b) => new Vector3(x + a, y + b, z));
            Skin(R(.85f, z0), R(1, z0 - .6f), R(1, z1 + .5f), R(.88f, z1), R(.7f, z1), R(.6f, z1 + 1.6f), R(.3f, z1 + 1.6f), R(.2f, z1 + .5f));
            for (int i = 0; i < 4; i++) { double a = Math.PI / 4 + i * Math.PI / 2; float cx = x + r * .98f * (float)Math.Cos(a), cy = y + r * .98f * (float)Math.Sin(a), h = r * .24f; Box(cx - h, cx + h, cy - h, cy + h, z1 + .2f, z1 + 2.2f); }
        }

        // A raised plate on a sloped surface: four corners in order, and how far it stands out (upwards by default).
        void Plate(float up, params float[] c) => Skin(Four(c, 0, -.3f), Four(c, 0, up));
        void SidePlate(float o, params float[] c) => Skin(Four(c, -.3f, 0), Four(c, o, 0));
        static Vector3[] Four(float[] c, float x, float y) => Enumerable.Range(0, c.Length / 3).Select(i => new Vector3(c[3 * i] + x, c[3 * i + 1] + y, c[3 * i + 2])).ToArray();
        // The same as a frame: four narrow bars around the corners.
        void Frame(float up, float bar, params float[] c)
        {
            var o = Four(c, 0, 0); var mid = (o[0] + o[1] + o[2] + o[3]) / 4;
            var i = o.Select(p => p + Vector3.Normalize(mid - p) * bar * 1.4f).ToArray(); var y = new Vector3(0, up, 0); var d = new Vector3(0, -.3f, 0);
            for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; var q = new[] { o[k], o[n], i[n], i[k] }; Skin(q.Select(p => p + d).ToArray(), q.Select(p => p + y).ToArray()); }
        }

        // ---- the ship ----

        void Middle()
        {
            // Cockpit: hangs in the gap between the hulls, with a slanted window front.
            Skin(AtZ(9.4f, -2.7f, 4.3f, 2.7f, 4.3f, 3, 3.9f, 3, 3.4f, -3, 3.4f, -3, 3.9f),
                 AtZ(5, -3, 6.7f, 3, 6.7f, 3.5f, 6.3f, 3.5f, 1.9f, -3.5f, 1.9f, -3.5f, 6.3f),
                 AtZ(2.6f, -3, 7.7f, 3, 7.7f, 3.5f, 7.3f, 3.5f, 1.6f, -3.5f, 1.6f, -3.5f, 7.3f));
            foreach (float x in new[] { -2.7f, -.95f, .7f, 2.4f }) // window bars
                Skin(AtZ(9.3f, x, 4.6f, x + .28f, 4.6f, x + .28f, 4.2f, x, 4.2f), AtZ(3.4f, x, 7.75f, x + .28f, 7.75f, x + .28f, 7.2f, x, 7.2f));
            Box(-3, 3, 5.4f, 5.95f, 6.6f, 6.95f);

            // Long upper deck with sloped shoulders and the raised spine.
            float[] Deck(float w, float shoulder, float low) => new[] { -w + 2, 7.95f, w - 2, 7.95f, w, shoulder, w, low, -w, low, -w, shoulder };
            Skin(AtZ(5, -3.4f, 7.1f, 3.4f, 7.1f, 4.8f, 6.7f, 4.8f, 6.3f, -4.8f, 6.3f, -4.8f, 6.7f), AtZ(2.7f, -3.9f, 7.9f, 3.9f, 7.9f, 5.7f, 6.9f, 5.7f, 6.3f, -5.7f, 6.3f, -5.7f, 6.9f), AtZ(-1, -4.8f, 7.95f, 4.8f, 7.95f, 7, 6.8f, 7, 6.3f, -7, 6.3f, -7, 6.8f));
            Skin(AtZ(2.7f, Deck(5.7f, 6.8f, 3)), AtZ(-1, Deck(6.8f, 6.8f, 3.4f)), AtZ(-4, Deck(7.1f, 6.8f, 3.9f)), AtZ(-14, Deck(7.1f, 6.8f, 4.5f)));
            Skin(AtZ(-4.8f, -3.6f, 7.9f, 3.6f, 7.9f, 3.6f, 7.8f, -3.6f, 7.8f), AtZ(-6.2f, -3, 8.7f, 3, 8.7f, 4, 7.8f, -4, 7.8f), AtZ(-15, -3, 8.75f, 3, 8.75f, 4, 7.8f, -4, 7.8f));
            for (int i = 0; i < 3; i++) Box(-1.8f, 1.8f, 8.7f, 8.85f, -8.6f - i * 2.3f, -7 - i * 2.3f);

            // The big round deck.
            Vector3[] Round(float y, params float[] half) // right half from front to back, mirrored here
            {
                var r = Pairs(half, (x, z) => new Vector3(x, y, z)); return r.Concat(r.Reverse().Select(p => new Vector3(-p.X, p.Y, p.Z))).ToArray();
            }
            Skin(Round(4.6f, 8.6f, -13.7f, 10, -14.8f, 10.2f, -20, 10.8f, -24, 9.6f, -27.8f, 6, -31, 3, -32), Round(7.4f, 8.4f, -13.7f, 9.6f, -14.8f, 9.6f, -20, 8.8f, -24, 6.8f, -27.3f, 4.2f, -29.4f, 2, -30), Round(8.65f, 6.6f, -14.4f, 8, -15.8f, 8, -20, 7.4f, -23.4f, 5.6f, -26.4f, 3.2f, -28.6f, 1.5f, -29.2f));
            Disc(0, -21, 6.1f, 8.6f, 8.78f, 32); Disc(0, -21, 4.7f, 8.7f, 8.9f, 32); Disc(0, -21, 2.6f, 8.8f, 9.02f, 6);
            Box(-2.8f, 2.8f, 5.4f, 7.3f, -34.4f, -29); Box(-1.9f, -.2f, 7.2f, 7.5f, -31.8f, -30); Box(.2f, 1.9f, 7.2f, 7.5f, -31.8f, -30);

            // Bridge between the hulls, floor and centre engine.
            Box(-4.5f, 4.5f, -3.7f, .8f, 14.3f, 19.3f); Box(-4.5f, 4.5f, -.3f, .5f, 11.6f, 14.4f);
            Box(-3.5f, -.6f, -2.2f, -.3f, 19.2f, 19.5f); Box(.6f, 3.5f, -2.2f, -.3f, 19.2f, 19.5f);
            Box(-6.5f, 6.5f, 1.7f, 2.1f, 17.2f, 20.4f);
            Box(-4.6f, 4.6f, -3.4f, 3.3f, -5, 2.9f);
            Engine(0, 2.3f, 2.95f, -29.5f, -34);
            // Small top turret, on the left only, like the gun under the bridge.
            Disc(-4.4f, 18.8f, 1.1f, 2, 2.9f, 8); Box(-5.6f, -3.1f, 3.6f, 4.4f, 18.4f, 19.2f); Box(-4.8f, -4, 2.8f, 3.7f, 18.4f, 19.2f);
            Box(-4.3f, -1.9f, -5.4f, -3.7f, 12.3f, 17); Rod(-3.1f, -4.6f, .4f, 17, 21.8f);
        }

        // Everything that is on both sides; written for the right one.
        void Side()
        {
            // Front hull, from the blunt nose to the joint, wider and higher towards the back.
            Skin(AtZ(35.7f, 8, 1, 11, 1, 13.2f, .5f, 13.2f, -1.2f, 8.7f, -1.2f, 8, -.3f),
                 AtZ(34, 8, 1.4f, 11, 1.4f, 13.4f, .7f, 13.5f, -1.7f, 8.8f, -1.7f, 8, -.2f),
                 AtZ(31.6f, 8, 1.7f, 11, 1.7f, 13.8f, .9f, 13.8f, -3.3f, 9, -3.3f, 8, -.1f),
                 AtZ(24, 8, 2.6f, 11, 2.6f, 14.7f, 1.6f, 14.7f, -3.3f, 9, -3.3f, 8, 0),
                 AtZ(21.6f, 10, 2.8f, 11, 2.8f, 15, 1.8f, 15, -3.3f, 10, -3.3f, 10, 0),
                 AtZ(19, 10, 3.1f, 11, 3.1f, 15.3f, 2, 15.3f, -3.3f, 10, -3.3f, 10, 0),
                 AtZ(13.8f, 10, 2.5f, 11, 2.5f, 15.8f, 1.5f, 15.6f, -3.3f, 10, -3.3f, 10, 0),
                 AtZ(-4.4f, 10, 3.9f, 11, 3.9f, 15.9f, 2.6f, 15.6f, -3.3f, 10, -3.3f, 10, 0));
            // Its long armour cover with the overhanging outer edge.
            Skin(AtZ(13.6f, 9.8f, 2.9f, 11.2f, 2.9f, 16, 1.7f, 16, .6f, 9.8f, .6f), AtZ(-2, 9.8f, 4.8f, 11.2f, 4.8f, 18, 3.2f, 18, .7f, 9.8f, .7f), AtZ(-4.5f, 9.8f, 5, 11.2f, 5, 16.4f, 3.9f, 16.2f, .7f, 9.8f, .7f));
Frame(.22f, .35f, 11.5f, 2.95f, 12.8f, 14.2f, 2.2f, 12.8f, 15.4f, 4, -3.2f, 11.6f, 4.9f, -3.2f); // panel frame on the cover
            Skin(AtZ(12, 10.1f, 3.25f, 11.1f, 3.25f, 11.1f, 2.8f, 10.1f, 2.8f), AtZ(7.5f, 10.1f, 3.8f, 11.1f, 3.8f, 11.1f, 3.2f, 10.1f, 3.2f));
            Skin(AtZ(2, 10.1f, 4.5f, 11.1f, 4.5f, 11.1f, 4, 10.1f, 4), AtZ(-3.2f, 10.1f, 5.1f, 11.1f, 5.1f, 11.1f, 4.5f, 10.1f, 4.5f));
            Disc(12.1f, 28.7f, .55f, 1.2f, 2.1f, 8); Disc(11.8f, 22.8f, .6f, 2.2f, 3, 8); Disc(12, 7.5f, .55f, 3, 3.9f, 8);
            Plate(.16f, 8.5f, 1.9f, 31, 10.6f, 1.9f, 31, 10.6f, 2.55f, 25, 8.5f, 2.55f, 25); Plate(.14f, 11.4f, 1.45f, 32.5f, 13, .98f, 32.5f, 13.3f, 1.5f, 30, 11.4f, 1.85f, 30);
            Plate(.14f, 12.8f, 1.95f, 27.3f, 13.9f, 1.6f, 27.3f, 14.4f, 2, 21.5f, 12.8f, 2.4f, 21.5f); Plate(.18f, 11.3f, 3, 19.2f, 14.9f, 2.05f, 19.2f, 15.4f, 1.75f, 15, 11.3f, 2.7f, 15);
            SidePlate(.2f, 14.75f, .9f, 25, 14.95f, 1, 19.8f, 15.3f, -2.6f, 16, 14.8f, -2.6f, 23.5f); SidePlate(.25f, 13.75f, -1.2f, 32.2f, 14.3f, -1.2f, 27, 14.4f, -2.8f, 26, 13.8f, -2.8f, 31.4f);
            SidePlate(.22f, 16.6f, 2.1f, 9.5f, 17.8f, 3, -1, 17.8f, 1.1f, -1, 16.6f, 1.1f, 9.5f);
            for (int i = 0; i < 4; i++) Box(15.4f, 15.8f, -2.3f, -.4f, 4.7f + i * 2.4f, 6.6f + i * 2.4f); // panels low on the side
            Box(15.5f, 15.95f, -2.2f, -.3f, -3.6f, 2.2f);

            // Bridge plate in front, and the inner arm beside the cockpit.
            Skin(AtY(.8f, 0, 14.3f, 0, 21.8f, 3.6f, 21.8f, 5.5f, 23.7f, 8, 23.7f, 10, 21.7f, 10, 14.3f), AtY(1.8f, 0, 14.3f, 0, 21.8f, 3.6f, 21.8f, 5.5f, 23.7f, 8, 23.7f, 10, 21.7f, 10, 14.3f));
            Skin(AtZ(22.2f, 4.5f, .8f, 10, .8f, 10, -3.4f, 4.5f, -3.4f), AtZ(14.3f, 4.5f, 1.9f, 10, 1.9f, 10, -3.7f, 4.5f, -3.7f), AtZ(8, 4.5f, 2.5f, 10, 2.5f, 10, -3.7f, 4.5f, -3.7f), AtZ(-5, 4.5f, 4, 10, 4, 10, -3.5f, 4.5f, -3.5f));
            Plate(.2f, 5.2f, 2.1f, 13.4f, 9, 2.1f, 13.4f, 9, 2.4f, 9.6f, 5.2f, 2.4f, 9.6f); Plate(.2f, 7.2f, 2.65f, 7, 9.3f, 2.65f, 7, 9.3f, 3.3f, 1.5f, 7.8f, 3.3f, 1.5f); Plate(.2f, 8, 3.5f, -.5f, 9.3f, 3.5f, -.5f, 9.3f, 3.85f, -4, 8, 3.85f, -4);
            Box(8, 9.6f, 1.7f, 2.05f, 21.2f, 23.2f); Box(4.7f, 6.4f, 1.7f, 2.05f, 14.6f, 16.6f); Box(7.2f, 9.6f, 1.7f, 2.2f, 14.8f, 18.5f);
            Box(5.6f, 7.8f, -2.4f, -.4f, 22.1f, 22.45f); Box(4.6f, 9.8f, -3.1f, -2.8f, 22.1f, 22.5f);
            for (int i = 0; i < 3; i++) SidePlate(.2f, 15, -3.7f, 13.5f - i * 4.6f, 15, -3.7f, 9.8f - i * 4.6f, 14.2f, -5.6f, 9.8f - i * 4.6f, 14.2f, -5.6f, 13.5f - i * 4.6f);
            Rod(4.1f, 1.2f, .3f, 5, 9.5f, 13); Rod(4.1f, .1f, .3f, 19.3f, 22, 24.6f); Rod(4.1f, -2.3f, .3f, 19.3f, 22, 24.6f);

            // Lower hull with the boarding ramp and the landing feet.
            Skin(AtZ(17.8f, 9.8f, -3.2f, 15, -3.2f, 13.9f, -6.3f, 10.2f, -6.3f), AtZ(15.5f, 7.6f, -3.2f, 15.2f, -3.2f, 13.9f, -6.4f, 8.2f, -6.4f), AtZ(-.6f, 7.2f, -3.2f, 15.2f, -3.2f, 13.9f, -6.4f, 8.2f, -6.4f), AtZ(-3.8f, 8, -3.2f, 15.2f, -3.2f, 14.6f, -3.7f, 8.6f, -3.7f));
            Skin(AtX(10.7f, 17.5f, -6, 17.5f, -7, 20, -7.1f, 26.8f, -8.8f, 20, -6.4f), AtX(13.3f, 17.5f, -6, 17.5f, -7, 20, -7.1f, 26.8f, -8.8f, 20, -6.4f));
            Rod(7.4f, -5.5f, .5f, 5, 11.5f, 19);
            void Foot(float z)
            {
                float[] Sole(float g) => new[] { 9.6f - g, z - 7.2f - g, 9.6f - g, z - 3, 9.1f - g, z - 2.4f, 9.1f - g, z + 1 + g, 13.7f + g, z + 1 + g, 13.7f + g, z - 2.4f, 13.2f + g, z - 3, 13.2f + g, z - 7.2f - g };
                Skin(AtY(-8.8f, Sole(0)), AtY(-8.2f, Sole(0)), AtY(-8, Sole(-.25f))); Skin(AtY(-8.1f, Sole(-.6f)), AtY(-7.3f, Sole(-.7f)), AtY(-6.9f, Sole(-1.1f)));
                Box(9.9f, 12.9f, -7.2f, -6.5f, z - 4.6f, z - .8f); Box(8.9f, 9.5f, -8.3f, -7.4f, z - 1.8f, z + .4f); Box(13.3f, 13.9f, -8.3f, -7.4f, z - 1.8f, z + .4f);
            }
            Foot(7); Foot(-11.1f); Box(10.4f, 12.4f, -7, -6, 2, 5.5f);
            Skin(AtX(10.5f, -11.5f, -3.6f, -14.5f, -3.6f, -16.8f, -6.9f, -13.6f, -6.9f), AtX(12.3f, -11.5f, -3.6f, -14.5f, -3.6f, -16.8f, -6.9f, -13.6f, -6.9f));

            // Joint, then the rear body with its side blocks.
            Box(0, 15.9f, -3.2f, 3.9f, -6.2f, -4);
            for (int i = 0; i < 3; i++) Box(0, 16.05f, -3.3f, 4 + i * .05f, -4.75f - i * .5f, -4.55f - i * .5f); // ribs of the joint
            SidePlate(.18f, 18, 3.2f, -6.6f, 18, 3.2f, -9.8f, 18, .9f, -9.8f, 18, .9f, -6.6f); SidePlate(.35f, 15.7f, -.8f, -7, 15.7f, -.8f, -20.5f, 15.7f, -2.6f, -20.5f, 15.7f, -2.6f, -7);
            Box(10.6f, 12.8f, 4.6f, 5, -14.5f, -11.6f); Box(10.4f, 11.4f, 4.6f, 5.4f, -18.6f, -15.6f); Box(11.8f, 14.8f, 4.6f, 5, -20.9f, -19.6f);
            Frame(.2f, .3f, 16.6f, 5.5f, -19.8f, 19.4f, 5.5f, -19.8f, 19.4f, 5.5f, -22, 17, 5.5f, -22.8f); SidePlate(.2f, 20, 4.2f, -12.4f, 20, 4.2f, -15.6f, 20, 2.2f, -15.6f, 20, 2.2f, -12.4f);
            float[] Rear = { 0, -3.3f, 0, 4.4f, 9.8f, 4.9f, 11.2f, 4.9f, 18, 3.8f, 18, .4f, 15.7f, -.3f, 15.7f, -3.3f };
            Skin(AtZ(-6, Rear), AtZ(-10.3f, Rear)); Box(10.8f, 13.2f, 4.5f, 5.3f, -10, -7);
            float[] Wide = { 0, -3.3f, 0, 4.7f, 16, 4.7f, 20, 4.7f, 20, 1.6f, 17.8f, .4f, 15.7f, -.3f, 15.7f, -3.3f };
            Skin(AtZ(-10.2f, 0, -3.3f, 0, 4.7f, 16, 4.7f, 18.6f, 4.6f, 18.6f, 1.6f, 17.8f, .4f, 15.7f, -.3f, 15.7f, -3.3f), AtZ(-11.2f, Wide), AtZ(-22, Wide), AtZ(-25.5f, 0, -3.6f, 0, 4.9f, 15, 4.9f, 18.5f, 4.4f, 18.5f, .8f, 16.8f, -.5f, 14, -1.6f, 13.6f, -3.3f), AtZ(-28.8f, 0, -1.6f, 0, 4.9f, 14.5f, 4.9f, 17.6f, 4.3f, 17, 1.4f, 16.4f, .4f, 13, -.2f, 10, -1.4f));
            Skin(AtY(4.6f, 16, -10.4f, 18.8f, -10.4f, 20.1f, -11.6f, 20.1f, -22, 18.8f, -23.6f, 14.8f, -23.6f, 14.8f, -21, 16, -19.8f), AtY(5.5f, 16, -10.4f, 18.6f, -10.4f, 19.9f, -11.6f, 19.9f, -22, 18.6f, -23.4f, 14.8f, -23.4f, 14.8f, -21, 16, -19.8f));
            // Back plate over the engines.
            Skin(AtY(4.8f, 0, -21.2f, 14.6f, -21.2f, 14.8f, -23.4f, 18, -27.8f, 18.4f, -29, 16.8f, -32, 14.5f, -32.7f, 14.3f, -34.1f, 7.3f, -35.6f, 6.4f, -34, 0, -34), AtY(5.5f, 0, -21.2f, 14.6f, -21.2f, 14.8f, -23.4f, 15.6f, -27.8f, 15.4f, -29, 14.8f, -32, 14.5f, -32.7f, 14.3f, -34.1f, 7.3f, -35.6f, 6.4f, -34, 0, -34));
            Box(13.6f, 14.2f, 5.4f, 6.1f, -34.2f, -27.8f); Disc(11, -29.4f, .6f, 5.4f, 6.1f, 8);
            Skin(AtZ(-28.6f, 3.1f, 8.6f, 3.9f, 8.6f, 5.4f, 7, 6.6f, 5.4f, 3.1f, 5.4f), AtZ(-34.6f, 3.1f, 8.75f, 3.7f, 8.75f, 4.2f, 7.2f, 5, 5.4f, 3.1f, 5.4f), AtZ(-35.7f, 3.1f, 8.75f, 3.3f, 8.7f, 3.3f, 8, 3.3f, 7.6f, 3.1f, 7.6f)); // tail fin
            Box(0, 9, -1.4f, -.6f, -33, -28); Box(0, 8.6f, -3.9f, -3.2f, -25, -7);
            Engine(7, 2.3f, 2.4f, -28.5f, -33.8f); Engine(12.4f, 1.8f, 2, -28.5f, -32.2f);

            // Wing: thick at the root, thin at the tip.
            Skin(AtX(19.5f, -12.2f, 3.3f, -16, 4.2f, -28.6f, 4.5f, -28.6f, 4.1f, -24.5f, .2f, -16.5f, .2f, -12.2f, 1.6f), AtX(26.2f, -16.6f, 2, -18.2f, 2.6f, -26.9f, 2.9f, -26.9f, 2.6f, -24.6f, .2f, -18, .2f, -16.6f, 1.2f), AtX(28.2f, -17.9f, 1.8f, -18.8f, 2.1f, -23.2f, 2.2f, -23.2f, 1.9f, -22.8f, .3f, -19, .2f, -17.9f, 1), AtX(29.2f, -19.4f, 1.6f, -19.8f, 1.8f, -22.6f, 1.8f, -22.6f, 1.6f, -22.4f, .5f, -20, .5f, -19.4f, .8f));
            Frame(.2f, .4f, 20.8f, 3.95f, -17.2f, 25.4f, 2.75f, -19.4f, 25.4f, 2.9f, -23.6f, 20.8f, 4.1f, -23.6f); Frame(.2f, .4f, 19.3f, 4.55f, -24.6f, 25.6f, 3, -24.6f, 25.6f, 3.1f, -26.3f, 19.3f, 4.6f, -27.8f);
            Plate(.18f, 21.2f, 3.2f, -14.2f, 25.6f, 2.2f, -17, 25.6f, 2.55f, -18.2f, 21.2f, 3.75f, -16.2f);
            for (int i = 0; i < 3; i++) Plate(.2f, 7.8f + i * 1.9f, 5.5f, -31 - i * .1f, 9 + i * 1.9f, 5.5f, -31 - i * .1f, 9 + i * 1.9f, 5.5f, -33.6f, 7.8f + i * 1.9f, 5.5f, -33.6f); // vents on the back plate
            Disc(24.8f, -20.2f, .55f, 2.6f, 3.6f, 8); Disc(27, -21.4f, .6f, 2, 2.9f, 8);

            // Ribs, windows and hatches of the round deck and the upper deck.
            foreach (var q in new[] { new[] { 8, -20, 9.7f, -20 }, new[] { 7.4f, -23.4f, 8.9f, -24.1f }, new[] { 5.6f, -26.4f, 6.9f, -27.4f }, new[] { 3.2f, -28.6f, 4.3f, -29.5f } })
                Skin(AtY(8.8f, q[0], q[1] - .15f, q[0], q[1] + .15f, q[0] - 1, q[1] + .6f, q[0] - 1, q[1] + .3f), AtY(7.4f, q[2], q[3] - .15f, q[2], q[3] + .15f, q[2] - 1, q[3] + .6f, q[2] - 1, q[3] + .3f));
            for (int i = 0; i < 3; i++) Box(9.6f, 10.25f, 5.6f, 6.9f, -17 - i * 1.6f, -15.8f - i * 1.6f);
            for (int i = 0; i < 4; i++) Box(6.9f, 7.3f, 5.4f, 6.4f, -6.6f - i * 1.7f, -5.4f - i * 1.7f);
            Plate(.2f, 4.9f, 8, -1.8f, 6.8f, 7, -1.8f, 6.9f, 7, -4.6f, 5, 8, -4.6f); Plate(.2f, 5, 8, -6, 6.9f, 7, -6, 6.9f, 7, -12.6f, 5, 8, -12.6f);
            Box(7, 7.7f, 4, 5.1f, -13, -1.5f); Box(5.2f, 7.4f, 8.6f, 8.8f, -17.5f, -15.8f);

            // Turret on the side block: ring, foot, head and two barrels.
            Disc(16, -16.3f, 2.9f, 5.3f, 5.8f); Disc(16, -16.3f, 1.3f, 5.7f, 6.8f, 12);
            Skin(AtZ(-19.4f, 15, 6.8f, 17, 6.8f, 17.2f, 7.4f, 16.8f, 8, 15.2f, 8, 14.8f, 7.4f), AtZ(-17.5f, 14.7f, 6.5f, 17.3f, 6.5f, 17.7f, 7.4f, 17.2f, 8.4f, 14.8f, 8.4f, 14.3f, 7.4f), AtZ(-14, 14.9f, 6.7f, 17.1f, 6.7f, 17.4f, 7.4f, 17, 8.1f, 15, 8.1f, 14.6f, 7.4f));
            Rod(15.1f, 7.4f, .55f, -14, -12, -10.6f); Rod(16.9f, 7.4f, .55f, -14, -12, -10.6f);
            Box(14, 18, 6.1f, 7.1f, -17.4f, -15.6f); Box(15.3f, 16.7f, 8.3f, 8.65f, -18, -15); for (int i = 0; i < 3; i++) Box(14.6f, 17.4f, 7, 7.8f, -12.2f + i * .7f, -11.95f + i * .7f);

            // Small guns: beside the nose, on the upper deck, at the side block and at the wing tip.
            Rod(14.6f, .1f, .45f, 25.9f, 31, 35.2f); Rod(3.7f, 8.2f, .4f, -4.9f, 0, 2.2f); Rod(20.4f, 5.1f, .4f, -15.8f, -11, -8.8f); Rod(28.4f, 1, .4f, -19, -14, -11.8f); Rod(20, -.4f, .4f, -24, -18, -14.8f);
        }
    }
}
