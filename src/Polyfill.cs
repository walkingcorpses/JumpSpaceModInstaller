// The hologram renderer was written for a newer .NET. These are the few small functions that .NET Framework 4.8 lacks.
using System;

namespace HoloHud
{
    static class MathF
    {
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
    }

    static class Missing
    {
        extension(Math) { public static float Clamp(float v, float low, float high) => v < low ? low : v > high ? high : v; }
        extension(Array)
        {
            public static void Fill<T>(T[] all, T value) { for (int i = 0; i < all.Length; i++) all[i] = value; }
            public static void Clear(Array all) => Array.Clear(all, 0, all.Length);
        }
    }
}
