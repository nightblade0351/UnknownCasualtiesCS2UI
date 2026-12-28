using UnityEngine;

namespace UCCS2
{
    /// <summary>CS2 风格的配色与常用颜色转换。</summary>
    public static class Theme
    {
        public const int Bg0 = 0x0e1317;      // 最深背景
        public const int Bg1 = 0x151b20;      // 背景
        public const int Bg2 = 0x1c242a;      // 顶栏
        public const int Panel = 0x1e262c;    // 面板
        public const int Panel2 = 0x27313a;   // 面板高亮
        public const int Panel3 = 0x33404b;   // 悬停
        public const int Line = 0x3b4751;     // 分隔线
        public const int Line2 = 0x4c5b66;
        public const int Text = 0xe9edef;
        public const int TextDim = 0x9dabb2;
        public const int TextDis = 0x5d686f;
        public const int Accent = 0x4fa3dd;
        public const int Accent2 = 0x86c8f0;
        public const int Green = 0x3d9646;
        public const int Green2 = 0x52bb5c;
        public const int GreenDk = 0x2c6d33;
        public const int Red = 0xb0463d;
        public const int Red2 = 0xd05a50;
        public const int Yellow = 0xe6b93c;
        public const int Shadow = 0x000000;

        public static Color C(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        public static Color C(int rgb, float a, float mul)
        {
            return new Color((((rgb >> 16) & 255) / 255f) * mul, (((rgb >> 8) & 255) / 255f) * mul, ((rgb & 255) / 255f) * mul, a);
        }
    }
}