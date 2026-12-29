using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>可复用的 CS2 风格横向页签。
    /// primary=true：一级大页签（选中白色文字 + 底部亮线）。
    /// primary=false：二级横向菜单（选中蓝色底板 + 白色文字），用于页面内切换，例如联机设置 / 本机设置。</summary>
    public class TabStrip
    {
        public RectTransform Root;
        public bool Primary;
        public int Selected;

        /// <summary>给横向菜单加一层整宽深色底条，用来区分层级（2=页面一级页签，3=页面二级页签）。
        /// 顶栏本身已有底条；二级用深蓝灰、三级用近黑，两层之间有细分隔线，像 CS2 的阶梯式菜单栏。</summary>
        public static void Backdrop(Transform parent, int tier, float top, float height)
        {
            RectTransform rt = Ui.Node(parent, tier == 2 ? "Tier2Bar" : "Tier3Bar");
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -top); rt.sizeDelta = new Vector2(0f, height);
            Image bg = Ui.Img(rt, "Bg", tier == 2 ? 0x12273a : 0x08131d, tier == 2 ? .95f : .97f);
            Ui.Fill(bg.rectTransform);
            Image line = Ui.Img(rt, "Line", tier == 2 ? 0x2a4d67 : 0x1c3448, .6f);
            line.rectTransform.anchorMin = new Vector2(0f, 0f); line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(.5f, 0f); line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        public static TabStrip Create(Transform parent, string[] labels, int selected, bool primary, float topY, Action<int> onSelect)
        {
            TabStrip s = new TabStrip();
            s.Primary = primary;
            s.Selected = Mathf.Clamp(selected, 0, Mathf.Max(0, labels.Length - 1));
            if (labels == null || labels.Length == 0) return s;
            // 字号层级：顶栏一级（23/31）> 页面一级页签（20）> 二级横向菜单（16）。
            float h = primary ? 54f : 42f;
            int fs = primary ? 20 : 16;
            float pad = primary ? 24f : 16f;
            float minW = primary ? 100f : 84f;
            float gap = primary ? 6f : 4f;

            RectTransform bar = Ui.Node(parent, primary ? "PrimaryTabs" : "SecondaryTabs");
            bar.anchorMin = Ui.TC; bar.anchorMax = Ui.TC; bar.pivot = Ui.TC;
            bar.anchoredPosition = new Vector2(0f, topY);
            bar.sizeDelta = new Vector2(100f, h);
            s.Root = bar;

            int n = labels.Length;
            Button[] btns = new Button[n];
            RectTransform[] rts = new RectTransform[n];
            Image[] plates = new Image[n];
            Text[] texts = new Text[n];
            Image[] inds = new Image[n];
            float[] widths = new float[n];
            for (int i = 0; i < n; i++)
            {
                bool sel = i == s.Selected;
                Button b = Ui.Area(bar, "Tab" + i);
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
                rt.anchoredPosition = new Vector2(0f, 0f); rt.sizeDelta = new Vector2(100f, h);
                Image plate = Ui.Rounded(rt, "Plate", primary ? 0xdfeeff : 0x2f6285, 0f, primary ? 2 : 4);
                Ui.Fill(plate.rectTransform, primary ? 0f : 2f, primary ? 6f : 3f, primary ? 0f : 2f, primary ? 0f : 3f);
                int baseCol = sel ? 0xffffff : (primary ? 0xcdd9e5 : 0xc2d0de);
                Text t = Ui.Txt(rt, "Label", labels[i], fs, baseCol, TextAnchor.MiddleCenter, 1f, primary && sel);
                Ui.Fill(t.rectTransform, 0f, 0f, 0f, primary ? 2f : 0f);
                Image ind = Ui.Img(rt, "Ind", 0xbfe6ff, 0f);
                Ui.Place(ind.rectTransform, Ui.BC, Ui.BC, 0f, 0f, 80f, 2.5f);
                float tw;
                // 先按原始字号测宽，再启用自动缩字；否则 Best Fit 会把 preferredWidth 限制在初始 100 宽，英文长页签不会变宽。
                bool fitWas = t.resizeTextForBestFit;
                t.resizeTextForBestFit = false;
                try { tw = t.preferredWidth; } catch { tw = labels[i].Length * fs; }
                t.resizeTextForBestFit = fitWas;
                float w = Mathf.Max(minW, tw + pad * 2f);
                widths[i] = w;

                btns[i] = b; rts[i] = rt; plates[i] = plate; texts[i] = t; inds[i] = ind;
                int idx = i;
                HoverFx fx = b.GetComponent<HoverFx>();
                fx.autoTint = true; fx.tint = plate;
                fx.whiteHover = false;   // 页签自带底板高亮
                fx.speed = 18f;
                fx.onClick = delegate { if (onSelect != null) onSelect(idx); };
                if (primary)
                {
                    // 悬停改为白色高亮底板；选中仍保留接近 CS2 顶栏的深蓝灰底板。
                    fx.normal = Theme.C(0x7f9cb5, sel ? .22f : 0f);
                    fx.hover = sel ? Theme.C(0x8fb0ca, .30f) : new Color(1f, 1f, 1f, .12f);
                    fx.press = Theme.C(0x6f8aa2, .28f);
                    fx.onEnter = delegate { if (!sel) { t.color = Color.white; ind.color = new Color(1f, 1f, 1f, .55f); } };
                    fx.onExit = delegate { if (!sel) { t.color = Theme.C(0xcdd9e5); ind.color = new Color(1f, 1f, 1f, 0f); } };
                }
                else
                {
                    fx.normal = sel ? new Color(0.18f, 0.39f, 0.53f, .88f) : new Color(1f, 1f, 1f, 0f);
                    fx.hover = sel ? new Color(0.22f, 0.46f, 0.62f, .95f) : new Color(1f, 1f, 1f, .12f);
                    fx.press = new Color(0.14f, 0.32f, 0.44f, .95f);
                    fx.onEnter = delegate { if (!sel) t.color = Color.white; };
                    fx.onExit = delegate { if (!sel) t.color = Theme.C(0xc2d0de); };
                }
                if (sel)
                {
                    if (primary) ind.color = new Color(0.76f, 0.92f, 1f, .96f);
                    else plate.color = new Color(0.18f, 0.39f, 0.53f, .88f);
                }
            }

            float total = 0f;
            for (int i = 0; i < n; i++) total += widths[i] + (i > 0 ? gap : 0f);
            // 子页签以 bar 的左上角为原点排布；bar 本身以 TC 锚定，从而整条居中。
            float x = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = widths[i];
                rts[i].sizeDelta = new Vector2(w, h);
                rts[i].anchoredPosition = new Vector2(x, 0f);
                inds[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, w - 30f), 2.5f);
                if (i > 0)
                {
                    Image sep = Ui.Img(bar, "Sep" + i, 0xe4eefb, .16f);
                    Ui.Place(sep.rectTransform, Ui.TL, Ui.ML, x - gap * .5f, -h * .5f, 1f, h * .42f);
                }
                x += w + gap;
            }
            bar.sizeDelta = new Vector2(total, h);
            return s;
        }
    }
}
