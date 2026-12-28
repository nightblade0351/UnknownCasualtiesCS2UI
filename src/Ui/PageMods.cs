using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>模组列表：只读展示 BepInEx 已加载插件（名称 / 版本 / GUID / 位置）。</summary>
    public class PageMods : PageBase
    {
        public override string Id { get { return MenuRoot.PageMods; } }

        private RectTransform _viewport, _content;
        private WheelScroller _scroller;
        private Text _count;
        private bool _built;

        private sealed class Marquee
        {
            public RectTransform rt;
            public float maxOffset, width, time;
        }
        private readonly List<Marquee> _marquees = new List<Marquee>();
        private const float NameViewW = 420f;
        private const float MarqueeSpeed = 32f;
        private const float MarqueePause = 1.2f;

        protected override void Build()
        {
            Text title = Ui.Txt(Root, "Title", I18n.T("mods.title"), 34, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 60f, -78f, 600f, 46f);
            _count = Ui.Txt(Root, "Count", "", 18, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(_count.rectTransform, Ui.TL, Ui.TL, 60f, -126f, 600f, 26f);
            Text hint = Ui.Txt(Root, "Hint", I18n.T("mods.hint"), 16, Theme.TextDis, TextAnchor.MiddleRight);
            Ui.Place(hint.rectTransform, Ui.TR, Ui.TR, -120f, -124f, 660f, 26f);
            // 模组设置统一入口：以后模组相关设置都从模组列表这里或各行的“设置”按钮进入。
            BuildManagerShortcut();
            SmallButton(Root, "ModSettingsBtn", I18n.IsZh ? "模组设置" : "Mod Settings", 1650f, 78f, 150f, 38f, delegate
            {
                M.OpenModSettings("");
            }, true);
            Image line = Ui.Img(Root, "Line", Theme.Line, 0.8f);
            Ui.Place(line.rectTransform, Ui.TC, Ui.TC, -30f, -156f, 1740f, 1.5f);

            _viewport = Ui.Node(Root, "Viewport");
            _viewport.anchorMin = new Vector2(0.5f, 0f); _viewport.anchorMax = new Vector2(0.5f, 1f); _viewport.pivot = new Vector2(0.5f, 0.5f);
            _viewport.anchoredPosition = new Vector2(-30f, -92f); // 右侧给好友栏和滚动条留位
            _viewport.sizeDelta = new Vector2(1740f, -270f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = _viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0f); hit.raycastTarget = true;
            _scroller = _viewport.gameObject.AddComponent<WheelScroller>();
            _scroller.viewport = _viewport;
            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero; _content.sizeDelta = new Vector2(0f, 100f);
            _scroller.content = _content;
        }

        public override void OnShow()
        {
            Rebuild();
        }

        public override void OnHide()
        {
            _marquees.Clear();
        }

        public override void Tick()
        {
            // 长模组名在固定宽度视口内自动滚动（走完停 1.2s，再回开头），不压到版本/GUID。
            if (_marquees.Count == 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            for (int i = 0; i < _marquees.Count; i++)
            {
                Marquee m = _marquees[i];
                if (m == null || m.rt == null || m.maxOffset <= 1f) continue;
                m.time += dt;
                float travel = m.maxOffset / MarqueeSpeed;
                float cycle = MarqueePause + travel + MarqueePause;
                float t = m.time % cycle;
                float x;
                if (t < MarqueePause) x = 0f;
                else if (t < MarqueePause + travel) x = -(t - MarqueePause) * MarqueeSpeed;
                else x = -m.maxOffset;
                m.rt.anchoredPosition = new Vector2(x, 0f);
            }
        }

        private void Rebuild()
        {
            Ui.Clear(_content);
            _marquees.Clear();
            List<ModEntry> mods = GameBridge.LoadedMods();
            _count.text = I18n.F("mods.count", mods.Count);
            float y = 0f;
            for (int i = 0; i < mods.Count; i++)
            {
                ModEntry m = mods[i];
                RectTransform row = Ui.Node(_content, "Mod" + i);
                row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, -y);
                row.sizeDelta = new Vector2(0f, 64f);
                Image bg = Ui.Rounded(row, "Bg", 0x182026, 0.9f, 4);
                Ui.Fill(bg.rectTransform);
                if (m.isSelf)
                {
                    Image bar = Ui.Img(row, "Bar", Theme.Accent, 0.95f);
                    Ui.Place(bar.rectTransform, Ui.ML, Ui.ML, 0f, 0f, 3f, 64f);
                }
                Image ic = Ui.Icon(row, "Icon", "cube", m.isSelf ? Theme.Accent2 : Theme.TextDim, 1f, 28f);
                Ui.Place(ic.rectTransform, Ui.ML, Ui.ML, 22f, 0f, 28f, 28f);
                // 名称放入固定宽度视口：短的直接显示；长的由 Tick 自动横向滚动，超出部分裁剪，不再压住版本/GUID。
                RectTransform nv = Ui.Node(row, "NameView");
                nv.anchorMin = Ui.ML; nv.anchorMax = Ui.ML; nv.pivot = Ui.ML;
                nv.anchoredPosition = new Vector2(62f, 0f); nv.sizeDelta = new Vector2(NameViewW, 30f);
                nv.gameObject.AddComponent<RectMask2D>();
                Text nm = Ui.Txt(nv, "Name", m.name, 21, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
                nm.raycastTarget = false;
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                nm.verticalOverflow = VerticalWrapMode.Truncate;
                nm.supportRichText = false;
                float need = nm.preferredWidth;
                if (need < 1f || float.IsNaN(need)) need = m.name.Length * 13f;
                need = Mathf.Max(NameViewW, need + 8f);
                nm.rectTransform.anchorMin = Ui.ML; nm.rectTransform.anchorMax = Ui.ML; nm.rectTransform.pivot = Ui.ML;
                nm.rectTransform.anchoredPosition = new Vector2(0f, 0f);
                nm.rectTransform.sizeDelta = new Vector2(need, 30f);
                if (need > NameViewW + 2f)
                {
                    Marquee mq = new Marquee();
                    mq.rt = nm.rectTransform; mq.maxOffset = need - NameViewW; mq.width = need;
                    _marquees.Add(mq);
                }
                Text ver = Ui.Txt(row, "Ver", "v" + m.version, 17, Theme.Accent2, TextAnchor.MiddleLeft);
                Ui.Place(ver.rectTransform, Ui.ML, Ui.ML, 500f, 0f, 130f, 26f);
                Text guid = Ui.Txt(row, "Guid", m.guid, 16, Theme.TextDim, TextAnchor.MiddleLeft);
                Ui.Place(guid.rectTransform, Ui.ML, Ui.ML, 640f, 0f, 520f, 26f);
                // 若模组在商城里对应到已安装模组且有更新，在“设置”左侧显示更新按钮（点开商城详情更新）。
                NexusModInfo nupd = NexusStore.UpdateForLoadedMod(m);
                if (nupd != null)
                {
                    Button ub = Ui.Area(row, "Update");
                    RectTransform urt = ub.GetComponent<RectTransform>();
                    urt.anchorMin = Ui.MR; urt.anchorMax = Ui.MR; urt.pivot = Ui.MR;
                    urt.anchoredPosition = new Vector2(-220f, 0f); urt.sizeDelta = new Vector2(88f, 32f);
                    Image ubg = Ui.Rounded(urt, "Bg", 0xa8641f, 1f, 3); Ui.Fill(ubg.rectTransform);
                    Text ut = Ui.Txt(urt, "T", I18n.IsZh ? "更新" : "Update", 15, 0xffffff, TextAnchor.MiddleCenter, 1f, true);
                    Ui.Fill(ut.rectTransform, 3f, 0f, 3f, 0f);
                    ut.raycastTarget = false;
                    HoverFx ufx = ub.GetComponent<HoverFx>();
                    ufx.tint = ubg; ufx.normal = Theme.C(0xa8641f); ufx.hover = Theme.C(0xc57a2b); ufx.press = Theme.C(0x7a4814);
                    ufx.scaleTarget = urt; ufx.hoverScale = 1.02f; ufx.pressScale = .98f;
                    int mid = nupd.modId;
                    ufx.onClick = delegate { M.OpenStoreMod(mid, MenuRoot.PageMods); };
                }
                if (m.isSelf)
                {
                    Text self = Ui.Txt(row, "Self", I18n.T("mods.self"), 16, Theme.Accent2, TextAnchor.MiddleRight);
                    Ui.Place(self.rectTransform, Ui.MR, Ui.MR, -112f, 0f, 100f, 26f);
                }
                // 每个模组都预留“设置”按钮：已适配=蓝色可用；未适配=暗色，点进去显示占位说明。
                bool adapted = ModSettingsRegistry.Has(m.guid);
                Button sb = Ui.Area(row, "Settings");
                RectTransform srt = sb.GetComponent<RectTransform>();
                srt.anchorMin = Ui.MR; srt.anchorMax = Ui.MR; srt.pivot = Ui.MR;
                srt.anchoredPosition = new Vector2(-16f, 0f); srt.sizeDelta = new Vector2(84f, 32f);
                Image sbg = Ui.Rounded(srt, "Bg", adapted ? 0x2d6b96 : 0x1c2b3a, 1f, 3); Ui.Fill(sbg.rectTransform);
                Text sbt = Ui.Txt(srt, "T", I18n.IsZh ? "设置" : "Settings", 15, adapted ? 0xffffff : 0x7f95aa, TextAnchor.MiddleCenter, 1f, true);
                Ui.Fill(sbt.rectTransform, 3f, 0f, 3f, 0f);
                HoverFx sfx = sb.GetComponent<HoverFx>();
                sfx.tint = sbg;
                sfx.normal = Theme.C(adapted ? 0x2d6b96 : 0x1c2b3a);
                sfx.hover = Theme.C(adapted ? 0x3987bc : 0x263b50);
                sfx.press = Theme.C(adapted ? 0x225474 : 0x142433);
                sfx.scaleTarget = srt; sfx.hoverScale = 1.02f; sfx.pressScale = .98f;
                sfx.onClick = delegate { M.OpenModSettings(m.guid); };
                y += 70f;
            }
            _content.sizeDelta = new Vector2(0f, y + 20f);
            float viewH = _viewport.rect.height;
            _scroller.minY = 0f;
            _scroller.maxY = Mathf.Max(0f, (y + 20f) - viewH);
        }

        private static Button SmallButton(Transform parent, string name, string label, float x, float yTop, float w, float h, Action onClick, bool primary)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            int rgb = primary ? 0x2d6b96 : 0x1d3349;
            int hov = primary ? 0x3987bc : 0x2b4b68;
            int prs = primary ? 0x225474 : 0x142638;
            Image bg = Ui.Rounded(rt, "Bg", rgb, 1f, 3); Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, 17, 0xffffff, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 4f, 0f, 4f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(rgb); fx.hover = Theme.C(hov); fx.press = Theme.C(prs);
            fx.scaleTarget = rt; fx.hoverScale = 1.02f; fx.pressScale = .98f;
            fx.onClick = onClick;
            return b;
        }
        private static string FindExternalManager()
        {
            string root = System.IO.Path.GetDirectoryName(Application.dataPath);
            foreach (string dir in new string[] { root, System.IO.Path.Combine(root, "CU Mod Manager"), System.IO.Path.Combine(root, "CUModManager") })
                foreach (string file in new string[] { "CU Mod Manager.exe", "CUModManager.exe", "C U Mod Manager.exe" })
                {
                    string candidate = System.IO.Path.Combine(dir, file);
                    if (System.IO.File.Exists(candidate)) return candidate;
                }
            return null;
        }

        private void BuildManagerShortcut()
        {
            string path = FindExternalManager();
            Button button = Ui.Area(Root, "ManagerShortcut");
            RectTransform rect = button.GetComponent<RectTransform>();
            Ui.Place(rect, Ui.TL, Ui.TL, 1400f, -78f, 238f, 38f);
            Image bg = Ui.Rounded(rect, "Background", 0x1d3349, 1f, 4); Ui.Fill(bg.rectTransform);
            Text label = Ui.Txt(rect, "Label", "CU Mod Manager ↗", 16, Theme.Text, TextAnchor.MiddleCenter);
            Ui.Fill(label.rectTransform); label.raycastTarget = false;
            HoverFx fx = button.GetComponent<HoverFx>(); fx.whiteHover = false;
            fx.tint = bg; fx.normal = Theme.C(0x1d3349); fx.hover = Theme.C(0x2b4b68); fx.press = Theme.C(0x142638);
            if (path == null) {
                button.interactable = false; fx.enabled = false;
                rect.gameObject.AddComponent<CanvasGroup>().alpha = .42f; return;
            }
            bool armed = false; float until = 0f;
            fx.onClick = delegate {
                if (!armed || Time.unscaledTime > until) {
                    armed = true; until = Time.unscaledTime + 5f;
                    label.text = I18n.IsZh ? "确认启动外部管理器" : "Launch external app?"; return;
                }
                armed = false; label.text = "CU Mod Manager ↗";
                try {
                    if (FindExternalManager() != path) return;
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) {
                        WorkingDirectory = System.IO.Path.GetDirectoryName(path), UseShellExecute = false
                    });
                } catch (System.Exception ex) { label.text = I18n.IsZh ? "启动失败" : "Launch failed"; Log.Warn(ex.Message); }
            };
        }

    }
}