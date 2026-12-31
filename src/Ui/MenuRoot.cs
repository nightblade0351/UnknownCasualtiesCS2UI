using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


namespace UCCS2
{
    /// <summary>CS2 风格主界面的总控：Canvas、顶栏、页面切换、提示气泡、退出确认、淡入淡出。</summary>
    public class MenuRoot : MonoBehaviour
    {
        public static MenuRoot Instance;

        /// <summary>True 表示正处于“从本模组进入角色页、选完要渐隐回来”的流程，且角色的第一次确认已经完成；
        /// 此时应拦截再次触发的 StartRun，避免房主刚选完角色就被带进地图。</summary>
        private float _suppressStartUntil;

        public static bool CharFlowBlockingStart
        {
            get
            {
                MenuRoot m = Instance;
                if (m == null) return false;
                // 选角刚确认后的短暂窗口内也拦截：避免“确认角色”的同一/下一帧又被联机模组补丁链或误触触发开始，
                // 即使我们已经完成渐隐返回、清掉了流程标志。
                if (Time.unscaledTime < m._suppressStartUntil) return true;
                return m._handedOver && (m._returnAfterChosen || m._clientFlowActive);
            }
        }

        public const float TopBarH = 64f;
        public const string PageHome = "home";
        public const string PageSettings = "settings";
        public const string PageMods = "mods";
        public const string PageModSettings = "modsettings";
        public const string PageMultiplayer = "mp";
        public const string PageStart = "start";
        public const string PageMusic = "music";
        public const string PageStore = "store";

        public Canvas Canvas;
        private RectTransform _root;
        private RectTransform _pageHost;
        private Image _fade;
        private float _fadeA = 1f, _fadeTarget = 0f, _fadeSpeed = 1.2f;
        private Action _fadeDone;
        private bool _fadeDoneArmed;
        private bool _handedOver;   // 已交还原版角色选择页；Canvas 保持激活以便“返回”时恢复本菜单

        /// <summary>CS2 菜单在最上层时暂缓显示原版角色选择页（防止联机模组在后台打开它导致音乐盒切歌）。
        /// 点击「开始」交还原版前会置为 false，让角色选择页正常显示。</summary>
        public static bool SuppressOriginalRunSettings = true;

        private readonly Dictionary<string, PageBase> _pages = new Dictionary<string, PageBase>();
        private PageBase _cur;
        private string _curId = "";
        private string _pendingPage;
        private float _switchT = 1f;
        private const float SwitchDur = 0.13f;
        private float _exitAlpha;
        private Image _slider;
        private IconHover _homeIcon, _settingsIcon;

        // 顶栏
        private class Tab
        {
            public string pageId, labelKey;
            public Button btn;
            public Text text;
            public Image indicator, plate;
            public HoverFx fx;
            public bool enabled = true;
            public string disabledTipKey;
            public bool selected;
            public float hoverT;
            public float textW = 100f;
        }
        private readonly List<Tab> _tabs = new List<Tab>();
        private readonly List<KeyValuePair<Image, HoverFx>> _iconBtns = new List<KeyValuePair<Image, HoverFx>>();
        private Text _statusText;

        // 提示气泡
        private RectTransform _tip;
        private Text _tipText;
        private CanvasGroup _tipGroup;
        private RectTransform _previewHost;
        private float _tipA;
        private string _tipWanted = "";
        // 悬停副文字：保持悬停 3 秒后才开始渐显；移出立即渐出。
        private const float TipHoldSeconds = 2f;
        private float _tipHold;

        // 退出确认
        private GameObject _quitDialog;
        private GameObject _appearanceDialog;

        private RawImage _backdrop;
        private LobbyRail _rail;
        // 带睡袋的背景场景已在素材阶段移到左下角；这里只保留鼠标视差。
        private readonly Vector2 _backdropBase = Vector2.zero;
        private CanvasGroup _rootGroup;
        private bool _togetherOpen, _togetherSeen, _togetherUpdate;
        internal static bool UpdateOverlayActive;
        private float _togetherTimer, _togetherPoll;
        private Vector2 _paraFirst, _paraLast;
        private bool _handoverPending;
        private string _handoverReturnPage;
        private bool _clientFlowActive, _clientFlowDismissed, _returnPending, _returnAfterChosen, _cancelHandover;
        private bool _chosenCovered;
        private bool _officialGateDismissed;
        private float _closeTogetherUntil;
        private float _clientFlowReturnAt, _clientFlowOpenedAt, _clientAutoReadyAt, _nextClientPanelEnsure, _nextClientBackHook;
        private bool _modUiDisabled, _uiToggleBusy;
        private GameObject _restoreChip;
        internal readonly LobbyArt Art = new LobbyArt();
        public string CurrentPageId { get { return _curId; } }
        public PageHome Home { get { return _pages[PageHome] as PageHome; } }
        public RectTransform PreviewLayer { get { return _previewHost; } }
        public PageStart StartPage { get { return _pages[PageStart] as PageStart; } }

        // ------------------------------------------------------------------
        public void Build(RectTransform canvasRoot)
        {
            UpdateOverlayActive = false;
            Instance = this;
            _root = canvasRoot;
            _rootGroup = Ui.Group(_root.gameObject);
            // 每次重建菜单都重新读取游戏当前字体（换设备/换语言/字体模组后跟随，不再永久缓存首次结果）。
            Ui.ResetFont();

            // 背景：原版等待画面的洞口（overscan 供鼠标视差移动）
            RectTransform bdRt = Ui.Fill(Ui.Node(_root, "Backdrop"), -60f, -60f, -60f, -60f);
            _backdrop = bdRt.gameObject.AddComponent<RawImage>();
            _backdrop.raycastTarget = false;
            _backdrop.color = Color.white;
            bdRt.localScale = Vector3.one;
            SetBackdrop(0);

            // 页面宿主
            _pageHost = Ui.Fill(Ui.Node(_root, "Pages"));

            _pages[PageHome] = new PageHome();
            _pages[PageSettings] = new PageSettings();
            _pages[PageMods] = new PageMods();
            _pages[PageModSettings] = new PageModSettings();
            _pages[PageMultiplayer] = new PageMultiplayer();
            _pages[PageStart] = new PageStart();
            _pages[PageMusic] = new PageMusic();
            _pages[PageStore] = new PageStore();
            // 固定构建顺序（不依赖 Dictionary 枚举顺序）
            _pages[PageHome].Init(_pageHost, this);
            _pages[PageStart].Init(_pageHost, this);
            _pages[PageSettings].Init(_pageHost, this);
            _pages[PageMods].Init(_pageHost, this);
            _pages[PageModSettings].Init(_pageHost, this);
            _pages[PageMultiplayer].Init(_pageHost, this);
            _pages[PageMusic].Init(_pageHost, this);
            _pages[PageStore].Init(_pageHost, this);

            BuildTopBar();
            // 好友/大厅成员栏：全局显示在所有页面右侧（全屏弹窗/淡出时自动隐藏或收起）。
            _rail = new LobbyRail(this, _root);
            // 页面预览层（联机设置→聊天 的聊天框预览等）：在顶栏/好友栏之上、提示与淡入淡出之下。
            _previewHost = Ui.Fill(Ui.Node(_root, "PreviewLayer"));
            BuildTooltip();

            // “是否启用CSTCU界面”关闭后，原版界面上只保留这个小恢复条；按 F9 或点它可渐显切回。
            BuildRestoreChip();

            // 淡化遮罩（最上层）
            Image fade = Ui.Img(_root, "Fade", 0x000000, 1f);
            Ui.Fill(fade.rectTransform);
            fade.raycastTarget = true;
            _fade = fade;
            _fadeA = 1f; _fadeTarget = 0f; _fadeSpeed = 1f / 1.1f;
            _fade.color = new Color(0, 0, 0, 1f);

            Log.Info("CS2 风格主界面已构建。");
        }

        private void BuildRestoreChip()
        {
            Button b = Ui.Area(_root, "RestoreChip");
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.TL, Ui.TL, 18f, -18f, 430f, 40f);
            Image bg = Ui.Rounded(rt, "Bg", 0x16283a, .94f, 4);
            Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", I18n.IsZh ? "CSTCU 已关闭 · 点击恢复（Ctrl+F9）" : "CSTCU UI off · Click to restore (Ctrl+F9)", 15, 0xdcebf7, TextAnchor.MiddleCenter, 1f);
            Ui.Fill(t.rectTransform, 10f, 0f, 10f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.whiteHover = false; fx.tint = bg; fx.autoTint = true;
            fx.normal = Theme.C(0x16283a, .94f); fx.hover = Theme.C(0x22405a, .98f); fx.press = Theme.C(0x101f2d, .98f);
            fx.onClick = delegate { Cs2UiPlugin.SetCs2UiEnabled(true); };
            _restoreChip = rt.gameObject;
            _restoreChip.SetActive(false);
        }

