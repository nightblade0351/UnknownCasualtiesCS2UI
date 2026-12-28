using System;

namespace UCCS2.Stage
{
    /// <summary>程序化生成 5 张主界面“地图”背景（纯 C#，输出 0xAARRGGBB）。</summary>
    public static class BackdropGen
    {
        public const int MapCount = 5;
        public static readonly string[] Keys = { "map.tundra", "map.cavern", "map.frost", "map.lab", "map.woods" };

        private static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        private static float Noise(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static float Fbm(float x, float y, int seed, int oct)
        {
            float s = 0f, amp = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++) { s += Noise(x * f, y * f, seed + i * 17) * amp; amp *= 0.5f; f *= 2f; }
            return s;
        }

        private static int Mix(int a, int b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            int ar = (a >> 16) & 255, ag = (a >> 8) & 255, ab = a & 255;
            int br = (b >> 16) & 255, bg = (b >> 8) & 255, bb = b & 255;
            return ((int)(ar + (br - ar) * t) << 16) | ((int)(ag + (bg - ag) * t) << 8) | (int)(ab + (bb - ab) * t);
        }

        private static int Add(int a, int r, int g, int b)
        {
            int ar = (a >> 16) & 255, ag = (a >> 8) & 255, ab = a & 255;
            ar += r; ag += g; ab += b;
            if (ar > 255) ar = 255; if (ag > 255) ag = 255; if (ab > 255) ab = 255;
            return (ar << 16) | (ag << 8) | ab;
        }

