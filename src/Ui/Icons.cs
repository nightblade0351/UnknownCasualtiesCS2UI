using System;
using System.Collections.Generic;
using UnityEngine;

namespace UCCS2
{
    /// <summary>用有向距离场在 64×64 画布上画图标（白模，由 Image.color 上色）。</summary>
    public class Ico
    {
        public int S;
        public float[] buf;
        public Ico(int size) { S = size; buf = new float[S * S]; }

        private void Blend(int x, int y, float cov)
        {
            if (x < 0 || y < 0 || x >= S || y >= S) return;
            int i = y * S + x;
            if (cov > buf[i]) buf[i] = cov;
        }

        private void Fill(Func<float, float, float> dist)
        {
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = dist((x + 0.5f) / S, 1f - (y + 0.5f) / S) * S; // 归一化坐标(左下原点)
                    float c = 0.5f - d;
                    if (c <= 0f) continue;
                    if (c > 1f) c = 1f;
                    Blend(x, y, c);
                }
        }

        public Ico Circle(float cx, float cy, float r) { Fill(delegate (float x, float y) { return Len(x - cx, y - cy) - r; }); return this; }
        public Ico Ring(float cx, float cy, float r, float w) { Fill(delegate (float x, float y) { return Math.Abs(Len(x - cx, y - cy) - r) - w * 0.5f; }); return this; }
        public Ico Line(float x0, float y0, float x1, float y1, float w) { Fill(delegate (float x, float y) { return Seg(x, y, x0, y0, x1, y1) - w * 0.5f; }); return this; }
        public Ico Arch(float cx, float cy, float r, float deg0, float deg1, float w)
        {
            float ar0 = deg0 * 0.0174533f, ar1 = deg1 * 0.0174533f;
            Fill(delegate (float x, float y)
            {
                float dx = x - cx, dy = y - cy;
                float a = (float)Math.Atan2(dy, dx);
                // 把角度折到 [ar0, ar1]
                float span = ar1 - ar0;
                float rel = a - ar0;
                while (rel < 0) rel += 6.2831853f;
                while (rel > 6.2831853f) rel -= 6.2831853f;
                if (rel <= span) return Math.Abs(Len(dx, dy) - r) - w * 0.5f;
                float e0x = cx + (float)Math.Cos(ar0) * r, e0y = cy + (float)Math.Sin(ar0) * r;
                float e1x = cx + (float)Math.Cos(ar1) * r, e1y = cy + (float)Math.Sin(ar1) * r;
                return Math.Min(Len(x - e0x, y - e0y), Len(x - e1x, y - e1y)) - w * 0.5f;
            });
            return this;
        }
        public Ico Rect(float x0, float y0, float x1, float y1) { return RRect(x0, y0, x1, y1, 0f); }
        public Ico RRect(float x0, float y0, float x1, float y1, float rad)
        {
            Fill(delegate (float x, float y)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hx = (x1 - x0) * 0.5f - rad, hy = (y1 - y0) * 0.5f - rad;
                float dx = Math.Abs(x - cx) - hx, dy = Math.Abs(y - cy) - hy;
                float ox = Math.Max(dx, 0f), oy = Math.Max(dy, 0f);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - rad;
            });
            return this;
        }
        public Ico StrokeRRect(float x0, float y0, float x1, float y1, float rad, float w)
        {
            Fill(delegate (float x, float y)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hx = (x1 - x0) * 0.5f - rad, hy = (y1 - y0) * 0.5f - rad;
                float dx = Math.Abs(x - cx) - hx, dy = Math.Abs(y - cy) - hy;
                float ox = Math.Max(dx, 0f), oy = Math.Max(dy, 0f);
                float d = (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - rad;
                return Math.Abs(d) - w * 0.5f;
            });
            return this;
        }
        /// <summary>凸多边形（或简单多边形）填充；顶点成对给出 (x,y)。</summary>
        public Ico Poly(params float[] pts)
        {
            int n = pts.Length / 2;
            Fill(delegate (float x, float y)
            {
                float d = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float xi = pts[i * 2], yi = pts[i * 2 + 1], xj = pts[j * 2], yj = pts[j * 2 + 1];
                    d = Math.Min(d, Seg(x, y, xi, yi, xj, yj));
                    if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) inside = !inside;
                }
                return inside ? -d : d;
            });
            return this;
        }
        public Ico StrokePoly(float w, params float[] pts)
        {
            int n = pts.Length / 2;
            Fill(delegate (float x, float y)
            {
                float d = float.MaxValue;
                for (int i = 0, j = n - 1; i < n; j = i++)
                    d = Math.Min(d, Seg(x, y, pts[i * 2], pts[i * 2 + 1], pts[j * 2], pts[j * 2 + 1]));
                return d - w * 0.5f;
            });
            return this;
        }
        public Ico Erase(float cx, float cy, float r)
        {
            // 只清除圆内像素（含抗锯齿边缘）。不能用 Fill：Fill 会把圆外整片区域填满。
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = (Len((x + 0.5f) / S - cx, 1f - (y + 0.5f) / S - cy) - r) * S;
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov > 0f) buf[y * S + x] *= 1f - cov;
                }
            return this;
        }

        private static float Len(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
        private static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float l2 = vx * vx + vy * vy;
            float t = l2 > 1e-9f ? (wx * vx + wy * vy) / l2 : 0f;
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            float dx = px - (ax + vx * t), dy = py - (ay + vy * t);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public Texture2D ToTexture()
        {
            Texture2D t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float a = buf[(S - 1 - y) * S + x]; // 纹理第 0 行在底部
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }
    }

    /// <summary>内置图标库。</summary>
    public static class Icons
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            Sprite s;
            if (Cache.TryGetValue(name, out s) && s != null) return s;
            Ico c = new Ico(64);
            Draw(c, name);
            Texture2D t = c.ToTexture();
            s = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
            Cache[name] = s;
            return s;
        }

        private static void Draw(Ico c, string n)
        {
            switch (n)
            {
                case "home":
                    c.Poly(0.50f, 0.94f, 0.06f, 0.52f, 0.20f, 0.52f, 0.50f, 0.78f, 0.80f, 0.52f, 0.94f, 0.52f);
                    c.Rect(0.20f, 0.14f, 0.80f, 0.56f);
                    c.Erase(0.50f, 0.30f, 0.085f); c.Rect(0.415f, 0.14f, 0.585f, 0.30f);
                    break;
                case "gear":
                    c.Ring(0.5f, 0.5f, 0.30f, 0.14f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 0.785398f;
                        float x0 = 0.5f + (float)Math.Cos(a) * 0.30f, y0 = 0.5f + (float)Math.Sin(a) * 0.30f;
                        float x1 = 0.5f + (float)Math.Cos(a) * 0.44f, y1 = 0.5f + (float)Math.Sin(a) * 0.44f;
                        c.Line(x0, y0, x1, y1, 0.14f);
                    }
                    c.Circle(0.5f, 0.5f, 0.16f);
                    c.Erase(0.5f, 0.5f, 0.09f);
                    break;
                case "power":
                    c.Arch(0.5f, 0.48f, 0.30f, 125f, 415f, 0.10f);
                    c.Line(0.5f, 0.50f, 0.5f, 0.86f, 0.10f);
                    break;
                case "check":
                    c.Line(0.22f, 0.50f, 0.42f, 0.28f, 0.12f).Line(0.42f, 0.28f, 0.80f, 0.72f, 0.12f);
                    break;
                case "circle-minus":
                    c.Ring(0.5f, 0.5f, 0.37f, 0.085f);
                    c.Line(0.27f, 0.5f, 0.73f, 0.5f, 0.10f);
                    break;
                case "circle-check":
                    c.Ring(0.5f, 0.5f, 0.37f, 0.085f);
                    c.Line(0.27f, 0.5f, 0.43f, 0.32f, 0.10f).Line(0.43f, 0.32f, 0.74f, 0.68f, 0.10f);
                    break;
                case "close":
                    c.Line(0.24f, 0.24f, 0.76f, 0.76f, 0.11f).Line(0.76f, 0.24f, 0.24f, 0.76f, 0.11f);
                    break;
                case "left":
                    c.Line(0.62f, 0.22f, 0.34f, 0.50f, 0.11f).Line(0.34f, 0.50f, 0.62f, 0.78f, 0.11f);
                    break;
                case "right":
                    c.Line(0.38f, 0.22f, 0.66f, 0.50f, 0.11f).Line(0.66f, 0.50f, 0.38f, 0.78f, 0.11f);
                    break;
                case "down":
                    c.Line(0.22f, 0.38f, 0.50f, 0.66f, 0.11f).Line(0.50f, 0.66f, 0.78f, 0.38f, 0.11f);
                    break;
                case "lock":
                    c.RRect(0.18f, 0.12f, 0.82f, 0.56f, 0.08f);
                    c.Arch(0.5f, 0.56f, 0.20f, 0f, 180f, 0.12f);
                    c.Erase(0.5f, 0.34f, 0.08f);
                    break;
                case "cube":
                    c.StrokePoly(0.085f, 0.50f, 0.90f, 0.12f, 0.68f, 0.12f, 0.24f, 0.50f, 0.02f, 0.88f, 0.24f, 0.88f, 0.68f);
                    c.Line(0.12f, 0.24f, 0.50f, 0.44f, 0.075f).Line(0.88f, 0.24f, 0.50f, 0.44f, 0.075f).Line(0.50f, 0.44f, 0.50f, 0.02f, 0.0f);
                    c.Line(0.50f, 0.46f, 0.50f, 0.04f, 0.075f);
                    break;
                case "globe":
                    c.Ring(0.5f, 0.5f, 0.36f, 0.085f);
                    c.Line(0.14f, 0.5f, 0.86f, 0.5f, 0.075f);
                    c.Line(0.5f, 0.14f, 0.5f, 0.86f, 0.0f);
                    c.Ring(0.5f, 0.5f, 0.36f, 0.0f);
                    c.Erase(0.5f, 0.5f, 0.0f);
                    // 纵向弧线用细长椭圆近似
                    FillEllipseRing(c, 0.5f, 0.5f, 0.17f, 0.36f, 0.07f);
                    break;
                case "play":
                    c.Poly(0.28f, 0.84f, 0.28f, 0.16f, 0.84f, 0.50f);
                    break;
                case "note":
                    c.Circle(0.30f, 0.24f, 0.13f).Circle(0.72f, 0.34f, 0.13f);
                    c.Rect(0.36f, 0.24f, 0.45f, 0.82f).Rect(0.78f, 0.34f, 0.87f, 0.90f);
                    c.Poly(0.36f, 0.86f, 0.87f, 0.94f, 0.87f, 0.80f, 0.36f, 0.72f);
                    break;
                case "cart":
                    c.StrokePoly(0.085f, 0.10f, 0.84f, 0.26f, 0.84f, 0.60f, 0.42f, 0.72f, 0.42f, 0.78f, 0.18f, 0.86f, 0.86f);
                    c.Circle(0.34f, 0.22f, 0.08f).Circle(0.68f, 0.22f, 0.08f);
                    break;
                case "person":
                    c.Circle(0.5f, 0.66f, 0.18f);
                    c.Ring(0.5f, 0.22f, 0.34f, 0.16f);
                    break;
                case "wrench":
                    c.Line(0.30f, 0.30f, 0.72f, 0.72f, 0.16f);
                    c.Ring(0.26f, 0.26f, 0.17f, 0.14f);
                    c.Circle(0.74f, 0.74f, 0.13f);
                    c.Erase(0.26f, 0.26f, 0.10f);
                    break;
                case "gun":
                    c.Rect(0.10f, 0.52f, 0.84f, 0.66f);
                    c.Rect(0.84f, 0.56f, 0.94f, 0.62f);
                    c.Poly(0.22f, 0.52f, 0.38f, 0.52f, 0.30f, 0.24f, 0.16f, 0.24f);
                    c.RRect(0.46f, 0.40f, 0.58f, 0.52f, 0.02f);
                    break;
                case "knife":
                    c.Poly(0.20f, 0.30f, 0.30f, 0.20f, 0.86f, 0.62f, 0.80f, 0.74f, 0.68f, 0.72f);
                    c.Line(0.14f, 0.34f, 0.34f, 0.14f, 0.11f);
                    break;
                case "save":
                    c.StrokeRRect(0.14f, 0.14f, 0.86f, 0.86f, 0.08f, 0.09f);
                    c.Rect(0.32f, 0.58f, 0.68f, 0.78f);
                    c.Rect(0.34f, 0.24f, 0.66f, 0.44f);
                    break;
                case "star":
                    Star(c, 0.5f, 0.5f, 0.40f, 0.17f, 5);
                    break;
                case "dot":
                    c.Circle(0.5f, 0.5f, 0.22f);
                    break;
                case "server":
                    c.RRect(0.14f, 0.54f, 0.86f, 0.86f, 0.07f);
                    c.RRect(0.14f, 0.14f, 0.86f, 0.46f, 0.07f);
                    c.Erase(0.28f, 0.70f, 0.05f).Erase(0.28f, 0.30f, 0.05f);
                    break;
                default:
                    c.Ring(0.5f, 0.5f, 0.34f, 0.10f);
                    break;
            }
        }

        private static void FillEllipseRing(Ico c, float cx, float cy, float rx, float ry, float w)
        {
            // 用大量小线段拼出椭圆环，避免单独实现椭圆距离场
            int seg = 40;
            float px = 0, py = 0;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * 6.2831853f / seg;
                float x = cx + (float)Math.Cos(a) * rx, y = cy + (float)Math.Sin(a) * ry;
                if (i > 0) c.Line(px, py, x, y, w);
                px = x; py = y;
            }
        }

        private static void Star(Ico c, float cx, float cy, float r0, float r1, int n)
        {
            float[] pts = new float[n * 4];
            for (int i = 0; i < n * 2; i++)
            {
                float a = 1.5707963f + i * 3.1415926f / n;
                float r = (i % 2 == 0) ? r0 : r1;
                pts[i * 2] = cx + (float)Math.Cos(a) * r;
                pts[i * 2 + 1] = cy + (float)Math.Sin(a) * r;
            }
            c.Poly(pts);
        }
    }
}