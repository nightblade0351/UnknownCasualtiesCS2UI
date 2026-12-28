using System;

namespace UCCS2.Stage
{
    /// <summary>
    /// CPU 软光栅：把程序化 3D 角色（卡通着色 + 墨线描边）渲染成带透明通道的位图。
    /// 游戏本体只打包了 URP 2D 着色器，无法直接给 3D 网格上光，因此这里自带一套光栅化。
    /// </summary>
    public class SoftRenderer
    {
        public int W, H;          // 输出尺寸
        public int SS;            // 超采样倍数（1 或 2）
        private int RW, RH;

        private int[] _color;     // 0xRRGGBB 着色结果
        private float[] _depth;   // 1/vz，越大越近
        private short[] _part;    // 部件编号，-1 = 空，-2 = 背景
        private int[] _nrm;       // 打包法线（3×8bit 有符号）
        public int[] Out;         // 输出 ARGB（非预乘，alpha 0 = 透明）

        // 相机
        private V3 _camPos;
        private V3 _rx, _ry, _rz;  // 相机右/上/前
        private float _focal;
        private float _cx, _cy;

        // 光照
        private V3 _light;

        public SoftRenderer(int w, int h, int ss)
        {
            W = w; H = h; SS = ss < 1 ? 1 : ss;
            RW = W * SS; RH = H * SS;
            _color = new int[RW * RH];
            _depth = new float[RW * RH];
            _part = new short[RW * RH];
            _nrm = new int[RW * RH];
            Out = new int[W * H];
            _light = new V3(-0.40f, 0.78f, 0.50f).Normalized();
        }

        public void SetCamera(V3 pos, V3 target, float fovYDeg)
        {
            _camPos = pos;
            _rz = (target - pos).Normalized();
            V3 up = new V3(0, 1, 0);
            _rx = V3.Cross(up, _rz).Normalized();
            _ry = V3.Cross(_rz, _rx).Normalized();
            float f = 1f / (float)Math.Tan(fovYDeg * 0.5f * 0.0174532924f);
            _focal = (RH * 0.5f) * f;
            _cx = RW * 0.5f; _cy = RH * 0.5f;
        }

        public void Begin()
        {
            int n = RW * RH;
            for (int i = 0; i < n; i++) { _depth[i] = -1f; _part[i] = -1; }
        }

        /// <summary>把角色（含武器部件）画进缓冲。partBase 用于区分不同角色的部件编号。</summary>
        public void DrawModel(CharDef def, M4[] world, int partBase)
        {
            for (int pi = 0; pi < def.parts.Count; pi++)
            {
                Part part = def.parts[pi];
                MeshData m = part.mesh;
                if (m == null || m.idx.Count == 0) continue;
                M4 w = world[part.bone];
                short pid = (short)(partBase + pi);
                int nv = m.pos.Count;
                float[] sx = new float[nv], sy = new float[nv], sw = new float[nv];
                float[] cr = new float[nv], cg = new float[nv], cb = new float[nv];
                float[] nx = new float[nv], ny = new float[nv], nz = new float[nv];
                float[] wx = new float[nv], wy = new float[nv], wz = new float[nv];
                for (int i = 0; i < nv; i++)
                {
                    V3 p = w.Point(m.pos[i]);
                    V3 n = w.Dir(m.nrm[i]).Normalized();
                    float dx = p.x - _camPos.x, dy = p.y - _camPos.y, dz = p.z - _camPos.z;
                    float vx = dx * _rx.x + dy * _rx.y + dz * _rx.z;
                    float vy = dx * _ry.x + dy * _ry.y + dz * _ry.z;
                    float vz = dx * _rz.x + dy * _rz.y + dz * _rz.z;
                    if (vz < 0.05f) vz = 0.05f;
                    float iv = 1f / vz;
                    sx[i] = _cx + vx * _focal * iv;
                    sy[i] = _cy - vy * _focal * iv;
                    sw[i] = iv;
                    int c = m.col[i];
                    cr[i] = ((c >> 16) & 255); cg[i] = ((c >> 8) & 255); cb[i] = (c & 255);
                    nx[i] = n.x; ny[i] = n.y; nz[i] = n.z;
                    wx[i] = p.x; wy[i] = p.y; wz[i] = p.z;
                }
                int tc = m.idx.Count / 3;
                for (int t = 0; t < tc; t++)
                {
                    int ia = m.idx[t * 3], ib = m.idx[t * 3 + 1], ic = m.idx[t * 3 + 2];
                    // 背面剔除：几何法线（顶点法线之和）背向相机则跳过
                    float gx = nx[ia] + nx[ib] + nx[ic], gy = ny[ia] + ny[ib] + ny[ic], gz = nz[ia] + nz[ib] + nz[ic];
                    float mx = (wx[ia] + wx[ib] + wx[ic]) * 0.3333f - _camPos.x;
                    float my = (wy[ia] + wy[ib] + wy[ic]) * 0.3333f - _camPos.y;
                    float mz = (wz[ia] + wz[ib] + wz[ic]) * 0.3333f - _camPos.z;
                    if (gx * mx + gy * my + gz * mz > 0f) continue;
                    byte flag = m.flag[ia];
                    RasterTri(ia, ib, ic, sx, sy, sw, cr, cg, cb, nx, ny, nz, wx, wy, wz, flag, pid);
                }
            }
        }