        public static void Render(int map, int w, int h, int[] outPixels)
        {
            int[][] pal = Palettes(map);
            int skyTop = pal[0][0], skyHor = pal[0][1], far = pal[1][0], mid = pal[1][1], ground = pal[2][0], ground2 = pal[2][1], accent = pal[2][2];
            float horizon = (map == 3) ? 0.42f : 0.60f;
            float glowX = (map == 0) ? 0.70f : (map == 3 ? 0.30f : 0.5f);
            float glowY = (map == 0) ? 0.66f : 0.60f;

            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y + 0.5f) / h;            // 0 = 底, 1 = 顶
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float asp = (float)w / h;
                    int c;
                    if (map == 3) c = Lab(u, v, asp, pal);
                    else if (map == 4) c = Woods(u, v, asp, pal, ground, ground2, accent);
                    else if (map == 1) c = Cavern(u, v, asp, pal);
                    else
                    {
                        // 天空
                        float t = v / horizon; if (t > 1f) t = 1f;
                        c = Mix(skyHor, skyTop, (float)Math.Pow(t, 0.8));
                        // 太阳 / 天光
                        float gx = (u - glowX) * asp, gy = v - glowY;
                        float gd = (float)Math.Sqrt(gx * gx + gy * gy);
                        float gl = 1f - gd / (map == 0 ? 0.16f : 0.35f);
                        if (gl > 0) c = Mix(c, accent, gl * gl * (map == 0 ? 0.95f : 0.45f));
                        // 远山
                        float r1 = Ridge(u, 0.47f, 0.10f, 11 + map * 7, map == 2 ? 2 : 3);
                        if (v < r1) c = Mix(far, c, (r1 - v) * 2.2f);
                        float r2 = Ridge(u, 0.36f, 0.085f, 31 + map * 5, 3);
                        if (v < r2) c = Mix(mid, c, (r2 - v) * 2.0f);
                        // 地面
                        float gline = 0.30f + (Fbm(u * 6f, 1.3f, 5 + map, 2) - 0.5f) * 0.05f;
                        if (v < gline)
                        {
                            float gt = v / gline;
                            c = Mix(ground2, ground, gt);
                            float n = Fbm(u * 14f, v * 12f + 3f, 55 + map, 3);
                            c = Add(c, (int)(n * 16), (int)(n * 16), (int)(n * 16));
                        }
                    }
                    // 细微颗粒与暗角
                    float vx = (u - 0.5f) * 2f, vy = (v - 0.55f) * 2f;
                    float vig = 1f - 0.42f * (vx * vx * 0.55f + vy * vy * 0.5f);
                    int rr = (int)(((c >> 16) & 255) * vig), gg = (int)(((c >> 8) & 255) * vig), bb = (int)((c & 255) * vig);
                    c = (rr << 16) | (gg << 8) | bb;
                    outPixels[y * w + x] = unchecked((int)0xFF000000) | c;
                }
            }
        }

        private static float Ridge(float u, float baseV, float amp, int seed, int oct)
        {
            return baseV + (Fbm(u * 3.2f + 2.1f, 0.5f, seed, oct) - 0.5f) * amp * 2f;
        }

        private static int Cavern(float u, float v, float asp, int[][] pal)
        {
            int top = pal[0][0], bot = pal[0][1], rock = pal[1][0], rock2 = pal[1][1], glow = pal[2][2];
            int c = Mix(bot, top, v);
            // 洞顶钟乳石（从上向下垂）
            float spike = 0.86f - 0.20f * Fbm(u * 9f, 0.2f, 77, 3) - 0.10f * Math.Abs((float)Math.Sin(u * 46f + Fbm(u * 5f, 0.1f, 3, 2) * 8f));
            if (v > spike) c = Mix(rock, c, (v - spike) * 9f);
            // 洞底石笋
            float spike2 = 0.20f + 0.16f * Fbm(u * 8f + 3f, 0.7f, 99, 3);
            if (v < spike2) c = Mix(rock2, c, (spike2 - v) * 9f);
            // 荧光菌光点
            for (int i = 0; i < 14; i++)
            {
                float px = Hash(i, 3, 5) * 1.0f, py = 0.08f + Hash(i, 9, 7) * 0.34f + (i % 3 == 0 ? 0.5f : 0f);
                float dx = (u - px) * asp, dy = v - py;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float r = 0.045f + Hash(i, 1, 2) * 0.03f;
                if (d < r * 2.2f) { float g = 1f - d / (r * 2.2f); c = Mix(c, glow, g * g * 0.85f); }
            }
            return c;
        }

        private static int Lab(float u, float v, float asp, int[][] pal)
        {
            int wall = pal[0][0], wall2 = pal[0][1], panel = pal[1][0], beam = pal[2][2], lamp = pal[2][1];
            int c = Mix(wall, wall2, v);
            // 墙面竖向嵌板
            float px = u * 9f;
            float cell = Math.Abs(px - (float)Math.Floor(px) - 0.5f);
            if (cell > 0.44f) c = Mix(c, panel, 0.55f);
            if (v < 0.16f) c = Mix(pal[1][1], c, v * 5f);                   // 地面
            // 斜向光柱（来自左侧窗口）
            float sx = u - 0.26f + (0.72f - v) * 0.55f;
            float beamM = (float)Math.Exp(-(sx * sx) / 0.0045f) * (v > 0.16f ? 1f : 0.2f) * (0.35f + 0.65f * v);
            c = Add(c, (int)(beamM * 70f), (int)(beamM * 95f), (int)(beamM * 110f));
            // 顶部灯带
            if (v > 0.90f) c = Mix(beam, c, (v - 0.90f) * 5f);
            // 右下警示灯
            float dx = (u - 0.86f) * asp, dy = v - 0.30f;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.10f) c = Mix(c, lamp, (1f - d / 0.10f) * 0.9f);
            return c;
        }

        private static int Woods(float u, float v, float asp, int[][] pal, int ground, int ground2, int accent)
        {
            int top = pal[0][0], bot = pal[0][1], tr = pal[1][0], tr2 = pal[1][1];
            int c = Mix(bot, top, v);
            // 远景树干
            for (int layer = 0; layer < 2; layer++)
            {
                int col = layer == 0 ? tr2 : tr;
                int n = layer == 0 ? 9 : 5;
                for (int i = 0; i < n; i++)
                {
                    float tx = Hash(i, layer, 41) * 1.1f - 0.05f;
                    float tw = (layer == 0 ? 0.016f : 0.030f) + Hash(i, layer, 13) * 0.012f;
                    float off = (Hash(i, layer, 23) - 0.5f) * 0.05f;
                    float dx = u - (tx + (v - 0.3f) * off);
                    if (Math.Abs(dx) < tw)
                    {
                        float edge = 1f - Math.Abs(dx) / tw;
                        c = Mix(c, col, Math.Min(1f, edge * 3f) * (layer == 0 ? 0.75f : 0.95f));
                    }
                }
            }
            // 地面与雾
            if (v < 0.24f) c = Mix(ground2, ground, v / 0.24f);
            float mist = (float)Math.Exp(-Math.Pow((v - 0.26f) / 0.10f, 2));
            c = Add(c, (int)(mist * 26f), (int)(mist * 34f), (int)(mist * 26f));
            // 荧光蘑菇
            for (int i = 0; i < 12; i++)
            {
                float px = Hash(i, 7, 3) * 1.0f, py = 0.05f + Hash(i, 5, 9) * 0.22f;
                float dx = (u - px) * asp, dy = v - py;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float r = 0.022f + Hash(i, 2, 4) * 0.016f;
                if (d < r * 3f) { float g = 1f - d / (r * 3f); c = Mix(c, accent, g * g * 0.8f); }
            }
            return c;
        }

        private static int[][] Palettes(int map)
        {
            switch (map)
            {
                case 0: return new int[][] { new[] { 0x22313b, 0x7f9aa0 }, new[] { 0x3a505c, 0x283a45 }, new[] { 0x24323c, 0x161f27, 0xd8e6e2 } };
                case 1: return new int[][] { new[] { 0x081113, 0x16302c }, new[] { 0x1d332f, 0x101d1c }, new[] { 0x182a28, 0x0a1314, 0xd7e46a } };
                case 2: return new int[][] { new[] { 0x1a2c42, 0x9dc0da }, new[] { 0x44658a, 0x2c4763 }, new[] { 0x2a3f55, 0x172536, 0xeaf6ff } };
                case 3: return new int[][] { new[] { 0x12161a, 0x232b31 }, new[] { 0x2b353d, 0x0d1114 }, new[] { 0x0c1013, 0x1a2126, 0xbcd6e2 } };
                default: return new int[][] { new[] { 0x0d1813, 0x1e3527 }, new[] { 0x2a4232, 0x16261d }, new[] { 0x1a2a20, 0x0b130f, 0xe2c84a } };
            }
        }
    }
}