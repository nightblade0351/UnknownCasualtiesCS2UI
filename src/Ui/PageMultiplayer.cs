using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>联机游戏页：保留本模组顶栏，在主内容区用 CS2 风格二级横向页签映射联机模组 (Together) 的
    /// 服务器列表 / 连接（玩家·规则·资料 + 右侧名称与连接项）/ 设置 / 关于。所有功能通过 TogetherApi 调用联机模组原有逻辑。</summary>
    public class PageMultiplayer : PageBase
    {
        public override string Id { get { return MenuRoot.PageMultiplayer; } }

        private static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(.5f, 1), TR = new Vector2(1, 1),
            ML = new Vector2(0, .5f), MC = new Vector2(.5f, .5f), MR = new Vector2(1, .5f),
            BL = new Vector2(0, 0), BC = new Vector2(.5f, 0), BR = new Vector2(1, 0);
        private const int ColText = 0xe8f0f8, ColDim = 0xa8bdd1, ColAccent = 0x8fd4ff, ColLine = 0x2a3f53;

        private RectTransform _body;
        private int _mainTab = 1;           // 0 服务器列表, 1 连接, 2 设置, 3 关于
        private int _connSub = 1;           // 0 玩家, 1 规则, 2 资料
        private int _setSub = 0;
        private readonly Dictionary<string, bool> _expanded = new Dictionary<string, bool>();
        private RectTransform _ruleContent;
        private float _ruleScrollY;
        private readonly Dictionary<string, Text> _ruleHeadTexts = new Dictionary<string, Text>();
        private readonly Dictionary<string, MpRuleCategory> _ruleHeadCats = new Dictionary<string, MpRuleCategory>();
        private readonly Dictionary<string, int> _ruleHeadCounts = new Dictionary<string, int>();
        private bool _rulesInit;
        private string _presetName = "", _ruleSearch = "", _serverSearch = "";
        private int _presetIdx = -1;
        private bool _presetDirty;
        private float _presetSaveAt;
        private bool _hideIp, _showPass;
        private float _tickT, _rebuildAt;
        private string _playersSig = "";
        private bool _gmOpen;
        private string _gmNotice = "";
        private Vector2 _lastSize;
        private string _lastNetState = "";
        private Text _topState, _statusValue, _updateLabel;
        private float _updateT;
        private RectTransform _serverContent;
        private WheelScroller _serverScroller;
        private float _serverViewH;
        private string _serverSig = "";
        // 服务器列表直连按钮 / “已连接”提示（显示 3 秒后渐隐）
        private Text _srvConnectToast;
        private bool _srvWasConnected, _srvToastPending, _srvToastActive;
        private float _srvToastStart;
        private List<MpSettingGroup> _groups;
        private bool _building;
        private bool _notice;
        private string _noticeText = "";
        private string _confirmAction = "";
        private float _confirmUntil;
        private string _toastText = "";
        private float _toastUntil;
        // 联机设置 → 聊天：实时聊天框预览（原版在聊天设置页会显示聊天 HUD 预览）
        private RectTransform _chatPreview;
        private Image _chatPreviewInputBg, _chatPreviewSpeechBg;
        private Text _chatPreviewBadge, _chatPreviewHistory, _chatPreviewInput, _chatPreviewSpeechText;
        private string _chatPreviewSig = "";

        private static string Z(string cn, string en) { return I18n.IsZh ? cn : en; }
        private static string L(string key, string fallback) { return TogetherApi.L(key, fallback); }
        private bool IsArmed(string key) { return _confirmAction == key && Time.unscaledTime < _confirmUntil; }
        private void Arm(string key) { _confirmAction = key; _confirmUntil = Time.unscaledTime + 3f; }
        private void SetToast(string s) { _toastText = s ?? ""; _toastUntil = Time.unscaledTime + 2.6f; }

        // ------------------------------------------------------------------ lifecycle
        protected override void Build()
        {
            _body = Ui.Fill(Ui.Node(Root, "Body"));
        }

        public override void OnShow()
        {
            if (!_rulesInit) { _expanded["lobby"] = true; _rulesInit = true; }
            string pn = TogetherApi.Available ? TogetherApi.RulePresetName : "";
            if (string.IsNullOrEmpty(pn) && TogetherApi.Available)
            {
                string savedPreset = PlayerPrefs.GetString("CSTCU_RulePreset", "");
                if (savedPreset.Length > 0 && TogetherApi.GetPresets().IndexOf(savedPreset) >= 0)
                {
                    TogetherApi.LoadPreset(savedPreset);
                    pn = savedPreset;
                }
            }
            if (!string.IsNullOrEmpty(pn)) _presetName = pn;
            _presetDirty = false; _presetSaveAt = 0f;
            _lastNetState = TogetherApi.Available ? TogetherApi.NetStateLabel() : "";
            _lastSize = Vector2.zero;
            _notice = false;
            _gmOpen = false; _gmNotice = "";
            _playersSig = TogetherApi.Available ? TogetherApi.PlayersSignature() : "";
            _srvWasConnected = TogetherApi.ClientConnected;
            _srvToastPending = false;
            _srvToastActive = false;
            _confirmAction = "";
            _toastText = "";
            _toastUntil = 0f;
            Rebuild();
        }

        private void OnApplicationQuit() { FlushPreset(); }

        private void OnDisable() { FlushPreset(); }

        public override void OnHide()
        {
            FlushPreset();
            ClearChatPreview();
            _srvConnectToast = null;
            _srvToastPending = false;
            _srvToastActive = false;
            if (TogetherApi.Available) TogetherApi.SaveTogetherSettings();
        }

        public override void Tick()
        {
            if (!TogetherApi.Available) return;
            if (_presetDirty && Time.unscaledTime >= _presetSaveAt) FlushPreset();
            // 服务器列表直连：检测连接成功，准备“已连接”提示（3 秒后渐隐）；跨页签也保持状态同步，避免切回列表误弹。
            bool nowConnected = TogetherApi.ClientConnected;
            if (_mainTab == 0 && nowConnected && !_srvWasConnected) _srvToastPending = true;
            _srvWasConnected = nowConnected;
            // 确认态/提示超时：3 秒内没点第二次自动取消；toast 2.6 秒后消失。
            if (!Typing() && ((_confirmAction.Length > 0 && Time.unscaledTime >= _confirmUntil) || (_toastText.Length > 0 && Time.unscaledTime >= _toastUntil)))
            {
                if (_confirmAction.Length > 0 && Time.unscaledTime >= _confirmUntil) _confirmAction = "";
                if (_toastText.Length > 0 && Time.unscaledTime >= _toastUntil) { _toastText = ""; _toastUntil = 0f; }
                if (_rebuildAt <= 0f) _rebuildAt = Time.unscaledTime + .05f;
            }
            if (_rebuildAt > 0f && Time.unscaledTime >= _rebuildAt && !Typing())
            {
                _rebuildAt = 0f;
                Rebuild();
                return;
            }
            Vector2 size = Root.rect.size;
            if (size.y > 1f && _lastSize.y > 1f && (size - _lastSize).sqrMagnitude > 1f && _rebuildAt <= 0f && !Typing())
                _rebuildAt = Time.unscaledTime + .12f;
            string st = TogetherApi.NetStateLabel();
            if (st != _lastNetState && !Typing())
            {
                _lastNetState = st;
                _rebuildAt = Time.unscaledTime + .2f;
            }
            // 有成员加入/离开、换角色/芯片/颜色时，自动刷新“连接”页的成员列表与玩家页。
            if (_mainTab == 1 && !Typing())
            {
                string ps = TogetherApi.PlayersSignature();
                if (ps != _playersSig)
                {
                    _playersSig = ps;
                    if (_rebuildAt <= 0f) _rebuildAt = Time.unscaledTime + .25f;
                }
            }
            if (_topState != null) _topState.text = TopStateText();
            if (_statusValue != null) _statusValue.text = TogetherApi.StatusMessage;
            if (_updateLabel != null)
            {
                _updateT -= Time.unscaledDeltaTime;
                if (_updateT <= 0f)
                {
                    _updateT = .7f;
                    string us = TogetherApi.UpdateStateText();
                    if (_updateLabel.text != us) _updateLabel.text = us;
                    _updateLabel.color = TogetherApi.UpdateHasUpdate ? Theme.C(0x9fe5ff) : Theme.C(ColText);
                }
            }
            _tickT -= Time.unscaledDeltaTime;
            if (_tickT <= 0f)
            {
                _tickT = 1.2f;
                if (_mainTab == 0 && _serverContent != null && !Typing()) RefreshServerRows(false);
            }
            // “已连接”提示：新构建的 toast 若处于 pending/active 状态要恢复显示；显示 3 秒后渐隐。
            if (_srvConnectToast != null)
            {
                if (!_srvToastActive && _srvToastPending)
                {
                    _srvToastPending = false;
                    _srvToastActive = true;
                    _srvToastStart = Time.unscaledTime;
                    _srvConnectToast.gameObject.SetActive(true);
                    Color cc = _srvConnectToast.color; cc.a = 1f; _srvConnectToast.color = cc;
                    Log.Info("服务器列表：连接成功，显示“已连接”（3 秒后渐隐）。");
                }
                if (_srvToastActive)
                {
                    if (!_srvConnectToast.gameObject.activeSelf) _srvConnectToast.gameObject.SetActive(true);
                    float t = Time.unscaledTime - _srvToastStart;
                    float a = t <= 3f ? 1f : Mathf.Clamp01(1f - (t - 3f) / .5f);
                    Color cc = _srvConnectToast.color; cc.a = a; _srvConnectToast.color = cc;
                    if (t >= 3.5f)
                    {
                        _srvConnectToast.gameObject.SetActive(false);
                        _srvToastActive = false;
                    }
                }
            }
            if (_chatPreview != null) RefreshChatPreview();
        }

        private static bool Typing()
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            return es.currentSelectedGameObject.GetComponent<InputField>() != null;
        }

        private string TopStateText()
        {
            GameBridge.TogetherInfo tg = GameBridge.Together();
            string ed = tg != null && tg.coopEdition ? Z("修饰版", "Co-op") : Z("官方版", "Official");
            return ed + "  v" + (tg != null ? tg.version : "?") + "  ·  " + TogetherApi.NetStateLabel();
        }

        private void Rebuild()
        {
            if (_building) return;
            _building = true;
            try
            {
                ClearChatPreview();
                Ui.Clear(_body);
                _topState = null; _statusValue = null; _updateLabel = null; _serverContent = null; _serverScroller = null; _ruleContent = null;
                if (!TogetherApi.Available)
                {
                    HTxt(_body, "Missing", Z("未检测到联机模组（CasualtiesMP / Together）。", "Multiplayer mod (Together) not detected."),
                        24, ColDim, TextAnchor.MiddleCenter, 0, 420, 1920, 60);
                    return;
                }
                Vector2 size = Root.rect.size;
                _lastSize = size;
                float W = size.x - 40f, H = size.y; // 右侧预留 40px，配合全局好友栏（64px 宽）
                if (W < 100f) W = 1880f;
                if (H < 100f) H = 1200f;
                _groups = _mainTab == 2 ? TogetherApi.GetSettingGroups() : null;

                // 二级/三级横向菜单紧贴顶栏与上一级，各加一条整宽深色底条（像 CS2 的阶梯菜单栏）。
                TabStrip.Backdrop(_body, 2, 64f, 54f);
                if (_mainTab == 1 || _mainTab == 2) TabStrip.Backdrop(_body, 3, 118f, 42f);

                // 顶栏已显示当前页签名称，这里不再重复页面标题。
                _topState = HTxtR(_body, "PageState", TopStateText(), 16, 0xb7cde0, TextAnchor.MiddleRight, 86, 78, 460, 28);

                string[] mainLabels = { Z("服务器列表", "Servers"), Z("连接", "Connect"), Z("设置", "Settings"), Z("关于", "About") };
                TabStrip.Create(_body, mainLabels, _mainTab, true, -64f, delegate(int idx)
                {
                    if (_mainTab == idx) return;
                    _mainTab = idx;
                    _notice = false;
                    if (idx == 0) { TogetherApi.RefreshServers(); _serverSig = ""; }
                    Rebuild();
                });

                if (_mainTab == 1)
                {
                    string[] subs = { L("mmct_plrs", "玩家"), L("mmct_rules", "规则"), L("mmct_profile", "资料") };
                    TabStrip.Create(_body, subs, Mathf.Clamp(_connSub, 0, 2), false, -118f, delegate(int idx)
                    {
                        if (_connSub == idx) return;
                        _connSub = idx; _notice = false; Rebuild();
                    });
                }
                else if (_mainTab == 2)
                {
                    if (_groups != null && _groups.Count > 0)
                    {
                        string[] subs = new string[_groups.Count];
                        for (int i = 0; i < _groups.Count; i++) subs[i] = _groups[i].title;
                        _setSub = Mathf.Clamp(_setSub, 0, _groups.Count - 1);
                        TabStrip.Create(_body, subs, _setSub, false, -118f, delegate(int idx)
                        {
                            if (_setSub == idx) return;
                            _setSub = idx; _notice = false; Rebuild();
                        });
                    }
                }

                float top = (_mainTab == 1 || _mainTab == 2) ? 170f : 128f;
                switch (_mainTab)
                {
                    case 0: BuildServerBrowser(W, H, top); break;
                    case 1: BuildConnection(W, H, top); break;
                    case 2: BuildSettings(W, H, top); break;
                    default: BuildAbout(W, H, top); break;
                }
                if (_toastText.Length > 0 && Time.unscaledTime < _toastUntil)
                {
                    float tw = Mathf.Clamp(_toastText.Length * 15f + 56f, 240f, 760f);
                    RectTransform tb = Ui.Node(_body, "Toast");
                    tb.anchorMin = new Vector2(.5f, 0f); tb.anchorMax = new Vector2(.5f, 0f); tb.pivot = new Vector2(.5f, 0f);
                    tb.anchoredPosition = new Vector2(0f, 18f); tb.sizeDelta = new Vector2(tw, 38f);
                    Image tbg = Ui.Rounded(tb, "Bg", 0x173322, .97f, 5); Ui.Fill(tbg.rectTransform);
                    Text tt = Ui.Txt(tb, "T", _toastText, 16, 0xc8f5d4, TextAnchor.MiddleCenter, 1f, true);
                    Ui.Fill(tt.rectTransform, 12f, 0f, 12f, 0f);
                }
            }
            catch (Exception e)
            {
                Log.Error("联机界面映射失败", e);
                try
                {
                    Ui.Clear(_body);
                    HTxt(_body, "Err", Z("联机界面映射失败：", "Failed to map multiplayer UI: ") + e.Message, 20, 0xffb0a8, TextAnchor.MiddleCenter, 100, 360, 1720, 100);
                }
                catch { }
            }
            finally { _building = false; }
        }

        // ------------------------------------------------------------------ base controls
        private static RectTransform RNode(Transform p, string name, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            RectTransform rt = Ui.Node(p, name);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private Text HTxt(Transform p, string name, string s, int size, int rgb, TextAnchor align, float x, float yTop, float w, float h, bool bold = false, bool wrap = false)
        {
            Text t = Ui.Txt(p, name, s, size, rgb, align, 1f, bold);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = TL; rt.anchorMax = TL; rt.pivot = TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            if (wrap) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; }
            else Ui.Fit(t, Mathf.RoundToInt(size * 0.62f));
            return t;
        }
        private Text HTxtR(Transform p, string name, string s, int size, int rgb, TextAnchor align, float right, float yTop, float w, float h, bool bold = false, bool wrap = false)
        {
            Text t = Ui.Txt(p, name, s, size, rgb, align, 1f, bold);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = TR; rt.anchorMax = TR; rt.pivot = TR;
            rt.anchoredPosition = new Vector2(-right, -yTop); rt.sizeDelta = new Vector2(w, h);
            if (wrap) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; }
            else Ui.Fit(t, Mathf.RoundToInt(size * 0.62f));
            return t;
        }
        private RectTransform HPanel(Transform p, string name, float x, float yTop, float w, float h, int rgb, float a, int radius = 4)
        {
            Image im = Ui.Rounded(p, name, rgb, a, radius);
            RectTransform rt = im.rectTransform;
            rt.anchorMin = TL; rt.anchorMax = TL; rt.pivot = TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }
        private Button HBtn(Transform p, string name, string label, float x, float yTop, float w, float h, int rgb, int hover, int press, int textRgb, Action onClick, int fontSize = 18)
        {
            Button b = Ui.Area(p, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = TL; rt.anchorMax = TL; rt.pivot = TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            Image bg = Ui.Rounded(rt, "Bg", rgb, 1f, 3); Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, fontSize, textRgb, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 4f, 0f, 4f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(rgb); fx.hover = Theme.C(hover); fx.press = Theme.C(press);
            fx.scaleTarget = rt; fx.hoverScale = 1.02f; fx.pressScale = .98f;
            fx.onClick = onClick;
            return b;
        }
        private Button HBtnMR(Transform p, string name, string label, float right, float yCenter, float w, float h, int rgb, int hover, int press, int textRgb, Action onClick, int fontSize = 17)
        {
            Button b = Ui.Area(p, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = MR; rt.anchorMax = MR; rt.pivot = MR;
            rt.anchoredPosition = new Vector2(-right, yCenter); rt.sizeDelta = new Vector2(w, h);
            Image bg = Ui.Rounded(rt, "Bg", rgb, 1f, 3); Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, fontSize, textRgb, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 3f, 0f, 3f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(rgb); fx.hover = Theme.C(hover); fx.press = Theme.C(press);
            fx.scaleTarget = rt; fx.hoverScale = 1.02f; fx.pressScale = .98f;
            fx.onClick = onClick;
            return b;
        }
        private InputField InputAt(Transform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h,
            string value, bool password, int limit, Action<string> onChanged, Action<string> onEnd, string placeholder, bool enabled, int fontSize = 19)
        {
            Image bg = Ui.Rounded(parent, name, 0x122238, 1f, 3);
            bg.raycastTarget = true;
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            InputField f = rt.gameObject.AddComponent<InputField>();
            f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = limit;
            f.caretWidth = 2;
            f.customCaretColor = true;
            f.caretColor = Theme.C(ColAccent);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            Text t = Ui.Txt(rt, "Text", "", fontSize, ColText, TextAnchor.MiddleLeft);
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(t.rectTransform, 10f, 0f, 10f, 0f);
            f.textComponent = t;
            Text ph = Ui.Txt(rt, "Ph", placeholder ?? "", fontSize, 0x6d8298, TextAnchor.MiddleLeft);
            ph.supportRichText = false;
            Ui.Fill(ph.rectTransform, 10f, 0f, 10f, 0f);
            f.placeholder = ph;
            f.interactable = enabled;
            if (!enabled) { bg.color = Theme.C(0x0d1a29); t.color = Theme.C(0x9aafc2); }
            if (onChanged != null) f.onValueChanged.AddListener(delegate(string v) { onChanged(v); });
            if (onEnd != null) f.onEndEdit.AddListener(delegate(string v) { onEnd(v); });
            f.text = value ?? "";
            return f;
        }
        private InputField HInput(Transform parent, string name, float x, float yTop, float w, float h, string value, bool password, int limit, Action<string> onChanged, Action<string> onEnd, string placeholder = "", bool enabled = true, int fontSize = 19)
        {
            return InputAt(parent, name, TL, TL, x, -yTop, w, h, value, password, limit, onChanged, onEnd, placeholder, enabled, fontSize);
        }
        private void HCheck(Transform parent, float x, float yTop, string label, bool value, Action<bool> onChange, int fontSize = 15)
        {
            Image block; RawImage ck;
            RectTransform root = GameToggle.Create(parent, M, value, onChange, out block, out ck, 22f, 36f);
            Ui.Place(root, TL, TL, x - 6f, -(yTop - 6f), 36f, 36f);
            HTxt(parent, "ChkLabel", label, fontSize, 0xcbd9e8, TextAnchor.MiddleLeft, x + 30f, yTop, 180f, 24f);
        }
        /// <summary>游戏原生方形开关（uiBlockSmall + Checkmark）。</summary>
        private void HSwitch(Transform parent, float right, float centerY, bool value, Action<bool> onChange)
        {
            Image block; RawImage ck;
            RectTransform root = GameToggle.Create(parent, M, value, onChange, out block, out ck, 28f, 44f);
            Ui.Place(root, MR, MC, -(right + 22f), centerY, 44f, 44f);
        }
        private Text HCycle(Transform parent, float right, float centerY, float width, string value, Action<int> onCycle)
        {
            // anchor/pivot 均在右侧中点：right 表示控件右边缘距父级右边缘的距离。
            RectTransform box = RNode(parent, "Cycle", MR, MR, -right, centerY, width, 36f);
            Button left = Ui.Area(box, "L");
            RectTransform lr = left.GetComponent<RectTransform>();
            lr.anchorMin = ML; lr.anchorMax = ML; lr.pivot = ML;
            lr.anchoredPosition = Vector2.zero; lr.sizeDelta = new Vector2(32f, 34f);
            Image lbg = Ui.Rounded(lr, "Bg", 0x1d3349, 1f, 3); Ui.Fill(lbg.rectTransform);
            Image li = Ui.Icon(lr, "I", "left", ColText, 1f, 16f); Ui.Place(li.rectTransform, MC, MC, 0f, 0f, 16f, 16f);
            HoverFx lfx = left.GetComponent<HoverFx>(); lfx.tint = lbg; lfx.normal = Theme.C(0x1d3349); lfx.hover = Theme.C(0x2c4a66); lfx.press = Theme.C(0x142536);
            lfx.onClick = delegate { if (onCycle != null) onCycle(-1); };
            Button rightB = Ui.Area(box, "R");
            RectTransform rr = rightB.GetComponent<RectTransform>();
            rr.anchorMin = MR; rr.anchorMax = MR; rr.pivot = MR;
            rr.anchoredPosition = Vector2.zero; rr.sizeDelta = new Vector2(32f, 34f);
            Image rbg = Ui.Rounded(rr, "Bg", 0x1d3349, 1f, 3); Ui.Fill(rbg.rectTransform);
            Image ri = Ui.Icon(rr, "I", "right", ColText, 1f, 16f); Ui.Place(ri.rectTransform, MC, MC, 0f, 0f, 16f, 16f);
            HoverFx rfx = rightB.GetComponent<HoverFx>(); rfx.tint = rbg; rfx.normal = Theme.C(0x1d3349); rfx.hover = Theme.C(0x2c4a66); rfx.press = Theme.C(0x142536);
            rfx.onClick = delegate { if (onCycle != null) onCycle(1); };
            Text val = Ui.Txt(box, "V", value ?? "", 17, ColText, TextAnchor.MiddleCenter);
            Ui.Fill(val.rectTransform, 34f, 0f, 34f, 0f);
            return val;
        }
        private Slider HSlider(Transform parent, float right, float centerY, float width, float min, float max, bool whole, float value, Action<float> onChange)
        {
            // anchor/pivot 均在右侧中点：right 表示滑条右边缘距父级右边缘的距离。
            Slider sl = RNode(parent, "Slider", MR, MR, -right, centerY, width, 26f).gameObject.AddComponent<Slider>();
            RectTransform rt = (RectTransform)sl.transform;
            // 整条滑轨都可点击定位：透明命中区覆盖整个滑条，点击任意位置握把会直接跳过去。
            Image slHit = Ui.Img(rt, "HitArea", 0x000000, 0f);
            Ui.Fill(slHit.rectTransform);
            slHit.raycastTarget = true;
            RectTransform bg = Ui.Node(rt, "Bg");
            bg.anchorMin = new Vector2(0, .5f); bg.anchorMax = new Vector2(1, .5f); bg.pivot = new Vector2(.5f, .5f);
            bg.sizeDelta = new Vector2(0f, 5f);
            Image bgi = bg.gameObject.AddComponent<Image>(); bgi.color = Theme.C(0x33485f); bgi.raycastTarget = false;
            RectTransform fa = Ui.Node(rt, "FillArea");
            fa.anchorMin = new Vector2(0, .5f); fa.anchorMax = new Vector2(1, .5f); fa.pivot = new Vector2(.5f, .5f); fa.sizeDelta = new Vector2(0f, 5f);
            RectTransform fill = Ui.Node(fa, "Fill");
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            Image fimg = fill.gameObject.AddComponent<Image>(); fimg.color = Theme.C(0x5fb4ea); fimg.raycastTarget = false;
            RectTransform ha = Ui.Node(rt, "HandleArea");
            ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = Vector2.zero; ha.offsetMax = Vector2.zero;
            RectTransform handle = Ui.Node(ha, "Handle");
            // Slider 会把 Handle 的上下锚点拉到父级 HandleArea 的 0..1（高度 26），
            // 所以 sizeDelta.y 是相对父高的增量；-2 → 实际手柄高度 = 26-2 = 24。
            handle.sizeDelta = new Vector2(12f, -2f);
            Image himg = handle.gameObject.AddComponent<Image>();
            himg.sprite = SpriteBank.Rounded(4); himg.type = Image.Type.Sliced; himg.color = Theme.C(0xeef6ff);
            sl.fillRect = fill; sl.handleRect = handle; sl.targetGraphic = himg;
            sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = min; sl.maxValue = max; sl.wholeNumbers = whole;
            sl.value = Mathf.Clamp(value, min, max);
            if (onChange != null) sl.onValueChanged.AddListener(delegate(float v) { onChange(v); });
            return sl;
        }
        private RectTransform HScroll(Transform parent, string name, float x, float yTop, float w, float h, out WheelScroller scroller)
        {
            RectTransform view = RNode(parent, name, TL, TL, x, -yTop, w, h);
            view.gameObject.AddComponent<RectMask2D>();
            Image hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f); hit.raycastTarget = true;
            scroller = view.gameObject.AddComponent<WheelScroller>();
            scroller.viewport = view; scroller.step = 72f;
            RectTransform content = Ui.Node(view, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0f, 100f);
            scroller.content = content;
            return content;
        }
        private static void FinishScroll(WheelScroller sc, float viewH, float contentH)
        {
            sc.minY = 0f; sc.maxY = Mathf.Max(0f, contentH - viewH);
        }
        private RectTransform Row(Transform parent, float y, float h, out Image line)
        {
            RectTransform row = RNode(parent, "Row", new Vector2(0, 1), new Vector2(.5f, 1), 0f, -y, 0f, h);
            row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(.5f, 1);
            row.anchoredPosition = new Vector2(0f, -y); row.sizeDelta = new Vector2(0f, h);
            line = Ui.Img(row, "Line", ColLine, .55f);
            Ui.Place(line.rectTransform, BC, BC, 0f, 0f, 0f, 1f);
            line.rectTransform.anchorMin = new Vector2(0, 0); line.rectTransform.anchorMax = new Vector2(1, 0);
            line.rectTransform.offsetMin = new Vector2(8f, 0f); line.rectTransform.offsetMax = new Vector2(-8f, 1f);
            return row;
        }

        // ------------------------------------------------------------------ 联机模组更新按钮
        /// <summary>放在规则搜索框正上方（右对齐）；不再占用左上角与一级页签同一行。</summary>
        private void BuildUpdateButtons(float x, float yTop, float right)
        {
            if (!TogetherApi.UpdateUiAvailable) return;
            TogetherApi.UpdateEnsure(false);
            string st = TogetherApi.UpdateStateText();
            float reW = 80f, stW = 186f, gap = 8f;
            float reX = right - reW;
            float stX = reX - gap - stW;
            _updateLabel = PixelButton(_body, "UpdateState", st, stX, yTop, stW, 32f, delegate
            {
                if (!TogetherApi.UpdateClickable) return;
                if (TogetherApi.UpdateFailed)
                {
                    TogetherApi.UpdateEnsure(true);
                    if (_updateLabel != null) _updateLabel.text = Z("检查中…", "Checking…");
                    _updateT = 0f;
                }
                else M.OpenUpdateUi();
            }, 15);
            _updateLabel.color = TogetherApi.UpdateHasUpdate ? Theme.C(0x9fe5ff) : Theme.C(ColText);
            PixelButton(_body, "UpdateRecheck", Z("重新检查", "Recheck"), reX, yTop, reW, 32f, delegate
            {
                TogetherApi.UpdateEnsure(true);
                if (_updateLabel != null) _updateLabel.text = Z("检查中…", "Checking…");
                _updateT = 0f;
            }, 15);
        }
        private Text PixelButton(Transform p, string name, string label, float x, float yTop, float w, float h, Action onClick, int fontSize = 17)
        {
            Button b = Ui.Area(p, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = TL; rt.anchorMax = TL; rt.pivot = TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            Image block = Ui.Sprite(rt, "Block", M.Art.BlockSprite(), 0xffffff, 1f, Image.Type.Sliced);
            Ui.Fill(block.rectTransform);
            Text t = Ui.Txt(rt, "T", label, fontSize, ColText, TextAnchor.MiddleCenter);
            Ui.Fill(t.rectTransform, 6f, 0f, 6f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.autoTint = false;
            fx.onEnter = delegate { if (block != null) block.color = Theme.C(0xbfe6ff); };
            fx.onExit = delegate { if (block != null) block.color = Color.white; };
            fx.onClick = onClick;
            return t;
        }

        // ------------------------------------------------------------------ top-level content sections
        private void BuildConnection(float W, float H, float top)
        {
            float panelW = 430f, gap = 24f, lx = 46f;
            float lw = W - lx - panelW - gap - 46f;
            float leftH = H - top - 28f;
            switch (_connSub)
            {
                case 0: BuildPlayers(lx, top, lw, leftH); break;
                case 1: BuildRules(lx, top, lw, leftH); break;
                default: BuildProfile(lx, top, lw, leftH); break;
            }
            BuildConnectionPanel(W - 46f - panelW, top, panelW, leftH);
        }

        private void BuildPlayers(float x, float top, float w, float h)
        {
            List<MpPlayer> players = TogetherApi.GetPlayers();
            bool online = TogetherApi.NetRunning;
            HTxt(_body, "PlayersHead", Z("玩家", "Players") + "  (" + players.Count + ")", 22, ColText, TextAnchor.MiddleLeft, x, top, 500, 34, true);
            // 只有修饰版有“联机游戏模式（合作/大逃杀）”；官方版没有该模式，整块按钮/面板都不显示。
            bool gmOpen = TogetherApi.Coop && _gmOpen;
            if (TogetherApi.Coop)
            {
                HBtn(_body, "PlayersGm", Z("游戏模式", "Gamemode"), x + w - 250f, top - 2f, 136f, 36f,
                    gmOpen ? 0x2d6b96 : 0x1d3349, gmOpen ? 0x3987bc : 0x2b4b68, gmOpen ? 0x225474 : 0x142638,
                    gmOpen ? 0xffffff : ColText,
                    delegate { _gmOpen = !_gmOpen; _gmNotice = ""; Rebuild(); }, 15);
            }
            else
            {
                // 官方版没有合作/大逃杀，但有官方自己的 MP Gamemodes（Imposter / Prop Hunt / PvP 等）。
                HBtn(_body, "PlayersMpGm", Z("游戏模式", "Gamemodes"), x + w - 264f, top - 2f, 150f, 36f,
                    0x1d3349, 0x2b4b68, 0x142638, ColText,
                    delegate { TogetherApi.OpenOfficialMpGamemodes(); }, 14);
            }
            HBtn(_body, "PlayersRefresh", Z("刷新", "Refresh"), x + w - 104f, top - 2f, 104f, 36f,
                0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { Rebuild(); }, 16);
            float listTop = top + 50f;
            if (gmOpen) listTop = BuildGamemodePanel(x, top + 46f, w) + 12f;
            if (!online)
            {
                HTxt(_body, "PlrOffline", L("mmct_offline", "离线"), 28, ColDim, TextAnchor.MiddleLeft, x + 6f, listTop + 10f, 600, 40, true);
                HTxt(_body, "PlrOfflineHint", Z("启动主机或加入房间后显示房间成员。", "Host a room or join a server to see players."),
                    17, ColDim, TextAnchor.UpperLeft, x + 6f, listTop + 60f, w - 20f, 60f, false, true);
                return;
            }
            WheelScroller sc;
            float listH = Mathf.Max(80f, h - (listTop - top));
            RectTransform content = HScroll(_body, "PlayersScroll", x, listTop, w, listH, out sc);
            float y = 0f;
            if (players.Count == 0)
            {
                string emptyMsg = TogetherApi.ClientNeedsConfirm
                    ? Z("已连接主机，确认角色后同步成员…", "Connected; confirm your character to sync members.")
                    : L("mmct_nobody", "服务器为空……");
                HTxt(content, "Nobody", emptyMsg, 20, ColDim, TextAnchor.MiddleLeft, 8, 18, 900, 34);
                FinishScroll(sc, listH, 70f);
                return;
            }
            for (int i = 0; i < players.Count; i++)
            {
                MpPlayer p = players[i];
                RectTransform row = RNode(content, "P" + i, new Vector2(0, 1), new Vector2(.5f, 1), 0f, -y, w, 64f);
                row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(.5f, 1);
                row.anchoredPosition = new Vector2(0f, -y); row.sizeDelta = new Vector2(0f, 64f);
                Image bg = Ui.Rounded(row, "Bg", 0x12263a, .75f, 4); Ui.Fill(bg.rectTransform);
                if (p.hasColor)
                {
                    Image cbar = Ui.Img(row, "Cbar", 0xffffff, 1f);
                    cbar.color = new Color(p.r / 255f, p.g / 255f, p.b / 255f, 1f);
                    Ui.Place(cbar.rectTransform, ML, ML, 2f, 0f, 4f, 44f);
                }
                // 玩家行不再放头像/问号：头像与“?”在左侧两行交界处显得像错位；
                // 角色头像已在右侧玩家栏/角色页展示，这里只保留名字、身份、角色、芯片与准备状态。
                Color ncol = p.hasColor
                    ? new Color(Mathf.Clamp01(p.r / 255f + .12f), Mathf.Clamp01(p.g / 255f + .12f), Mathf.Clamp01(p.b / 255f + .12f), 1f)
                    : (p.local ? Theme.C(ColAccent) : Theme.C(ColText));
                HTxt(row, "Name", p.name, 19, p.local ? ColAccent : ColText, TextAnchor.MiddleLeft, 18f, 8f, 600f, 26f, p.local).color = ncol;
                // 房间成员管理：信任（所有人可点，本地信任名单）；踢出/封禁（主机/管理员，官方与修饰版共用控制台命令）。
                if (!p.local)
                {
                    float right = 16f;
                    MpPlayer target = p;
                    if (TogetherApi.CanManagePlayers && p.playerId > 0)
                    {
                        string bk = "ban:" + p.playerId;
                        bool bArmed = IsArmed(bk);
                        HBtnMR(row, "Ban", bArmed ? Z("确认封禁", "Confirm") : Z("封禁", "Ban"), right, 0f, 72f, 32f,
                            bArmed ? 0x8a2f2b : 0x5a2525, bArmed ? 0xa83a35 : 0x773131, 0x421b1b, 0xffdede,
                            delegate
                            {
                                if (!IsArmed(bk)) { Arm(bk); Rebuild(); return; }
                                _confirmAction = "";
                                bool ok = TogetherApi.BanPlayer(target);
                                SetToast(ok ? Z("已封禁 " + target.name, "Banned " + target.name) : Z("封禁失败（仅主机）", "Ban failed (host only)"));
                                _rebuildAt = Time.unscaledTime + .8f;
                                Rebuild();
                            }, 14);
                        right += 80f;
                        string kk = "kick:" + p.playerId;
                        bool kArmed = IsArmed(kk);
                        HBtnMR(row, "Kick", kArmed ? Z("确认踢出", "Confirm") : Z("踢出", "Kick"), right, 0f, 72f, 32f,
                            kArmed ? 0x8a5a1f : 0x5a3a14, kArmed ? 0xa86f2b : 0x784f1c, 0x40280e, 0xffe6c2,
                            delegate
                            {
                                if (!IsArmed(kk)) { Arm(kk); Rebuild(); return; }
                                _confirmAction = "";
                                bool ok = TogetherApi.KickPlayer(target);
                                SetToast(ok ? Z("已踢出 " + target.name, "Kicked " + target.name) : Z("踢出失败（仅主机）", "Kick failed (host only)"));
                                _rebuildAt = Time.unscaledTime + .8f;
                                Rebuild();
                            }, 14);
                        right += 80f;
                    }
                    bool trusted = TogetherApi.IsTrusted(p);
                    HBtnMR(row, "Trust", trusted ? Z("取消信任", "Untrust") : Z("信任", "Trust"), right, 0f, 88f, 32f,
                        0x1d3349, 0x2b4b68, 0x142638, trusted ? 0x9fe5ff : ColText,
                        delegate
                        {
                            bool was = trusted;
                            bool ok = was ? TogetherApi.UntrustPlayer(target) : TogetherApi.TrustPlayer(target);
                            SetToast(ok ? (was ? Z("已取消信任 " + target.name, "Untrusted " + target.name) : Z("已信任 " + target.name, "Trusted " + target.name)) : Z("操作失败", "Failed"));
                            Rebuild();
                        }, 14);
                }
                string tags = (p.host ? Z("主机", "Host") : "") + (p.host && p.local ? "  ·  " : "") + (p.local ? Z("本地玩家", "You") : "");
                if (p.selectingCharacter)
                {
                    tags += (tags.Length > 0 ? "  ·  " : "") + Z("正在选择角色", "Choosing character...");
                }
                else
                {
                    string cname = p.hasCharacter ? Store.CharKeys[Mathf.Clamp(p.character, 0, 2)] : "";
                    if (cname.Length > 0) tags += (tags.Length > 0 ? "  ·  " : "") + cname;
                    if (p.hasChipInfo) tags += (tags.Length > 0 ? "  ·  " : "") + (p.unchipped ? Z("无芯片", "No chip") : Z("有芯片", "Chip"));
                    // 修饰版：其它玩家明确标出准备状态；官方版没有“准备/未准备”这一套（官方由 CharacterSelectWait 准备门控），不显示。
                    if (TogetherApi.Coop && p.hasCharacter && !p.local)
                        tags += (tags.Length > 0 ? "  ·  " : "") + (p.ready ? Z("已准备", "Ready") : Z("未准备", "Not ready"));
                }
                HTxt(row, "Tags", tags, 14, ColDim, TextAnchor.MiddleLeft, 18f, 35f, 800f, 22f);
                Image line = Ui.Img(row, "Line", ColLine, .4f); Ui.Fill(line.rectTransform, 18f, 0f, 8f, 0f);
                line.rectTransform.pivot = new Vector2(.5f, 0f); line.rectTransform.sizeDelta = new Vector2(0f, 1f);
                y += 72f;
            }
            content.sizeDelta = new Vector2(0f, y + 6f);
            FinishScroll(sc, listH, y + 10f);
        }

        /// <summary>联机游戏模式面板（对应修饰版 Together 的 P6 模式菜单）：合作模式 / 大逃杀；仅主机可切换。</summary>
        private float BuildGamemodePanel(float x, float yTop, float w)
        {
            float ph = 150f;
            RectTransform gm = HPanel(_body, "GmPanel", x, yTop, w, ph, 0x0c1f31, .97f, 4);
            Image topLine = Ui.Img(gm, "TopLine", 0x5ca8d8, .75f);
            topLine.rectTransform.anchorMin = new Vector2(0, 1); topLine.rectTransform.anchorMax = new Vector2(1, 1);
            topLine.rectTransform.pivot = new Vector2(.5f, 1f); topLine.rectTransform.anchoredPosition = Vector2.zero; topLine.rectTransform.sizeDelta = new Vector2(0f, 2f);

            bool battle = TogetherApi.GamemodeIsBattle;
            bool can = TogetherApi.GamemodeSelectable;
            string readyWhy = "";
            bool ready = can && TogetherApi.GamemodeReady(out readyWhy);
            string gmDesc;
            if (!can) gmDesc = Z("仅主机可在房间内切换；先启动主机。", "Host only: start hosting to switch.");
            else if (battle) gmDesc = Z("大逃杀进行中：退出地图不会自动重进；再点“大逃杀”重新启用自动开局（约 20 秒）。", "Battle Royale active: leaving the map won't auto-restart; click Battle Royale again to re-arm auto-start (~20s).");
            else if (!ready) gmDesc = Z("切大逃杀前需选角并准备：", "Before switching to Battle Royale: ") + readyWhy;
            else gmDesc = Z("合作：多人合作探索；大逃杀：玩家对抗生存竞赛。", "Co-op: standard exploration; Battle Royale: competitive survival.");
            HTxt(gm, "GmTitle", Z("联机游戏模式", "Multiplayer Gamemode"), 20, ColText, TextAnchor.MiddleLeft, 18f, 10f, 260f, 30f, true);
            HTxtR(gm, "GmCur", Z("当前：", "Current: ") + (battle ? Z("大逃杀", "Battle Royale") : Z("合作模式", "Co-op")), 16, 0x9fe5ff, TextAnchor.MiddleRight, 18f, 15f, 380f, 26f, true);
            HTxt(gm, "GmDesc", gmDesc, 13, ready || battle || !can ? ColDim : 0xffcf8a, TextAnchor.MiddleLeft, 18f, 42f, w - 36f, 24f);
            if (can)
            {
                HBtn(gm, "GmCoop", Z("合作模式", "Co-op"), 18f, 74f, 210f, 36f,
                    battle ? 0x1d3349 : 0x2d6b96, battle ? 0x2b4b68 : 0x3987bc, battle ? 0x142638 : 0x225474,
                    battle ? ColText : 0xffffff,
                    delegate
                    {
                        if (!TogetherApi.GamemodeIsBattle) return;
                        bool ok = TogetherApi.SetGamemode(false);
                        _gmNotice = ok ? Z("已切换为：合作模式", "Switched to Co-op") : Z("切换失败：仅主机可切换。", "Switch failed: host required.");
                        Rebuild();
                    }, 15);
                bool battleClickable = battle || ready;
                HBtn(gm, "GmBattle", Z("大逃杀", "Battle Royale"), 238f, 74f, 230f, 36f,
                    battle ? 0x2d6b96 : (battleClickable ? 0x1d3349 : 0x16212a),
                    battle ? 0x3987bc : (battleClickable ? 0x2b4b68 : 0x16212a),
                    battle ? 0x225474 : (battleClickable ? 0x142638 : 0x16212a),
                    battle ? 0xffffff : (battleClickable ? ColText : 0x73879a),
                    delegate
                    {
                        if (TogetherApi.GamemodeIsBattle)
                        {
                            TogetherApi.EnableBattleRoyaleAutoStart();
                            _gmNotice = Z("已重新启用大逃杀自动开局（约 20 秒；退出后不自动重进）。", "Battle Royale auto-start re-armed (~20s; won't auto-restart after leaving).");
                            Rebuild();
                            return;
                        }
                        if (!ready)
                        {
                            _gmNotice = Z("需房主及所有客机先选角并准备：", "Choose characters and ready up first: ") + readyWhy;
                            Rebuild();
                            return;
                        }
                        bool ok = TogetherApi.SetGamemode(true);
                        _gmNotice = ok ? Z("已切换为大逃杀；约 20 秒后自动开局（勿退出/取消准备）。", "Switched to Battle Royale; auto-start in ~20s (don't leave or unready).") : Z("切换失败：需主机且全员已准备。", "Switch failed: host and ready state required.");
                        Rebuild();
                    }, 15);
            }
            if (_gmNotice.Length > 0)
                HTxt(gm, "GmNote", _gmNotice, 13, 0x9fe5ff, TextAnchor.MiddleLeft, 18f, 118f, w - 36f, 22f);
            return yTop + ph;
        }

        private void BuildConnectionPanel(float x, float top, float w, float h)
        {
            RectTransform panel = HPanel(_body, "ConnPanel", x, top, w, h, 0x0b1a2b, .94f, 4);
            Image topLine = Ui.Img(panel, "TopLine", 0x5ca8d8, .75f);
            topLine.rectTransform.anchorMin = new Vector2(0, 1); topLine.rectTransform.anchorMax = new Vector2(1, 1);
            topLine.rectTransform.pivot = new Vector2(.5f, 1f); topLine.rectTransform.anchoredPosition = Vector2.zero; topLine.rectTransform.sizeDelta = new Vector2(0f, 2f);

            float pad = 22f;
            HTxt(panel, "ConnTitle", L("mmct_directconnecttitle", "通过 IP 直接连接"), 22, ColText, TextAnchor.MiddleLeft, pad, 18f, w - pad * 2f, 34f, true);
            Image sep = Ui.Img(panel, "Sep", ColLine, .8f);
            Ui.Place(sep.rectTransform, TL, TL, pad, -60f, w - pad * 2f, 1f);

            bool running = TogetherApi.NetRunning;
            bool client = running && TogetherApi.NetClient;

            HTxt(panel, "LServer", L("mmct_sconfig_servername", "服务器名称："), 16, ColDim, TextAnchor.MiddleLeft, pad, 74f, w - pad * 2f, 24f);
            string serverName = client ? TogetherApi.CurrentServerName : TogetherApi.MyServerName;
            HInput(panel, "ServerName", pad, 100f, w - pad * 2f, 42f, serverName, false, 48,
                delegate(string v) { TogetherApi.SetServerName(v); }, null, Z("输入房间名称…", "Room name…"), !client);

            HTxt(panel, "LIp", L("mmct_ipportfield", "IP端口"), 16, ColDim, TextAnchor.MiddleLeft, pad, 156f, 180f, 24f);
            string directIp = TogetherApi.PreferredIpPort();
            HInput(panel, "IpPort", pad, 180f, 236f, 42f, directIp, _hideIp, 64,
                delegate(string v) { TogetherApi.SetIpPort(v); TogetherApi.RememberIp(v); }, delegate(string v) { TogetherApi.RememberIp(v); }, "127.0.0.1:7790", !running);
            HCheck(panel, pad + 254f, 188f, L("mmct_hideip", "隐藏 IP"), _hideIp, delegate(bool v) { _hideIp = v; Rebuild(); });

            HTxt(panel, "LUser", L("mmct_usernamefield", "用户名"), 16, ColDim, TextAnchor.MiddleLeft, pad, 236f, 180f, 24f);
            HInput(panel, "UserName", pad, 260f, 210f, 42f, TogetherApi.UserName, false, 16,
                delegate(string v) { TogetherApi.SetUserName(v); }, null, Z("你的名称…", "Your name…"), !running);
            HTxt(panel, "LColor", Z("颜色", "Color"), 15, ColDim, TextAnchor.MiddleLeft, pad + 226f, 236f, 70f, 24f);
            string hex = TogetherApi.ColorHex;
            Color swatchColor;
            if (!TryHex(hex, out swatchColor)) swatchColor = Color.white;
            Image swatchBg = Ui.Rounded(panel, "SwatchBg", 0x20364c, 1f, 3);
            RectTransform sbrt = swatchBg.rectTransform; sbrt.anchorMin = UL(); sbrt.anchorMax = UL(); sbrt.pivot = UL();
            sbrt.anchoredPosition = new Vector2(pad + 360f, -263f); sbrt.sizeDelta = new Vector2(34f, 34f);
            Image swatch = Ui.Rounded(sbrt, "Swatch", 0xffffff, 1f, 2);
            Ui.Fill(swatch.rectTransform, 3f, 3f, 3f, 3f);
            swatch.color = swatchColor;
            HInput(panel, "ColorHex", pad + 226f, 260f, 124f, 42f, hex, false, 7,
                delegate(string v) { TogetherApi.SetColorHex(v); Color c; if (TryHex(v, out c)) swatch.color = c; }, null, "#FFFFFF", !running, 17);

            HTxt(panel, "LPass", L("mmct_passwordfield", "密码"), 16, ColDim, TextAnchor.MiddleLeft, pad, 318f, 180f, 24f);
            HInput(panel, "Password", pad, 342f, 236f, 42f, TogetherApi.Password, !_showPass, 64,
                delegate(string v) { TogetherApi.SetPassword(v); }, null, Z("留空表示无密码…", "Empty = no password…"), !running);
            HCheck(panel, pad + 254f, 350f, Z("显示", "Show"), _showPass, delegate(bool v) { _showPass = v; Rebuild(); });

            float by = 410f;
            if (running)
            {
                string label = client ? (TogetherApi.NetConnecting ? Z("中止连接", "Abort connection") : L("mmct_disconnect", "断开连接")) : L("mmct_disconnect_server", "停止");
                HBtn(panel, "Disconnect", label, pad, by, w - pad * 2f, 48f, 0x7f3d39, 0x9b4b45, 0x612e2b, 0xffffff,
                    delegate { TogetherApi.RememberCurrentIp(); TogetherApi.Disconnect(); _rebuildAt = Time.unscaledTime + .35f; }, 21);
            }
            else
            {
                float bw = (w - pad * 2f - 14f) * .5f;
                HBtn(panel, "Host", L("mmct_starthost", "启动主机"), pad, by, bw, 48f, 0x348447, 0x42a158, 0x286a37, 0xffffff, delegate
                {
                    TogetherApi.RememberCurrentIp();
                    if (TogetherApi.Host()) { _rebuildAt = Time.unscaledTime + .35f; }
                }, 20);
                HBtn(panel, "Connect", L("mmct_startclient", "加入房间"), pad + bw + 14f, by, bw, 48f, 0x2e6c99, 0x3a85bb, 0x23567a, 0xffffff, delegate
                {
                    TogetherApi.RememberCurrentIp();
                    if (TogetherApi.ConnectClient()) { _rebuildAt = Time.unscaledTime + .35f; }
                }, 20);
            }

            HTxt(panel, "LStatus", L("mmct_last_status_msg", "上一条状态消息："), 15, ColDim, TextAnchor.MiddleLeft, pad, by + 70f, w - pad * 2f, 24f);
            _statusValue = HTxt(panel, "StatusValue", TogetherApi.StatusMessage, 15, 0xd6e2ee, TextAnchor.UpperLeft, pad, by + 96f, w - pad * 2f, h - (by + 96f) - 134f, false, true);
            // 说明两个按钮与“中止连接”的含义；并提醒直连是 UDP（FRP 必须 UDP 转发，TCP 隧道连不上）与主机/FRP 端口分工。


            GameBridge.TogetherInfo tg = GameBridge.Together();
            string foot = Z("联机模组：", "Multiplayer mod: ") + (tg != null ? (tg.coopEdition ? Z("修饰版", "Co-op") : Z("官方版", "Official")) + " v" + tg.version : "?");
            HTxt(panel, "Foot", foot, 13, 0x7f95aa, TextAnchor.MiddleLeft, pad, h - 30f, w - pad * 2f, 20f);
        }

        // ------------------------------------------------------------------ rules
        private void BuildRules(float x, float top, float w, float h)
        {
            List<string> presets = TogetherApi.GetPresets();
            if (_presetIdx < 0 || _presetIdx >= presets.Count || presets[_presetIdx] != _presetName)
            {
                int found = _presetName.Length > 0 ? presets.IndexOf(_presetName) : -1;
                _presetIdx = found;
            }
            float y0 = top + 2f;
            HTxt(_body, "PresetNameL", L("mmct_presetname", "预设名称："), 16, ColDim, TextAnchor.MiddleLeft, x, y0 + 8f, 150f, 26f);
            HInput(_body, "PresetName", x + 98f, y0, 220f, 38f, _presetName, false, 48,
                delegate(string v) { _presetName = v; }, null, Z("预设名称…", "Preset name…"), true, 17);
            HBtn(_body, "PresetSave", L("mmct_presetsave", "保存"), x + 328f, y0, 82f, 38f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate
            {
                string name = (_presetName ?? "").Trim();
                if (name.Length == 0) { SetToast(Z("先填写预设名称", "Enter a preset name")); Rebuild(); return; }
                _confirmAction = "";
                TogetherApi.SavePreset(name);
                _presetName = name;
                _presetDirty = false; _presetSaveAt = 0f;
                PlayerPrefs.SetString("CSTCU_RulePreset", name);
                PlayerPrefs.Save();
                SetToast(Z("已保存预设：" + name, "Preset saved: " + name));
                Rebuild();
            }, 16);
            bool delArmed = IsArmed("delpreset");
            HBtn(_body, "PresetDel", delArmed ? Z("确认删除", "Confirm") : L("mmct_presetremove", "删除"), x + 420f, y0, 82f, 38f,
                delArmed ? 0x8a2f2b : 0x1d3349, delArmed ? 0xa83a35 : 0x2b4b68, 0x421b1b, 0xffdede,
                delegate
                {
                    string name = (_presetName ?? "").Trim();
                    if (name.Length == 0) { SetToast(Z("先填写或选择预设", "Enter or select a preset")); Rebuild(); return; }
                    if (!IsArmed("delpreset")) { Arm("delpreset"); Rebuild(); return; }
                    _confirmAction = "";
                    TogetherApi.DeletePreset(name);
                    _presetName = ""; _presetIdx = -1; _presetDirty = false;
                    PlayerPrefs.DeleteKey("CSTCU_RulePreset"); PlayerPrefs.Save();
                    SetToast(Z("已删除预设：" + name, "Preset deleted: " + name));
                    Rebuild();
                }, 16);

            float y1 = y0 + 50f;
            HTxt(_body, "PresetSelL", L("mmct_presetselect", "已选预设："), 16, ColDim, TextAnchor.MiddleLeft, x, y1 + 5f, 150f, 26f);
            HBtn(_body, "PresetPrev", "", x + 98f, y1, 34f, 36f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { CyclePreset(-1); }, 16).GetComponentInChildren<Text>().text = "<";
            string pshow = _presetIdx >= 0 ? presets[_presetIdx] : L("mmct_preset_none", Z("无预设", "No preset"));
            HTxt(_body, "PresetShow", pshow, 16, ColAccent, TextAnchor.MiddleCenter, x + 134f, y1 + 4f, 206f, 30f);
            HBtn(_body, "PresetNext", "", x + 344f, y1, 34f, 36f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { CyclePreset(1); }, 16).GetComponentInChildren<Text>().text = ">";
            bool resetArmed = IsArmed("resetrules");
            HBtn(_body, "RulesReset", resetArmed ? Z("确认重置", "Confirm") : L("mmct_reset_rules", "重置规则"), x + 392f, y1, 120f, 36f,
                resetArmed ? 0x8a2f2b : 0x1d3349, resetArmed ? 0xa83a35 : 0x2b4b68, 0x421b1b, 0xffdede,
                delegate
                {
                    if (!IsArmed("resetrules")) { Arm("resetrules"); Rebuild(); return; }
                    _confirmAction = "";
                    TogetherApi.ResetRules(); _presetName = ""; _presetIdx = -1; _presetDirty = false;
                    PlayerPrefs.DeleteKey("CSTCU_RulePreset"); PlayerPrefs.Save();
                    SetToast(Z("规则已重置", "Rules reset"));
                    Rebuild();
                }, 16);

            HarnessSearchCreate(x + w - 270f, y1, 270f);
            // 更新状态/重新检查放在搜索框正上方（右对齐），不再占用左上角与一级页签同一行。
            BuildUpdateButtons(x, y0 + 3f, x + w);

            if (_noticeText.Length > 0) { HTxt(_body, "RuleNotice", _noticeText, 14, 0xffcf9a, TextAnchor.MiddleLeft, x + 530f, y1 + 8f, 360f, 24f); _noticeText = ""; }

            float listTop = y0 + 100f;
            float listH = h - 100f;
            float y = 0f;
            WheelScroller sc;
            RectTransform content = HScroll(_body, "RulesScroll", x, listTop, w, listH, out sc);
            _ruleContent = content;
            _ruleHeadTexts.Clear(); _ruleHeadCats.Clear(); _ruleHeadCounts.Clear();
            List<MpRuleCategory> cats = TogetherApi.GetRuleCategories();
            bool searching = !string.IsNullOrWhiteSpace(_ruleSearch);
            string q = (_ruleSearch ?? "").Trim();
            int shown = 0;
            for (int ci = 0; ci < cats.Count; ci++)
            {
                MpRuleCategory cat = cats[ci];
                List<MpRuleField> fields = new List<MpRuleField>();
                for (int fi = 0; fi < cat.fields.Count; fi++)
                {
                    MpRuleField rf = cat.fields[fi];
                    if (!searching || Contains(rf.label, q) || Contains(rf.name, q) || Contains(rf.desc, q) || Contains(cat.title, q))
                        fields.Add(rf);
                }
                if (fields.Count == 0) continue;
                shown++;
                bool exp = searching || (_expanded.ContainsKey(cat.id) && _expanded[cat.id]);
                RectTransform hrow = RNode(content, "Cat" + ci, new Vector2(0, 1), new Vector2(.5f, 1), 0f, -y, w, 44f);
                hrow.anchorMin = new Vector2(0, 1); hrow.anchorMax = new Vector2(1, 1); hrow.pivot = new Vector2(.5f, 1);
                hrow.anchoredPosition = new Vector2(0f, -y); hrow.sizeDelta = new Vector2(0f, 44f);
                Button hb = Ui.Area(hrow, "Hit");
                Ui.Fill(hb.GetComponent<RectTransform>()); // 整行可点；之前只有居中的 100x100，点左侧标题无反应
                Image hbg = Ui.Rounded(hrow, "Bg", 0x142a40, .9f, 3); Ui.Fill(hbg.rectTransform);
                Image arrow = Ui.Icon(hrow, "Arrow", exp ? "down" : "right", ColAccent, 1f, 16f);
                Ui.Place(arrow.rectTransform, ML, ML, 12f, 0f, 16f, 16f);
                Text hname = HTxt(hrow, "Name", RuleHeaderText(cat, fields.Count),
                    18, ColText, TextAnchor.MiddleLeft, 40f, 8f, w - 80f, 28f, true);
                _ruleHeadTexts[cat.id] = hname;
                _ruleHeadCats[cat.id] = cat;
                _ruleHeadCounts[cat.id] = fields.Count;
                HoverFx hf = hb.GetComponent<HoverFx>(); hf.tint = hbg; hf.normal = Theme.C(0x142a40, .9f); hf.hover = Theme.C(0x1d3b57, 1f); hf.press = Theme.C(0x102233, 1f);
                hf.autoTint = true;
                string cid = cat.id;
                hf.onClick = delegate
                {
                    SaveRuleScroll();
                    _expanded[cid] = !exp;
                    Rebuild();
                };
                y += 46f;
                if (!exp) continue;
                for (int fi = 0; fi < fields.Count; fi++)
                {
                    MpRuleField rf = fields[fi];
                    float rh = string.IsNullOrEmpty(rf.desc) ? 42f : 54f;
                    Image ln;
                    RectTransform row = Row(content, y, rh, out ln);
                    HTxt(row, "Label", rf.label, 17, ColText, TextAnchor.MiddleLeft, 22f, 6f, Mathf.Max(360f, w * .46f), 24f);
                    if (!string.IsNullOrEmpty(rf.desc)) HTxt(row, "Desc", rf.desc, 12, 0x8097ac, TextAnchor.MiddleLeft, 22f, 30f, Mathf.Max(360f, w * .56f), 20f);
                    BuildRuleControl(row, rf, cat.id);
                    y += rh;
                }
            }
            if (shown == 0)
            {
                HTxt(content, "NoRules", searching ? L("filter_found_nothing", "没有匹配项") : Z("暂无可显示的规则。", "No rules to show."), 18, ColDim, TextAnchor.MiddleLeft, 12f, 16f, 600f, 30f);
                y = 60f;
            }
            content.sizeDelta = new Vector2(0f, y + 8f);
            FinishScroll(sc, listH, y + 10f);
            // 展开/收起或切换规则后保持原滚动位置，避免列表跳回顶部。
            float maxY = Mathf.Max(0f, (y + 10f) - listH);
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(_ruleScrollY, 0f, maxY));
            _ruleScrollY = 0f;
        }
        private void SaveRuleScroll()
        {
            if (_ruleContent != null)
            {
                _ruleScrollY = _ruleContent.anchoredPosition.y;
                _ruleContent = null;
            }
        }
        private static bool Contains(string s, string q)
        {
            return !string.IsNullOrEmpty(s) && s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        private bool IsPresetSelected(List<string> presets)
        {
            return _presetName.Length > 0 && presets.IndexOf(_presetName) >= 0;
        }

        private void MarkPresetDirty()
        {
            if (!TogetherApi.Available) return;
            if (IsPresetSelected(TogetherApi.GetPresets()))
            {
                _presetDirty = true;
                _presetSaveAt = 0f;
                // 用户可能改完规则马上退出游戏：立即写回预设，不等防抖/页面隐藏。
                FlushPreset();
            }
        }

        private void FlushPreset()
        {
            _presetDirty = false; _presetSaveAt = 0f;
            if (!TogetherApi.Available) return;
            List<string> presets = TogetherApi.GetPresets();
            if (IsPresetSelected(presets))
            {
                TogetherApi.SavePreset(_presetName);
                PlayerPrefs.SetString("CSTCU_RulePreset", _presetName);
                PlayerPrefs.Save();
                return;
            }
            // 没有选中预设时同步“无预设”，避免下次启动回退到旧预设。
            if (_presetName.Length == 0)
            {
                if (TogetherApi.RulePresetName.Length > 0)
                {
                    TogetherApi.RulePresetName = "";
                    TogetherApi.RememberRulePreset("");
                }
                PlayerPrefs.DeleteKey("CSTCU_RulePreset");
                PlayerPrefs.Save();
            }
        }

        private void CyclePreset(int dir)
        {
            FlushPreset();
            List<string> presets = TogetherApi.GetPresets();
            int idx = _presetIdx;
            if (idx < -1 || idx >= presets.Count || (idx >= 0 && presets[idx] != _presetName)) idx = presets.IndexOf(_presetName);
            int next = idx + dir;
            if (next >= presets.Count) next = -1;
            if (next < -1) next = presets.Count - 1;
            _presetIdx = next;
            _presetDirty = false; _presetSaveAt = 0f;
            if (next >= 0)
            {
                _presetName = presets[next];
                TogetherApi.LoadPreset(_presetName);
                PlayerPrefs.SetString("CSTCU_RulePreset", _presetName);
                PlayerPrefs.Save();
            }
            else
            {
                _presetName = "";
                TogetherApi.RulePresetName = "";
                TogetherApi.RememberRulePreset("");
                PlayerPrefs.DeleteKey("CSTCU_RulePreset");
                PlayerPrefs.Save();
            }
            Rebuild();
        }
        private void HarnessSearchCreate(float x, float yTop, float w)
        {
            HInput(_body, "RuleSearch", x, yTop, w, 36f, _ruleSearch, false, 48,
                delegate(string v) { _ruleSearch = v; }, delegate(string v) { _ruleSearch = v; Rebuild(); },
                Z("搜索规则…", "Search rules…"), true, 16);
        }
        private string RuleHeaderText(MpRuleCategory cat, int count)
        {
            int changed = TogetherApi.ChangedCount(cat);
            return cat.title + "  (" + count + (changed > 0 ? ", " + L("mmct_rules_changed", "已改动") + ": " + changed : "") + ")";
        }
        private void RefreshRuleHeader(string catId)
        {
            if (string.IsNullOrEmpty(catId)) return;
            Text t; MpRuleCategory c; int cnt;
            if (!_ruleHeadTexts.TryGetValue(catId, out t) || t == null) return;
            if (!_ruleHeadCats.TryGetValue(catId, out c)) return;
            if (!_ruleHeadCounts.TryGetValue(catId, out cnt)) return;
            t.text = RuleHeaderText(c, cnt);
        }
        private void BuildRuleControl(RectTransform row, MpRuleField rf, string catId)
        {
            object v = TogetherApi.GetRuleValue(rf);
            if (rf.kind == 0)
            {
                HSwitch(row, 24f, 0f, v is bool && (bool)v, delegate(bool nv) { SaveRuleScroll(); TogetherApi.SetRuleValue(rf, nv); MarkPresetDirty(); Rebuild(); });
            }
            else if (rf.kind == 1)
            {
                int cur = 0; try { cur = Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { }
                float max = Mathf.Max(rf.min + 1f, rf.max);
                EditableNumber ed = null;
                Slider sl = HSlider(row, 132f, 0f, 280f, rf.min, max, true, cur, delegate(float fv)
                {
                    int nv = Mathf.RoundToInt(fv);
                    TogetherApi.SetRuleValue(rf, (byte)Mathf.Clamp(nv, 0, 255)); MarkPresetDirty();
                    RefreshRuleHeader(catId);
                    if (ed != null) ed.SetDisplay(nv + rf.postfix);
                });
                // 数值右边缘与下方开关框右边缘对齐（-32）；点击数字可编辑。
                ed = EditableNumber.Create(row, "Val", MR, MR, -32f, 0f, 84f, 28f, cur + rf.postfix, 17, ColText, TextAnchor.MiddleRight,
                    delegate(float parsed)
                    {
                        int nv = Mathf.RoundToInt(Mathf.Clamp(parsed, rf.min, max));
                        TogetherApi.SetRuleValue(rf, (byte)Mathf.Clamp(nv, 0, 255)); MarkPresetDirty();
                        RefreshRuleHeader(catId);
                        if (sl != null) sl.SetValueWithoutNotify(nv);
                        return nv + rf.postfix;
                    });
            }
            else if (rf.kind == 2)
            {
                float cur = 0f; try { cur = Convert.ToSingle(v, CultureInfo.InvariantCulture); } catch { }
                float min = Mathf.Min(rf.min, cur), max = Mathf.Max(rf.max, cur);
                EditableNumber ed = null;
                Slider sl = HSlider(row, 132f, 0f, 280f, min, max, false, cur, delegate(float fv)
                {
                    float rounded = Mathf.Round(fv * 10f) / 10f;
                    TogetherApi.SetRuleValue(rf, rounded); MarkPresetDirty();
                    RefreshRuleHeader(catId);
                    if (ed != null) ed.SetDisplay(rounded.ToString("0.0") + rf.postfix);
                });
                ed = EditableNumber.Create(row, "Val", MR, MR, -32f, 0f, 84f, 28f, cur.ToString("0.0") + rf.postfix, 17, ColText, TextAnchor.MiddleRight,
                    delegate(float parsed)
                    {
                        float rounded = Mathf.Round(Mathf.Clamp(parsed, min, max) * 10f) / 10f;
                        TogetherApi.SetRuleValue(rf, rounded); MarkPresetDirty();
                        RefreshRuleHeader(catId);
                        if (sl != null) sl.SetValueWithoutNotify(rounded);
                        return rounded.ToString("0.0") + rf.postfix;
                    });
            }
            else if (rf.kind == 3)
            {
                string sv = Convert.ToString(v, CultureInfo.InvariantCulture);
                InputField inf = InputAt(row, "Num", MR, MC, -24f, 0f, 110f, 32f, sv, false, 10, null, delegate(string nv)
                {
                    int parsed;
                    if (!int.TryParse(nv, out parsed)) return;
                    if (parsed < 0) parsed = 0;
                    if (rf.field.FieldType == typeof(ushort) && parsed > 65535) parsed = 65535;
                    TogetherApi.SetRuleValue(rf, parsed); MarkPresetDirty();
                    RefreshRuleHeader(catId);
                }, "", true, 17);
            }
            else
            {
                Text vt = HTxt(row, "Val", v != null ? v.ToString() : "", 16, ColDim, TextAnchor.MiddleRight, row.rect.width - 30f, 8f, 200f, 26f);
                vt.rectTransform.anchorMin = MR; vt.rectTransform.anchorMax = MR; vt.rectTransform.pivot = MR;
                vt.rectTransform.anchoredPosition = new Vector2(-24f, 0f); vt.rectTransform.sizeDelta = new Vector2(220f, 28f);
            }
        }

        // ------------------------------------------------------------------ profile / consent
        private void BuildProfile(float x, float top, float w, float h)
        {
            WheelScroller sc;
            RectTransform content = HScroll(_body, "ProfileScroll", x, top, w, h, out sc);
            float y = 0f;
            string[] sleeps = TogetherApi.SleepLabels();
            int curSleep = TogetherApi.GetSleep();
            HTxt(content, "PlayTitle", L("mmct_profile_playstyle", "玩法偏好"), 20, ColText, TextAnchor.MiddleLeft, 8f, y, 500f, 32f, true);
            y += 44f;
            HTxt(content, "SleepL", L("mmct_profile_sleep", "启用睡眠"), 17, ColDim, TextAnchor.MiddleLeft, 8f, y + 4f, 260f, 26f);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                bool sel = i == curSleep;
                HBtn(content, "Sleep" + i, sleeps[i], 300f + i * 176f, y, 166f, 36f,
                    sel ? 0x2f6b96 : 0x1d3349, sel ? 0x3a82b8 : 0x2b4b68, 0x163044, sel ? 0xffffff : ColText,
                    delegate { TogetherApi.SetSleep(idx); Rebuild(); }, 16);
            }
            y += 54f;

            HTxt(content, "ConsentTitle", L("mmct_profile_whitelist", "自动同意白名单"), 20, ColText, TextAnchor.MiddleLeft, 8f, y, 600f, 32f, true);
            y += 40f;
            HTxt(content, "ColAction", Z("行为", "Action"), 14, ColDim, TextAnchor.MiddleLeft, 22f, y, 300f, 24f);
            HTxt(content, "ColStranger", L("mmct_profile_strangers", "陌生人"), 14, ColDim, TextAnchor.MiddleLeft, 520f, y, 260f, 24f);
            HTxt(content, "ColTrusted", L("mmct_profile_trusted", "信任的玩家"), 14, ColDim, TextAnchor.MiddleLeft, 880f, y, 260f, 24f);
            y += 30f;
            int actions = TogetherApi.GetProfileActionCount();
            float colW = 320f;
            for (int a = 0; a < actions; a++)
            {
                int ai = a;
                Image ln;
                RectTransform row = Row(content, y, 46f, out ln);
                HTxt(row, "Act", TogetherApi.ActionLabel(a), 17, ColText, TextAnchor.MiddleLeft, 22f, 10f, 440f, 26f);
                Text sv = null, tv = null;
                sv = HCycle(row, w - 840f, 0f, colW, TogetherApi.ConsentLabel(ai, false), delegate(int dir)
                {
                    TogetherApi.CycleConsent(ai, false, dir);
                    sv.text = TogetherApi.ConsentLabel(ai, false);
                });
                tv = HCycle(row, w - 1200f, 0f, colW, TogetherApi.ConsentLabel(ai, true), delegate(int dir)
                {
                    TogetherApi.CycleConsent(ai, true, dir);
                    tv.text = TogetherApi.ConsentLabel(ai, true);
                });
                y += 46f;
            }
            y += 18f;

            List<MpTrustEntry> trusted = TogetherApi.GetTrusted();
            HTxt(content, "TrustTitle", L("mmct_trusted_players", "信任的玩家") + "  (" + trusted.Count + ")", 20, ColText, TextAnchor.MiddleLeft, 8f, y, 600f, 32f, true);
            HBtn(content, "GoPlayersTrust", Z("信任 / 封禁玩家", "Trust / Ban players"), w - 250f, y - 2f, 230f, 32f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate { _setSub = 0; _connSub = 0; _notice = false; Rebuild(); }, 15);
            y += 40f;
            if (trusted.Count == 0)
            {
                HTxt(content, "TrustNone", L("mmct_trusted_nobody", "没有信任的玩家。"), 16, ColDim, TextAnchor.MiddleLeft, 22f, y, 800f, 28f);
                y += 38f;
            }
            else
            {
                for (int i = 0; i < trusted.Count; i++)
                {
                    MpTrustEntry te = trusted[i];
                    Image ln;
                    RectTransform row = Row(content, y, 42f, out ln);
                    string tdisp = te.display + (string.IsNullOrEmpty(te.notes) ? "" : "  ·  " + te.notes);
                    HTxt(row, "TN", tdisp, 17, ColText, TextAnchor.MiddleLeft, 22f, 8f, 760f, 26f);
                    HBtnMR(row, "TrustRm", Z("移除", "Remove"), 24f, 0f, 84f, 30f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { TogetherApi.RemoveTrusted(te); Rebuild(); }, 14);
                    y += 42f;
                }
            }
            y += 18f;

            List<MpBanEntry> bans = TogetherApi.GetBans();
            HTxt(content, "BanTitle", L("mmct_profile_banned", "已封禁的玩家") + "  (" + bans.Count + ")", 20, ColText, TextAnchor.MiddleLeft, 8f, y, 600f, 32f, true);
            HBtn(content, "GoPlayersBan", Z("管理玩家", "Manage players"), w - 250f, y - 2f, 230f, 32f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { _setSub = 0; _connSub = 0; _notice = false; Rebuild(); }, 15);
            y += 40f;
            if (bans.Count == 0)
            {
                HTxt(content, "BanNone", L("mmct_profile_nobodybanned", "没有已封禁的玩家。"), 16, ColDim, TextAnchor.MiddleLeft, 22f, y, 800f, 28f);
                y += 38f;
            }
            else
            {
                for (int i = 0; i < bans.Count; i++)
                {
                    MpBanEntry be = bans[i];
                    Image ln;
                    RectTransform row = Row(content, y, 42f, out ln);
                    string bdisp = be.text + (string.IsNullOrEmpty(be.reason) ? "" : "  ·  " + be.reason);
                    HTxt(row, "BN", bdisp, 17, ColText, TextAnchor.MiddleLeft, 22f, 8f, 800f, 26f);
                    HBtnMR(row, "Unban", L("mmct_profile_unban", "解除封禁"), 24f, 0f, 104f, 30f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { TogetherApi.Unban(be); Rebuild(); }, 14);
                    y += 42f;
                }
            }
            content.sizeDelta = new Vector2(0f, y + 16f);
            FinishScroll(sc, h, y + 24f);
        }
        private static Vector2 UL() { return new Vector2(0, 1); }

        // ------------------------------------------------------------------ settings
        private void BuildSettings(float W, float H, float top)
        {
            if (_groups == null || _groups.Count == 0)
            {
                HTxt(_body, "NoGroups", Z("未找到联机模组设置项。", "No multiplayer settings found."), 20, ColDim, TextAnchor.MiddleLeft, 46, top + 8f, 800, 36);
                return;
            }
            _setSub = Mathf.Clamp(_setSub, 0, _groups.Count - 1);
            MpSettingGroup g = _groups[_setSub];
            HTxt(_body, "GrpTitle", g.title, 24, ColText, TextAnchor.MiddleLeft, 46, top, 700, 38, true);
            string gk = g.key ?? "";
            if (gk == "mmst_general")
            {
                BuildGeneralSettings(top + 54f);
                return;
            }
            bool hasReloadBtn = gk == "mmst_gui";
            bool skinGroup = false;
            for (int si = 0; si < g.fields.Count; si++)
            {
                MpSettingField sf0 = g.fields[si];
                if (sf0 != null && sf0.field != null && sf0.field.DeclaringType != null && sf0.field.DeclaringType.Name == "SkinSettings") { skinGroup = true; break; }
            }
            float viewTop = top + 52f;
            float bottom = hasReloadBtn || gk == "mmst_chat" ? 96f : 74f;
            float vh = H - viewTop - bottom;
            WheelScroller sc;
            RectTransform content = HScroll(_body, "SetScroll", 46f, viewTop, W - 92f, vh, out sc);
            float y = 0f;
            if (g.fields.Count == 0)
            {
                HTxt(content, "NoFields", Z("此页暂无可设置的联机选项。", "No multiplayer settings on this page."), 17, ColDim, TextAnchor.MiddleLeft, 18f, 12f, 900f, 30f);
                y = 54f;
            }
            for (int i = 0; i < g.fields.Count; i++)
            {
                MpSettingField sf = g.fields[i];
                if (skinGroup && sf.kind == 2 && sf.field != null && sf.field.DeclaringType != null && sf.field.DeclaringType.Name == "SkinSettings") continue;
                float rh = string.IsNullOrEmpty(sf.desc) ? 50f : 62f;
                Image ln;
                RectTransform row = Row(content, y, rh, out ln);
                HTxt(row, "L", sf.label, 18, ColText, TextAnchor.MiddleLeft, 24f, 8f, 620f, 28f);
                if (!string.IsNullOrEmpty(sf.desc)) HTxt(row, "D", sf.desc, 13, 0x8299ae, TextAnchor.MiddleLeft, 24f, 34f, 900f, 22f);
                BuildSettingControl(row, sf);
                y += rh;
            }
            if (skinGroup)
            {
                y += 8f;
                HBtn(content, "OpenSkinUi", Z("打开皮肤槽", "Open skin slots"), 24f, y, 260f, 44f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate
                {
                    if (!TogetherApi.OpenSkinUi()) SetToast(Z("皮肤界面未打开", "Skin UI unavailable"));
                }, 18);
                y += 58f;
            }
            content.sizeDelta = new Vector2(0f, y + 8f);
            FinishScroll(sc, vh, y + 12f);

            HBtn(_body, "SetReset", L("mmst_resettodefault", "恢复默认"), 46f, H - 58f, 200f, 40f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
            {
                TogetherApi.ResetSettingGroup(g); Rebuild();
            }, 17);
            HBtn(_body, "SetSave", L("mmst_apply", "保存"), W - 46f - 140f, H - 58f, 140f, 40f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate
            {
                TogetherApi.SaveTogetherSettings();
            }, 17);
            if (hasReloadBtn)
            {
                HBtn(_body, "ReloadUi", L("mmst_forcereloaduitex", "重载贴图"), 260f, H - 58f, 230f, 40f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { TogetherApi.ReloadUiTextures(); }, 17);
            }
            if (gk == "mmst_chat" || gk == "mmst_voip")
            {
                bool isChat = gk == "mmst_chat";
                string bindName = isChat ? "casualtiestogether_chat" : "casualtiestogether_voicechat";
                string keyName = "";
                try { keyName = KeyBinds.GetBindName(bindName); } catch { }
                if (string.IsNullOrEmpty(keyName)) keyName = "—";
                string label = L(isChat ? "mmst_chatbutton" : "mmst_vcbutton", isChat ? "聊天按键：  " : "语音按键：  ") + keyName;
                HBtn(_body, isChat ? "ChatKey" : "VoiceKey", label, 260f, H - 58f, 360f, 40f, 0x1d3349, 0x2b4b68, 0x142638, 0xffffff, delegate
                {
                    PageSettings.PendingTab = 3;
                    M.ShowPage(MenuRoot.PageSettings);
                }, 17);
                if (isChat) BuildChatPreview();
            }
        }
        private void BuildGeneralSettings(float y)
        {
            HTxt(_body, "GenNote", Z("本菜单不含更新检查与停用联机模组；下面是在此可直接使用的项。", "Update checks and disabling the multiplayer mod aren't available here; available actions are below."),
                16, ColDim, TextAnchor.UpperLeft, 46f, y, 1300f, 48f, false, true);
            HBtn(_body, "OpenGameSettings", L("mmst_game_settings", "游戏设置"), 46f, y + 66f, 260f, 44f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate
            {
                M.ShowPage(MenuRoot.PageSettings);
            }, 18);
            HBtn(_body, "ReloadUi2", L("mmst_forcereloaduitex", "重载贴图"), 322f, y + 66f, 240f, 44f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { TogetherApi.ReloadUiTextures(); }, 18);
        }
        private void BuildSettingControl(RectTransform row, MpSettingField sf)
        {
            if (sf.kind == 0)
            {
                HSwitch(row, 24f, 0f, sf.value is bool && (bool)sf.value, delegate(bool nv) { TogetherApi.SetSetting(sf, nv); });
            }
            else if (sf.kind == 1)
            {
                float cur = 0f; try { cur = Convert.ToSingle(sf.value, CultureInfo.InvariantCulture); } catch { }
                float min = Mathf.Min(sf.min, cur), max = Mathf.Max(sf.max, cur);
                EditableNumber ed = null;
                Slider sl = HSlider(row, 132f, 0f, 280f, min, max, false, cur, delegate(float fv)
                {
                    float rounded = Mathf.Round(fv * 10f) / 10f;
                    TogetherApi.SetSetting(sf, rounded);
                    if (ed != null) ed.SetDisplay(rounded.ToString("0.0") + sf.postfix);
                });
                ed = EditableNumber.Create(row, "V", MR, MR, -32f, 0f, 84f, 28f, cur.ToString("0.0") + sf.postfix, 17, ColText, TextAnchor.MiddleRight,
                    delegate(float parsed)
                    {
                        float rounded = Mathf.Round(Mathf.Clamp(parsed, min, max) * 10f) / 10f;
                        TogetherApi.SetSetting(sf, rounded);
                        if (sl != null) sl.SetValueWithoutNotify(rounded);
                        return rounded.ToString("0.0") + sf.postfix;
                    });
            }
            else if (sf.kind == 2)
            {
                int idx = TogetherApi.SettingChoiceIndex(sf);
                string[] labels = sf.choiceLabels ?? sf.choices;
                string cur = labels != null && labels.Length > 0 ? labels[idx] : "";
                Text vt = null;
                vt = HCycle(row, 24f, 0f, 330f, cur, delegate(int dir)
                {
                    if (labels == null || labels.Length == 0) return;
                    idx = (idx + dir + labels.Length) % labels.Length;
                    TogetherApi.SetSetting(sf, idx);
                    vt.text = labels[idx];
                });
            }
            else
            {
                Text vt = HTxt(row, "V", sf.value != null ? sf.value.ToString() : "", 15, ColDim, TextAnchor.MiddleRight, row.rect.width - 30f, 10f, 260f, 26f);
                vt.rectTransform.anchorMin = MR; vt.rectTransform.anchorMax = MR; vt.rectTransform.pivot = MR;
                vt.rectTransform.anchoredPosition = new Vector2(-24f, 0f); vt.rectTransform.sizeDelta = new Vector2(280f, 28f);
            }
        }

        // ------------------------------------------------------------------ chat preview
        // 原版联机模组在“设置 → 聊天”页会直接显示聊天 HUD 作为预览（位置/尺寸/缩放实时生效）。
        // 本模组用自己的设置界面替代了原版 UI，所以在这里按同样的参数补一个只读预览框。
        private MpSettingGroup ChatGroup()
        {
            if (_groups == null) return null;
            for (int i = 0; i < _groups.Count; i++)
                if (_groups[i] != null && _groups[i].key == "mmst_chat") return _groups[i];
            return null;
        }

        private static float SettingFloat(MpSettingGroup g, string fieldName, float fallback)
        {
            if (g == null || g.fields == null) return fallback;
            for (int i = 0; i < g.fields.Count; i++)
            {
                MpSettingField f = g.fields[i];
                if (f == null || f.field == null || f.field.Name != fieldName) continue;
                try
                {
                    object v = f.field.GetValue(null);
                    if (v != null) return Convert.ToSingle(v, CultureInfo.InvariantCulture);
                }
                catch { }
            }
            return fallback;
        }

        private static bool SettingBool(MpSettingGroup g, string fieldName, bool fallback)
        {
            if (g == null || g.fields == null) return fallback;
            for (int i = 0; i < g.fields.Count; i++)
            {
                MpSettingField f = g.fields[i];
                if (f == null || f.field == null || f.field.Name != fieldName) continue;
                try
                {
                    object v = f.field.GetValue(null);
                    if (v is bool) return (bool)v;
                }
                catch { }
            }
            return fallback;
        }

        private void ClearChatPreview()
        {
            if (_chatPreview != null) { UnityEngine.Object.Destroy(_chatPreview.gameObject); _chatPreview = null; }
            _chatPreviewInputBg = null; _chatPreviewSpeechBg = null;
            _chatPreviewBadge = null; _chatPreviewHistory = null; _chatPreviewInput = null; _chatPreviewSpeechText = null;
            _chatPreviewSig = "";
        }

        private void BuildChatPreview()
        {
            ClearChatPreview();
            _chatPreview = Ui.Node(M.PreviewLayer != null ? (Transform)M.PreviewLayer : Root, "ChatPreview");
            Ui.Place(_chatPreview, TL, TL, 0f, 0f, 500f, 290f);
            CanvasGroup cg = Ui.Group(_chatPreview.gameObject);
            cg.blocksRaycasts = false; cg.interactable = false; cg.alpha = 1f;

            Image bg = Ui.Rounded(_chatPreview, "Bg", 0x070c11, 0.86f, 5);
            Ui.Fill(bg.rectTransform);
            Image bt = Ui.Img(_chatPreview, "BTop", 0x7fb6da, .5f);
            bt.rectTransform.anchorMin = new Vector2(0f, 1f); bt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bt.rectTransform.pivot = new Vector2(.5f, 1f); bt.rectTransform.anchoredPosition = Vector2.zero; bt.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            Image bb = Ui.Img(_chatPreview, "BBottom", 0x7fb6da, .28f);
            bb.rectTransform.anchorMin = new Vector2(0f, 0f); bb.rectTransform.anchorMax = new Vector2(1f, 0f);
            bb.rectTransform.pivot = new Vector2(.5f, 0f); bb.rectTransform.anchoredPosition = Vector2.zero; bb.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            Image bl = Ui.Img(_chatPreview, "BLeft", 0x7fb6da, .28f);
            bl.rectTransform.anchorMin = new Vector2(0f, 0f); bl.rectTransform.anchorMax = new Vector2(0f, 1f);
            bl.rectTransform.pivot = new Vector2(0f, .5f); bl.rectTransform.anchoredPosition = Vector2.zero; bl.rectTransform.sizeDelta = new Vector2(1.5f, 0f);
            Image br = Ui.Img(_chatPreview, "BRight", 0x7fb6da, .28f);
            br.rectTransform.anchorMin = new Vector2(1f, 0f); br.rectTransform.anchorMax = new Vector2(1f, 1f);
            br.rectTransform.pivot = new Vector2(1f, .5f); br.rectTransform.anchoredPosition = Vector2.zero; br.rectTransform.sizeDelta = new Vector2(1.5f, 0f);

            _chatPreviewBadge = Ui.Txt(_chatPreview, "Badge", Z("聊天框预览", "Chat preview"), 12, 0xb7d4ea, TextAnchor.UpperRight, .9f);
            _chatPreviewHistory = Ui.Txt(_chatPreview, "History", "", 16, 0xe8f0f8, TextAnchor.UpperLeft);
            _chatPreviewHistory.supportRichText = true;
            _chatPreviewHistory.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatPreviewHistory.verticalOverflow = VerticalWrapMode.Truncate;
            _chatPreviewHistory.lineSpacing = 1.12f;

            _chatPreviewInputBg = Ui.Rounded(_chatPreview, "InputBg", 0x101922, .96f, 3);
            _chatPreviewInput = Ui.Txt(_chatPreview, "Input", Z("按 Enter 聊天…", "Press Enter to chat…"), 14, 0xa8bdd1, TextAnchor.MiddleLeft);
            _chatPreviewInput.horizontalOverflow = HorizontalWrapMode.Overflow;

            _chatPreviewSpeechBg = Ui.Rounded(_chatPreview, "SpeechBg", 0x182735, .96f, 4);
            _chatPreviewSpeechText = Ui.Txt(_chatPreviewSpeechBg.transform, "SpeechText", "", 13, 0xffe0b6, TextAnchor.MiddleLeft);
            _chatPreviewSpeechText.supportRichText = true;
            _chatPreviewSpeechText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _chatPreviewSpeechText.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(_chatPreviewSpeechText.rectTransform, 8f, 2f, 8f, 2f);
            _chatPreviewSpeechBg.gameObject.SetActive(false);

            _chatPreviewSig = "";
            RefreshChatPreview();
        }

        private void RefreshChatPreview()
        {
            if (_chatPreview == null) return;
            MpSettingGroup g = ChatGroup();
            if (g == null) return;
            float posX = Mathf.Clamp01(SettingFloat(g, "SETTING_posX", 1f));
            float posY = Mathf.Clamp01(SettingFloat(g, "SETTING_posY", 1f));
            float sizeX = Mathf.Max(0f, SettingFloat(g, "SETTING_sizeX", 1f));
            float sizeY = Mathf.Max(0f, SettingFloat(g, "SETTING_sizeY", 1f));
            float scale = Mathf.Max(0f, SettingFloat(g, "SETTING_scale", 1f));
            bool speechOn = SettingBool(g, "_DEV_ENABLE_PREVIEW", true);
            bool onSideCfg = SettingBool(g, "_DEV_PREVIEW_ON_SIDE", false);

            Vector2 screen = Root.rect.size;
            if (screen.x < 100f || screen.y < 100f) screen = new Vector2(1920f, 1200f);
            string sig = posX.ToString("F3") + "|" + posY.ToString("F3") + "|" + sizeX.ToString("F3") + "|" + sizeY.ToString("F3") + "|" + scale.ToString("F3") +
                         "|" + (speechOn ? 1 : 0) + "|" + (onSideCfg ? 1 : 0) + "|" + screen.x.ToString("F0") + "x" + screen.y.ToString("F0") + "|" + (I18n.IsZh ? "zh" : "en");
            if (sig == _chatPreviewSig) return;
            _chatPreviewSig = sig;

            bool visible = scale > 0.001f && sizeX > 0.001f && sizeY > 0.001f;
            _chatPreview.gameObject.SetActive(visible);
            if (!visible) return;

            // 与 Together.Chat.ChatWindow() 同一套公式：宽度∝缩放×尺寸X，历史区高度∝缩放×尺寸Y，
            // 位置按屏幕剩余空间的 posX/posY 比例放置。
            // 实际 Chat HUD 用屏幕像素 + UIBullshit.uiScale；预览在 Canvas 设计单位，需按比例换算，否则会小一号。
            float canvasScale = Mathf.Max(0.0001f, Root.lossyScale.x);
            float uiRatio = Mathf.Clamp(TogetherApi.UiScale / canvasScale, 0.5f, 3f);
            float fs = Mathf.Max(11f, 17f * uiRatio * scale);
            float inputH = Mathf.Max(fs * 1.5f, 40f * uiRatio * scale);
            float w = Mathf.Min(screen.x, Mathf.Max(fs * 12f, 500f * uiRatio * scale * sizeX));
            float histBase = Mathf.Max(fs * 4f, 250f * uiRatio * scale * sizeY);
            float h = Mathf.Min(screen.y, histBase + inputH);
            float histAreaH = Mathf.Max(1f, h - inputH);
            float x = (screen.x - w) * posX;
            float y = (screen.y - h) * posY;
            Ui.Place(_chatPreview, TL, TL, x, -y, w, h);

            float pad = Mathf.Max(4f, 7f * scale);
            float badgeFs = Mathf.Max(10f, fs * 0.64f);
            bool side = speechOn && onSideCfg;
            float avail = posX > 0.5f ? x - 10f : screen.x - (x + w) - 10f;
            if (side && avail < 130f) side = false;

            float sfs = Mathf.Max(11f, fs * 0.82f);
            float speechH = Mathf.Max(sfs * 1.8f + 8f, 36f * scale);

            bool showBadge = false; // 实际聊天 HUD 没有“预览”角标；预览不再占用历史区顶部
            _chatPreviewBadge.gameObject.SetActive(showBadge);
            if (showBadge)
            {
                _chatPreviewBadge.fontSize = Mathf.RoundToInt(badgeFs);
                _chatPreviewBadge.rectTransform.anchorMin = TR; _chatPreviewBadge.rectTransform.anchorMax = TR; _chatPreviewBadge.rectTransform.pivot = TR;
                _chatPreviewBadge.rectTransform.anchoredPosition = new Vector2(-pad, -pad * .4f);
                _chatPreviewBadge.rectTransform.sizeDelta = new Vector2(Mathf.Min(w - pad * 2f, 220f), badgeFs * 1.5f);
            }

            float topPad = pad + (showBadge ? badgeFs * 1.3f : 0f) + 2f;
            float histTextH = Mathf.Max(1f, histAreaH - topPad - pad - (speechOn && !side ? speechH + 4f : 0f));
            _chatPreviewHistory.fontSize = Mathf.RoundToInt(fs);
            _chatPreviewHistory.rectTransform.anchorMin = TL; _chatPreviewHistory.rectTransform.anchorMax = TL; _chatPreviewHistory.rectTransform.pivot = TL;
            _chatPreviewHistory.rectTransform.anchoredPosition = new Vector2(pad, -topPad);
            _chatPreviewHistory.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, w - pad * 2f), histTextH);
            _chatPreviewHistory.text = "<color=#8fd4ff>[系统]</color> " + Z("聊天框位置/尺寸/缩放实时预览。", "Chat position / size / scale previewed live.") + "\n" +
                                       "<color=#ffd27f>Experiment</color>" + Z("：晚上好，能听到我说话吗？", ": Evening. Can you hear me?") + "\n" +
                                       "<color=#ffd27f>Milky</color>" + Z("：听得见，别靠太近。", ": Loud and clear. Don't get too close.");

            Ui.Place(_chatPreviewInputBg.rectTransform, BL, BL, 0f, 0f, w, inputH);
            _chatPreviewInput.fontSize = Mathf.RoundToInt(Mathf.Max(11f, fs * 0.95f));
            Ui.Place(_chatPreviewInput.rectTransform, BL, ML, pad * 1.4f, inputH * 0.5f, Mathf.Max(1f, w - pad * 2.8f), inputH * 0.9f);

            if (speechOn)
            {
                _chatPreviewSpeechBg.gameObject.SetActive(true);
                _chatPreviewSpeechText.fontSize = Mathf.RoundToInt(sfs);
                _chatPreviewSpeechText.text = L("chat_preview", "预览：") + Z("我……我—我…听—听得到…", "I—I c—can he—hear...");
                if (side)
                {
                    float sw = Mathf.Min(Mathf.Max(fs * 15f, 250f * scale), Mathf.Max(120f, avail));
                    float sh = Mathf.Max(sfs * 1.9f + 8f, 38f * scale);
                    float sx = posX > 0.5f ? -sw - 8f : w + 8f;
                    float sy = Mathf.Max(4f, h - Mathf.Max(inputH, sh) - 8f);
                    Ui.Place(_chatPreviewSpeechBg.rectTransform, TL, TL, sx, -sy, sw, sh);
                }
                else
                {
                    float sw = Mathf.Max(40f, w - pad * 2f);
                    float sy = Mathf.Max(pad, histAreaH - speechH - pad);
                    Ui.Place(_chatPreviewSpeechBg.rectTransform, TL, TL, pad, -sy, sw, speechH);
                }
            }
            else
            {
                _chatPreviewSpeechBg.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ server browser
        private void BuildServerBrowser(float W, float H, float top)
        {
            float lx = 46f, lw = W - 92f;
            HInput(_body, "SrvSearch", lx, top, 360f, 40f, _serverSearch, false, 48,
                delegate(string v) { _serverSearch = v; }, delegate(string v) { _serverSearch = v; RefreshServerRows(true); },
                Z("搜索服务器名称…", "Search server name…"), true, 17);
            HBtn(_body, "SrvRefresh", L("mmsb_refresh", "刷新"), lx + 376f, top, 110f, 40f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate
            {
                TogetherApi.RefreshServers(); _serverSig = ""; RefreshServerRows(true);
            }, 17);
            float y = top + 54f;
            if (_noticeText.Length > 0)
            {
                HTxt(_body, "SrvNotice", _noticeText, 15, 0xffcf9a, TextAnchor.MiddleLeft, lx, y, lw, 26f);
                y += 32f;
                _noticeText = "";
            }
            if (!TogetherApi.SteamLoaded)
            {
                HTxt(_body, "SrvOffline", L("mmct_offline_hint", "Steam 未加载：无法浏览大厅列表，仍可 IP 直连加入；创建 IP 房间见「连接」。"),
                    15, 0xffd39b, TextAnchor.UpperLeft, lx, y, lw, 44f, false, true);
                y += 52f;
                HTxt(_body, "SrvDcLabel", L("mmct_directconnecttitle", "通过 IP 直接连接"), 17, ColText, TextAnchor.MiddleLeft, lx, y + 6f, 400f, 28f, true);
                string srvIp = TogetherApi.PreferredIpPort();
                HInput(_body, "SrvIp", lx + 220f, y, 300f, 38f, srvIp, false, 64,
                    delegate(string v) { TogetherApi.SetIpPort(v); TogetherApi.RememberIp(v); }, delegate(string v) { TogetherApi.RememberIp(v); }, "127.0.0.1:7790", !TogetherApi.NetRunning, 17);
                // 直连按钮与“连接”页保持一致：连接中=中止连接，已连接=断开连接，主机中=停止服务器；
                // 连接成功后旁边显示“已连接”，3 秒后渐隐（见 Tick 里的 toast 逻辑）。
                bool srvRunning = TogetherApi.NetRunning;
                bool srvClient = srvRunning && TogetherApi.NetClient;
                string srvLabel = srvRunning
                    ? (srvClient ? (TogetherApi.NetConnecting ? Z("中止连接", "Abort connection") : L("mmct_disconnect", "断开连接")) : L("mmct_disconnect_server", "停止"))
                    : L("mmct_startclient", "加入房间");
                int sRgb = srvRunning ? 0x7f3d39 : 0x2e6c99;
                int sHov = srvRunning ? 0x9b4b45 : 0x3a85bb;
                int sPrs = srvRunning ? 0x612e2b : 0x23567a;
                HBtn(_body, "SrvConnect", srvLabel, lx + 532f, y, 170f, 38f, sRgb, sHov, sPrs, 0xffffff, delegate
                {
                    TogetherApi.RememberCurrentIp();
                    if (TogetherApi.NetRunning)
                    {
                        // 中止连接 / 断开连接 / 停止服务器：与连接页的红按钮一致
                        _srvToastPending = false; _srvToastActive = false;
                        TogetherApi.Disconnect();
                    }
                    else
                    {
                        TogetherApi.ConnectClient();
                    }
                    _rebuildAt = Time.unscaledTime + .20f;
                }, 17);
                _srvConnectToast = HTxt(_body, "SrvConnectedToast", Z("已连接", "Connected"), 17, 0x8fe3a8, TextAnchor.MiddleLeft, lx + 716f, y, 260f, 38f);
                if (_srvConnectToast != null)
                {
                    _srvConnectToast.raycastTarget = false;
                    if (_srvToastActive || _srvToastPending)
                    {
                        bool wasActive = _srvToastActive;
                        _srvToastPending = false;
                        _srvToastActive = true;
                        if (!wasActive) _srvToastStart = Time.unscaledTime;
                        _srvConnectToast.gameObject.SetActive(true);
                        Color tc = _srvConnectToast.color; tc.a = 1f; _srvConnectToast.color = tc;
                    }
                    else
                    {
                        _srvConnectToast.gameObject.SetActive(false);
                    }
                }
                y += 56f;
            }
            HTxt(_body, "SrvListHead", Z("联机大厅列表", "Public lobbies"), 18, ColText, TextAnchor.MiddleLeft, lx, y, 400f, 28f, true);
            y += 32f;
            float listTop = y;
            float listH = H - listTop - 28f;
            _serverContent = HScroll(_body, "SrvScroll", lx, listTop, lw, listH, out _serverScroller);
            _serverViewH = listH;
            _serverSig = "";
            RefreshServerRows(true);
        }
        private void RefreshServerRows(bool force)
        {
            if (_serverContent == null || _serverScroller == null) return;
            List<MpServer> all = TogetherApi.GetServers();
            List<MpServer> list = new List<MpServer>();
            string q = (_serverSearch ?? "").Trim();
            for (int i = 0; i < all.Count; i++)
                if (q.Length == 0 || Contains(all[i].name, q)) list.Add(all[i]);
            string sig = "" + all.Count + "|" + list.Count;
            for (int i = 0; i < list.Count; i++) sig += "|" + list[i].name + "," + list[i].players + "," + list[i].version;
            if (!force && sig == _serverSig) return;
            _serverSig = sig;
            Ui.Clear(_serverContent);
            float y = 0f, w = _serverContent.rect.width;
            if (w < 100f) w = 1828f;
            if (list.Count == 0)
            {
                string msg = all.Count == 0 ? Z("列表为空，点「刷新」重试。", "No lobbies. Click Refresh to retry.") : L("filter_found_nothing", "没有匹配项");
                HTxt(_serverContent, "SrvEmpty", msg, 18, ColDim, TextAnchor.MiddleLeft, 12f, 18f, 800f, 32f);
                y = 70f;
            }
            for (int i = 0; i < list.Count; i++)
            {
                MpServer s = list[i];
                RectTransform row = RNode(_serverContent, "S" + i, new Vector2(0, 1), new Vector2(.5f, 1), 0f, -y, w, 78f);
                row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(.5f, 1);
                row.anchoredPosition = new Vector2(0f, -y); row.sizeDelta = new Vector2(0f, 78f);
                Image bg = Ui.Rounded(row, "Bg", 0x12263a, .8f, 4); Ui.Fill(bg.rectTransform);
                HTxt(row, "N", string.IsNullOrEmpty(s.name) ? Z("未命名房间", "Unnamed lobby") : s.name, 19, ColText, TextAnchor.MiddleLeft, 18f, 12f, 680f, 28f, true);
                string meta = Z("版本 ", "v") + s.version + "    " + (s.password ? Z("有密码", "Password") : Z("无密码", "Open")) + (s.locked ? "    " + Z("禁止中途加入", "No late join") : "");
                HTxt(row, "M", meta, 14, ColDim, TextAnchor.MiddleLeft, 18f, 42f, 760f, 24f);
                HTxt(row, "P", s.players + " / " + s.max, 18, ColAccent, TextAnchor.MiddleLeft, w - 430f, 24f, 110f, 28f);
                HTxt(row, "L", Z("层 ", "Layer ") + (s.layer >= 0 ? s.layer.ToString() : "-"), 15, ColDim, TextAnchor.MiddleLeft, w - 320f, 26f, 110f, 24f);
                bool joinable = s.steam && !s.password;
                HBtnMR(row, "Join", L("mmsb_lobbyjoin", "加入"), 22f, 0f, 104f, 36f,
                    joinable ? 0x2d6b96 : 0x2b3d50, joinable ? 0x3987bc : 0x38506a, 0x225474, joinable ? 0xffffff : 0xa9b9c9, delegate
                    {
                        if (!TogetherApi.JoinServer(s))
                        {
                            _noticeText = Z("无法直接加入（需 Steam 大厅且无密码）。", "Cannot join directly (Steam lobby, no password).");
                            _rebuildAt = Time.unscaledTime + .05f;
                        }
                    }, 16);
                y += 86f;
            }
            _serverContent.sizeDelta = new Vector2(0f, y + 8f);
            FinishScroll(_serverScroller, _serverViewH, y + 12f);
        }

        // ------------------------------------------------------------------ about
        private void BuildAbout(float W, float H, float top)
        {
            GameBridge.TogetherInfo tg = GameBridge.Together();
            RectTransform panel = HPanel(_body, "AboutPanel", 46f, top, W - 92f, Mathf.Min(560f, H - top - 40f), 0x0b1a2b, .9f, 4);
            HTxt(panel, "T", Z("关于联机模组", "About the multiplayer mod"), 24, ColText, TextAnchor.MiddleLeft, 26f, 22f, 900f, 36f, true);
            string body = Z("本页对应联机模组 Together（CasualtiesMP）的房间、设置与资料功能。\n\n模组版本：", "This page covers Together (CasualtiesMP) rooms, settings and profile features.\n\nVersion: ")
                + (tg != null ? tg.version : "?") + "  ·  " + (tg != null && tg.coopEdition ? Z("修饰版", "Co-op edition") : Z("官方版", "Official edition")) + "\n"
                + Z("当前状态：", "State: ") + TogetherApi.NetStateLabel() + "\n\n"
                + Z("联机规则与设置沿用 Together 原逻辑，本模组不改动联机功能。", "Rules and settings use Together's own logic; this mod doesn't change multiplayer.");
            Text bodyText = HTxt(panel, "Body", body, 18, 0xd2dfeb, TextAnchor.UpperLeft, 26f, 78f, W - 150f, 260f, false, true);
            bodyText.lineSpacing = 1.2f;
            HBtn(panel, "OpenSettings", Z("打开设置", "Open Settings"), 26f, 360f, 240f, 42f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { M.ShowPage(MenuRoot.PageSettings); }, 18);
            if (TogetherApi.UpdateUiAvailable)
            {
                HTxt(panel, "UpdState", Z("联机模组更新：", "Multiplayer update: ") + TogetherApi.UpdateStateText(), 16, TogetherApi.UpdateHasUpdate ? 0x9fe5ff : ColDim, TextAnchor.MiddleLeft, 26f, 420f, 900f, 26f);
                HBtn(panel, "UpdateInfo", Z("更新详情", "Update details"), 26f, 456f, 340f, 42f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { M.OpenUpdateUi(); }, 17);
            }
        }

        // ------------------------------------------------------------------ util
        private static bool TryHex(string s, out Color c)
        {
            c = Color.white;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length != 6) return false;
            int v;
            if (!int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
            c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
            return true;
        }
    }
}
