using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>设置页：只展示原版游戏的设置项（不含其它模组注入项）+ 语言切换 + 制作人员。</summary>
    public class PageSettings : PageBase
    {
        public override string Id { get { return MenuRoot.PageSettings; } }

        public static int PendingTab = -1;   // 语言切换导致场景重载后要回到的页签

        private const int TabVideo = 0, TabAudio = 1, TabGame = 2, TabInput = 3, TabLang = 4, TabCredits = 5;
        private static readonly string[] TabKeys = { "set.tab.video", "set.tab.audio", "set.tab.game", "set.tab.input", "set.tab.language", "set.tab.credits" };

        private int _tab = 0;
        private RectTransform _tabHost;
        private RectTransform _viewport, _content;
        private CanvasGroup _contentGroup;
        private WheelScroller _scroller;
        private Text _toast;
        private float _toastT;
        private bool _capturing;
        private Text _captureText;
        private SettingKeybind _captureBind;
        private float _contentH;
        private bool _tabAnim;
        private int _tabAnimId, _tabAnimPhase, _tabTarget;
        private float _tabAnimT;

        protected override void Build()
        {
            // 二级横向页签（与联机页面共用 CS2 风格组件）
            _tabHost = Ui.Fill(Ui.Node(Root, "SubTabsHost"));
            BuildTabs();

            // 内容视口
            _viewport = Ui.Node(Root, "Viewport");
            _viewport.anchorMin = new Vector2(0.5f, 0f); _viewport.anchorMax = new Vector2(0.5f, 1f);
            _viewport.pivot = new Vector2(0.5f, 0.5f);
            // 二级页签紧贴顶栏下方（顶栏高 64），内容视口随之上移。
            _viewport.anchoredPosition = new Vector2(0f, -22f);
            _viewport.sizeDelta = new Vector2(1060f, -188f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = _viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0f); hit.raycastTarget = true;
            _scroller = _viewport.gameObject.AddComponent<WheelScroller>();
            _scroller.viewport = _viewport;

            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = new Vector2(0f, 100f);
            _contentGroup = Ui.Group(_content.gameObject);
            _scroller.content = _content;

            // 右下角：恢复默认
            Button reset = Ui.Area(Root, "ResetBtn");
            RectTransform rrt = reset.GetComponent<RectTransform>();
            Ui.Place(rrt, Ui.BR, Ui.BR, -120f, 22f, 230f, 44f); // 右侧给全局好友栏留位，右缘对齐 1800
            Image rbg = Ui.Rounded(rrt, "Bg", 0x1e262d, 0.95f, 4);
            Ui.Fill(rbg.rectTransform);
            Text rt2 = Ui.Txt(rrt, "T", I18n.T("set.reset"), 19, Theme.TextDim, TextAnchor.MiddleCenter);
            Ui.Fill(rt2.rectTransform);
            HoverFx rfx = reset.GetComponent<HoverFx>();
            rfx.tint = rbg; rfx.normal = Theme.C(0x1e262d, 0.95f); rfx.hover = Theme.C(0x2c3741); rfx.press = Theme.C(0x161d22);
            rfx.onClick = delegate { ResetDefaults(); };

            _toast = Ui.Txt(Root, "Toast", "", 18, Theme.Accent2, TextAnchor.MiddleRight);
            Ui.Place(_toast.rectTransform, Ui.BR, Ui.BR, -400f, 30f, 420f, 30f);
            _toast.color = new Color(Theme.C(Theme.Accent2).r, Theme.C(Theme.Accent2).g, Theme.C(Theme.Accent2).b, 0f);
        }

        private void BuildTabs()
        {
            Ui.Clear(_tabHost);
            // 二级横向菜单使用深蓝灰底条（与联机页一级页签同一层级底色）。
            TabStrip.Backdrop(_tabHost, 2, 64f, 42f);
            string[] labels = new string[TabKeys.Length];
            for (int i = 0; i < TabKeys.Length; i++) labels[i] = I18n.T(TabKeys[i]);
            TabStrip.Create(_tabHost, labels, _tab, false, -64f, delegate(int idx) { SelectTab(idx); });
        }

        public override void OnShow()
        {
            if (PendingTab >= 0) { _tab = PendingTab; PendingTab = -1; }
            SelectTabImmediate(_tab);
        }

        public override void OnHide()
        {
            GameBridge.SaveSettings();
            if (_capturing) StopCapture();
            CancelTabAnim();
        }

        private void SelectTabImmediate(int idx)
        {
            CancelTabAnim();
            _tab = idx;
            if (_contentGroup != null) { _contentGroup.alpha = 1f; }
            if (_content != null) _content.anchoredPosition = Vector2.zero;
            BuildTabs();
            Rebuild();
        }

        private void CancelTabAnim()
        {
            _tabAnimId++;
            _tabAnim = false; _tabAnimPhase = 0; _tabAnimT = 0f;
            if (_contentGroup != null) _contentGroup.alpha = 1f;
            if (_content != null) _content.anchoredPosition = Vector2.zero;
        }

        private void SelectTab(int idx)
        {
            if (_tabAnim) return;
            if (idx == _tab)
            {
                BuildTabs();
                return;
            }
            if (_contentGroup == null || _content == null)
            {
                SelectTabImmediate(idx);
                return;
            }
            // CS2 风格二级页签切换：旧内容快速左移淡出 → 换页 → 新内容从右侧轻微滑入淡入。
            _tabAnim = true; _tabAnimPhase = 1; _tabAnimT = 0f; _tabTarget = idx;
            _tab = idx;
            BuildTabs();
        }

        private void TickTabAnim()
        {
            if (!_tabAnim || _contentGroup == null || _content == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (_tabAnimPhase == 1)
            {
                _tabAnimT += dt / .10f;
                float k = Mathf.Clamp01(_tabAnimT);
                _contentGroup.alpha = 1f - k;
                _content.anchoredPosition = new Vector2(-18f * k, 0f);
                if (k >= 1f)
                {
                    _contentGroup.alpha = 0f;
                    Rebuild();
                    _content.anchoredPosition = new Vector2(18f, 0f);
                    _contentGroup.alpha = 0f;
                    _tabAnimPhase = 2; _tabAnimT = 0f;
                }
            }
            else
            {
                _tabAnimT += dt / .16f;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(_tabAnimT), 3f);
                _contentGroup.alpha = k;
                _content.anchoredPosition = new Vector2(18f * (1f - k), 0f);
                if (k >= .999f)
                {
                    _contentGroup.alpha = 1f;
                    _content.anchoredPosition = Vector2.zero;
                    _tabAnim = false; _tabAnimPhase = 0;
                }
            }
        }

        private void Rebuild()
        {
            Ui.Clear(_content);
            _content.anchoredPosition = Vector2.zero;
            float y = 0f;
            if (_tab <= TabInput) BuildSettingList((Setting.SettingCategory)_tab, ref y);
            else if (_tab == TabLang) BuildLanguageList(ref y);
            else BuildCredits(ref y);
            _contentH = y + 40f;
            _content.sizeDelta = new Vector2(0f, _contentH);
            float viewH = _viewport.rect.height;
            _scroller.minY = 0f;
            _scroller.maxY = Mathf.Max(0f, _contentH - viewH);
        }

        private void BuildSettingList(Setting.SettingCategory cat, ref float y)
        {
            List<Setting> list = GameBridge.VisibleSettings(cat);
            List<Setting> togetherKeys = cat == Setting.SettingCategory.Input ? GameBridge.TogetherKeybindSettings() : null;
            if (cat == Setting.SettingCategory.Video) BuildCstcuRow(ref y);
            if (list.Count == 0 && (togetherKeys == null || togetherKeys.Count == 0))
            {
                Text e = Ui.Txt(_content, "Empty", I18n.T("set.empty"), 19, Theme.TextDim, TextAnchor.MiddleLeft);
                Ui.Place(e.rectTransform, Ui.TL, Ui.TL, 20f, -20f, 800f, 30f);
                y = 60f;
                return;
            }
            // 联机模组快捷键（聊天/语音按键）放在“键盘/鼠标”最上方，方便从联机聊天/语音页跳转后直接看到。
            if (togetherKeys != null && togetherKeys.Count > 0)
            {
                Text h = Ui.Txt(_content, "TogetherHead", I18n.IsZh ? "多人模式按键" : "Multiplayer keybinds", 15, Theme.Accent2, TextAnchor.MiddleLeft, 1f, true);
                Ui.Place(h.rectTransform, Ui.TL, Ui.TL, 16f, -y - 2f, 600f, 26f);
                y += 32f;
                for (int i = 0; i < togetherKeys.Count; i++)
                    if (togetherKeys[i] is SettingKeybind) BuildKeybindRow((SettingKeybind)togetherKeys[i], ref y);
                y += 10f;
            }
            for (int i = 0; i < list.Count; i++)
            {
                Setting s = list[i];
                if (s is SettingKeybind) BuildKeybindRow((SettingKeybind)s, ref y);
                else if (s is SettingFloat) BuildFloatRow((SettingFloat)s, ref y);
                else if (s is SettingInt) BuildIntRow((SettingInt)s, ref y);
                else if (s is SettingDropdown) BuildDropdownRow((SettingDropdown)s, ref y);
                else if (s is SettingBool) BuildBoolRow((SettingBool)s, ref y);
            }
        }

        private void BuildCstcuRow(ref float y)
        {
            // 只保留“是否启用CSTCU界面”这一行，下面不再显示说明文字；行高与普通开关行一致（52）。
            RectTransform row = Row(I18n.T("set.cstcu"), ref y, 52f);
            Image block; RawImage ck;
            RectTransform tog = GameToggle.Create(row, M, Cs2UiPlugin.Cs2UiEnabled, delegate(bool v)
            {
                Cs2UiPlugin.SetCs2UiEnabled(v);
            }, out block, out ck, 26f, 44f);
            Ui.Place(tog, Ui.MR, Ui.MR, -14f, 0f, 44f, 44f);
        }

        private string Label(Setting s)
        {
            if (s.name == "casualtiestogether_chat") return I18n.IsZh ? "多人模式：聊天" : "Multiplayer: Chat";
            if (s.name == "casualtiestogether_voicechat") return I18n.IsZh ? "多人模式：语音聊天" : "Multiplayer: Voice Chat";
            if (s.name.StartsWith("casualtiestogether_"))
            {
                string k1 = "casualtiestogether_gameset_" + s.name;
                string loc = Locale.GetOther(k1);
                if (loc != k1) return loc;
                return (I18n.IsZh ? "多人模式：" : "Multiplayer: ") + s.name.Substring("casualtiestogether_".Length);
            }
            string key = "gameset" + s.name;
            string loc2 = Locale.GetOther(key);
            if (string.IsNullOrEmpty(loc2) || loc2 == key) return s.name ?? "";
            return loc2;
        }

        /// <summary>设置说明：原版/音乐盒用 gameset&lt;name&gt;dsc；空说明不显示。</summary>
        private string SettingTipText(Setting s)
        {
            if (s == null) return "";
            try
            {
                string key = "gameset" + s.name + "dsc";
                string d = Locale.GetOther(key);
                if (!string.IsNullOrEmpty(d) && d != key) return d;
            }
            catch { }
            return "";
        }

        private RectTransform Row(string label, ref float y, float h, string tip = null)
        {
            RectTransform row = Ui.Node(_content, "Row");
            row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -y);
            row.sizeDelta = new Vector2(0f, h);
            // 整行悬停热区（放在最底层）：鼠标停在文字/空白/控件上都能显示设置说明。
            Image rowHit = Ui.Img(row, "RowHit", 0x000000, 0f);
            Ui.Fill(rowHit.rectTransform);
            rowHit.raycastTarget = true;
            if (!string.IsNullOrEmpty(tip))
            {
                SettingTip st = row.gameObject.AddComponent<SettingTip>();
                st.text = tip;
                st.menu = M;
            }
            Image line = Ui.Img(row, "Line", Theme.Line, 0.55f);
            Ui.Place(line.rectTransform, Ui.BC, Ui.BC, 0f, 0f, 1020f, 1f);
            Text lab = Ui.Txt(row, "Label", label, 20, Theme.Text, TextAnchor.MiddleLeft);
            Ui.Place(lab.rectTransform, Ui.ML, Ui.ML, 16f, 0f, 520f, 30f);
            Ui.Fit(lab, 12);
            y += h;
            return row;
        }

        // ---- 各类控件 ----
        private void BuildBoolRow(SettingBool s, ref float y)
        {
            RectTransform row = Row(Label(s), ref y, 52f, SettingTipText(s));
            Image block; RawImage ck;
            RectTransform tog = GameToggle.Create(row, M, s.value, delegate(bool v) { s.SetValue(v); s.Apply(); }, out block, out ck, 26f, 44f);
            Ui.Place(tog, Ui.MR, Ui.MR, -14f, 0f, 44f, 44f);
        }

        private void BuildFloatRow(SettingFloat s, ref float y)
        {
            RectTransform row = Row(Label(s), ref y, 56f, SettingTipText(s));
            Slider sl = MakeSlider(row, s.min, s.max, false);
            EditableNumber ed = null;
            string initDisp = s.GetDisplayString();
            // 游戏里部分百分比设置（胶片颗粒/亮度增益/屏幕抖动等）底层是 0..1，显示成 0%..100%。
            // 用户输入的是“百分比数字”（50 = 50%）：底层范围 <= 1.5 时除以 100 再写回。
            bool pctField = initDisp != null && initDisp.TrimEnd().EndsWith("%");
            bool pctFrac = pctField && s.max <= 1.5f;
            sl.value = s.value;
            sl.onValueChanged.AddListener(delegate (float v)
            {
                s.SetValue(v); s.Apply();
                if (ed != null) ed.SetDisplay(s.GetDisplayString());
            });
            // 点击数值编辑；百分比项输入纯数字会自动补回 %（由 GetDisplayString 格式化）。
            ed = EditableNumber.Create(row, "Val", Ui.MR, Ui.MR, -24f, 0f, 96f, 30f, initDisp, 18, Theme.Text, TextAnchor.MiddleRight,
                delegate (float parsed)
                {
                    float raw = pctFrac ? parsed / 100f : parsed;
                    float nv = Mathf.Clamp(raw, s.min, s.max);
                    s.SetValue(nv); s.Apply();
                    if (sl != null) sl.SetValueWithoutNotify(nv);
                    return s.GetDisplayString();
                });
        }

        private void BuildIntRow(SettingInt s, ref float y)
        {
            RectTransform row = Row(Label(s), ref y, 56f, SettingTipText(s));
            float step = s.name == "lineofsightcount" ? 64f : (s.name == "framerate" ? 10f : 10f);
            // 数字放在 - 和 + 中间：pivot=MR 时 x 是右边缘，-48 → 占 -144..-48，正好在
            // 减号（-184..-146）与加号（-46..-8）之间；之前 x=-96 会使数字块压到减号上。
            EditableNumber ed = EditableNumber.Create(row, "Val", Ui.MR, Ui.MR, -48f, 0f, 96f, 32f, s.value.ToString(), 19, Theme.Text, TextAnchor.MiddleCenter,
                delegate (float parsed)
                {
                    int nv = Mathf.Clamp(Mathf.RoundToInt(parsed), s.min, s.max);
                    s.SetValue(nv); s.Apply();
                    return nv.ToString();
                });
            SmallBtn(row, "Minus", "-", -146f, delegate { SetInt(s, s.value - (int)step, ed); });
            SmallBtn(row, "Plus", "+", -8f, delegate { SetInt(s, s.value + (int)step, ed); });
        }

        private void SetInt(SettingInt s, int v, EditableNumber ed)
        {
            if (v < s.min) v = s.min; if (v > s.max) v = s.max;
            s.SetValue(v); s.Apply();
            if (ed != null) ed.SetDisplay(v.ToString());
        }

        private void SmallBtn(RectTransform row, string name, string label, float x, Action onClick)
        {
            Button b = Ui.Area(row, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.MR, Ui.MR, x, 0f, 38f, 38f);
            Image bg = Ui.Rounded(rt, "Bg", 0x252f38, 1f, 4);
            Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, 24, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(0x252f38); fx.hover = Theme.C(0x364653); fx.press = Theme.C(0x1a2229);
            fx.onClick = onClick;
        }

        private void BuildDropdownRow(SettingDropdown s, ref float y)
        {
            RectTransform row = Row(Label(s), ref y, 56f, SettingTipText(s));
            Text val = Ui.Txt(row, "Val", OptionText(s, s.value), 19, Theme.Text, TextAnchor.MiddleCenter);
            Ui.Place(val.rectTransform, Ui.MR, Ui.MR, -54f, 0f, 250f, 32f);
            SmallBtn(row, "Prev", "<", -308f, delegate { Cycle(s, -1); val.text = OptionText(s, s.value); });
            SmallBtn(row, "Next", ">", -8f, delegate { Cycle(s, +1); val.text = OptionText(s, s.value); });
        }

        private string OptionText(SettingDropdown s, int idx)
        {
            if (s.choices == null || s.choices.Length == 0) return "";
            idx = Mathf.Clamp(idx, 0, s.choices.Length - 1);
            string key = "gameset" + s.name + s.choices[idx];
            string loc = Locale.GetOther(key);
            if (string.IsNullOrEmpty(loc) || loc == key) return s.choices[idx] ?? "";
            return loc;
        }

        private void Cycle(SettingDropdown s, int dir)
        {
            int n = s.choices != null ? s.choices.Length : 0;
            if (n <= 0) return;
            int v = (s.value + dir + n) % n;
            s.SetValue(v); s.Apply();
        }

        private void BuildKeybindRow(SettingKeybind s, ref float y)
        {
            RectTransform row = Row(Label(s), ref y, 52f, SettingTipText(s));
            Button b = Ui.Area(row, "Key");
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.MR, Ui.MR, -16f, 0f, 190f, 36f);
            Image bg = Ui.Rounded(rt, "Bg", 0x252f38, 1f, 4);
            Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", s.GetDisplayString(), 18, Theme.Text, TextAnchor.MiddleCenter);
            Ui.Fill(t.rectTransform);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(0x252f38); fx.hover = Theme.C(0x364653); fx.press = Theme.C(0x1a2229);
            SettingKeybind cap = s; Text capText = t;
            fx.onClick = delegate { BeginCapture(cap, capText); };
        }

        private void BeginCapture(SettingKeybind s, Text t)
        {
            if (_capturing) StopCapture();
            _capturing = true; _captureBind = s; _captureText = t;
            t.text = I18n.T("set.presskey");
        }

        private void StopCapture()
        {
            _capturing = false;
            if (_captureBind != null && _captureText != null) _captureText.text = _captureBind.GetDisplayString();
            _captureBind = null; _captureText = null;
        }

        private Slider MakeSlider(RectTransform row, float min, float max, bool whole)
        {
            Slider sl = Ui.Node(row, "Slider").gameObject.AddComponent<Slider>();
            RectTransform rt = (RectTransform)sl.transform;
            Ui.Place(rt, Ui.MR, Ui.MR, -290f, 0f, 290f, 24f);
            // 整条滑轨都可点击定位：透明命中区覆盖整个滑条，点击任意位置握把会直接跳过去。
            Image slHit = Ui.Img(rt, "HitArea", 0x000000, 0f);
            Ui.Fill(slHit.rectTransform);
            slHit.raycastTarget = true;

            RectTransform bg = Ui.Node(rt, "Bg");
            bg.anchorMin = new Vector2(0, 0.5f); bg.anchorMax = new Vector2(1, 0.5f); bg.pivot = new Vector2(0.5f, 0.5f);
            bg.sizeDelta = new Vector2(0f, 5f);
            Image bgi = bg.gameObject.AddComponent<Image>();
            bgi.color = Theme.C(0x39454f); bgi.raycastTarget = false;

            RectTransform fillArea = Ui.Node(rt, "FillArea");
            fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 5f);
            RectTransform fill = Ui.Node(fillArea, "Fill");
            fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(1, 1);
            fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            Image fimg = fill.gameObject.AddComponent<Image>();
            fimg.color = Theme.C(Theme.Accent); fimg.raycastTarget = false;

            RectTransform handleArea = Ui.Node(rt, "HandleArea");
            handleArea.anchorMin = new Vector2(0, 0); handleArea.anchorMax = new Vector2(1, 1);
            handleArea.offsetMin = Vector2.zero; handleArea.offsetMax = Vector2.zero;
            RectTransform handle = Ui.Node(handleArea, "Handle");
            // Slider 将 Handle 上下锚点拉满 HandleArea（高 24）；0 → 实际高度 24（竖条取中间长度）。
            handle.sizeDelta = new Vector2(12f, 0f);
            Image himg = handle.gameObject.AddComponent<Image>();
            himg.sprite = SpriteBank.Rounded(4);
            himg.type = Image.Type.Sliced;
            himg.color = Theme.C(Theme.Text);

            sl.fillRect = fill;
            sl.handleRect = handle;
            sl.targetGraphic = himg;
            sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = min; sl.maxValue = max;
            sl.wholeNumbers = whole;
            return sl;
        }

        private void BuildLanguageList(ref float y)
        {
            Text hint = Ui.Txt(_content, "Hint", I18n.T("set.language.hint"), 17, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(hint.rectTransform, Ui.TL, Ui.TL, 16f, -8f, 900f, 26f);
            y = 44f;
            string cur = GameBridge.CurrentLanguageRef();
            List<MiniLang> langs = GameBridge.Languages();
            for (int i = 0; i < langs.Count; i++)
            {
                MiniLang l = langs[i];
                bool sel = string.Equals(l.reference, cur, StringComparison.OrdinalIgnoreCase);
                RectTransform row = Row(l.name, ref y, 54f);
                if (sel)
                {
                    Image ck = Ui.Icon(row, "Ck", "check", Theme.Accent2, 1f, 22f);
                    Ui.Place(ck.rectTransform, Ui.MR, Ui.MR, -26f, 0f, 22f, 22f);
                }
                Button hit = Ui.Area(row, "Hit");
                RectTransform hr = hit.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0, 0); hr.anchorMax = new Vector2(1, 1); hr.offsetMin = Vector2.zero; hr.offsetMax = Vector2.zero;
                string reference = l.reference;
                hit.GetComponent<HoverFx>().onClick = delegate
                {
                    if (string.Equals(reference, cur, StringComparison.OrdinalIgnoreCase)) return;
                    PendingTab = TabLang;
                    Cs2UiPlugin.PendingPageAfterReload = MenuRoot.PageSettings;
                    GameBridge.ChangeLanguage(reference);
                };
            }
        }

        private void BuildCredits(ref float y)
        {
            Text title = Ui.Txt(_content, "Title", I18n.T("credits.title"), 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 16f, -12f, 900f, 40f);
            Text body = Ui.Txt(_content, "Body", I18n.T("credits.body"), 19, Theme.TextDim, TextAnchor.UpperLeft);
            Ui.Place(body.rectTransform, Ui.TL, Ui.TL, 16f, -64f, 980f, 460f);
            Ui.Wrap(body);
            body.lineSpacing = 1.2f;
            y = 560f;
        }

        private void ResetDefaults()
        {
            GameBridge.ResetVanillaSettingsToDefault();
            Rebuild();
            Toast(I18n.T("set.reset.done"));
        }

        private void Toast(string s)
        {
            _toast.text = s; _toastT = 2.2f;
        }

        public override void Tick()
        {
            TickTabAnim();
            if (_toastT > 0f)
            {
                _toastT -= Time.unscaledDeltaTime;
                Color c = _toast.color; c.a = Mathf.Clamp01(_toastT * 2f); _toast.color = c;
            }
            if (_capturing)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { StopCapture(); return; }
                foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode)))
                {
                    if (kc == KeyCode.None) continue;
                    if (Input.GetKeyDown(kc))
                    {
                        _captureBind.SetValue(kc);
                        _captureBind.Apply();
                        _captureText.text = _captureBind.GetDisplayString();
                        _capturing = false; _captureBind = null; _captureText = null;
                        break;
                    }
                }
            }
        }
    }
}