        /// <summary>“是否启用CSTCU界面”开关：关闭→渐隐到原版界面（保留恢复条/F9/原版设置开关）；重新启用→渐显回本模组界面。</summary>
        public void SetModUiEnabled(bool enabled, bool animate)
        {
            if (_uiToggleBusy) return;
            if (!enabled)
            {
                if (_modUiDisabled) return;
                _uiToggleBusy = true;
                _handoverPending = false;
                if (animate)
                {
                    FadeTo(1f, .22f, CompleteDisableModUi);
                }
                else
                {
                    _fadeA = 1f; _fadeTarget = 1f; if (_fade != null) { _fade.color = new Color(0f, 0f, 0f, 1f); _fade.raycastTarget = true; }
                    CompleteDisableModUi();
                }
            }
            else
            {
                if (!_modUiDisabled) return;
                _uiToggleBusy = true;
                _fadeA = 0f; _fadeTarget = 0f;
                if (_fade != null) { _fade.color = new Color(0f, 0f, 0f, 0f); _fade.raycastTarget = false; }
                FadeTo(1f, .22f, CompleteEnableModUi);
            }
        }

        private void CompleteDisableModUi()
        {
            try
            {
                _modUiDisabled = true;
                _rootGroup.alpha = 1f;
                _rootGroup.blocksRaycasts = true;
                _rootGroup.interactable = true;
                for (int i = 0; i < _root.childCount; i++)
                {
                    GameObject ch = _root.GetChild(i).gameObject;
                    if (_fade != null && ch == _fade.gameObject) continue;
                    if (_restoreChip != null && ch == _restoreChip) continue;
                    ch.SetActive(false);
                }
                if (_restoreChip != null) _restoreChip.SetActive(true);
                if (_rail != null) _rail.Dismiss();
                GameBridge.CloseTogetherMenu();
                // 切到原版界面后不再用本模组的 RunSettingsGuard 拦截原版页面/联机菜单；切回时再恢复限制。
                SuppressOriginalRunSettings = false;
                GameBridge.RestoreOriginal();
                // 原版设置菜单如果仍开着（从原版设置勾选切回 CSTCU 的情况），必须重建它：
                // 否则里面“是否启用CSTCU界面”的 Toggle 仍显示为“是”（内存值已被同步为 false）。
                GameBridge.RefreshNativeSettingsIfOpen();
            }
            catch (Exception e) { Log.Error("切换到原版界面失败", e); }
            FadeTo(0f, .35f, delegate { _uiToggleBusy = false; });
            Log.Info("已渐隐到原版界面；恢复条/Ctrl+F9/原版设置→视频可切回。");
        }

        private void CompleteEnableModUi()
        {
            try
            {
                // 切回 CS2 界面后恢复本模组对原版角色选择/联机页面的拦截。
                SuppressOriginalRunSettings = true;
                GameBridge.HideOriginal();
                _modUiDisabled = false;
                _rootGroup.alpha = 1f;
                _rootGroup.blocksRaycasts = true;
                _rootGroup.interactable = true;
                for (int i = 0; i < _root.childCount; i++)
                    _root.GetChild(i).gameObject.SetActive(true);
                if (_restoreChip != null) _restoreChip.SetActive(false);
                if (_cur != null)
                {
                    _cur.OnShow();
                    _cur.Group.alpha = 1f;
                    _cur.Group.blocksRaycasts = true;
                    _cur.Group.interactable = true;
                    _cur.Rect.anchoredPosition = Vector2.zero;
                }
            }
            catch (Exception e) { Log.Error("切回 CS2 界面失败", e); }
            FadeTo(0f, .35f, delegate { _uiToggleBusy = false; });
            Log.Info("已渐显回 CS2 界面。");
        }

        // ------------------------------------------------------------------
        //  顶栏
        // ------------------------------------------------------------------
        private void BuildTopBar()
        {
            RectTransform bar = Ui.Node(_root, "TopBar");
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero; bar.sizeDelta = new Vector2(0, TopBarH);
            Image bg = Ui.Sprite(bar, "Bg", SpriteBank.VGrad(0x1b2228, 0x12171c, 0.97f, 0.97f), 0xffffff, 1f);
            Ui.Fill(bg.rectTransform);
            Ui.Fill(Art.Image(bar, "lines").rectTransform);
            _slider = Ui.Img(bar, "ActiveTab", 0xbde6ff, 0f);
            Ui.Place(_slider.rectTransform, Ui.TC, Ui.TC, 0f, 0f, 100f, TopBarH);
            Image line = Ui.Img(bar, "Line", 0x39444d, 0.9f);
            line.rectTransform.anchorMin = new Vector2(0, 0); line.rectTransform.anchorMax = new Vector2(1, 0);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0, 1.5f);

            // 左侧三个小按钮：主界面 / 设置 / 返回桌面
            _homeIcon = MakeIconButton(bar, "BtnHome", "home", "tip.home", 16f, delegate { ShowPage(PageHome); });
            _settingsIcon = MakeIconButton(bar, "BtnSettings", "gear", "tip.settings", 66f, delegate { ShowPage(PageSettings); });
            MakeIconButton(bar, "BtnQuit", "power", "tip.quit", 116f, delegate { ShowQuitDialog(); });

            // 中间文字标签
            AddTab(bar, "tab.mods", PageMods);
            AddTab(bar, "tab.mp", PageMultiplayer);
            AddTab(bar, "tab.start", PageStart);
            AddTab(bar, "tab.music", PageMusic);
            AddTab(bar, "tab.store", PageStore);
            LayoutTabs();

            // 右侧状态文字
            _statusText = Ui.Txt(bar, "Status", "", 15, Theme.TextDim, TextAnchor.MiddleRight);
            Ui.Place(_statusText.rectTransform, Ui.MR, Ui.MR, -18f, 0f, 420f, 30f);
            RefreshTabStates();
        }

