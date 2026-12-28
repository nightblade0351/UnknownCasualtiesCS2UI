using System;
using System.Collections.Generic;

namespace UCCS2.Stage
{
    /// <summary>一个网格（顶点位于骨骼局部空间）。</summary>
    public class MeshData
    {
        public List<V3> pos = new List<V3>();
        public List<V3> nrm = new List<V3>();
        public List<int> col = new List<int>();
        public List<byte> flag = new List<byte>();
        public List<int> idx = new List<int>();

        public int VertCount { get { return pos.Count; } }
        public int TriCount { get { return idx.Count / 3; } }
    }

    /// <summary>
    /// 程序化建模基元。约定：
    ///   xf 为纯旋转（绕 center / a 点旋转，不移动基元位置）；
    ///   顶点位置位于骨骼局部空间。
    /// </summary>
    public static class Mb
    {
        private static int V(MeshData md, V3 p, V3 n, int c, byte f)
        {
            md.pos.Add(p); md.nrm.Add(n); md.col.Add(c); md.flag.Add(f);
            return md.pos.Count - 1;
        }

        public static void QuadN(MeshData md, V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, V3 nc, V3 nd, int ca, int cb, int cc, int cd, byte flag)
        {
            int i0 = V(md, a, na, ca, flag);
            int i1 = V(md, b, nb, cb, flag);
            int i2 = V(md, c, nc, cc, flag);
            int i3 = V(md, d, nd, cd, flag);
            md.idx.Add(i0); md.idx.Add(i1); md.idx.Add(i2);
            md.idx.Add(i0); md.idx.Add(i2); md.idx.Add(i3);
        }

        private static V3 Rd(M4 r, V3 v) { return r.Dir(v); }

