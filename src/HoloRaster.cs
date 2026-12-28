// Draws the ship as a hologram picture on the processor, from its triangles.
// This needs no custom shader, runs once per ship on a background thread, and can be tested without the game.
using System;
using System.Collections.Generic;
using System.Numerics;

namespace HoloHud
{
    public sealed class HoloPicture
    {
        public int Width, Height;
        public byte[] Rgba;             // rows run bottom to top, the way Unity wants them
        internal Vector3 Right, Up, Centre;
        internal float Scale;

        // Where a point of the ship lands on the picture, from 0 to 1, counted from the bottom left.
        public Vector2 Project(Vector3 p)
        {
            p -= Centre;
            return new Vector2(0.5f + Vector3.Dot(p, Right) * Scale / Width, 0.5f + Vector3.Dot(p, Up) * Scale / Height);
        }
    }

    // Working memory of one turning model, kept between pictures.
    public sealed class HoloWork { public float[] Depth, Glow; public Vector3[] Normal; public byte[] Rgba; public Vector3 Centre; public float Wide, High; }

    public static class HoloRaster
    {
        // Seen from the front right and above. The ship's nose points along +Z.
        static readonly Vector3 View = Vector3.Normalize(new Vector3(-0.62f, -0.55f, -0.56f));
        const int Fine = 2; // drawn this many times larger, then averaged down for smooth edges

        // Simplified copies of a model for seeing it from far away.
        public static bool IsFar(string n)
        {
            foreach (var far in new[] { "Lod1", "Lod2", "Lod3", "LOD1", "LOD2", "LOD3" }) if (n.Contains(far)) return true;
            return false;
        }

        // Fewer triangles for a model that is drawn all the time: points move onto a grid of "steps" along the
        // longest side, and triangles that vanish or come out the same are dropped. Small models stay as they are.
        public static Vector3[] Thin(List<Vector3> all, int steps)
        {
            if (all.Count < 180000) return all.ToArray();
            Vector3 low = new(float.MaxValue), top = new(float.MinValue);
            foreach (var p in all) { low = Vector3.Min(low, p); top = Vector3.Max(top, p); }
            var span = top - low; float cell = Math.Max(span.X, Math.Max(span.Y, span.Z)) / steps;
            long Key(Vector3 p) => (long)((p.X - low.X) / cell) | (long)((p.Y - low.Y) / cell) << 20 | (long)((p.Z - low.Z) / cell) << 40;
            var place = new Dictionary<long, Vector3>(); var seen = new HashSet<(long, long, long)>(); var kept = new List<Vector3>();
            for (int i = 0; i + 2 < all.Count; i += 3)
            {
                long a = Key(all[i]), b = Key(all[i + 1]), c = Key(all[i + 2]);
                if (a == b || b == c || a == c) continue;
                long min = Math.Min(a, Math.Min(b, c)), max = Math.Max(a, Math.Max(b, c));
                if (!seen.Add((min, a ^ b ^ c, max))) continue;
                for (int k = 0; k < 3; k++) { long key = k == 0 ? a : k == 1 ? b : c; if (!place.TryGetValue(key, out var p)) place[key] = p = all[i + k]; kept.Add(p); }
            }
            return kept.ToArray();
        }

        // One picture of a model turned by "angle" around its upright axis. The size stays the same all the way round.
        public static HoloPicture Turn(Vector3[] model, int width, int height, float angle, HoloWork work) =>
            Draw(model, width, height, Vector3.Normalize(new Vector3(MathF.Sin(angle), -.38f, MathF.Cos(angle))), work);

        // vertices: three per triangle, in ship space.
        public static HoloPicture Draw(IReadOnlyList<Vector3> vertices, int width, int height) => Draw(System.Linq.Enumerable.ToArray(vertices), width, height, View, null);

        static HoloPicture Draw(Vector3[] vertices, int width, int height, Vector3 View, HoloWork work)
        {
            var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, View));
            var up = Vector3.Cross(View, right);
            int w = width * Fine, h = height * Fine;
            var pic = new HoloPicture { Width = width, Height = height, Rgba = new byte[width * height * 4], Right = right, Up = up };
            if (vertices.Length < 3) return pic;
            if (work != null && work.Rgba == null)
            {
                // The middle and the reach of the model, measured once.
                Vector3 low = new(float.MaxValue), top = new(float.MinValue);
                foreach (var v in vertices) { low = Vector3.Min(low, v); top = Vector3.Max(top, v); }
                work.Centre = (low + top) / 2;
                foreach (var v in vertices) { var d = v - work.Centre; work.Wide = Math.Max(work.Wide, MathF.Sqrt(d.X * d.X + d.Z * d.Z)); work.High = Math.Max(work.High, Math.Abs(d.Y)); }
                work.Depth = new float[w * h]; work.Glow = new float[w * h]; work.Normal = new Vector3[w * h]; work.Rgba = new byte[width * height * 4];
            }
            if (work != null) { pic.Rgba = work.Rgba; Array.Clear(work.Rgba); Array.Clear(work.Glow); }