        private void RasterTri(int ia, int ib, int ic,
            float[] sx, float[] sy, float[] sw,
            float[] crs, float[] cgs, float[] cbs,
            float[] nxs, float[] nys, float[] nzs,
            float[] wxs, float[] wys, float[] wzs, byte flag, short pid)
        {
            float x0 = sx[ia], y0 = sy[ia], x1 = sx[ib], y1 = sy[ib], x2 = sx[ic], y2 = sy[ic];
            float area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (area > -1e-6f && area < 1e-6f) return;
            float invArea = 1f / area;
            int minX = (int)Math.Floor(Math.Min(x0, Math.Min(x1, x2)));
            int maxX = (int)Math.Ceiling(Math.Max(x0, Math.Max(x1, x2)));
            int minY = (int)Math.Floor(Math.Min(y0, Math.Min(y1, y2)));
            int maxY = (int)Math.Ceiling(Math.Max(y0, Math.Max(y1, y2)));
            if (minX < 0) minX = 0; if (minY < 0) minY = 0;
            if (maxX > RW - 1) maxX = RW - 1; if (maxY > RH - 1) maxY = RH - 1;
            if (minX > maxX || minY > maxY) return;

            float w0 = sw[ia], w1 = sw[ib], w2 = sw[ic];
            float cr0 = crs[ia], cg0 = cgs[ia], cb0 = cbs[ia];
            float cr1 = crs[ib], cg1 = cgs[ib], cb1 = cbs[ib];
            float cr2 = crs[ic], cg2 = cgs[ic], cb2 = cbs[ic];
            float nX0 = nxs[ia], nY0 = nys[ia], nZ0 = nzs[ia];
            float nX1 = nxs[ib], nY1 = nys[ib], nZ1 = nzs[ib];
            float nX2 = nxs[ic], nY2 = nys[ic], nZ2 = nzs[ic];
            float pX0 = wxs[ia], pY0 = wys[ia], pZ0 = wzs[ia];
            float pX1 = wxs[ib], pY1 = wys[ib], pZ1 = wzs[ib];
            float pX2 = wxs[ic], pY2 = wys[ic], pZ2 = wzs[ic];
            float lx = _light.x, ly = _light.y, lz = _light.z;
            float fwx = _rz.x, fwy = _rz.y, fwz = _rz.z;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f;
                int row = y * RW;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float e0 = ((x1 - px) * (y2 - py) - (x2 - px) * (y1 - py)) * invArea;
                    float e1 = ((x2 - px) * (y0 - py) - (x0 - px) * (y2 - py)) * invArea;
                    float e2 = 1f - e0 - e1;
                    if (e0 < -0.0001f || e1 < -0.0001f || e2 < -0.0001f) continue;
                    float ww = e0 * w0 + e1 * w1 + e2 * w2;
                    int idx = row + x;
                    if (ww <= _depth[idx]) continue;

                    float kk = 1f / ww;
                    float b0 = e0 * w0 * kk, b1 = e1 * w1 * kk, b2 = e2 * w2 * kk;

                    float nX = nX0 * b0 + nX1 * b1 + nX2 * b2;
                    float nY = nY0 * b0 + nY1 * b1 + nY2 * b2;
                    float nZ = nZ0 * b0 + nZ1 * b1 + nZ2 * b2;
                    float nl2 = nX * nX + nY * nY + nZ * nZ;
                    if (nl2 > 1e-8f) { float il = 1f / (float)Math.Sqrt(nl2); nX *= il; nY *= il; nZ *= il; }
                    float ndl = nX * lx + nY * ly + nZ * lz;

                    float R = cr0 * b0 + cr1 * b1 + cr2 * b2;
                    float G = cg0 * b0 + cg1 * b1 + cg2 * b2;
                    float B = cb0 * b0 + cb1 * b1 + cb2 * b2;

                    float shade;
                    float rim = 0f, spec = 0f;
                    if (flag == Shade.Flat) { shade = 1f; }
                    else if (flag == Shade.Glass)
                    {
                        shade = 0.85f + 0.35f * ndl;
                        rim = 0.45f;
                        spec = ndl > 0.70f ? 0.40f : 0f;
                    }
                    else if (flag == Shade.Metal)
                    {
                        shade = ndl > 0.22f ? 1.06f : 0.68f;
                        spec = ndl > 0.80f ? 0.55f : 0f;
                        rim = 0.10f;
                    }
                    else
                    {
                        shade = ndl > 0.26f ? 1.0f : (ndl > -0.16f ? 0.80f : 0.60f);
                        rim = 0.16f;
                    }
                    if (rim > 0f)
                    {
                        float ndv = nX * fwx + nY * fwy + nZ * fwz;
                        if (ndv < 0) ndv = -ndv;
                        float rf = (1f - ndv); rf = rf * rf * rim;
                        R += rf * 150f; G += rf * 175f; B += rf * 190f;
                    }
                    if (spec > 0f)
                    {
                        float wxp = (pX0 * b0 + pX1 * b1 + pX2 * b2);
                        float wyp = (pY0 * b0 + pY1 * b1 + pY2 * b2);
                        float wzp = (pZ0 * b0 + pZ1 * b1 + pZ2 * b2);
                        float s = (float)Math.Sin((wxp * 0.7f + wyp * 0.9f + wzp * 0.3f) * 34f);
                        if (s > 0.70f) { R += 255f * spec; G += 250f * spec; B += 235f * spec; }
                    }
                    R *= shade; G *= shade; B *= shade;
                    int ri = (int)R, gi = (int)G, bi = (int)B;
                    if (ri > 255) ri = 255; if (gi > 255) gi = 255; if (bi > 255) bi = 255;
                    if (ri < 0) ri = 0; if (gi < 0) gi = 0; if (bi < 0) bi = 0;
                    _color[idx] = (ri << 16) | (gi << 8) | bi;
                    _depth[idx] = ww;
                    _part[idx] = pid;
                    _nrm[idx] = ((int)(nX * 127f) & 0xFF) | (((int)(nY * 127f) & 0xFF) << 8) | (((int)(nZ * 127f) & 0xFF) << 16);
                }
            }
        }

        /// <summary>描边 + 降采样，写入 Out（0xAARRGGBB，非预乘）。</summary>
        public void Resolve(int inkColor, float depthTol)
        {
            int RWm = RW - 1, RHm = RH - 1;
            for (int y = 0; y < RH; y++)
            {
                for (int x = 0; x < RW; x++)
                {
                    int i = y * RW + x;
                    if (_part[i] < 0) { _part[i] = -2; continue; }
                    if (IsEdge(x, y, i, RWm, RHm, depthTol)) { _color[i] = inkColor; }
                }
            }
            if (SS == 1)
            {
                for (int i = 0; i < W * H; i++)
                {
                    if (_part[i] < 0) { Out[i] = 0; continue; }
                    Out[i] = unchecked((int)0xFF000000) | _color[i];
                }
                return;
            }
            int ss2 = SS * SS;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int ar = 0, ag = 0, ab = 0, cov = 0;
                    for (int j = 0; j < SS; j++)
                    {
                        int row = (y * SS + j) * RW + x * SS;
                        for (int i2 = 0; i2 < SS; i2++)
                        {
                            int p = row + i2;
                            if (_part[p] < 0) continue;
                            int c = _color[p];
                            ar += (c >> 16) & 255; ag += (c >> 8) & 255; ab += c & 255; cov++;
                        }
                    }
                    int o = y * W + x;
                    if (cov == 0) { Out[o] = 0; continue; }
                    int a = (cov * 255) / ss2;
                    Out[o] = (a << 24) | ((ar / cov) << 16) | ((ag / cov) << 8) | (ab / cov);
                }
            }
        }

        private bool IsEdge(int x, int y, int i, int RWm, int RHm, float depthTol)
        {
            int p = _part[i];
            float d = _depth[i];
            int n0 = _nrm[i];
            if (x > 0 && Check(i - 1, p, d, n0, depthTol)) return true;
            if (x < RWm && Check(i + 1, p, d, n0, depthTol)) return true;
            if (y > 0 && Check(i - RW, p, d, n0, depthTol)) return true;
            if (y < RHm && Check(i + RW, p, d, n0, depthTol)) return true;
            if (x > 0 && y > 0 && Check(i - RW - 1, p, d, n0, depthTol)) return true;
            if (x < RWm && y > 0 && Check(i - RW + 1, p, d, n0, depthTol)) return true;
            if (x > 0 && y < RHm && Check(i + RW - 1, p, d, n0, depthTol)) return true;
            if (x < RWm && y < RHm && Check(i + RW + 1, p, d, n0, depthTol)) return true;
            return false;
        }

        private bool Check(int j, int p, float d, int n0, float depthTol)
        {
            int q = _part[j];
            if (q == -2) return true;              // 对背景：轮廓线
            if (q != p) return true;               // 不同部件：内轮廓线
            float d2 = _depth[j];
            if (Math.Abs(d - d2) > depthTol) return true;
            int n1 = _nrm[j];
            if ((n0 ^ n1) != 0)
            {
                float ax = (sbyte)(n0 & 255) / 127f, ay = (sbyte)((n0 >> 8) & 255) / 127f, az = (sbyte)((n0 >> 16) & 255) / 127f;
                float bx = (sbyte)(n1 & 255) / 127f, by = (sbyte)((n1 >> 8) & 255) / 127f, bz = (sbyte)((n1 >> 16) & 255) / 127f;
                float dot = ax * bx + ay * by + az * bz;
                if (dot < 0.45f) return true;
            }
            return false;
        }
    }
}