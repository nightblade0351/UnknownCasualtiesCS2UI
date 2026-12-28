using System;
using System.Collections.Generic;

namespace UCCS2.Stage
{
    /// <summary>三维向量（纯 C#，模组与离线预览工具共用）。</summary>
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static V3 operator *(V3 a, float s) { return new V3(a.x * s, a.y * s, a.z * s); }
        public static V3 operator /(V3 a, float s) { float i = 1f / s; return new V3(a.x * i, a.y * i, a.z * i); }
        public static V3 operator -(V3 a) { return new V3(-a.x, -a.y, -a.z); }

        public static float Dot(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static V3 Cross(V3 a, V3 b)
        {
            return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }
        public static V3 Lerp(V3 a, V3 b, float t) { return new V3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t); }
        public float Length() { return (float)Math.Sqrt(x * x + y * y + z * z); }
        public V3 Normalized()
        {
            float l = (float)Math.Sqrt(x * x + y * y + z * z);
            if (l < 1e-8f) return new V3(0, 1, 0);
            return new V3(x / l, y / l, z / l);
        }
    }

    /// <summary>4x4 矩阵（行向量约定：v' = v * M，平移在第 4 行）。</summary>
    public struct M4
    {
        public float m00, m01, m02, m03;
        public float m10, m11, m12, m13;
        public float m20, m21, m22, m23;
        public float m30, m31, m32, m33;

        public static M4 Identity()
        {
            M4 r = new M4();
            r.m00 = 1; r.m11 = 1; r.m22 = 1; r.m33 = 1;
            return r;
        }

        public static M4 Mul(M4 a, M4 b)
        {
            M4 r = new M4();
            r.m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20 + a.m03 * b.m30;
            r.m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21 + a.m03 * b.m31;
            r.m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22 + a.m03 * b.m32;
            r.m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03 * b.m33;
            r.m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20 + a.m13 * b.m30;
            r.m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21 + a.m13 * b.m31;
            r.m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22 + a.m13 * b.m32;
            r.m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13 * b.m33;
            r.m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20 + a.m23 * b.m30;
            r.m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21 + a.m23 * b.m31;
            r.m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22 + a.m23 * b.m32;
            r.m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23 * b.m33;
            r.m30 = a.m30 * b.m00 + a.m31 * b.m10 + a.m32 * b.m20 + a.m33 * b.m30;
            r.m31 = a.m30 * b.m01 + a.m31 * b.m11 + a.m32 * b.m21 + a.m33 * b.m31;
            r.m32 = a.m30 * b.m02 + a.m31 * b.m12 + a.m32 * b.m22 + a.m33 * b.m32;
            r.m33 = a.m30 * b.m03 + a.m31 * b.m13 + a.m32 * b.m23 + a.m33 * b.m33;
            return r;
        }

        public static M4 Translate(float x, float y, float z)
        {
            M4 r = Identity();
            r.m30 = x; r.m31 = y; r.m32 = z;
            return r;
        }
        public static M4 Scale(float x, float y, float z)
        {
            M4 r = new M4();
            r.m00 = x; r.m11 = y; r.m22 = z; r.m33 = 1;
            return r;
        }
        public static M4 RotX(float deg)
        {
            float a = deg * 0.0174532924f; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            M4 r = Identity();
            r.m11 = c; r.m12 = s; r.m21 = -s; r.m22 = c;
            return r;
        }
        public static M4 RotY(float deg)
        {
            float a = deg * 0.0174532924f; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            M4 r = Identity();
            r.m00 = c; r.m02 = -s; r.m20 = s; r.m22 = c;
            return r;
        }
        public static M4 RotZ(float deg)
        {
            float a = deg * 0.0174532924f; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            M4 r = Identity();
            r.m00 = c; r.m01 = s; r.m10 = -s; r.m11 = c;
            return r;
        }
        /// <summary>欧拉角（度）：与 Unity 相同顺序 —— 先 Z，再 X，再 Y。</summary>
        public static M4 Euler(float x, float y, float z)
        {
            return Mul(Mul(RotZ(z), RotX(x)), RotY(y));
        }

        public V3 Point(V3 p)
        {
            return new V3(
                p.x * m00 + p.y * m10 + p.z * m20 + m30,
                p.x * m01 + p.y * m11 + p.z * m21 + m31,
                p.x * m02 + p.y * m12 + p.z * m22 + m32);
        }
        public V3 Dir(V3 p)
        {
            return new V3(
                p.x * m00 + p.y * m10 + p.z * m20,
                p.x * m01 + p.y * m11 + p.z * m21,
                p.x * m02 + p.y * m12 + p.z * m22);
        }
    }

    /// <summary>顶点着色常量：与渲染器约定一致。</summary>
    public static class Shade
    {
        public const byte Toon = 0;      // 双色阶卡通光照
        public const byte Glass = 1;     // 面罩玻璃：深色 + 斜向高光条
        public const byte Flat = 2;      // 不受光（轮廓/发光/纯色）
        public const byte Metal = 3;     // 金属：更强的高光带
    }

    public static class Col
    {
        public static int Rgb(int hex) { return hex & 0xFFFFFF; }
        public static int Mix(int a, int b, float t)
        {
            int ar = (a >> 16) & 255, ag = (a >> 8) & 255, ab = a & 255;
            int br = (b >> 16) & 255, bg = (b >> 8) & 255, bb = b & 255;
            int r = (int)(ar + (br - ar) * t), g = (int)(ag + (bg - ag) * t), bl = (int)(ab + (bb - ab) * t);
            if (r < 0) r = 0; if (r > 255) r = 255;
            if (g < 0) g = 0; if (g > 255) g = 255;
            if (bl < 0) bl = 0; if (bl > 255) bl = 255;
            return (r << 16) | (g << 8) | bl;
        }
        public static int Scale(int c, float f)
        {
            int r = (int)(((c >> 16) & 255) * f), g = (int)(((c >> 8) & 255) * f), b = (int)((c & 255) * f);
            if (r > 255) r = 255; if (g > 255) g = 255; if (b > 255) b = 255;
            return (r << 16) | (g << 8) | b;
        }
    }
}