        /// <summary>盒体：center 为几何中心，xf 绕 center 旋转。</summary>
        public static void Box(MeshData md, M4 xf, V3 center, V3 half, int col, byte flag)
        {
            V3[] ax = { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0), new V3(0, 0, 1), new V3(0, 0, -1) };
            V3[] bx = { new V3(0, 1, 0), new V3(0, 1, 0), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0), new V3(1, 0, 0) };
            V3[] by = { new V3(0, 0, 1), new V3(0, 0, 1), new V3(0, 0, 1), new V3(0, 0, 1), new V3(0, 1, 0), new V3(0, 1, 0) };
            for (int f = 0; f < 6; f++)
            {
                V3 n = ax[f]; V3 u = bx[f]; V3 v = by[f];
                V3 fc = new V3(n.x * half.x, n.y * half.y, n.z * half.z);
                V3 hu = new V3(u.x * half.x, u.y * half.y, u.z * half.z);
                V3 hv = new V3(v.x * half.x, v.y * half.y, v.z * half.z);
                V3 wn = Rd(xf, n).Normalized();
                V3 p0 = center + Rd(xf, fc - hu - hv), p1 = center + Rd(xf, fc + hu - hv), p2 = center + Rd(xf, fc + hu + hv), p3 = center + Rd(xf, fc - hu + hv);
                QuadN(md, p0, p1, p2, p3, wn, wn, wn, wn, col, col, col, col, flag);
            }
        }

        public static void Ellipsoid(MeshData md, M4 xf, V3 center, V3 radii, int col, int lat, int lon, byte flag)
        {
            Ellipsoid2(md, xf, center, radii, col, col, lat, lon, flag);
        }

        /// <summary>椭球（上半/下半不同颜色）。xf 绕 center 旋转。</summary>
        public static void Ellipsoid2(MeshData md, M4 xf, V3 center, V3 radii, int colTop, int colBot, int lat, int lon, byte flag)
        {
            int start = md.pos.Count;
            for (int i = 0; i <= lat; i++)
            {
                float th = (float)Math.PI * i / lat;          // 0 = 顶
                float sy = (float)Math.Cos(th), sr = (float)Math.Sin(th);
                for (int j = 0; j <= lon; j++)
                {
                    float ph = 2f * (float)Math.PI * j / lon;
                    float sx = sr * (float)Math.Cos(ph), sz = sr * (float)Math.Sin(ph);
                    V3 lp = new V3(sx * radii.x, sy * radii.y, sz * radii.z);
                    V3 ln = new V3(sx / radii.x, sy / radii.y, sz / radii.z).Normalized();
                    int c = Col.Mix(colBot, colTop, i <= lat / 2 ? 0f : 1f);
                    V(md, center + Rd(xf, lp), Rd(xf, ln).Normalized(), c, flag);
                }
            }
            int ring = lon + 1;
            for (int i = 0; i < lat; i++)
            {
                for (int j = 0; j < lon; j++)
                {
                    int a = start + i * ring + j, b = a + 1, c2 = a + ring, d = c2 + 1;
                    md.idx.Add(a); md.idx.Add(c2); md.idx.Add(b);
                    md.idx.Add(b); md.idx.Add(c2); md.idx.Add(d);
                }
            }
        }

        /// <summary>圆台：a 端半径 ra，b 端半径 rb。xf 绕 a 点旋转。</summary>
        public static void Cyl(MeshData md, M4 xf, V3 a, V3 b, float ra, float rb, int seg, int col, byte flag, bool capA, bool capB)
        {
            V3 axis = b - a;
            float len = axis.Length();
            if (len < 1e-6f) return;
            V3 w = axis * (1f / len);
            V3 u = V3.Cross(w, Math.Abs(w.y) > 0.95f ? new V3(1, 0, 0) : new V3(0, 1, 0)).Normalized();
            V3 v = V3.Cross(w, u).Normalized();
            float slant = (ra - rb) / len;
            int start = md.pos.Count;
            for (int i = 0; i <= seg; i++)
            {
                float ang = 2f * (float)Math.PI * i / seg;
                V3 dir = u * (float)Math.Cos(ang) + v * (float)Math.Sin(ang);
                V3 n = (dir + w * slant).Normalized();
                V(md, a + Rd(xf, dir * ra), Rd(xf, n).Normalized(), col, flag);
                V(md, a + Rd(xf, axis + dir * rb), Rd(xf, n).Normalized(), col, flag);
            }
            for (int i = 0; i < seg; i++)
            {
                int i0 = start + i * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                md.idx.Add(i0); md.idx.Add(i1); md.idx.Add(i2);
                md.idx.Add(i2); md.idx.Add(i1); md.idx.Add(i3);
            }
            if (capA && ra > 1e-5f) Disc(md, xf, a, -w, u, v, ra, seg, col, flag);
            if (capB && rb > 1e-5f) Disc(md, xf, a + axis, w, u, v, rb, seg, col, flag);
        }

        private static void Disc(MeshData md, M4 xf, V3 c, V3 n, V3 u, V3 v, float r, int seg, int col, byte flag)
        {
            int start = md.pos.Count;
            V3 wn = Rd(xf, n).Normalized();
            V(md, c, wn, col, flag);
            for (int i = 0; i <= seg; i++)
            {
                float ang = 2f * (float)Math.PI * i / seg;
                V(md, c + Rd(xf, (u * (float)Math.Cos(ang) + v * (float)Math.Sin(ang)) * r), wn, col, flag);
            }
            for (int i = 0; i < seg; i++)
            {
                md.idx.Add(start); md.idx.Add(start + 1 + i); md.idx.Add(start + 2 + i);
            }
        }

        /// <summary>肢体：圆台 + 两端球帽。</summary>
        public static void Limb(MeshData md, M4 xf, V3 a, V3 b, float ra, float rb, int seg, int col, byte flag)
        {
            Cyl(md, xf, a, b, ra, rb, seg, col, flag, false, false);
            Ellipsoid(md, xf, a, new V3(ra, ra, ra), col, 4, seg, flag);
            Ellipsoid(md, xf, b, new V3(rb, rb, rb), col, 4, seg, flag);
        }

        /// <summary>圆锥（底在 a，尖在 b）。xf 绕 a 点旋转。</summary>
        public static void Cone(MeshData md, M4 xf, V3 a, V3 b, float ra, int seg, int col, byte flag)
        {
            V3 axis = b - a; float len = axis.Length(); if (len < 1e-6f) return;
            V3 w = axis * (1f / len);
            V3 u = V3.Cross(w, Math.Abs(w.y) > 0.95f ? new V3(1, 0, 0) : new V3(0, 1, 0)).Normalized();
            V3 v = V3.Cross(w, u).Normalized();
            int start = md.pos.Count;
            for (int i = 0; i <= seg; i++)
            {
                float ang = 2f * (float)Math.PI * i / seg;
                V3 dir = u * (float)Math.Cos(ang) + v * (float)Math.Sin(ang);
                V3 n = (dir * len + w * ra).Normalized();
                V(md, a + Rd(xf, dir * ra), Rd(xf, n).Normalized(), col, flag);
                V(md, a + Rd(xf, axis), Rd(xf, n).Normalized(), col, flag);
            }
            for (int i = 0; i < seg; i++)
            {
                int i0 = start + i * 2;
                md.idx.Add(i0); md.idx.Add(i0 + 2); md.idx.Add(i0 + 1);
                md.idx.Add(i0 + 1); md.idx.Add(i0 + 2); md.idx.Add(i0 + 3);
            }
            Disc(md, xf, a, -w, u, v, ra, seg, col, flag);
        }
    }
}