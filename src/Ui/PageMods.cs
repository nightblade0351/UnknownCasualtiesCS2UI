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
        private Text _count, _toast;
        private float _toastT;
        private GameObject _deleteDialog;
        private ModEntry _deleteTarget;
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
            _toast = Ui.Txt(Root, "Toast", "", 17, 0xd8f0e0, TextAnchor.MiddleCenter);
            Ui.Place(_toast.rectTransform, Ui.BC, Ui.BC, 0f, 24f, 1200f, 30f);
            _toast.color = new Color(Theme.C(0xd8f0e0).r, Theme.C(0xd8f0e0).g, Theme.C(0xd8f0e0).b, 0f);
            _toast.raycastTarget = false;
        }

        public override void OnShow()
        {
            Rebuild();
        }

        public override void OnHide()
        {
            CloseDeleteDialog();
            _marquees.Clear();
        }

        public override void Tick()
        {
            if (_toastT > 0f)
            {
                _toastT -= Time.unscaledDeltaTime;
                Color c = _toast.color; c.a = Mathf.Clamp01(_toastT * 2f); _toast.color = c;
            }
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
                Image bg = Ui.Rounded(row, "Bg", m.disabled ? 0x141b20 : 0x182026, m.disabled ? 0.78f : 0.9f, 4);
                Ui.Fill(bg.rectTransform);
                if (m.isSelf)
                {
                    Image bar = Ui.Img(row, "Bar", Theme.Accent, 0.95f);
                    Ui.Place(bar.rectTransform, Ui.ML, Ui.ML, 0f, 0f, 3f, 64f);
                }
                Image ic = Ui.Icon(row, "Icon", "cube", m.isSelf ? Theme.Accent2 : (m.disabled ? 0x6f8396 : Theme.TextDim), 1f, 28f);
                Ui.Place(ic.rectTransform, Ui.ML, Ui.ML, 22f, 0f, 28f, 28f);
                // 名称固定视口：短名直显，长名跑马灯，不压版本/GUID。
                RectTransform nv = Ui.Node(row, "NameView");
                nv.anchorMin = Ui.ML; nv.anchorMax = Ui.ML; nv.pivot = Ui.ML;
                nv.anchoredPosition = new Vector2(62f, 0f); nv.sizeDelta = new Vector2(NameViewW, 30f);
                nv.gameObject.AddComponent<RectMask2D>();
                Text nm = Ui.Txt(nv, "Name", string.IsNullOrEmpty(m.name) ? "—" : m.name, 21, m.disabled ? 0x6f8396 : Theme.Text, TextAnchor.MiddleLeft, 1f, true);
                nm.raycastTarget = false;
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                nm.verticalOverflow = VerticalWrapMode.Truncate;
                nm.supportRichText = false;
                float need = nm.preferredWidth;
                if (need < 1f || float.IsNaN(need)) need = (m.name ?? "").Length * 13f;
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
                string verText = m.disabled ? (I18n.IsZh ? "已禁用" : "Disabled") : (m.pendingRestart ? (I18n.IsZh ? "待重启" : "Restart") : "v" + m.version);
                int verColor = m.disabled ? 0x7f95aa : (m.pendingRestart ? 0xffc36b : Theme.Accent2);
                Text ver = Ui.Txt(row, "Ver", verText, 17, verColor, TextAnchor.MiddleLeft);
                Ui.Place(ver.rectTransform, Ui.ML, Ui.ML, 500f, 0f, 130f, 26f);
                Text guid = Ui.Txt(row, "Guid", string.IsNullOrEmpty(m.guid) ? "—" : m.guid, 16, Theme.TextDim, TextAnchor.MiddleLeft);
                Ui.Place(guid.rectTransform, Ui.ML, Ui.ML, 640f, 0f, 500f, 26f);
                if (m.isSelf)
                {
                    Text self = Ui.Txt(row, "Self", I18n.T("mods.self"), 16, Theme.Accent2, TextAnchor.MiddleRight);
                    Ui.Place(self.rectTransform, Ui.MR, Ui.MR, -196f, 0f, 78f, 26f);
                    Ui.Fit(self, 10);
                }
                bool usable = !m.disabled && !m.pendingRestart;
                // 更新按钮（禁用/待重启的模组不显示）。
                if (usable)
                {
                    NexusModInfo nupd = NexusStore.UpdateForLoadedMod(m);
                    if (nupd != null)
                    {
                        Button ub = Ui.Area(row, "Update");
                        RectTransform urt = ub.GetComponent<RectTransform>();
                        urt.anchorMin = Ui.MR; urt.anchorMax = Ui.MR; urt.pivot = Ui.MR;
                        urt.anchoredPosition = new Vector2(-282f, 0f); urt.sizeDelta = new Vector2(88f, 32f);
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
                }
                // 设置按钮：禁用/待重启时不可用。
                bool adapted = usable && ModSettingsRegistry.Has(m.guid);
                Button sb = Ui.Area(row, "Settings");
                RectTransform srt = sb.GetComponent<RectTransform>();
                srt.anchorMin = Ui.MR; srt.anchorMax = Ui.MR; srt.pivot = Ui.MR;
                srt.anchoredPosition = new Vector2(-104f, 0f); srt.sizeDelta = new Vector2(84f, 32f);
                Image sbg = Ui.Rounded(srt, "Bg", adapted ? 0x2d6b96 : 0x1c2b3a, usable ? 1f : .55f, 3); Ui.Fill(sbg.rectTransform);
                Text sbt = Ui.Txt(srt, "T", I18n.IsZh ? "设置" : "Settings", 15, adapted ? 0xffffff : (usable ? 0x7f95aa : 0x5d686f), TextAnchor.MiddleCenter, 1f, true);
                Ui.Fill(sbt.rectTransform, 3f, 0f, 3f, 0f);
                HoverFx sfx = sb.GetComponent<HoverFx>();
                sfx.whiteHover = false;
                sfx.tint = sbg;
                sfx.normal = Theme.C(adapted ? 0x2d6b96 : 0x1c2b3a, usable ? 1f : .55f);
                sfx.hover = Theme.C(adapted ? 0x3987bc : 0x263b50);
                sfx.press = Theme.C(adapted ? 0x225474 : 0x142433);
                sfx.scaleTarget = srt; sfx.hoverScale = 1.02f; sfx.pressScale = .98f;
                sfx.interactable = usable;
                ModEntry sm = m;
                sfx.onClick = delegate { if (usable) M.OpenModSettings(sm.guid); };
                if (!usable)
                {
                    CanvasGroup scg = srt.gameObject.AddComponent<CanvasGroup>(); scg.alpha = .55f;
                }
                // 启用/禁用与删除图标按钮：设置、禁用、删除从左到右；禁用=圆减号，启用=圆勾号。
                bool canOperate = !m.isSelf;
                string powerTip = m.isSelf ? (I18n.IsZh ? "不可用" : "Unavailable") : (m.disabled ? (I18n.IsZh ? "启用" : "Enable") : (I18n.IsZh ? "禁用" : "Disable"));
                IconAction(row, "Power", m.disabled ? "circle-check" : "circle-minus", 60f,
                    m.disabled ? 0x1f4a35 : 0x3a2e18, m.disabled ? 0x2b6649 : 0x554424, m.disabled ? 0x143324 : 0x281f0f,
                    m.disabled ? 0xa8efb8 : 0xffd27a, powerTip, canOperate, delegate
                    {
                        if (sm.isSelf) { ShowToast(I18n.IsZh ? "不可用" : "Unavailable"); return; }
                        string msg;
                        bool ok = GameBridge.SetModDisabled(sm, !sm.disabled, out msg);
                        if (!ok && msg.Length == 0) msg = I18n.IsZh ? "操作失败" : "Failed";
                        ShowToast(msg);
                        Rebuild();
                    });
                string delTip = m.isSelf ? (I18n.IsZh ? "不可用" : "Unavailable") : (I18n.IsZh ? "删除" : "Delete");
                IconAction(row, "Delete", "close", 16f, 0x4a2222, 0x6a2d2d, 0x331717, 0xffb0a8, delTip, canOperate, delegate
                {
                    if (sm.isSelf) { ShowToast(I18n.IsZh ? "不可用" : "Unavailable"); return; }
                    ShowDeleteDialog(sm);
                });
                y += 70f;
            }
            _content.sizeDelta = new Vector2(0f, y + 20f);
            float viewH = _viewport.rect.height;
            _scroller.minY = 0f;
            _scroller.maxY = Mathf.Max(0f, (y + 20f) - viewH);
        }

        private Button IconAction(Transform parent, string name, string icon, float right, int rgb, int hov, int prs, int fg, string tip, bool interactable, Action onClick)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = Ui.MR; rt.anchorMax = Ui.MR; rt.pivot = Ui.MR;
            rt.anchoredPosition = new Vector2(-right, 0f); rt.sizeDelta = new Vector2(34f, 32f);
            Image bg = Ui.Rounded(rt, "Bg", rgb, interactable ? 1f : .45f, 3); Ui.Fill(bg.rectTransform);
            Image im = Ui.Icon(rt, "I", icon, fg, interactable ? 1f : .5f, 18f);
            Ui.Place(im.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 18f, 18f);
            im.raycastTarget = false;
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.whiteHover = false;
            fx.tint = bg; fx.normal = Theme.C(rgb, interactable ? 1f : .45f); fx.hover = Theme.C(hov); fx.press = Theme.C(prs);
            fx.interactable = interactable;
            fx.onClick = delegate { if (interactable && onClick != null) onClick(); };
            if (!interactable)
            {
                CanvasGroup cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.alpha = .55f;
            }
            SettingTip st = rt.gameObject.AddComponent<SettingTip>();
            st.menu = M; st.text = tip;
            return b;
        }

        private void ShowDeleteDialog(ModEntry m)
        {
            if (_deleteDialog != null || m == null) return;
            _deleteTarget = m;
            Image dim = Ui.Img(Root, "DeleteDim", 0x000000, 0.72f);
            Ui.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            _deleteDialog = dim.gameObject;
            dim.transform.SetAsLastSibling();

            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 0f, 700f, 310f);
            Image bg = Ui.Rounded(box, "Bg", 0x161f27, 0.99f, 6); Ui.Fill(bg.rectTransform);
            Image line = Ui.Img(box, "TopLine", 0x8a3535, .95f);
            Ui.Place(line.rectTransform, Ui.TC, Ui.TC, 0f, 0f, 700f, 2f);
            Text title = Ui.Txt(box, "Title", I18n.IsZh ? "删除模组" : "Delete mod", 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 30f, -20f, 600f, 36f);
            Text warn = Ui.Txt(box, "Warn", I18n.IsZh ? "是否继续删除，这会消失很久（真的很久）！" : "Delete this mod? It will be gone for a long, long time!", 21, 0xffd7d2, TextAnchor.MiddleCenter, 1f, true);
            Ui.Place(warn.rectTransform, Ui.TL, Ui.TL, 30f, -86f, 640f, 40f);
            Text who = Ui.Txt(box, "Who", (m.name ?? "") + (string.IsNullOrEmpty(m.guid) ? "" : "  ·  " + m.guid), 15, 0x9fb3c6, TextAnchor.MiddleCenter);
            Ui.Place(who.rectTransform, Ui.TL, Ui.TL, 30f, -134f, 640f, 26f);
            Button cancel = Ui.Area(box, "Cancel");
            RectTransform crt = cancel.GetComponent<RectTransform>();
            Ui.Place(crt, Ui.BL, Ui.BL, 170f, 26f, 160f, 46f);
            Image cbg = Ui.Rounded(crt, "Bg", 0x3a434c, 1f, 4); Ui.Fill(cbg.rectTransform);
            Text ct = Ui.Txt(crt, "T", I18n.IsZh ? "取消" : "Cancel", 19, 0xffffff, TextAnchor.MiddleCenter, 1f, true); Ui.Fill(ct.rectTransform);
            HoverFx cfx = cancel.GetComponent<HoverFx>();
            cfx.whiteHover = false; cfx.tint = cbg; cfx.normal = Theme.C(0x3a434c); cfx.hover = Theme.C(0x4a5560); cfx.press = Theme.C(0x2a3239);
            cfx.onClick = CloseDeleteDialog;

            Button del = Ui.Area(box, "ConfirmDelete");
            RectTransform drt = del.GetComponent<RectTransform>();
            Ui.Place(drt, Ui.BL, Ui.BL, 370f, 26f, 160f, 46f);
            Image dbg = Ui.Rounded(drt, "Bg", 0xa83232, 1f, 4); Ui.Fill(dbg.rectTransform);
            Text dt = Ui.Txt(drt, "T", I18n.IsZh ? "删除" : "Delete", 19, 0xffffff, TextAnchor.MiddleCenter, 1f, true); Ui.Fill(dt.rectTransform);
            HoverFx dfx = del.GetComponent<HoverFx>();
            dfx.whiteHover = false; dfx.tint = dbg; dfx.normal = Theme.C(0xa83232); dfx.hover = Theme.C(0xc43d3d); dfx.press = Theme.C(0x7c2424);
            ModEntry target = m;
            dfx.onClick = delegate
            {
                CloseDeleteDialog();
                string msg;
                GameBridge.DeleteMod(target, out msg);
                ShowToast(msg);
                Rebuild();
            };
        }

        private void CloseDeleteDialog()
        {
            if (_deleteDialog != null) { UnityEngine.Object.Destroy(_deleteDialog); _deleteDialog = null; }
            _deleteTarget = null;
        }

        private void ShowToast(string text)
        {
            if (_toast == null) return;
            _toast.text = text ?? "";
            _toastT = 4.5f;
            Color c = _toast.color; c.a = 1f; _toast.color = c;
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