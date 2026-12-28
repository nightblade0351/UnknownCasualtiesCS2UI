using System;
using System.Collections.Generic;
using UnityEngine;

namespace UCCS2
{
    /// <summary>程序化生成 UI 精灵（圆角九宫格、渐变、光晕、噪点等），不依赖任何外部素材。</summary>
    public static class SpriteBank
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite _white;

        private static Sprite Make(string key, int w, int h, Func<int, int, Color32> f, Vector4 border)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f(x, y);
            t.SetPixels32(px); t.Apply(false, true);
            s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            Cache[key] = s;
            return s;
        }

        public static Sprite White()
        {
            if (_white == null)
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Color32[] px = new Color32[4];
                for (int i = 0; i < 4; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px); t.Apply(false, true);
                _white = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
            }
            return _white;
        }

        /// <summary>圆角九宫格（白色，按 Image.color 上色）。radius 为设计像素。</summary>
        public static Sprite Rounded(int radius)
        {
            if (radius < 1) radius = 1;
            if (radius > 40) radius = 40;
            string key = "rr" + radius;
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;
            int pad = 2;
            int n = radius * 2 + pad * 2;
            float r = radius;
            s = Make(key, n, n, delegate (int x, int y)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = Math.Abs(px - n * 0.5f) - (n * 0.5f - r);
                float dy = Math.Abs(py - n * 0.5f) - (n * 0.5f - r);
                float ox = Math.Max(dx, 0f), oy = Math.Max(dy, 0f);
                float d = (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - r;
                float a = 0.5f - d;
                if (a < 0) a = 0; if (a > 1) a = 1;
                return new Color32(255, 255, 255, (byte)(a * 255f));
            }, new Vector4(radius + pad, radius + pad, radius + pad, radius + pad));
            return s;
        }

        /// <summary>竖向渐变（上 → 下），颜色直接烘进位图。</summary>
        public static Sprite VGrad(int topRgb, int botRgb, float topA, float botA)
        {
            string key = "vg" + topRgb.ToString("X6") + "_" + botRgb.ToString("X6") + "_" + (int)(topA * 100) + "_" + (int)(botA * 100);
            int tr = (topRgb >> 16) & 255, tg = (topRgb >> 8) & 255, tb = topRgb & 255;
            int br = (botRgb >> 16) & 255, bg = (botRgb >> 8) & 255, bb = botRgb & 255;
            return Make(key, 4, 64, delegate (int x, int y)
            {
                float t = y / 63f;
                return new Color32(
                    (byte)(br + (tr - br) * t), (byte)(bb + (tb - bb) * t), (byte)(bg + (tg - bg) * t),
                    (byte)((botA + (topA - botA) * t) * 255f));
            }, Vector4.zero);
        }

        /// <summary>径向光晕：中心白（带 alpha），到边缘衰减到 0。</summary>
        public static Sprite Glow()
        {
            Sprite s;
            if (Cache.TryGetValue("glow", out s) && s != null) return s;
            s = Make("glow", 64, 64, delegate (int x, int y)
            {
                float dx = (x + 0.5f) / 64f * 2f - 1f, dy = (y + 0.5f) / 64f * 2f - 1f;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float a = 1f - d; if (a < 0) a = 0; a = a * a;
                return new Color32(255, 255, 255, (byte)(a * 255f));
            }, Vector4.zero);
            return s;
        }

        /// <summary>水平线性渐变（左 → 右，用于边缘压暗）。</summary>
        public static Sprite HGrad(float leftA, float rightA)
        {
            string key = "hg" + (int)(leftA * 100) + "_" + (int)(rightA * 100);
            return Make(key, 64, 4, delegate (int x, int y)
            {
                float t = x / 63f;
                return new Color32(255, 255, 255, (byte)((leftA + (rightA - leftA) * t) * 255f));
            }, Vector4.zero);
        }

        /// <summary>带透明边缘的噪点（胶片颗粒）。</summary>
        public static Sprite Noise()
        {
            Sprite s;
            if (Cache.TryGetValue("noise", out s) && s != null) return s;
            uint seed = 0x9E3779B9;
            s = Make("noise", 128, 128, delegate (int x, int y)
            {
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                byte v = (byte)(seed & 255);
                byte a = (byte)((seed >> 8) & 22);
                return new Color32(v, v, v, a);
            }, Vector4.zero);
            return s;
        }

        /// <summary>圆形九宫格（白色）。</summary>
        public static Sprite Circle()
        {
            Sprite s;
            if (Cache.TryGetValue("circle", out s) && s != null) return s;
            int n = 64;
            s = Make("circle", n, n, delegate (int x, int y)
            {
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                float d = (float)Math.Sqrt(dx * dx + dy * dy) - (n * 0.5f - 1f);
                float a = 0.5f - d; if (a < 0) a = 0; if (a > 1) a = 1;
                return new Color32(255, 255, 255, (byte)(a * 255f));
            }, new Vector4(31, 31, 31, 31));
            return s;
        }

        /// <summary>把任意 Texture2D 包装成 Sprite。</summary>
        public static Sprite FromTexture(Texture2D t)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static void ClearCache() { Cache.Clear(); _white = null; }
    }
}