using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>运行时构建 uGUI 的工具集。</summary>
    public static class Ui
    {
        public static readonly Vector2 TL = new Vector2(0f, 1f);
        public static readonly Vector2 TC = new Vector2(0.5f, 1f);
        public static readonly Vector2 TR = new Vector2(1f, 1f);
        public static readonly Vector2 ML = new Vector2(0f, 0.5f);
        public static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 MR = new Vector2(1f, 0.5f);
        public static readonly Vector2 BL = new Vector2(0f, 0f);
        public static readonly Vector2 BC = new Vector2(0.5f, 0f);
        public static readonly Vector2 BR = new Vector2(1f, 0f);

        private static Font _font;

        /// <summary>重新解析游戏当前字体（菜单重建/切换语言后调用），使 UI 字体跟随游戏字体变化。</summary>
        internal static void ResetFont() { _font = null; }

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    try { _font = GameFont.Pick(); } catch { _font = null; }
                    if (_font == null)
                    {
                        string[] names;
                        if (I18n.IsZh) names = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "SimSun", "Arial" };
                        else names = new string[] { "Segoe UI", "Tahoma", "Arial" };
                        _font = UnityEngine.Font.CreateDynamicFontFromOSFont(names, 32);
                    }
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        public static RectTransform Node(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            rt.anchoredPosition3D = Vector3.zero;
            return rt;
        }

        /// <summary>按锚点放置（x 向右、y 向上为正的偏移）。</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>拉伸填满父级并留出边距。</summary>
        public static RectTransform Fill(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Img(Transform parent, string name, int rgb, float a = 1f)
        {
            RectTransform rt = Node(parent, name);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = null;
            im.color = Theme.C(rgb, a);
            im.raycastTarget = false;
            return im;
        }

        public static Image Sprite(Transform parent, string name, Sprite sp, int rgb, float a = 1f, Image.Type type = Image.Type.Simple)
        {
            RectTransform rt = Node(parent, name);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = sp;
            im.type = type;
            if (type == Image.Type.Sliced) im.pixelsPerUnitMultiplier = 1f;
            im.color = Theme.C(rgb, a);
            im.raycastTarget = false;
            return im;
        }

        public static Image Rounded(Transform parent, string name, int rgb, float a, int radius)
        {
            return Sprite(parent, name, SpriteBank.Rounded(radius), rgb, a, Image.Type.Sliced);
        }

        public static Image Icon(Transform parent, string name, string icon, int rgb, float a, float size)
        {
            Image im = Sprite(parent, name, Icons.Get(icon), rgb, a);
            im.rectTransform.sizeDelta = new Vector2(size, size);
            return im;
        }

        public static Text Txt(Transform parent, string name, string s, int size, int rgb, TextAnchor anchor, float a = 1f, bool bold = false)
        {
            RectTransform rt = Node(parent, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.text = s;
            t.color = Theme.C(rgb, a);
            t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            // 按钮/可点击行内的文字自动缩字，避免英文切换后长标签溢出按钮。
            bool buttonLabel = parent != null && (parent.GetComponent<Button>() != null || parent.GetComponent<HoverFx>() != null);
            if (buttonLabel)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMaxSize = size;
                t.resizeTextMinSize = Mathf.Max(8, Mathf.RoundToInt(size * 0.62f));
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return t;
        }

        /// <summary>单行文本自动缩字到指定最小字号，避免英文比中文长时压到相邻控件。</summary>
        public static Text Fit(Text t, int minSize)
        {
            if (t == null) return t;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(8, minSize);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static Text Wrap(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text WithShadow(Text t)
        {
            Shadow sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        /// <summary>透明可点击区域（带 Button + HoverFx）。</summary>
        public static Button Area(Transform parent, string name)
        {
            RectTransform rt = Node(parent, name);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = null;
            im.color = new Color(1f, 1f, 1f, 0f);
            im.raycastTarget = true;
            Button b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = im;
            HoverFx h = rt.gameObject.AddComponent<HoverFx>();
            return b;
        }

        public static CanvasGroup Group(GameObject go)
        {
            CanvasGroup g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            return g;
        }

        public static void Destroy(GameObject go)
        {
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static Color Lerp(Color a, Color b, float t) { return Color.Lerp(a, b, t); }
    }
}