        private IconHover MakeIconButton(RectTransform bar, string name, string icon, string tipKey, float x, Action onClick)
        {
            Button b = Ui.Area(bar, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.ML, Ui.ML, x, 0f, 44f, 44f);
            Image bg = Ui.Rounded(rt, "Bg", 0x2b3640, 0f, 6);
            Ui.Fill(bg.rectTransform);
            Image ic = Ui.Icon(rt, "Icon", icon, 0xdfe8f2, 1f, 25f);
            Ui.Place(ic.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 25f, 25f);
            Image activeBar = Ui.Img(rt, "ActiveBar", 0xffffff, 0f);
            Ui.Place(activeBar.rectTransform, Ui.BC, Ui.BC, 0f, 1f, 22f, 2f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.whiteHover = false;   // 图标按钮由 IconHover 做白色高亮
            fx.onClick = onClick;

            // 悬停/当前页面：白色高亮 + 图标变亮（不再缩放）
            IconHover ih = b.gameObject.AddComponent<IconHover>();
            ih.bg = bg; ih.icon = ic; ih.indicator = activeBar; ih.tipKey = tipKey;
            ih.SetTip = delegate (bool on) { if (on) SetTip(tipKey); else ClearTip(tipKey); };
            return ih;
        }

        private void AddTab(RectTransform bar, string labelKey, string pageId)
        {
            Tab t = new Tab();
            t.pageId = pageId; t.labelKey = labelKey;
            Button b = Ui.Area(bar, "Tab_" + pageId);
            t.btn = b;
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = Ui.TC; rt.anchorMax = Ui.TC; rt.pivot = Ui.MC;
            t.plate = Ui.Img(rt, "Plate", 0xffffff, 0f);
            Ui.Fill(t.plate.rectTransform, 0, 0, 0, 0);
            t.text = Ui.Txt(rt, "Label", I18n.T(labelKey), pageId == PageStart ? 31 : 23, Theme.TextDim, TextAnchor.MiddleCenter, 1f, false);
            Ui.Fill(t.text.rectTransform, 0, 0, 0, 2f);
            t.indicator = Ui.Img(rt, "Indicator", 0xffffff, 0f);
            Ui.Place(t.indicator.rectTransform, Ui.BC, Ui.BC, 0f, 0f, 60f, 2.5f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.autoTint = false;
            fx.whiteHover = false;   // 顶栏页签用白色底板做悬停高亮
            t.fx = fx;
            Tab captured = t;
            fx.onClick = delegate { OnTabClicked(captured); };
            fx.onEnter = delegate
            {
                if (!captured.enabled) SetTip(captured.disabledTipKey);
            };
            fx.onExit = delegate { ClearTip(captured.disabledTipKey); };
            _tabs.Add(t);
        }

        private void LayoutTabs()
        {
            float gap = 6f;
            float total = 0f;
            float[] widths = new float[_tabs.Count];
            for (int i = 0; i < _tabs.Count; i++)
            {
                widths[i] = Mathf.Max(96f, _tabs[i].text.preferredWidth + 44f);
                _tabs[i].textW = widths[i] - 44f;
                total += widths[i] + (i > 0 ? gap : 0f);
            }
            float x = -total * 0.5f;
            for (int i = 0; i < _tabs.Count; i++)
            {
                RectTransform rt = _tabs[i].btn.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(widths[i], TopBarH);
                rt.anchoredPosition = new Vector2(x + widths[i] * 0.5f, -TopBarH * 0.5f);
                x += widths[i] + gap;
            }
        }

        private void OnTabClicked(Tab t)
        {
            if (!t.enabled) return;
            ShowPage(t.pageId);
        }

        private void RefreshTabStates()
        {
            bool mp = GameBridge.Together().installed;
            bool music = GameBridge.MusicBoxInstalled;
            for (int i = 0; i < _tabs.Count; i++)
            {
                Tab t = _tabs[i];
                bool en = true; string tip = null;
                if (t.pageId == PageMultiplayer) { en = mp; tip = "tip.notinstalled"; }
                if (t.pageId == PageMusic) { en = music; tip = "tip.notinstalled"; }
                if (en && !t.enabled && t.fx.hovered) ClearTip(t.disabledTipKey);
                t.enabled = en; t.disabledTipKey = tip;
                t.fx.interactable = en;
                t.text.text = I18n.T(t.labelKey);
                if (!en) t.text.color = Theme.C(Theme.TextDis);
            }
            LayoutTabs();
        }

        // ------------------------------------------------------------------
        //  提示气泡
        // ------------------------------------------------------------------
        private void BuildTooltip()
        {
            _tip = Ui.Node(_root, "Tooltip");
            _tip.anchorMin = new Vector2(0, 0); _tip.anchorMax = new Vector2(0, 0); _tip.pivot = new Vector2(0, 1);
            _tip.sizeDelta = new Vector2(240f, 34f);
            Image bg = Ui.Rounded(_tip, "Bg", 0x0d1216, 0.96f, 5);
            Ui.Fill(bg.rectTransform);
            _tipText = Ui.Txt(_tip, "Text", "", 16, Theme.Text, TextAnchor.MiddleCenter);
            Ui.Fill(_tipText.rectTransform, 10, 0, 10, 0);
            _tipGroup = Ui.Group(_tip.gameObject);
            _tipGroup.alpha = 0f; _tipGroup.blocksRaycasts = false; _tipGroup.interactable = false;
            _tip.SetAsLastSibling();
        }

        /// <summary>悬停提示：默认悬停 3 秒后才渐显；immediate=true 用于点击不可用功能时的即时提示。</summary>
        public void SetTip(string textOrKey) { SetTip(textOrKey, false); }

        public void SetTip(string textOrKey, bool immediate)
        {
            if (string.IsNullOrEmpty(textOrKey)) return;
            string s = textOrKey.StartsWith("tip.") ? I18n.T(textOrKey) : textOrKey;
            if (_tipWanted == s)
            {
                if (immediate) _tipHold = TipHoldSeconds;
                return;
            }
            _tipWanted = s;
            _tipHold = immediate ? TipHoldSeconds : 0f;
        }

        public void ClearTip(string textOrKey)
        {
            if (string.IsNullOrEmpty(textOrKey)) return;
            string s = textOrKey.StartsWith("tip.") ? I18n.T(textOrKey) : textOrKey;
            if (_tipWanted == s) { _tipWanted = ""; _tipHold = 0f; }
        }

        private void UpdateTooltip(float dt)
        {
            bool want = !string.IsNullOrEmpty(_tipWanted);
            if (want)
            {
                _tipHold += dt;
                if (_tipHold >= TipHoldSeconds)
                {
                    if (_tipText.text != _tipWanted) _tipText.text = _tipWanted;
                    _tipA = Mathf.MoveTowards(_tipA, 1f, dt * 4f);   // 渐显
                }
                else
                {
                    // 等待 3 秒期间：若上一条提示还在显示，让它直接渐出。
                    _tipA = Mathf.MoveTowards(_tipA, 0f, dt * 14f);
                }
            }
            else
            {
                _tipHold = 0f;
                _tipA = Mathf.MoveTowards(_tipA, 0f, dt * 14f);      // 移出后直接渐出
            }
            _tipGroup.alpha = _tipA;
            Vector2 mp = Input.mousePosition;
            float w = _tipText.preferredWidth + 24f;
            _tip.sizeDelta = new Vector2(w, 34f);
            float x = Mathf.Min(mp.x + 20f, Screen.width - (w + 8f) * Canvas.scaleFactor);
            float y = Mathf.Max(mp.y - 14f, 44f);
            _tip.position = new Vector3(x, y, 0f);
        }

        // ------------------------------------------------------------------
        //  页面切换
        // ------------------------------------------------------------------
        public void ShowPage(string id)
        {
            PageBase p;
            if (!_pages.TryGetValue(id, out p)) return;
            if (id == PageMultiplayer && !GameBridge.Together().installed) { SetTip("tip.notinstalled", true); return; }
            if (id == PageMusic && !GameBridge.MusicBoxInstalled) return;
            if (id == _pendingPage) return;
            if (_curId == id) {
                _pendingPage = null;
                _cur.Group.blocksRaycasts = true;
                _pageInT = Mathf.Asin(Mathf.Clamp01(_cur.Group.alpha)*2f-1f)/Mathf.PI+.5f;
                return;
            }
            if (_cur == null) { SwitchNow(id); _pageInT = 1f; if (_cur != null) _cur.Group.alpha = 1f; return; }
            _cur.Group.blocksRaycasts = false;
            _exitAlpha = _cur.Group.alpha;
            _pendingPage = id;
            _switchT = 0f;
        }

        /// <summary>打开模组设置页；guid 为空时显示已适配模组列表（统一入口），否则打开对应模组设置（未适配显示占位说明）。</summary>
        public void OpenModSettings(string guid)
        {
            PageModSettings p = null;
            try { PageBase pb; _pages.TryGetValue(PageModSettings, out pb); p = pb as PageModSettings; } catch { }
            if (p != null) p.Open(guid ?? "");
            ShowPage(PageModSettings);
        }

        /// <summary>打开商城某个模组的详情页；backPage 为空时返回到商城当前列表，否则返回到上一层页面（如模组列表）。</summary>
        public void OpenStoreMod(int modId, string backPage)
        {
            PageStore p = null;
            try { PageBase pb; _pages.TryGetValue(PageStore, out pb); p = pb as PageStore; } catch { }
            if (p != null) p.OpenDetail(modId, backPage ?? "");
            ShowPage(PageStore);
        }

        /// <summary>立即切换页面（无过渡），用于初始化。</summary>
        public void ForceSwitch(string id)
        {
            PageBase p;
            if (!_pages.TryGetValue(id, out p)) return;
            _pendingPage = null;
            SwitchNow(id);
            _pageInT = 1f;
            if (_cur != null) _cur.Group.alpha = 1f;
        }

        /// <summary>联机按钮：交给联机模组自己的界面，并在关闭后恢复本菜单。</summary>
        public void OpenTogetherMenu()
        {
            if (_togetherOpen) return;
            GameBridge.TogetherInfo tg = GameBridge.Together();
            if (tg == null || !tg.installed) { SetTip("tip.notinstalled", true); return; }
            _pendingPage = null;
            if (_cur != null) { _cur.Group.alpha = 1f; _cur.Group.blocksRaycasts = true; }
            for (int i = 0; i < _tabs.Count; i++) { _tabs[i].fx.hovered = false; _tabs[i].fx.pressed = false; }
            bool ok = GameBridge.OpenTogetherLobby();
            if (!ok) { SetTip("tip.notinstalled", true); return; }
            _togetherOpen = true; _togetherSeen = false; _togetherUpdate = false; _togetherTimer = 0f; _togetherPoll = 0f;
            UpdateOverlayActive = false;
            _tipWanted = "";
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = false;
            _rootGroup.interactable = false;
            Log.Info("已打开联机模组自己的界面。");
        }

        /// <summary>打开联机模组自带的更新/版本界面（修饰版）。关闭其窗口后恢复本菜单。</summary>
        public void OpenUpdateUi()
        {
            if (_togetherOpen || !TogetherApi.UpdateUiAvailable) return;
            _pendingPage = null;
            if (_cur != null) { _cur.Group.alpha = 1f; _cur.Group.blocksRaycasts = true; }
            for (int i = 0; i < _tabs.Count; i++) { _tabs[i].fx.hovered = false; _tabs[i].fx.pressed = false; }
            if (!TogetherApi.OpenUpdatePopup()) return;
            _togetherOpen = true; _togetherSeen = false; _togetherUpdate = true; _togetherTimer = 0f; _togetherPoll = 0f;
            UpdateOverlayActive = true;
            _tipWanted = "";
            // 保留 CSTCU 画面作为底，原生更新弹窗通过 IMGUI 覆盖在上面；仅禁止底下的页面抢输入。
            _rootGroup.alpha = 1f;
            _rootGroup.blocksRaycasts = false;
            _rootGroup.interactable = false;
            Log.Info("已打开联机模组更新界面（覆盖在 CSTCU 上）。");
        }

        private void UpdateTogether(float dt)
        {
            if (!_togetherOpen) return;
            _togetherTimer += dt;
            _togetherPoll -= dt;
            if (_togetherPoll > 0f) return;
            _togetherPoll = 0.15f;
            // 更新弹窗要单独看 UpdateChecker.PopupOpen：OpenPopup 会顺手打开 UIMainMenu，关闭弹窗后 UIMainMenu 仍留在原版联机界面上。
            bool wasUpdate = _togetherUpdate;
            bool open = wasUpdate ? GameBridge.UpdatePopupOpen() : GameBridge.TogetherUiOpen();
            if (open) _togetherSeen = true;
            bool closed = _togetherSeen ? !open : _togetherTimer > 2.5f;
            if (!closed) return;
            _togetherOpen = false;
            _togetherUpdate = false;
            UpdateOverlayActive = false;
            if (wasUpdate) GameBridge.CloseTogetherMenu();
            _rootGroup.alpha = 1f;
            _rootGroup.blocksRaycasts = true;
            _rootGroup.interactable = true;
            if (_cur != null) _cur.OnShow();
            Log.Info(wasUpdate ? "更新界面已关闭，关闭原版联机界面并恢复本菜单。" : "联机模组界面已关闭，恢复本菜单。");
        }

        private void SwitchNow(string id)
        {
            if (_appearanceDialog != null) CloseAppearanceDialog();
            PageBase p = _pages[id];
            if (_cur != null) { _cur.OnHide(); _cur.Rect.gameObject.SetActive(false); }
            _cur = p; _curId = id;
            p.Rect.gameObject.SetActive(true);
            p.Group.blocksRaycasts = true;
            p.Rect.anchoredPosition = Vector2.zero;
            _tipWanted = "";
            p.OnShow();
            ApplyPageChrome();
            for (int i = 0; i < _tabs.Count; i++)
            {
                Tab t = _tabs[i];
                // 只有真正在对应页面时，顶栏页签才高亮；主界面/设置不再借用「开始」页签。
                t.selected = t.pageId == id;
            }
            if (_homeIcon != null) _homeIcon.SetActiveState(id == PageHome);
            if (_settingsIcon != null) _settingsIcon.SetActiveState(id == PageSettings);
        }

        private void ApplyPageChrome()
        {
            bool home = _curId == PageHome;
            _statusText.gameObject.SetActive(!home);
            // 主界面使用选中的清晰背景；其它页面使用同一背景的磨砂版本（不再只是压暗的透明背景）。
            try
            {
                _backdrop.texture = Art.Get(home ? HomeLook.HomeBackdropKey() : HomeLook.FrostKey());
            }
            catch (Exception e) { Log.Warn("切换背景失败：" + e.Message); }
            _backdrop.color = Color.white;
        }

        // ------------------------------------------------------------------
        //  退出确认
        // ------------------------------------------------------------------
        public void ShowQuitDialog()
        {
            if (_quitDialog != null) return;
            _quitDialog = BuildQuitDialog();
        }

        private GameObject BuildQuitDialog()
        {
            Image dim = Ui.Img(_root, "QuitDim", 0x000000, 0.55f);
            Ui.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 20f, 600f, 250f);
            Image bg = Ui.Rounded(box, "Bg", 0x232b32, 0.98f, 6);
            Ui.Fill(bg.rectTransform);
            Image topLine = Ui.Img(box, "TopLine", 0x4a5762, 0.9f);
            Ui.Place(topLine.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, 560f, 1.5f);

            Text title = Ui.Txt(box, "Title", I18n.T("quit.title"), 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 36f, -34f, 520f, 40f);
            Text desc = Ui.Txt(box, "Desc", I18n.T("quit.desc"), 16, Theme.TextDim, TextAnchor.UpperLeft);
            Ui.Place(desc.rectTransform, Ui.TL, Ui.TL, 36f, -86f, 520f, 50f);
            Ui.Wrap(desc);

            // 取消
            Button cancel = Ui.Area(box, "Cancel");
            RectTransform crt = cancel.GetComponent<RectTransform>();
            Ui.Place(crt, Ui.BR, Ui.BR, -196f, 28f, 160f, 46f);
            Image cbg = Ui.Rounded(crt, "Bg", 0x39454f, 1f, 4);
            Ui.Fill(cbg.rectTransform);
            Text ct = Ui.Txt(crt, "T", I18n.T("quit.cancel"), 20, Theme.Text, TextAnchor.MiddleCenter);
            Ui.Fill(ct.rectTransform);
            HoverFx cfx = cancel.GetComponent<HoverFx>();
            cfx.tint = cbg; cfx.normal = Theme.C(0x39454f); cfx.hover = Theme.C(0x4a5a66); cfx.press = Theme.C(0x2e3840);
            cfx.scaleTarget = crt; cfx.hoverScale = 1.03f; cfx.pressScale = 0.97f;
            cfx.onClick = CloseQuitDialog;

            // 返回桌面
            Button ok = Ui.Area(box, "Confirm");
            RectTransform ort = ok.GetComponent<RectTransform>();
            Ui.Place(ort, Ui.BR, Ui.BR, -28f, 28f, 160f, 46f);
            Image obg = Ui.Rounded(ort, "Bg", 0xa63d34, 1f, 4);
            Ui.Fill(obg.rectTransform);
            Text ot = Ui.Txt(ort, "T", I18n.T("quit.confirm"), 20, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(ot.rectTransform);
            HoverFx ofx = ok.GetComponent<HoverFx>();
            ofx.tint = obg; ofx.normal = Theme.C(0xa63d34); ofx.hover = Theme.C(0xc44e43); ofx.press = Theme.C(0x87302a);
            ofx.scaleTarget = ort; ofx.hoverScale = 1.03f; ofx.pressScale = 0.97f;
            ofx.onClick = delegate { QuitToDesktop(); };
            return dim.gameObject;
        }

        public void CloseQuitDialog()
        {
            if (_quitDialog != null) { Destroy(_quitDialog); _quitDialog = null; }
        }

        private static string L(string cn, string en) { return I18n.IsZh ? cn : en; }

        // ------------------------------------------------------------------
        //  更换背景与角色（主界面右下角白色按钮）
        // ------------------------------------------------------------------
        public void ShowAppearanceDialog()
        {
            if (_appearanceDialog != null) return;
            if (_quitDialog != null) CloseQuitDialog();
            ClearTip(I18n.T("home.appearance.btn"));
            Log.Info("打开外观面板。");
            _appearanceDialog = BuildAppearanceDialog();
        }

        public void CloseAppearanceDialog()
        {
            if (_appearanceDialog != null) { Destroy(_appearanceDialog); _appearanceDialog = null; }
        }

        private void RebuildAppearanceDialog()
        {
            if (_appearanceDialog == null) return;
            Destroy(_appearanceDialog);
            _appearanceDialog = null;
            _appearanceDialog = BuildAppearanceDialog();
        }

        private void SelectBackground(string id)
        {
            if (Array.IndexOf(HomeLook.BackgroundIds, id) < 0) return;
            Store.App.background = id;
            Store.SaveApp();
            ApplyAppearance();
            Log.Info("主界面背景切换为：" + id + "（" + HomeLook.BackgroundLabel(id) + "）");
            RebuildAppearanceDialog();
        }

        private void SelectHomeCharacter(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 2);
            Store.App.homeCharacter = idx;
            Store.SaveApp();
            ApplyAppearance();
            Log.Info("主界面展示角色切换为：" + HomeLook.CharacterLabel(idx));
            RebuildAppearanceDialog();
        }

        private void ResetAppearance()
        {
            Store.App.background = HomeLook.BgCave;
            Store.App.homeCharacter = 0;
            Store.SaveApp();
            ApplyAppearance();
            Log.Info("外观恢复默认：原版洞口 / Experiment");
            RebuildAppearanceDialog();
        }

        private void ApplyAppearance()
        {
            ApplyPageChrome();
            if (Home != null) Home.ApplyLook();
        }

        private static string ShortBgLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            string[] prefixes = { "等待画面", "加载画面", "Wait", "Loading" };
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (label.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    label = label.Substring(prefixes[i].Length).Trim();
                    if (label.StartsWith("·")) label = label.Substring(1).Trim();
                    break;
                }
            }
            return label;
        }

        private static void SelectionBorder(RectTransform rt, float w, float h)
        {
            Image t1 = Ui.Img(rt, "SelT", 0xffffff, 0.95f); Ui.Place(t1.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, w - 3f, 3f);
            Image t2 = Ui.Img(rt, "SelB", 0xffffff, 0.95f); Ui.Place(t2.rectTransform, Ui.BC, Ui.BC, 0f, 1.5f, w - 3f, 3f);
            Image t3 = Ui.Img(rt, "SelL", 0xffffff, 0.95f); Ui.Place(t3.rectTransform, Ui.ML, Ui.ML, 1.5f, 0f, 3f, h - 3f);
            Image t4 = Ui.Img(rt, "SelR", 0xffffff, 0.95f); Ui.Place(t4.rectTransform, Ui.MR, Ui.MR, -1.5f, 0f, 3f, h - 3f);
        }

        private static void SelectedCheck(RectTransform rt)
        {
            Image badge = Ui.Rounded(rt, "SelBadge", 0x0b141d, 0.94f, 4);
            Ui.Place(badge.rectTransform, Ui.TR, Ui.TR, -6f, -6f, 28f, 28f);
            Ui.Place(Ui.Icon(rt, "SelCheck", "check", 0xffffff, 1f, 17).rectTransform, Ui.TR, Ui.TR, -11.5f, -11.5f, 17f, 17f);
        }

        private GameObject BuildAppearanceDialog()
        {
            Image dim = Ui.Img(_root, "AppearanceDim", 0x000000, 0.68f);
            Ui.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 0f, 1500f, 1040f);
            Image bg = Ui.Rounded(box, "Bg", 0x161f27, 0.99f, 8);
            Ui.Fill(bg.rectTransform);
            Image topLine = Ui.Img(box, "TopLine", 0x4a5762, 0.9f);
            Ui.Place(topLine.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, 1420f, 1.5f);

            Text title = Ui.Txt(box, "Title", I18n.T("home.appearance.title"), 28, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 40f, -22f, 700f, 42f);
            Button close = Ui.Area(box, "Close");
            RectTransform crt = close.GetComponent<RectTransform>();
            Ui.Place(crt, Ui.TR, Ui.TR, -20f, -18f, 40f, 40f);
            Image cbg = Ui.Rounded(crt, "Bg", 0x2a343d, 1f, 4);
            Ui.Fill(cbg.rectTransform);
            Ui.Place(Ui.Icon(crt, "I", "close", Theme.Text, 1f, 18).rectTransform, Ui.MC, Ui.MC, 0f, 0f, 18f, 18f);
            HoverFx cfx = close.GetComponent<HoverFx>();
            cfx.tint = cbg; cfx.normal = Theme.C(0x2a343d); cfx.hover = Theme.C(0x3b4a56); cfx.press = Theme.C(0x1c242a);
            cfx.onClick = CloseAppearanceDialog;

            Text bl = Ui.Txt(box, "BgLabel", I18n.T("home.appearance.background"), 20, 0xb6dcf6, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(bl.rectTransform, Ui.TL, Ui.TL, 40f, -82f, 160f, 32f);
            string curBg = HomeLook.CurrentBackground;
            int curChar = Mathf.Clamp(Store.App.homeCharacter, 0, 2);
            for (int i = 0; i < HomeLook.BackgroundIds.Length; i++)
            {
                string id = HomeLook.BackgroundIds[i];
                bool sel = id == curBg;
                int col = i % 5, row = i / 5;
                float x = 89f + col * 268f, y = -118f - row * 178f;
                Button b = Ui.Area(box, "Bg_" + id);
                RectTransform rt = b.GetComponent<RectTransform>();
                Ui.Place(rt, Ui.TL, Ui.TL, x, y, 250f, 170f);
                Image plate = Ui.Rounded(rt, "Plate", sel ? 0x2c3f52 : 0x101820, 1f, 4);
                Ui.Fill(plate.rectTransform);
                try
                {
                    RawImage thumb = Art.Image(rt, HomeLook.ThumbKey(id));
                    Ui.Place(thumb.rectTransform, Ui.TL, Ui.TL, 4f, -6f, 242f, 132f);
                    LobbyArt.Cover(thumb);
                }
                catch { }
                Text lab = Ui.Txt(rt, "L", ShortBgLabel(HomeLook.BackgroundLabel(id)), 15, sel ? 0xffffff : 0xc2d0de, TextAnchor.MiddleCenter, 1f, sel);
                Ui.Place(lab.rectTransform, Ui.BL, Ui.BL, 6f, 4f, 238f, 26f);
                if (sel) { SelectionBorder(rt, 250f, 170f); SelectedCheck(rt); }
                HoverFx fx = b.GetComponent<HoverFx>();
                fx.onClick = delegate { SelectBackground(id); };
            }

            Text cl = Ui.Txt(box, "CharLabel", I18n.T("home.appearance.character"), 20, 0xb6dcf6, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(cl.rectTransform, Ui.TL, Ui.TL, 40f, -676f, 160f, 32f);
            Text ch = Ui.Txt(box, "CharHint", L("仅改变主界面展示，不影响游戏内选角", "Main-menu display only"), 14, 0x8fa9bf, TextAnchor.MiddleLeft);
            // 英文标题比中文宽，说明文字紧随标题实际宽度，避免“Character”和说明叠在一起。
            float chX = 40f + cl.preferredWidth + 16f;
            Ui.Place(ch.rectTransform, Ui.TL, Ui.TL, chX, -680f, Mathf.Max(300f, 1400f - chX), 26f);
            for (int i = 0; i < 3; i++)
            {
                bool sel = i == curChar;
                Button b = Ui.Area(box, "Char_" + i);
                RectTransform rt = b.GetComponent<RectTransform>();
                Ui.Place(rt, Ui.TL, Ui.TL, 89f + i * 178f, -714f, 160f, 180f);
                Image plate = Ui.Rounded(rt, "Plate", sel ? 0x2c3f52 : 0x101820, 1f, 4);
                Ui.Fill(plate.rectTransform);
                try
                {
                    RawImage thumb = Art.Image(rt, "charthumb" + (i + 1));
                    Ui.Place(thumb.rectTransform, Ui.TL, Ui.TL, 5f, -4f, 150f, 150f);
                }
                catch { }
                Text lab = Ui.Txt(rt, "L", HomeLook.CharacterLabel(i), 16, sel ? 0xffffff : 0xc2d0de, TextAnchor.MiddleCenter, 1f, sel);
                Ui.Place(lab.rectTransform, Ui.BL, Ui.BL, 4f, 4f, 152f, 24f);
                if (sel) { SelectionBorder(rt, 160f, 180f); SelectedCheck(rt); }
                int ci = i;
                HoverFx fx = b.GetComponent<HoverFx>();
                fx.onClick = delegate { SelectHomeCharacter(ci); };
            }

            Text hint = Ui.Txt(box, "Hint", I18n.T("home.appearance.hint"), 14, 0x8fa9bf, TextAnchor.MiddleCenter);
            Ui.Place(hint.rectTransform, Ui.BC, Ui.BC, 0f, 34f, 720f, 28f);

            Button reset = Ui.Area(box, "Reset");
            RectTransform rrt = reset.GetComponent<RectTransform>();
            Ui.Place(rrt, Ui.BL, Ui.BL, 28f, 26f, 190f, 44f);
            Image rbg = Ui.Rounded(rrt, "Bg", 0x26323c, 1f, 4);
            Ui.Fill(rbg.rectTransform);
            Ui.Fill(Ui.Txt(rrt, "T", I18n.T("home.appearance.reset"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
            HoverFx rfx = reset.GetComponent<HoverFx>();
            rfx.tint = rbg; rfx.normal = Theme.C(0x26323c); rfx.hover = Theme.C(0x354652); rfx.press = Theme.C(0x1b232a);
            rfx.onClick = ResetAppearance;

            Button done = Ui.Area(box, "Done");
            RectTransform drt = done.GetComponent<RectTransform>();
            Ui.Place(drt, Ui.BR, Ui.BR, -28f, 26f, 160f, 44f);
            Image dbg = Ui.Rounded(drt, "Bg", 0x2d6b96, 1f, 4);
            Ui.Fill(dbg.rectTransform);
            Ui.Fill(Ui.Txt(drt, "T", I18n.T("home.appearance.done"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
            HoverFx dfx = done.GetComponent<HoverFx>();
            dfx.tint = dbg; dfx.normal = Theme.C(0x2d6b96); dfx.hover = Theme.C(0x3987bc); dfx.press = Theme.C(0x225474);
            dfx.onClick = CloseAppearanceDialog;
            return dim.gameObject;
        }

        public void QuitToDesktop()
        {
            Log.Info("用户确认返回桌面。");
            try { Application.Quit(); } catch { }
        }

        // ------------------------------------------------------------------
        //  淡入淡出 / 回到原版界面
        // ------------------------------------------------------------------
        public void FadeTo(float target, float seconds, Action done)
        {
            _fadeTarget = target;
            _fadeSpeed = 1f / Mathf.Max(0.01f, seconds);
            _fadeDone = done;
            _fadeDoneArmed = true;
        }

        /// <summary>从黑屏淡入（菜单刚显示时调用）。</summary>
        public void FadeIn(float seconds)
        {
            _fadeA = 1f; _fade.color = new Color(0, 0, 0, 1f);
            FadeTo(0f, seconds, null);
        }

        /// <summary>点击「开始」：渐隐到黑 → 恢复原版并打开角色选择/难度界面 → 渐显 → 交还控制权。
        /// 原版点 Play 就是 runSettingsScreen.SetActive(true)；这里也保证联机大厅在后台准备好的角色选择页能显示出来。</summary>
        public void HandOverToOriginal(string returnPage = null)
        {
            // 快速连点“开始”时只允许一次交接，避免重复重置淡出流程导致原版页面闪动。
            if (_handedOver || _handoverPending || _modUiDisabled) return;
            _handoverReturnPage = string.IsNullOrEmpty(returnPage) ? PageStart : returnPage;
            // 联机房间里从本模组进入角色页（房主点开始 / 客机自动或点“选择角色”）：选好角色后渐隐回本模组界面。
            // 离线单人/未选角的普通开始流程不拦截（选完直接按原版流程开局）。
            // 官方版：角色页由官方 CharacterSelectWait 准备流程接管，不能“选完就回 CSTCU”，否则会打断 Ready/开局。
            _returnAfterChosen = TogetherApi.Coop && TogetherApi.NetRunning && !TogetherApi.Dedicated && !TogetherApi.LocalPlayerChosen
                && (_clientFlowActive || _handoverReturnPage == PageStart);
            if (_returnAfterChosen && _clientFlowOpenedAt <= 0f) _clientFlowOpenedAt = Time.unscaledTime;
            _handoverPending = true;
            _cancelHandover = false;
            _chosenCovered = false;
            _officialGateDismissed = false;
            _closeTogetherUntil = 0f;
            // 允许显示原版角色选择页（后台守卫生效中，这里先解除）。
            SuppressOriginalRunSettings = false;
            // 客机：先让 Together 的 StockCharacterSelectUI 真正接管角色页（确认按钮/芯片/返回），
            // 否则只打开原版 CharSelect，点“开始冒险”会被 Together 的客户端保护拒绝、看起来没反应。
            if (_clientFlowActive || _returnAfterChosen)
                TogetherApi.EnsureCharPanel();
            FadeTo(1f, 0.45f, delegate
            {
                if (_cancelHandover) return;
                try
                {
                    if (_clientFlowActive || _returnAfterChosen)
                        TogetherApi.EnsureCharPanel();
                    // 只显示角色选择页：原版主菜单/其它原版层保持隐藏，避免点开始后短暂闪出原版界面。
                    GameBridge.OpenOriginalCharacterSelectOnly();
                    // 由我们接管返回按钮（在 Together Show 之后，确保返回立即回 CSTCU 而不是被覆盖）。
                    GameBridge.HookCharacterSelectBack();
                    // 只保留顶层黑色遮罩，隐藏本模组所有界面层，让淡入时直接露出原版角色选择界面。
                    if (_root != null)
                    {
                        for (int i = 0; i < _root.childCount; i++)
                        {
                            GameObject ch = _root.GetChild(i).gameObject;
                            if (_fade != null && ch == _fade.gameObject) continue;
                            ch.SetActive(false);
                        }
                    }
                    _rootGroup.blocksRaycasts = false;
                    _rootGroup.interactable = false;
                    if (_rail != null) _rail.Dismiss();
                }
                catch (Exception e) { Log.Error("切换到原版角色选择界面失败", e); }
                // 渐显：露出原版角色选择界面。Canvas 保持激活（只剩透明黑幕与隐藏的界面层），
                // 这样原版“返回”按钮才能把本菜单重新恢复出来。
                FadeTo(0f, 0.55f, delegate
                {
                    if (_cancelHandover) return;
                    _handedOver = true;
                    _handoverPending = false;
                    Cs2UiPlugin.NotifyHandedOver();
                });
            });
        }

        /// <summary>原版角色选择页点“返回”时调用：关闭原版页面/联机界面，恢复本模组的 CS2 开始页。</summary>
        public void ReturnFromOriginal(string returnPage = null)
        {
            if (_returnPending) return;
            // 允许在渐隐交接尚未完成时取消交接（返回按钮在淡入后期已可点击）。
            if (!_handedOver && !_handoverPending) return;
            Log.Info("原版角色页返回请求：chosen=" + TogetherApi.LocalPlayerChosen + " handedOver=" + _handedOver + " pending=" + _handoverPending + " stockShown=" + TogetherApi.StockCharacterShown);
            // 立即黑幕遮住原版页（含 Together 可能已打开的房间界面），避免返回/取消时闪现原版多人界面。
            CoverOriginalWithBlack();
            GameBridge.CloseTogetherMenu();
            // 官方版：主机准备阶段的 Back 由 Together 自己的监听先处理（主机 AbortLobbyGate）；客户端按 Back 时记住“主动收起”，
            // 避免 Waiting 期间官方版自动交还逻辑立刻又把角色页弹回来。
            if (!TogetherApi.Coop && TogetherApi.OfficialWait) _officialGateDismissed = true;
            // 未选角色就返回：视为主动取消 —— 关闭 Together 角色面板，并让客机不再自动弹回角色页。
            if (!TogetherApi.LocalPlayerChosen)
            {
                TogetherApi.DismissCharacterPanel();
                if (TogetherApi.NetClient) _clientFlowDismissed = true;
            }
            _returnPending = true;
            if (!string.IsNullOrEmpty(returnPage)) _handoverReturnPage = returnPage;
            if (!_handedOver) _cancelHandover = true;
            StartCoroutine(ReturnFromOriginalCo());
        }

        /// <summary>客户端选角色：从当前页（开始/联机）渐隐到原版角色选择页；选完或返回后渐隐回原页。</summary>
        public bool StartClientCharacterSelect(string returnPage = null)
        {
            if (_handedOver || _handoverPending || _modUiDisabled) return false;
            _clientFlowActive = true;
            _clientFlowDismissed = false;
            _clientFlowReturnAt = 0f;
            _clientFlowOpenedAt = Time.unscaledTime;
            HandOverToOriginal(string.IsNullOrEmpty(returnPage) ? _curId : returnPage);
            return true;
        }

        private IEnumerator ReturnFromOriginalCo()
        {
            // 让原版按钮事件/页面状态先稳定下来，再恢复我们的菜单。
            yield return null;
            yield return null;
            RestoreMenuFromOriginal();
        }

        /// <summary>立即用顶层黑幕遮住原版界面（原版角色页/Together 房间界面），再恢复我们的菜单，避免闪现原版多人界面。</summary>
        private void CoverOriginalWithBlack()
        {
            _fadeA = 1f;
            _fadeTarget = 1f;
            _fadeSpeed = 1f;
            if (_fade != null)
            {
                if (!_fade.gameObject.activeSelf) _fade.gameObject.SetActive(true);
                _fade.color = new Color(0f, 0f, 0f, 1f);
                _fade.raycastTarget = true;
            }
        }

        private void RestoreMenuFromOriginal()
        {
            try
            {
                if (!GameBridge.MenuReady) { _returnPending = false; return; }
                string target = string.IsNullOrEmpty(_handoverReturnPage) ? PageStart : _handoverReturnPage;
                SuppressOriginalRunSettings = true;
                // 关掉联机模组可能顺手打开的 UIMainMenu（房间/原版联机界面），再重新隐藏原版主菜单。
                GameBridge.CloseTogetherMenu();
                GameBridge.HideOriginal();

                if (Canvas != null) Canvas.gameObject.SetActive(true);
                if (_root != null)
                {
                    for (int i = 0; i < _root.childCount; i++)
                    {
                        GameObject ch = _root.GetChild(i).gameObject;
                        ch.SetActive(_restoreChip == null || ch != _restoreChip);
                    }
                }
                _rootGroup.alpha = 1f;
                _rootGroup.blocksRaycasts = true;
                _rootGroup.interactable = true;
                _handedOver = false;
                _handoverPending = false;
                _chosenCovered = false;
                _pendingPage = null;
                _fadeDone = null;
                _fadeDoneArmed = false;

                if (_curId != target || _cur == null)
                {
                    SwitchNow(target);
                    _pageInT = 1f;
                    if (_cur != null) { _cur.Group.alpha = 1f; _cur.Group.blocksRaycasts = true; }
                }
                else
                {
                    _cur.OnShow();
                    _cur.Group.alpha = 1f;
                    _cur.Group.blocksRaycasts = true;
                    _pageInT = 1f;
                }
                _cur.Rect.anchoredPosition = Vector2.zero;
                Cs2UiPlugin.NotifyReturnedToMenu();
                _fadeA = 1f;
                if (_fade != null) { _fade.color = new Color(0, 0, 0, 1f); _fade.raycastTarget = true; }
                FadeTo(0f, 0.35f, null);
                _handoverReturnPage = null;
                _clientFlowActive = false;
                _returnAfterChosen = false;
                _cancelHandover = false;
                _handoverPending = false;
                _clientFlowReturnAt = 0f;
                _clientFlowOpenedAt = 0f;
                _returnPending = false;
                Log.Info("从原版角色选择界面返回 CSTCU：" + target);
            }
            catch (Exception e) { _returnPending = false; Log.Error("返回 CS2 菜单失败", e); }
        }

        /// <summary>联机选角流程：客机连接成功自动渐隐到角色页；房主/客机从本模组进入角色页选完后渐隐回原页面；
        /// 客机选完自动准备。点返回则回到原页面，客机不会立刻又自动弹出。</summary>
        private void UpdateClientFlow()
        {
            // 官方版：没有修饰版的客机自动选角/Stock/待准入/选完自动回 CSTCU 流程。
            // 官方版由主机点击开始开启 CharacterSelectWait 准备阶段，双方在原版角色页点“准备”；全部就绪后自动进图。
            // 这里只做一件事：官方准备阶段开始时，如果我们的界面还盖着，自动渐隐交还原版角色页（准备界面）。
            if (!TogetherApi.Coop)
            {
                _clientFlowActive = false;
                _returnAfterChosen = false;
                _clientFlowReturnAt = 0f;
                bool waiting = TogetherApi.OfficialWait;
                if (!waiting) _officialGateDismissed = false;
                if (waiting && !_officialGateDismissed && !_handedOver && !_handoverPending && !_modUiDisabled && !TogetherApi.InWorld && !_uiToggleBusy)
                {
                    Log.Info("官方版：主办方已开启准备阶段（CharacterSelectWait.Waiting），自动渐隐到原版角色选择/准备界面。");
                    HandOverToOriginal(_curId);
                }
                return;
            }
            // 主机开服后 Together 会自动打开原生 Stock 角色页；主机仍停留在 CSTCU 联机页时
            // 立即关闭该自动角色页和 RunSettings，避免音乐盒误以为进入选角界面而播放 ChoosePart。
            if (TogetherApi.Coop && TogetherApi.NetRunning && TogetherApi.NetServer && !TogetherApi.InWorld && !_modUiDisabled && !_handedOver && !_handoverPending && !_clientFlowActive && !_togetherOpen)
            {
                if (TogetherApi.StockCharacterShown || TogetherApi.StockCharacterVisible) TogetherApi.DismissCharacterPanel();
                GameBridge.HideRunSettingsScreen();
            }
            bool client = TogetherApi.ClientConnected;
            // 客机必须真正连上才进入联机选角流程；正在连接/连接失败时不要自动打开角色页。
            bool lobby = TogetherApi.NetRunning && !TogetherApi.Dedicated && (client || TogetherApi.NetServer);
            if (!lobby)
            {
                bool wasFlow = _clientFlowActive || _returnAfterChosen;
                _clientFlowActive = false;
                _clientFlowDismissed = false;
                _returnAfterChosen = false;
                _clientFlowReturnAt = 0f;
                _clientFlowOpenedAt = 0f;
                _nextClientPanelEnsure = 0f; _nextClientBackHook = 0f;
                _chosenCovered = false;
                // 在角色页期间掉线/被踢/关服：也要渐隐回我们的界面，不能把 CSTCU 界面留在隐藏状态。
                if (wasFlow && !_returnPending && (_handedOver || _handoverPending))
                    ReturnFromOriginal(_handoverReturnPage);
                return;
            }
            bool chosen = TogetherApi.LocalPlayerChosen;
            if (chosen) _clientFlowDismissed = false;

            if (!_handedOver)
            {
                if (client && !chosen && !TogetherApi.InWorld && !_clientFlowDismissed && !_clientFlowActive && !_handoverPending && !_uiToggleBusy)
                {
                    _clientFlowActive = true;
                    _clientFlowOpenedAt = Time.unscaledTime;
                    _clientFlowReturnAt = 0f;
                    _nextClientPanelEnsure = 0f; _nextClientBackHook = 0f;
                    Log.Info("检测到客机已连接且尚未确认角色" + (TogetherApi.ClientNeedsConfirm ? "（待确认）" : "") + "：自动渐隐到角色选择页。");
                    HandOverToOriginal(_curId);
                    return;
                }
                // 回到 CSTCU 后，如果客机角色已选好但还没准备，自动准备一次（房主即可开始）；已准备则不再调用。
                if (client && chosen && !TogetherApi.LocalPlayerReady && !_handoverPending && Time.unscaledTime >= _clientAutoReadyAt)
                {
                    _clientAutoReadyAt = Time.unscaledTime + .8f;
                    TogetherApi.EnsureClientReady();
                }
            }
            else if (_clientFlowActive || _returnAfterChosen)
            {
                if (chosen)
                {
                    // 选角一确认就进入“拦截误开始”窗口，覆盖我们渐隐返回期间及返回后的短暂时间。
                    _suppressStartUntil = Mathf.Max(_suppressStartUntil, Time.unscaledTime + 1.5f);
                    // Together 的 ConfirmPanel 会在下一帧执行 StockCharacterSelectUI.Hide() + UIMainMenu.OpenConnectedRoom()，
                    // 若不处理，会先露出约 0.4 秒的原版联机房间界面再被我们淡回。这里立即黑幕遮住并持续关闭原版房间菜单。
                    if (!_chosenCovered)
                    {
                        _chosenCovered = true;
                        _closeTogetherUntil = Time.unscaledTime + 2.5f;
                        CoverOriginalWithBlack();
                        GameBridge.CloseTogetherMenu();
                        Log.Info("选角已确认：立即黑幕遮罩并拦截 Together 原版联机界面（防闪现），准备返回 CSTCU。");
                    }
                    if (TogetherApi.TogetherMenuOpen) GameBridge.CloseTogetherMenu();
                    // 如果期间已经开始进图（房主点了开始/大逃杀自动开局），不要把人从加载中拽回来。
                    if (!GameBridge.MenuReady || TogetherApi.InWorld)
                    {
                        _clientFlowActive = false;
                        _returnAfterChosen = false;
                        _clientFlowReturnAt = 0f;
                        return;
                    }
                    if (_clientFlowReturnAt <= 0f) _clientFlowReturnAt = Time.unscaledTime + (client ? .16f : .06f);
                    else if (Time.unscaledTime >= _clientFlowReturnAt)
                    {
                        _clientFlowReturnAt = 0f;
                        _clientFlowActive = false;
                        _returnAfterChosen = false;
                        Log.Info((client ? "客机" : "房主") + "已选好角色：渐隐回 CSTCU 页面。");
                        ReturnFromOriginal(_handoverReturnPage);
                    }
                }
                else
                {
                    float elapsed = Time.unscaledTime - _clientFlowOpenedAt;
                    // 客机/房主在角色页期间：持续确保 Together 的 StockCharacterSelectUI 真正接管角色页，
                    // 并反复把“返回”接到我们的返回逻辑（防止 Together 后打开的 Show 把返回按钮改回 DismissAndReturnToRoom）。
                    if (!_returnPending && elapsed > .10f && !TogetherApi.TogetherMenuOpen)
                    {
                        if (Time.unscaledTime >= _nextClientPanelEnsure)
                        {
                            _nextClientPanelEnsure = Time.unscaledTime + .35f;
                            if (!TogetherApi.StockCharacterShown) TogetherApi.EnsureCharPanel();
                        }
                        if ((TogetherApi.StockCharacterShown || TogetherApi.StockCharacterVisible) && Time.unscaledTime >= _nextClientBackHook)
                        {
                            _nextClientBackHook = Time.unscaledTime + .25f;
                            GameBridge.HookCharacterSelectBack();
                        }
                    }
                    // 点“返回”或关闭角色页：Together 会打开房间菜单/隐藏角色页；此时也回 CSTCU，并记住这次是主动取消。
                    bool dismissed = TogetherApi.TogetherMenuOpen || (elapsed > 2.5f && !TogetherApi.StockCharacterShown);
                    if (dismissed)
                    {
                        _clientFlowReturnAt = 0f;
                        _clientFlowActive = false;
                        _returnAfterChosen = false;
                        _clientFlowDismissed = client;
                        Log.Info((client ? "客机" : "房主") + "取消/关闭角色选择页：渐隐回 CSTCU 页面。");
                        ReturnFromOriginal(_handoverReturnPage);
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // 淡化
            _fadeA = Mathf.MoveTowards(_fadeA, _fadeTarget, dt * _fadeSpeed);
            if (_fade != null)
            {
                _fade.color = new Color(0, 0, 0, _fadeA);
                _fade.raycastTarget = _fadeA > 0.2f;
            }
            if (_fadeDoneArmed && Mathf.Abs(_fadeA - _fadeTarget) < 0.001f)
            {
                _fadeDoneArmed = false;
                Action a = _fadeDone; _fadeDone = null;
                if (a != null) a();
            }
            // 选角确认/返回后的短暂窗口内，Together 的延迟动作可能再打开原版联机房间界面；持续关掉，防闪现。
            if (_closeTogetherUntil > 0f)
            {
                if (Time.unscaledTime < _closeTogetherUntil)
                {
                    if (TogetherApi.TogetherMenuOpen) GameBridge.CloseTogetherMenu();
                }
                else _closeTogetherUntil = 0f;
            }
            // 官方版：UIMainMenu 是官方 IMGUI 的联机菜单（左/右叠层）；本模组界面接管时保持关闭，避免它盖在 CSTCU 上。
            // 官方聊天窗口由 Chat 单独绘制，不受影响（位置/开关遵循官方聊天设置）。
            if (!TogetherApi.Coop && !_modUiDisabled && !_togetherOpen && _fadeA < .2f && TogetherApi.TogetherMenuOpen)
                GameBridge.CloseTogetherMenu();
            // 已关闭 CS2 界面（切到原版）：本模组只保留黑幕/恢复条；按 F9 或点恢复条可渐显切回。
            if (_modUiDisabled)
            {
                // 用 Ctrl+F9 而不是单独 F9：其他模组（如 MEDICAL HUD）已经占用了 F9。
                if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.F9))
                    Cs2UiPlugin.SetCs2UiEnabled(true);
                return;
            }
            // 防御：任何路径把原版“新手教程提示”打开时，都不允许它把界面切回原版；交给 CSTCU 自己处理。
            GameBridge.SuppressNativeTutorialWarning();
            // 客户端连接/选角色流程：连接成功自动渐隐到角色页；选完或返回后渐隐回我们的页面。
            UpdateClientFlow();
            // 已交还原版角色选择页：本模组只剩透明遮罩，不参与页面/输入逻辑；等待原版“返回”或选完触发恢复。
            if (_handedOver) return;

            // 原版背景的鼠标视差（两段阻尼 + Perlin 漂移）
            float sf = Canvas != null ? Mathf.Max(0.0001f, Canvas.scaleFactor) : 1f;
            Vector2 mouse = new Vector2((Input.mousePosition.x - Screen.width * 0.5f) / sf,
                                        (Input.mousePosition.y - Screen.height * 0.5f) / sf);
            mouse = Vector2.ClampMagnitude(mouse * 0.25f, 225f) * -1f;
            _paraFirst = Vector2.Lerp(_paraFirst, mouse, dt * 3f);
            _paraLast = Vector2.Lerp(_paraLast, _paraFirst, dt * 2.9f);
            if (_backdrop != null)
            {
                _backdrop.rectTransform.anchoredPosition = _backdropBase + Parallax(0.105f);
                if (_backdrop.texture != null) LobbyArt.Cover(_backdrop);
            }

            UpdateTogether(dt);
            if (_togetherOpen) return;

            // 页面切换过渡
            if (_pendingPage != null)
            {
                _switchT += dt / SwitchDur;
                float a = _exitAlpha * Mathf.Clamp01(1f - _switchT);
                if (_cur != null) _cur.Group.alpha = a;
                if (_switchT >= 1f)
                {
                    string target = _pendingPage;
                    _pendingPage = null;
                    SwitchNow(target);
                    _cur.Group.alpha = 0f;
                    _pageInT = 0f;
                }
            }
            else if (_cur != null)
            {
                _pageInT = Mathf.MoveTowards(_pageInT, 1f, dt / 0.22f);
                _cur.Group.alpha = Mathf.SmoothStep(0f, 1f, _pageInT);
                _cur.Rect.anchoredPosition = new Vector2((_curId == PageHome ? -14f : 24f) * (1f - _cur.Group.alpha),0f);
                _cur.Tick();
            }

            UpdateTabs(dt);
            // 音乐盒模组可能比本模组晚加载/设置名不同：定期刷新页签可用状态，避免顶部“音乐盒装备”永久置灰。
            if (Time.unscaledTime >= _nextTabRefresh)
            {
                _nextTabRefresh = Time.unscaledTime + .8f;
                RefreshTabStates();
            }
            if (_rail != null) _rail.Tick(dt);
            UpdateTooltip(dt);
            UpdateStatus();

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                PageStore ps = null;
                try { PageBase pb; if (_pages.TryGetValue(PageStore, out pb)) ps = pb as PageStore; } catch { }
                // 弹层可能刚被输入框失焦/保存关闭；同一 Esc 不再继续触发“回首页”。
                if (ps != null && Time.unscaledTime - ps.ModalClosedAt < .35f) return;
                if (ps != null && ps.CloseModalIfOpen()) return;
                if (_quitDialog != null) CloseQuitDialog();
                else if (_appearanceDialog != null) CloseAppearanceDialog();
                else if (_pendingPage != null) ShowPage(PageHome);
                else if (_rail != null && _rail.Dismiss()) return;
                else if (_curId != PageHome) ShowPage(PageHome);
                else ShowQuitDialog();
            }

        }
        private float _pageInT = 1f;

        private void UpdateTabs(float dt)
        {
            Tab focus = null;
            foreach (Tab item in _tabs) if (item.selected) focus = item;
            foreach (Tab item in _tabs) if (item.enabled && item.fx.hovered) focus = item;
            float blend = 1f-Mathf.Exp(-20f*dt);
            if (focus != null) {
                RectTransform r=(RectTransform)focus.btn.transform;
                RectTransform f=_slider.rectTransform;
                float t=_slider.color.a<.002f ? 1f : blend;
                f.anchoredPosition = Vector2.Lerp(f.anchoredPosition,new Vector2(r.anchoredPosition.x,0f),t);
                f.sizeDelta = Vector2.Lerp(f.sizeDelta,r.sizeDelta,t);
            }
            _slider.color=Color.Lerp(_slider.color,Theme.C(0x7f9cb5,focus==null?0f:.22f),blend);
            for (int i = 0; i < _tabs.Count; i++)
            {
                Tab t = _tabs[i];
                float target = t.selected ? 1f : (t.fx.hovered && t.enabled ? 0.55f : 0f);
                t.hoverT = Mathf.MoveTowards(t.hoverT, target, dt * 7f);
                float h = Mathf.SmoothStep(0f, 1f, t.hoverT);
                int baseCol = t.selected ? Theme.Text : (t.enabled ? 0xd3dbe5 : 0x83909d);
                int hoverCol = t.selected ? Theme.Text : (t.enabled ? Theme.Text : Theme.TextDis);
                t.text.color = Color.Lerp(Theme.C(baseCol), Theme.C(hoverCol), h);
                // 悬停用白色底板高亮；不再放大文字。
                float plateA = t.selected ? 0f : (t.fx.pressed ? 0.22f : 0.14f) * h;
                t.plate.color = new Color(1f, 1f, 1f, plateA);
                t.text.rectTransform.localScale = Vector3.one;
                // 底部指示条：选中/悬停都用白色
                Color ind = t.selected ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.85f * h);
                t.indicator.color = ind;
                float w = t.textW + (t.selected ? 26f : 10f);
                Vector2 sz = t.indicator.rectTransform.sizeDelta; sz.x = Mathf.Lerp(sz.x, w, 1f - Mathf.Exp(-14f * dt));
                t.indicator.rectTransform.sizeDelta = sz;
            }
        }

        private float _statusT;
        private float _nextTabRefresh;
        private bool _clientAttemptActive;
        private float _clientAttemptAt;
        private string _clientAttemptTarget = "";
        private void UpdateStatus()
        {
            _statusT -= Time.unscaledDeltaTime;
            if (_statusT > 0f) return;
            _statusT = 0.5f;
            GameBridge.TogetherInfo tg = GameBridge.Together();
            string s;
            if (tg.installed && tg.running)
                s = I18n.IsZh
                    ? (tg.isServer ? "主机" : "客户端") + " · " + tg.players.Count.ToString() + " 人"
                    : (tg.isServer ? "HOST" : "CLIENT") + " · " + tg.players.Count.ToString() + "P";
            else
                s = I18n.T("home.solo");
            s += "   v" + Application.version;
            if (_statusText != null) _statusText.text = s;

            // 客机连接诊断：记录目标与失败，附上 UDP/FRP 提示（Together 直连是 LiteNetLib UDP，TCP 隧道无效）。
            try
            {
                bool attempting = TogetherApi.NetRunning && TogetherApi.NetClient && !TogetherApi.NetConnected;
                bool connected = TogetherApi.ClientConnected;
                if (attempting && !_clientAttemptActive)
                {
                    _clientAttemptActive = true;
                    _clientAttemptAt = Time.unscaledTime;
                    _clientAttemptTarget = TogetherApi.IpPort;
                    Log.Info("客机连接中：目标 " + _clientAttemptTarget + "（Together 直连为 UDP；FRP/端口映射必须是 UDP 转发）");
                }
                else if (_clientAttemptActive && !attempting)
                {
                    float dur = Time.unscaledTime - _clientAttemptAt;
                    if (connected)
                        Log.Info("客机连接成功：目标 " + _clientAttemptTarget);
                    else if (TogetherApi.LastDisconnectWasUser)
                        Log.Info("客机已取消连接：目标 " + _clientAttemptTarget + "（耗时 " + dur.ToString("0.0") + "s）");
                    else
                        Log.Info("客机连接失败/已断开：目标 " + _clientAttemptTarget + "（耗时 " + dur.ToString("0.0") + "s）；Together 直连为 UDP，请检查 FRP 是否 UDP 转发、主机是否已启动主机、主机防火墙 UDP 7790");
                    _clientAttemptActive = false;
                }
            }
            catch { }
        }

        public void RefreshLanguageDependent()
        {
            I18n.ResetCache();
            RefreshTabStates();
        }

        /// <summary>官方版 IMGUI 叠层（左侧玩家/联机面板）是否应在本模组界面接管时隐藏。
        /// 手动切回原版、更新弹窗或菜单已销毁（世界内）时放行。</summary>
        /// <summary>修饰版原生主菜单/联机设置是否应隐藏：CSTCU 菜单接管中、角色页交还期间，或更新弹窗覆盖期间。</summary>
        /// <summary>主机在 CSTCU 联机页启动服务器后，Together 自动弹出的 Stock 角色页应被拦截；只有用户主动点开始/选角进入交接时才放行。</summary>
        public static bool ShouldBlockAutoHostCharacterPanel
        {
            get
            {
                try
                {
                    MenuRoot m = Instance;
                    return m != null && !m._modUiDisabled && !m._handedOver && !m._handoverPending && !m._clientFlowActive && !m._togetherOpen
                        && TogetherApi.Coop && TogetherApi.NetRunning && TogetherApi.NetServer && !TogetherApi.InWorld;
                }
                catch { return false; }
            }
        }

        public static bool ShouldHideTogetherChrome
        {
            get
            {
                try
                {
                    if (UpdateOverlayActive) return true;
                    MenuRoot m = Instance;
                    return m != null && !m._modUiDisabled && !m._togetherOpen && !m._handedOver;
                }
                catch { return false; }
            }
        }

        public static bool ShouldHideOfficialOverlay
        {
            get
            {
                try
                {
                    MenuRoot m = Instance;
                    return m != null && !m._modUiDisabled && !m._togetherOpen;
                }
                catch { return false; }
            }
        }

        internal bool Modal { get { return _quitDialog != null || _appearanceDialog != null || _fadeA > .2f || _togetherOpen; } }
        internal void SetBackdrop(int map) { _backdrop.texture = Art.Get("cavefar"); }

        /// <summary>复刻原版 MenuParallax：两段阻尼跟随鼠标 + 缓慢 Perlin 漂移，各层乘不同系数。</summary>
        internal Vector2 Parallax(float scale)
        {
            Vector2 drift = new Vector2(Mathf.PerlinNoise(Time.unscaledTime * 0.25f, 0f) - 0.5f,
                                        Mathf.PerlinNoise(0f, Time.unscaledTime * 0.25f) - 0.5f) * 200f;
            return (_paraLast + drift) * scale;
        }
        private void OnDestroy() { UpdateOverlayActive = false; Art.Dispose(); if (Instance == this) Instance = null; }
    }
}