            // Fit the ship into the picture with a small border.
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = x0, y1 = x1;
            if (work != null)
            {
                float x = Vector3.Dot(work.Centre, right), y = Vector3.Dot(work.Centre, up);
                float tall = work.High * MathF.Sqrt(1 - View.Y * View.Y) + work.Wide * Math.Abs(View.Y);
                x0 = x - work.Wide; x1 = x + work.Wide; y0 = y - tall; y1 = y + tall;
            }
            else foreach (var v in vertices)
            {
                float x = Vector3.Dot(v, right), y = Vector3.Dot(v, up);
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            }
            float scale = Math.Min(w * 0.94f / Math.Max(x1 - x0, 1e-3f), h * 0.94f / Math.Max(y1 - y0, 1e-3f));
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
            pic.Centre = right * cx + up * cy; pic.Scale = scale / Fine;

            var depth = work?.Depth ?? new float[w * h]; Array.Fill(depth, float.MaxValue);
            var normal = work?.Normal ?? new Vector3[w * h];
            for (int i = 0; i + 2 < vertices.Length; i += 3)
                Triangle(vertices[i], vertices[i + 1], vertices[i + 2]);

            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.LengthSquared() < 1e-12f) return;
                n = Vector3.Normalize(n);
                Vector3 S(Vector3 p) => new((Vector3.Dot(p, right) - cx) * scale + w / 2f, (Vector3.Dot(p, up) - cy) * scale + h / 2f, Vector3.Dot(p, View));
                a = S(a); b = S(b); c = S(c);
                float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (Math.Abs(area) < 1e-6f) return;
                int px0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), px1 = Math.Min(w - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)) + 1);
                int py0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), py1 = Math.Min(h - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)) + 1);
                for (int y = py0; y <= py1; y++)
                    for (int x = px0; x <= px1; x++)
                    {
                        float fx = x + 0.5f, fy = y + 0.5f;
                        float u = ((b.X - fx) * (c.Y - fy) - (b.Y - fy) * (c.X - fx)) / area;
                        float v = ((c.X - fx) * (a.Y - fy) - (c.Y - fy) * (a.X - fx)) / area;
                        float t = 1 - u - v;
                        if (u < 0 || v < 0 || t < 0) continue;
                        float z = u * a.Z + v * b.Z + t * c.Z;
                        int k = y * w + x;
                        if (z < depth[k]) { depth[k] = z; normal[k] = n; }
                    }
            }

            // Light: soft fill, bright rims, and bright lines where the shape breaks.
            var glow = work?.Glow ?? new float[w * h];
            var light = Vector3.Normalize(new Vector3(0.3f, 0.9f, 0.35f));
            float jump = (x1 - x0) * 0.012f; // depth step that counts as an edge
            var around = new[] { -1, 1, -w, w };    // made once: reserving it per pixel overflows the stack
            var few = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = work == null ? 1 : 3 };
            System.Threading.Tasks.Parallel.For(1, h - 1, few, y =>
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int k = y * w + x;
                    if (depth[k] == float.MaxValue) continue;
                    var n = normal[k];
                    if (Vector3.Dot(n, View) > 0) n = -n;                    // always face the viewer
                    float rim = 1 - Math.Abs(Vector3.Dot(n, View));
                    float edge = 0;
                    foreach (int step in around)
                    {
                        int q = k + step;
                        if (depth[q] == float.MaxValue) { edge = 1; break; }
                        if (Math.Abs(depth[q] - depth[k]) > jump) edge = Math.Max(edge, 0.85f);
                        else edge = Math.Max(edge, Math.Clamp((0.9f - Math.Abs(Vector3.Dot(normal[q], normal[k]))) * 1.1f, 0, 0.6f));
                    }
                    float lit = Math.Max(0, Vector3.Dot(n, light));
                    glow[k] = Math.Clamp(0.07f + 0.20f * lit * lit + 0.20f * rim * rim + 0.85f * edge, 0, 1);
                }
            });

            // Average down, add scan lines, colour from deep blue-green to near white.
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float g = 0, cover = 0;
                    for (int j = 0; j < Fine; j++)
                        for (int i = 0; i < Fine; i++)
                        {
                            float s = glow[(y * Fine + j) * w + x * Fine + i];
                            g += s; if (s > 0) cover++;
                        }
                    if (cover == 0) continue;
                    g /= cover; cover /= Fine * Fine;
                    float line = y % 5 < 2 ? 0.74f : 1f;
                    int o = (y * width + x) * 4;
                    pic.Rgba[o] = (byte)(20 + 215 * g * g);
                    pic.Rgba[o + 1] = (byte)(135 + 118 * g);
                    pic.Rgba[o + 2] = (byte)(185 + 70 * g);
                    pic.Rgba[o + 3] = (byte)(255 * Math.Clamp((0.13f + 1.0f * g) * cover * line, 0, 1));
                }
            return pic;
        }
    }
}
