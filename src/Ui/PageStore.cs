using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>商城：Nexus Mods 上未知伤亡（scavprototype）模组。
    /// 统一版式：页头（标题 + 热门/最新/收藏 + 状态/刷新/API 设置）；列表行只保留名称/元信息/摘要/安装按钮/星标；
    /// 详情页：返回、标题、元信息、更新提示、统一操作栏、文件、说明；API Key 与本地安装说明收进“API 设置”面板，避免按钮和文字互相抢位置。</summary>
    public class PageStore : PageBase
    {
        public override string Id { get { return MenuRoot.PageStore; } }

        private const int TabHot = 0, TabLatest = 1, TabFav = 2;
        private const int TabSearch = 3;
        private RectTransform _searchBar;
        private InputField _searchField;
        private string _query = "";
        private int _tab = TabHot;

        private readonly object _uiLock = new object();
        private const int PageSize = 10;
        private readonly List<NexusModInfo> _mods = new List<NexusModInfo>();
        private bool _loading;
        private string _error = "";
        private bool _dirty = true;
        private int _loadSeq;
        private int _listTotal, _listOffset;
        private bool _listHasMore, _loadingMore;
        private string _loadMoreError = "";

        private bool _inDetail;
        private int _detailId;
        private string _detailBackPage = "";
        private NexusModInfo _detail;
        private readonly List<NexusFileInfo> _files = new List<NexusFileInfo>();
        private bool _detailLoading;
        private string _detailError = "";
        private string _detailMsg = "";
        private int _detailSeq;

        private RectTransform _viewport, _content;
        private WheelScroller _scroller;
        private Button _backBtn;
        private GameObject _tabsRoot;
        private Text _apiStatus, _jobsText;
        private Image _jobsBg, _jobsProgBg, _jobsProgFill;
        private Button _jobsClose;
        private GameObject _keyDim, _keyPanel;
        private InputField _keyInput;
        private Text _keyStatus;
        private string _lastJobsSig = "";
        private float _pendingRebuildAt;
        private bool _built;

        private static readonly int ColText = 0xe8f1fa, ColDim = 0x8fa6ba, ColAccent = 0x6cc4ff, ColLine = 0x2b3d4c;

        protected override void Build()
        {
            // 与联机页完全相同的二级横向菜单：整条深蓝底板 + 居中页签（选中蓝灰底板/白字），不再重复显示“商城”页标题。
            TabStrip.Backdrop(Root, 2, 64f, 54f);
            RebuildTabs();

            // 详情页：二级菜单左侧显示“返回”（与联机页二级菜单同一底板/同一行高）
            Button back = Ui.Area(Root, "BackToStoreList");
            RectTransform brt = back.GetComponent<RectTransform>();
            brt.anchorMin = Ui.TL; brt.anchorMax = Ui.TL; brt.pivot = Ui.TL;
            brt.anchoredPosition = new Vector2(56f, -64f); brt.sizeDelta = new Vector2(104f, 54f);
            Image bpl = Ui.Rounded(brt, "Plate", 0xdfeeff, 0f, 2); Ui.Fill(bpl.rectTransform, 0f, 6f, 0f, 0f);
            Text bt = Ui.Txt(brt, "T", I18n.IsZh ? "返回" : "Back", 18, 0xe8f1fa, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(bt.rectTransform, 0f, 0f, 0f, 2f);
            Image bind = Ui.Img(brt, "Ind", 0xbfe6ff, .9f);
            Ui.Place(bind.rectTransform, Ui.BC, Ui.BC, 0f, 0f, 60f, 2.5f);
            HoverFx bfx = back.GetComponent<HoverFx>();
            bfx.autoTint = false;
            bfx.onEnter = delegate { bpl.color = new Color(1f, 1f, 1f, .10f); };
            bfx.onExit = delegate { bpl.color = new Color(1f, 1f, 1f, 0f); };
            bfx.onClick = delegate { BackFromDetail(); };
            _backBtn = back;
            _backBtn.gameObject.SetActive(false);

            _apiStatus = Ui.Txt(Root, "ApiStatus", "", 15, 0xb7cde0, TextAnchor.MiddleRight);
            Ui.Place(_apiStatus.rectTransform, Ui.TR, Ui.TR, -392f, -74f, 250f, 34f);
            _apiStatus.raycastTarget = false;
            Button refreshBtn = Btn(Root, "Refresh", I18n.IsZh ? "刷新" : "Refresh", -276f, 0f, 108f, 34f, 0x1b3a52, 0x28536f, 0x132b3d, 0xdfeaf5, delegate
            {
                NexusStore.ClearFinishedJobs();
                _lastJobsSig = "";
                _detailMsg = "";
                if (_inDetail) StartDetail(_detailId); else LoadTab();
            }, 15, true);
            RectTransform refreshRt = refreshBtn.GetComponent<RectTransform>();
            refreshRt.anchorMin = Ui.TR; refreshRt.anchorMax = Ui.TR; refreshRt.pivot = Ui.TR;
            refreshRt.anchoredPosition = new Vector2(-276f, -74f); refreshRt.sizeDelta = new Vector2(108f, 34f);
            Button apiBtn = Btn(Root, "ApiSettings", I18n.IsZh ? "API 设置" : "API Settings", -120f, 0f, 144f, 34f, 0x1b3a52, 0x28536f, 0x132b3d, 0xdfeaf5, delegate { ShowKeyPanel(true); }, 15, true);
            RectTransform apiRt = apiBtn.GetComponent<RectTransform>();
            apiRt.anchorMin = Ui.TR; apiRt.anchorMax = Ui.TR; apiRt.pivot = Ui.TR;
            apiRt.anchoredPosition = new Vector2(-120f, -74f); apiRt.sizeDelta = new Vector2(144f, 34f);

            _viewport = Ui.Node(Root, "Viewport");
            _viewport.anchorMin = new Vector2(0.5f, 0f); _viewport.anchorMax = new Vector2(0.5f, 1f); _viewport.pivot = new Vector2(0.5f, 0.5f);
            // 向下延伸到页面底部（只留 34 的安全边），不再在列表下方留 130 的空白；任务条出现时会盖住最底部。
            _viewport.anchoredPosition = new Vector2(-30f, -58f);
            _viewport.sizeDelta = new Vector2(1740f, -184f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = _viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0f); hit.raycastTarget = true;
            _scroller = _viewport.gameObject.AddComponent<WheelScroller>();
            _scroller.viewport = _viewport;
            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero; _content.sizeDelta = new Vector2(0f, 100f);
            _scroller.content = _content;

            // 页底下载/安装进度条（仅在有任务时显示；宽度与内容列对齐 60..1800）
            _jobsBg = Ui.Rounded(Root, "JobsBg", 0x101c26, .98f, 4);
            Ui.Place(_jobsBg.rectTransform, Ui.BL, Ui.BL, 60f, 26f, 1740f, 44f);
            Image jline = Ui.Img(_jobsBg.transform, "Top", 0x2b6f9e, .8f);
            Ui.Place(jline.rectTransform, Ui.TC, Ui.TC, 0f, 22f, 1740f, 1.5f);
            _jobsText = Ui.Txt(_jobsBg.transform, "T", "", 14, 0xcfe3f5, TextAnchor.MiddleLeft);
            Ui.Fill(_jobsText.rectTransform, 14f, 0f, 76f, 0f);
            _jobsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _jobsText.verticalOverflow = VerticalWrapMode.Truncate;
            _jobsText.raycastTarget = false;
            _jobsProgBg = Ui.Img(_jobsBg.transform, "ProgBg", 0x22384a, 1f);
            _jobsProgBg.rectTransform.anchorMin = new Vector2(0f, 0f); _jobsProgBg.rectTransform.anchorMax = new Vector2(1f, 0f); _jobsProgBg.rectTransform.pivot = new Vector2(.5f, 0f);
            _jobsProgBg.rectTransform.anchoredPosition = new Vector2(0f, 0f); _jobsProgBg.rectTransform.sizeDelta = new Vector2(0f, 3f);
            _jobsProgFill = Ui.Img(_jobsBg.transform, "ProgFill", 0x5cb8e8, .95f);
            _jobsProgFill.rectTransform.anchorMin = new Vector2(0f, 0f); _jobsProgFill.rectTransform.anchorMax = new Vector2(0f, 0f); _jobsProgFill.rectTransform.pivot = new Vector2(0f, 0f);
            _jobsProgFill.rectTransform.anchoredPosition = new Vector2(0f, 0f); _jobsProgFill.rectTransform.sizeDelta = new Vector2(0f, 3f);
            _jobsClose = Btn(_jobsBg.transform, "JobsClose", I18n.IsZh ? "关闭" : "Close", -10f, 0f, 58f, 26f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
            {
                NexusStore.ClearFinishedJobs();
                if (_jobsClose != null) _jobsClose.gameObject.SetActive(false);
                if (_jobsBg != null) _jobsBg.gameObject.SetActive(false);
                _lastJobsSig = "";
            }, 13, true);
            _jobsClose.gameObject.SetActive(false);
            _jobsProgBg.gameObject.SetActive(false);
            _jobsProgFill.gameObject.SetActive(false);
            _jobsBg.gameObject.SetActive(false);

            _searchBar = Ui.Node(Root, "SearchBar");
            Ui.Place(_searchBar, Ui.TC, Ui.TC, -30f, -132f, 820f, 42f);
            Image searchBg = Ui.Rounded(_searchBar, "Field", 0x13283a, .99f, 4);
            Ui.Fill(searchBg.rectTransform, 0f, 0f, 132f, 0f);
            searchBg.raycastTarget = true;
            Text value = Ui.Txt(searchBg.transform, "Value", "", 18, ColText, TextAnchor.MiddleLeft);
            Ui.Fill(value.rectTransform, 14f, 0f, 14f, 0f); value.supportRichText = false;
            Text hint = Ui.Txt(searchBg.transform, "Hint", I18n.IsZh ? "输入模组名称" : "Mod name", 17, ColDim, TextAnchor.MiddleLeft);
            Ui.Fill(hint.rectTransform, 14f, 0f, 14f, 0f);
            _searchField = searchBg.gameObject.AddComponent<InputField>();
            _searchField.targetGraphic = searchBg; _searchField.textComponent = value; _searchField.placeholder = hint;
            _searchField.characterLimit = 100; _searchField.lineType = InputField.LineType.SingleLine;
            _searchField.onEndEdit.AddListener(delegate(string text) {
                if (!_searchField.wasCanceled && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) SubmitSearch();
            });
            Btn(_searchBar, "Submit", I18n.IsZh ? "搜索" : "Search", 700f, 0f, 120f, 42f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, SubmitSearch, 17);
            _searchBar.gameObject.SetActive(false);
            BuildKeyPanel();
            _built = true;
            UpdateHeader();
        }

        private void BuildKeyPanel()
        {
            _keyDim = Ui.Area(Root, "KeyDim").gameObject;
            RectTransform dr = _keyDim.GetComponent<RectTransform>();
            Ui.Fill(dr, 0f, 0f, 0f, 0f);
            Image dimg = Ui.Img(_keyDim.transform, "Dim", 0x02070c, .62f);
            Ui.Fill(dimg.rectTransform);
            HoverFx dfx = _keyDim.GetComponent<HoverFx>();
            dfx.autoTint = false;
            dfx.whiteHover = false; // 关键：否则鼠标在弹层上时会给整屏+面板叠一层白，导致发灰、低对比
            dfx.onClick = delegate { ShowKeyPanel(false); };
            _keyDim.transform.SetAsLastSibling();

            RectTransform panel = Ui.Node(_keyDim.transform, "Panel");
            panel.anchorMin = new Vector2(.5f, .5f); panel.anchorMax = new Vector2(.5f, .5f); panel.pivot = new Vector2(.5f, .5f);
            panel.anchoredPosition = new Vector2(0f, 20f); panel.sizeDelta = new Vector2(700f, 456f);
            Image pbg = Ui.Rounded(panel, "Bg", 0x101c26, .99f, 6); Ui.Fill(pbg.rectTransform);
            // 面板主体拦截点击（避免点空白关闭面板）
            Image pblock = Ui.Img(panel, "Block", 0x101c26, 0f);
            Ui.Fill(pblock.rectTransform);
            pblock.raycastTarget = true;
            pblock.transform.SetAsFirstSibling();
            Button pbtn = panel.gameObject.AddComponent<Button>();
            pbtn.transition = Selectable.Transition.None;
            pbtn.targetGraphic = pblock;
            Image pl = Ui.Img(panel, "Top", 0x5ca8d8, .9f);
            Ui.Place(pl.rectTransform, Ui.TC, Ui.TC, 0f, 226f, 700f, 2f);
            _keyPanel = panel.gameObject;
            _keyPanel.transform.SetAsLastSibling();

            Text t = Ui.Txt(panel, "Title", "Nexus API Key", 26, ColText, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(t.rectTransform, Ui.TL, Ui.TL, 34f, -28f, 500f, 38f);
            Button closeBtn = Btn(panel, "Close", I18n.IsZh ? "关闭" : "Close", -28f, 0f, 76f, 32f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { ShowKeyPanel(false); }, 14, true);
            RectTransform crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = Ui.TR; crt.anchorMax = Ui.TR; crt.pivot = Ui.TR;
            crt.anchoredPosition = new Vector2(-28f, -32f); crt.sizeDelta = new Vector2(76f, 32f);

            Text d = Ui.Txt(panel, "Desc", I18n.IsZh
                ? "通过 Nexus Mods 官方 API 读取未知伤亡（scavprototype）的模组列表、详情与文件。"
                : "Reads Casualties: Unknown (scavprototype) mods, details and files via the official Nexus Mods API.", 15, ColDim, TextAnchor.UpperLeft);
            Ui.Place(d.rectTransform, Ui.TL, Ui.TL, 34f, -76f, 620f, 48f);
            Ui.Wrap(d);
            d.raycastTarget = false;

            Text kl = Ui.Txt(panel, "KeyLabel", "API Key", 15, ColDim, TextAnchor.MiddleLeft);
            Ui.Place(kl.rectTransform, Ui.TL, Ui.TL, 34f, -136f, 100f, 24f);
            _keyInput = MakeInput(panel, "KeyInput", 34f, 164f, 430f, 40f, NexusStore.ApiKey, 200, delegate(string v) { SaveKey(); });
            Btn(panel, "SaveKey", I18n.IsZh ? "保存" : "Save", 476f, 164f, 78f, 40f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate { SaveKey(); }, 16);
            _keyStatus = Ui.Txt(panel, "KeyStatus", "", 14, ColDim, TextAnchor.MiddleLeft);
            Ui.Place(_keyStatus.rectTransform, Ui.TL, Ui.TL, 34f, -212f, 620f, 24f);
            _keyStatus.raycastTarget = false;

            Btn(panel, "OpenApi", I18n.IsZh ? "获取 API Key" : "Get API key", 34f, 248f, 150f, 34f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { OpenUrl("https://www.nexusmods.com/users/myaccount?tab=api"); }, 14);
            Btn(panel, "OpenMods", I18n.IsZh ? "Nexus 模组页" : "Nexus mods", 194f, 248f, 180f, 34f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { OpenUrl("https://www.nexusmods.com/" + NexusStore.GameDomain + "/mods/"); }, 14);

            Text path = Ui.Txt(panel, "Path", NexusStore.DownloadsDir, 11, ColText, TextAnchor.MiddleLeft);
            Ui.Place(path.rectTransform, Ui.TL, Ui.TL, 34f, -300f, 632f, 32f);
            path.horizontalOverflow = HorizontalWrapMode.Wrap;
            path.verticalOverflow = VerticalWrapMode.Truncate;
            path.raycastTarget = false;
            Btn(panel, "CopyPath", I18n.IsZh ? "复制路径" : "Copy path", 34f, 342f, 90f, 30f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
            {
                try { GUIUtility.systemCopyBuffer = NexusStore.DownloadsDir; } catch { }
            }, 13);
            Btn(panel, "OpenDir", I18n.IsZh ? "打开目录" : "Open folder", 134f, 342f, 90f, 30f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
            {
                try { System.IO.Directory.CreateDirectory(NexusStore.DownloadsDir); Application.OpenURL("file:///" + NexusStore.DownloadsDir.Replace("\\", "/")); } catch { }
            }, 13);

            _keyDim.SetActive(false);
        }

        private void SaveKey()
        {
            if (_keyDim == null || !_keyDim.activeSelf || _keyInput == null) return;
            string v = (_keyInput.text ?? "").Trim();
            try
            {
                if (Cs2UiPlugin.NexusApiKey != null)
                {
                    Cs2UiPlugin.NexusApiKey.Value = v;
                    Cs2UiPlugin.NexusApiKey.ConfigFile.Save();
                }
            }
            catch (Exception e) { Log.Warn("保存 Nexus API Key 失败：" + e.Message); }
            ShowKeyPanel(false);
            UpdateHeader();
            if (_inDetail) StartDetail(_detailId); else LoadTab();
        }

        /// <summary>Esc 关闭 API 设置弹层（由 MenuRoot 统一处理，避免直接回首页）。</summary>
        public float ModalClosedAt { get; private set; }

        public bool CloseModalIfOpen()
        {
            if (_keyDim != null && _keyDim.activeSelf) { ShowKeyPanel(false); return true; }
            return false;
        }

        /// <summary>重建二级横向菜单（TabStrip 的选中态在创建时写死，切换后需重建才能高亮正确页签）。</summary>
        private void RebuildTabs()
        {
            if (_tabsRoot != null) { try { Ui.Destroy(_tabsRoot); } catch { } _tabsRoot = null; }
            string[] names = { I18n.IsZh ? "热门" : "Popular", I18n.IsZh ? "最新" : "Latest", I18n.IsZh ? "收藏" : "Favorites", I18n.IsZh ? "搜索" : "Search" };
            TabStrip tabs = TabStrip.Create(Root, names, _tab, true, -64f, delegate(int idx) { SwitchTab(idx); });
            _tabsRoot = tabs != null && tabs.Root != null ? tabs.Root.gameObject : null;
            if (_tabsRoot != null) { try { _tabsRoot.transform.SetSiblingIndex(1); } catch { } }
        }

        private void ShowKeyPanel(bool show)
        {
            if (_keyDim == null) return;
            if (!show && _keyDim.activeSelf) ModalClosedAt = Time.unscaledTime;
            _keyDim.SetActive(show);
            if (show)
            {
                if (_keyInput != null) _keyInput.text = NexusStore.ApiKey;
                if (_keyStatus != null)
                {
                    if (NexusStore.IsCustomApiBase) _keyStatus.text = I18n.IsZh ? "当前使用自定义 API 地址：" + NexusStore.ApiBase : "Using custom API: " + NexusStore.ApiBase;
                    else _keyStatus.text = NexusStore.ApiKey.Length > 0 ? (I18n.IsZh ? "已保存 API Key（官方 API）。" : "API key saved (official API).") : (I18n.IsZh ? "尚未设置 API Key。" : "No API key set.");
                }
                try { if (_keyInput != null) _keyInput.ActivateInputField(); } catch { }
            }
        }

        public override void OnShow()
        {
            NexusStore.ClearFinishedJobs();
            _lastJobsSig = "";
            _detailMsg = "";
            ShowKeyPanel(false);
            if (_inDetail)
            {
                if (_detail == null && !_detailLoading) StartDetail(_detailId);
                else RebuildContent();
            }
            else
            {
                if (_tab == TabFav) LoadFavorites(); else LoadTab();
            }
            UpdateHeader();
        }

        public override void OnHide()
        {
            NexusStore.ClearFinishedJobs();
            ShowKeyPanel(false);
        }

        public void OpenDetail(int modId, string backPage)
        {
            _inDetail = true;
            _detailId = modId;
            _detailBackPage = backPage ?? "";
            _detail = NexusStore.KnownMod(modId);
            _files.Clear();
            _detailError = "";
            _detailMsg = "";
            _detailLoading = false;
            StartDetail(modId);
        }

        private void BackFromDetail()
        {
            _inDetail = false;
            _detail = null;
            _files.Clear();
            _detailLoading = false;
            _detailError = "";
            _detailMsg = "";
            string bp = _detailBackPage;
            _detailBackPage = "";
            UpdateHeader();
            if (!string.IsNullOrEmpty(bp) && bp != MenuRoot.PageStore) { M.ShowPage(bp); return; }
            if (_tab == TabFav) LoadFavorites(); else if (_mods.Count == 0) LoadTab(); else { RebuildContent(); }
        }

        public override void Tick()
        {
            if (!_built) return;
            bool need = false;
            lock (_uiLock) { if (_dirty) { _dirty = false; need = true; } }
            if (need) { UpdateHeader(); RebuildContent(); }

            List<StoreJobView> jobs = NexusStore.JobViews();
            if (jobs.Count == 0)
            {
                if (_jobsBg.gameObject.activeSelf) _jobsBg.gameObject.SetActive(false);
            }
            else
            {
                if (!_jobsBg.gameObject.activeSelf) _jobsBg.gameObject.SetActive(true);
                StringBuilder sb = new StringBuilder();
                string sig = "";
                int shown = 0;
                float activeProg = -1f;
                for (int i = 0; i < jobs.Count && shown < 2; i++)
                {
                    StoreJobView j = jobs[i];
                    if (j == null) continue;
                    if (!j.done && !j.failed && activeProg < 0f) activeProg = Mathf.Clamp01(j.progress);
                    if (shown > 0) sb.Append("\n");
                    int pct = Mathf.RoundToInt(Mathf.Clamp01(j.progress) * 100f);
                    if (j.done) sb.Append(I18n.IsZh ? "[完成] " : "[Done] ").Append(j.modName).Append("  ·  ").Append(j.stage);
                    else if (j.failed) sb.Append(I18n.IsZh ? "[失败] " : "[Failed] ").Append(j.modName).Append("  ·  ").Append(j.error);
                    else sb.Append(j.modName).Append("  ").Append(pct).Append("%  ·  ").Append(j.stage);
                    sig += j.id + ":" + (j.done ? "D" : (j.failed ? "F" : "R")) + ";";
                    shown++;
                }
                if (jobs.Count > 2) sb.Append((I18n.IsZh ? "\n…另有 " : "\n…and ") + (jobs.Count - 2) + (I18n.IsZh ? " 个任务" : " more tasks"));
                _jobsText.text = sb.ToString();
                bool active = activeProg >= 0f;
                if (_jobsProgBg != null) { _jobsProgBg.gameObject.SetActive(active); _jobsProgFill.gameObject.SetActive(active); if (active) _jobsProgFill.rectTransform.sizeDelta = new Vector2(1740f * activeProg, 3f); }
                if (_jobsClose != null) _jobsClose.gameObject.SetActive(!active);
                if (sig != _lastJobsSig)
                {
                    _lastJobsSig = sig;
                    _pendingRebuildAt = Time.unscaledTime + .2f;
                }
            }
            if (_pendingRebuildAt > 0f && Time.unscaledTime >= _pendingRebuildAt)
            {
                _pendingRebuildAt = 0f;
                UpdateHeader();
                RebuildContent();
            }
            // 滚到列表底部附近自动加载下一页（每页 10 条）；失败后改为手动“重试”，避免死循环。
            if (!_inDetail && _tab != TabFav && !_loading && !_loadingMore && _listHasMore && _loadMoreError.Length == 0
                && _mods.Count > 0 && _scroller != null && _content != null
                && (_scroller.maxY <= 1f || (_content.anchoredPosition.y > 4f && _scroller.maxY - _content.anchoredPosition.y <= 48f)))
            {
                LoadMore();
            }
        }

        private void UpdateHeader()
        {
            if (!_built) return;
            if (_apiStatus != null)
            {
                if (NexusStore.IsCustomApiBase) { _apiStatus.text = I18n.IsZh ? "自定义 API" : "Custom API"; _apiStatus.color = Theme.C(0xffc36b); }
                else if (NexusStore.ApiKey.Length > 0) { _apiStatus.text = I18n.IsZh ? "Nexus 已连接" : "Nexus connected"; _apiStatus.color = Theme.C(0x8fd8a8); }
                else { _apiStatus.text = I18n.IsZh ? "未设置 API Key" : "API not set"; _apiStatus.color = Theme.C(0xffb3a8); }
            }
            if (_tabsRoot != null) _tabsRoot.SetActive(!_inDetail);
            if (_backBtn != null) _backBtn.gameObject.SetActive(_inDetail);
        }

        private void SwitchTab(int tab)
        {
            if (_inDetail) { _inDetail = false; _detail = null; _files.Clear(); _detailBackPage = ""; }
            _tab = tab;
            _detailMsg = "";
            NexusStore.ClearFinishedJobs();
            _lastJobsSig = "";
            RebuildTabs();
            if (_tab == TabFav) LoadFavorites(); else LoadTab();
            UpdateHeader();
        }

        private void LoadFavorites()
        {
            lock (_uiLock)
            {
                _loadSeq++;
                _mods.Clear();
                _mods.AddRange(NexusStore.FavoriteMods());
                _loading = false;
                _error = "";
                _dirty = true;
            }
        }

        private void SubmitSearch()
        {
            if (_tab != TabSearch || _inDetail) return;
            _query = (_searchField.text ?? "").Trim();
            LoadTab();
        }

        private void LoadTab()
        {
            string search = _tab == TabSearch ? _query : null;
            if (_content != null) _content.anchoredPosition = Vector2.zero;
            lock (_uiLock) {
                _listHasMore = false; _loadingMore = false; _loadMoreError = "";
                if (search != null && search.Length == 0) {
                    _loadSeq++; _mods.Clear(); _loading = false; _error = ""; _dirty = true; return;
                }
            }
            if (_tab == TabFav) { LoadFavorites(); return; }
            if (!NexusStore.CanUseApi)
            {
                lock (_uiLock) { _loadSeq++; _mods.Clear(); _loading = false; _error = ""; _dirty = true; }
                return;
            }
            int seq;
            lock (_uiLock)
            {
                seq = ++_loadSeq; _loading = true; _error = "";
                _listTotal = 0; _listOffset = 0; _listHasMore = false; _loadingMore = false; _loadMoreError = "";
                _dirty = true;
            }
            string kind = _tab == TabLatest ? "latest" : "trending";
            Thread t = new Thread(delegate()
            {
                try
                {
                    StoreListPage page = NexusStore.FetchListPage(kind, 0, PageSize, search);
                    lock (_uiLock)
                    {
                        if (seq != _loadSeq) return;
                        _mods.Clear(); _mods.AddRange(page.mods);
                        _listTotal = page.total; _listOffset = page.offset; _listHasMore = page.hasMore;
                        _loading = false; _error = ""; _dirty = true;
                    }
                }
                catch (Exception e)
                {
                    lock (_uiLock)
                    {
                        if (seq != _loadSeq) return;
                        _loading = false; _error = e.Message; _dirty = true;
                    }
                }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreList"; t.Start();
        }

        /// <summary>向下滚动到列表底部时追加下一页（每页 10 条）；失败可点“重试”。</summary>
        private void LoadMore()
        {
            if (_tab == TabFav || _inDetail || _loading || _loadingMore || !_listHasMore) return;
            string search = _tab == TabSearch ? _query : null;
            int seq, offset;
            lock (_uiLock)
            {
                seq = _loadSeq; offset = _listOffset;
                _loadingMore = true; _loadMoreError = ""; _dirty = true;
            }
            string kind = _tab == TabLatest ? "latest" : "trending";
            Thread t = new Thread(delegate()
            {
                try
                {
                    StoreListPage page = NexusStore.FetchListPage(kind, offset, PageSize, search);
                    lock (_uiLock)
                    {
                        if (seq != _loadSeq) return;
                        for (int i = 0; i < page.mods.Count; i++)
                        {
                            NexusModInfo m = page.mods[i];
                            if (m == null || m.modId <= 0) continue;
                            bool dup = false;
                            for (int k = 0; k < _mods.Count; k++) { if (_mods[k] != null && _mods[k].modId == m.modId) { dup = true; break; } }
                            if (!dup) _mods.Add(m);
                        }
                        _listTotal = page.total; _listOffset = page.offset;
                        _listHasMore = page.hasMore && page.mods.Count > 0;
                        _loadingMore = false; _loadMoreError = ""; _dirty = true;
                    }
                }
                catch (Exception e)
                {
                    lock (_uiLock)
                    {
                        if (seq != _loadSeq) return;
                        _loadingMore = false; _loadMoreError = e.Message; _dirty = true;
                    }
                }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreListMore"; t.Start();
        }

        private void StartDetail(int modId)
        {
            int seq;
            lock (_uiLock)
            {
                seq = ++_detailSeq;
                _detailLoading = true;
                _detailError = "";
                _detailMsg = "";
                if (_detail == null) _detail = NexusStore.KnownMod(modId);
                _files.Clear();
                _dirty = true;
            }
            Thread t = new Thread(delegate()
            {
                try
                {
                    List<NexusFileInfo> files;
                    NexusModInfo m = NexusStore.FetchDetail(modId, out files);
                    lock (_uiLock)
                    {
                        if (seq != _detailSeq) return;
                        if (m != null) _detail = m;
                        _files.Clear(); _files.AddRange(files);
                        _detailLoading = false; _detailError = ""; _dirty = true;
                    }
                }
                catch (Exception e)
                {
                    lock (_uiLock)
                    {
                        if (seq != _detailSeq) return;
                        _detailLoading = false; _detailError = e.Message; _dirty = true;
                    }
                }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreDetail"; t.Start();
        }

        // ------------------------------------------------------------------ content
        private void RebuildContent()
        {
            if (_content == null) return;
            bool searching = !_inDetail && _tab == TabSearch;
            _searchBar.gameObject.SetActive(searching);
            _viewport.anchoredPosition = new Vector2(-30f, searching ? -79f : -58f);
            _viewport.sizeDelta = new Vector2(1740f, searching ? -226f : -184f);
            Ui.Clear(_content);
            float y;
            if (_inDetail) y = BuildDetail();
            else if (_tab == TabFav) y = BuildList(NexusStore.FavoriteMods(), true);
            else if (_loading) y = BuildCentered(I18n.IsZh ? "正在读取 Nexus 模组列表…" : "Loading mods from Nexus...", ColDim);
            else if (_error.Length > 0) y = BuildError(_error);
            else if (!NexusStore.CanUseApi) y = BuildSetup();
            else if (searching && _query.Length == 0) y = 0f;
            else if (searching && SnapshotMods().Count == 0) y = BuildCentered(I18n.IsZh ? "未找到匹配的模组" : "No matching mods", ColDim);
            else y = BuildList(SnapshotMods(), false);
            _content.sizeDelta = new Vector2(0f, y + 24f);
            if (_scroller != null)
            {
                float viewH = _viewport.rect.height;
                _scroller.minY = 0f;
                _scroller.maxY = Mathf.Max(0f, (y + 24f) - viewH);
            }
        }

        private List<NexusModInfo> SnapshotMods()
        {
            lock (_uiLock) { return new List<NexusModInfo>(_mods); }
        }

        private float BuildCentered(string text, int color)
        {
            Text t = Ui.Txt(_content, "Center", text, 19, color, TextAnchor.MiddleCenter);
            Ui.Place(t.rectTransform, Ui.TC, Ui.TC, 0f, -170f, 1400f, 44f);
            return 300f;
        }

        private float BuildError(string msg)
        {
            Text t = Ui.Txt(_content, "Err", msg, 18, 0xffb3a8, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, Ui.TL, Ui.TL, 40f, -40f, 1500f, 90f);
            Ui.Wrap(t);
            float y = 130f;
            Btn(_content, "Retry", I18n.IsZh ? "重试" : "Retry", 40f, y, 110f, 36f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate { LoadTab(); }, 15);
            Btn(_content, "Api", I18n.IsZh ? "API 设置" : "API Settings", 160f, y, 130f, 36f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { ShowKeyPanel(true); }, 15);
            return 220f;
        }

        private float BuildSetup()
        {
            RectTransform card = Ui.Node(_content, "SetupCard");
            card.anchorMin = new Vector2(0f, 1f); card.anchorMax = new Vector2(0f, 1f); card.pivot = new Vector2(0f, 1f);
            card.anchoredPosition = new Vector2(320f, -40f); card.sizeDelta = new Vector2(1100f, 290f);
            Image bg = Ui.Rounded(card, "Bg", 0x101c26, .94f, 6); Ui.Fill(bg.rectTransform);
            Image top = Ui.Img(card, "Top", 0x5ca8d8, .8f);
            Ui.Place(top.rectTransform, Ui.TC, Ui.TC, 0f, 145f, 1100f, 2f);

            Text t = Ui.Txt(card, "T", I18n.IsZh ? "连接 Nexus Mods" : "Connect to Nexus Mods", 26, ColText, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(t.rectTransform, Ui.TL, Ui.TL, 38f, -30f, 900f, 40f);
            Text d = Ui.Txt(card, "D", I18n.IsZh
                ? "通过 Nexus Mods 官方 API 读取未知伤亡（scavprototype）模组。填入 API Key 即可开始。"
                : "Reads Casualties: Unknown (scavprototype) mods via the official Nexus Mods API. Enter your API key to start.", 16, ColDim, TextAnchor.UpperLeft);
            Ui.Place(d.rectTransform, Ui.TL, Ui.TL, 38f, -82f, 1000f, 54f);
            Ui.Wrap(d);
            d.raycastTarget = false;

            Btn(card, "FillKey", I18n.IsZh ? "填写 API Key" : "Enter API key", 38f, 152f, 170f, 40f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate { ShowKeyPanel(true); }, 16);
            Btn(card, "OpenApi", I18n.IsZh ? "获取 API Key" : "Get API key", 220f, 152f, 160f, 40f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { OpenUrl("https://www.nexusmods.com/users/myaccount?tab=api"); }, 15);
            Btn(card, "OpenMods", I18n.IsZh ? "Nexus 模组页" : "Nexus mods", 392f, 152f, 190f, 40f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { OpenUrl("https://www.nexusmods.com/" + NexusStore.GameDomain + "/mods/"); }, 15);
            return 350f;
        }

        private float BuildList(List<NexusModInfo> mods, bool favoritesTab)
        {
            float y = 0f;
            if (favoritesTab)
            {
                Text h = Ui.Txt(_content, "FavHead", I18n.IsZh ? "收藏（" + mods.Count + "）" : "Favorites (" + mods.Count + ")", 16, ColDim, TextAnchor.MiddleLeft);
                Ui.Place(h.rectTransform, Ui.TL, Ui.TL, 8f, -y, 600f, 24f);
                y += 30f;
            }
            if (mods.Count == 0)
            {
                string empty = favoritesTab
                    ? (I18n.IsZh ? "还没有收藏。在热门/最新点星标即可收藏。" : "No favorites yet. Star a mod in Popular/Latest.")
                    : (I18n.IsZh ? "列表为空，点“刷新”重试。" : "No mods here. Try Refresh.");
                Text e = Ui.Txt(_content, "Empty", empty, 18, ColDim, TextAnchor.MiddleLeft);
                Ui.Place(e.rectTransform, Ui.TL, Ui.TL, 8f, -y - 16f, 1200f, 36f);
                return y + 90f;
            }
            for (int i = 0; i < mods.Count; i++)
            {
                NexusModInfo m = mods[i];
                if (m == null) continue;
                BuildRow(m, i, y);
                y += 92f;
            }
            if (!favoritesTab)
            {
                y += 4f;
                string foot;
                if (_loadingMore) foot = I18n.IsZh ? "正在加载更多…" : "Loading more...";
                else if (_loadMoreError.Length > 0) foot = (I18n.IsZh ? "加载失败：" : "Load failed: ") + Cut(_loadMoreError, 80);
                else if (_listHasMore) foot = I18n.IsZh
                    ? "已显示 " + mods.Count + " / " + (_listTotal > 0 ? _listTotal.ToString() : "…") + " · 继续向下滚动加载更多"
                    : "Showing " + mods.Count + " / " + (_listTotal > 0 ? _listTotal.ToString() : "…") + " · scroll down for more";
                else foot = I18n.IsZh ? "已加载全部 " + mods.Count + " 个模组" : "All " + mods.Count + " mods loaded";
                Text ft = Ui.Txt(_content, "ListFoot", foot, 14, ColDim, TextAnchor.MiddleCenter);
                Ui.Place(ft.rectTransform, Ui.TC, Ui.TC, 0f, -y, 1200f, 26f);
                ft.raycastTarget = false;
                y += 36f;
                if (!_loadingMore && (_listHasMore || _loadMoreError.Length > 0))
                {
                    string lb = _loadMoreError.Length > 0 ? (I18n.IsZh ? "重试" : "Retry") : (I18n.IsZh ? "加载更多" : "Load more");
                    Btn(_content, "ListFootBtn", lb, 790f, y, 160f, 36f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
                    {
                        lock (_uiLock) { _loadMoreError = ""; }
                        LoadMore();
                    }, 15);
                    y += 46f;
                }
            }
            return y;
        }

        private void BuildRow(NexusModInfo m, int idx, float y)
        {
            RectTransform row = Ui.Node(_content, "Mod" + idx);
            row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -y); row.sizeDelta = new Vector2(0f, 90f);
            Image bg = Ui.Rounded(row, "Bg", 0x16222c, .96f, 5); Ui.Fill(bg.rectTransform);

            Button open = Ui.Area(row, "Open");
            Ui.Fill(open.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            HoverFx ofx = open.GetComponent<HoverFx>();
            ofx.autoTint = false;
            ofx.onClick = delegate { OpenDetail(m.modId, ""); };

            NexusModInfo known = NexusStore.KnownMod(m.modId) ?? m;
            string nm = known.name.Length > 0 ? known.name : m.name;
            string latestVer = known.version.Length > 0 ? known.version : m.version;
            StoreInstalledMod ins = NexusStore.InstalledFor(m.modId);
            string curVer = NexusStore.InstalledVersionForMod(known);
            bool upd = NexusStore.StoreNeedsUpdate(known);
            bool installed = curVer.Length > 0;

            Image ic = Ui.Icon(row, "Icon", "cart", 0x6fa8d0, .95f, 24f);
            Ui.Place(ic.rectTransform, Ui.ML, Ui.ML, 22f, 14f, 24f, 24f);
            ic.raycastTarget = false;

            Text title = Ui.Txt(row, "Name", Cut(nm, 58), 20, ColText, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 62f, -10f, 1000f, 28f);
            title.raycastTarget = false;

            string meta = "";
            if (known.author.Length > 0) meta += known.author + "  ·  ";
            meta += "v" + (latestVer.Length > 0 ? latestVer : "?");
            if (known.category.Length > 0) meta += "  ·  " + known.category;
            meta += I18n.IsZh
                ? "  ·  下载 " + FmtCount(m.downloads) + "  ·  点赞 " + FmtCount(m.endorsements) + "  ·  " + FmtDate(m.updated)
                : "  ·  DL " + FmtCount(m.downloads) + "  ·  End " + FmtCount(m.endorsements) + "  ·  " + FmtDate(m.updated);
            Text mt = Ui.Txt(row, "Meta", Cut(meta, 104), 14, ColDim, TextAnchor.MiddleLeft);
            if (installed)
            {
                string instPart = "  ·  <color=#ffc36b>" + (I18n.IsZh ? "已装 v" : "installed v") + curVer
                    + (upd ? " → " + (I18n.IsZh ? "最新 v" : "latest v") + latestVer : "") + "</color>";
                mt.text += instPart;
            }
            Ui.Place(mt.rectTransform, Ui.TL, Ui.TL, 62f, -38f, 1300f, 22f);
            mt.raycastTarget = false;

            Text sm = Ui.Txt(row, "Summary", Cut(StripBBCode(m.summary), 98), 14, 0x93a9bc, TextAnchor.MiddleLeft);
            Ui.Place(sm.rectTransform, Ui.TL, Ui.TL, 62f, -62f, 1300f, 20f);
            sm.raycastTarget = false;

            // 收藏星标
            bool fav = NexusStore.IsFavorite(m.modId);
            Button star = Ui.Area(row, "Fav");
            RectTransform srt = star.GetComponent<RectTransform>();
            srt.anchorMin = Ui.MR; srt.anchorMax = Ui.MR; srt.pivot = Ui.MR;
            srt.anchoredPosition = new Vector2(-14f, 0f); srt.sizeDelta = new Vector2(38f, 38f);
            Image sicon = Ui.Icon(srt, "Star", "star", fav ? 0xffd166 : 0x5f7488, fav ? 1f : .85f, 28f);
            Ui.Place(sicon.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 28f, 28f);
            sicon.raycastTarget = false;
            HoverFx sfx = star.GetComponent<HoverFx>();
            sfx.autoTint = false;
            sfx.onClick = delegate
            {
                NexusStore.ToggleFavorite(known);
                if (_tab == TabFav) LoadFavorites(); else RebuildContent();
            };

            // 主操作按钮：只保留一个（安装 / 更新 / 已安装），避免与其它按钮抢位置
            string label; int rgb, hov, prs, txt;
            if (upd) { label = I18n.IsZh ? "更新…" : "Update…"; rgb = 0xa8641f; hov = 0xc57a2b; prs = 0x7a4814; txt = 0xffffff; }
            else if (installed) { label = I18n.IsZh ? "已安装" : "Installed"; rgb = 0x1c2b3a; hov = 0x263b50; prs = 0x142433; txt = 0xa9c0d6; }
            else { label = I18n.IsZh ? "安装…" : "Install…"; rgb = 0x2d6b96; hov = 0x3987bc; prs = 0x225474; txt = 0xffffff; }
            Btn(row, "Action", label, -62f, 0f, 132f, 36f, rgb, hov, prs, txt, delegate { OpenDetail(m.modId, ""); }, 15, true);
        }

        // ------------------------------------------------------------------ detail
        private float BuildDetail()
        {
            NexusModInfo m; List<NexusFileInfo> files; bool loading; string err; string msg;
            lock (_uiLock)
            {
                m = _detail; files = new List<NexusFileInfo>(_files); loading = _detailLoading; err = _detailError; msg = _detailMsg;
            }
            if (m == null && loading) return BuildCentered(I18n.IsZh ? "正在读取模组详情…" : "Loading mod details...", ColDim);
            if (m == null && err.Length > 0)
            {
                Text t = Ui.Txt(_content, "DErr", err, 18, 0xffb3a8, TextAnchor.UpperLeft);
                Ui.Place(t.rectTransform, Ui.TL, Ui.TL, 30f, -40f, 1500f, 90f); Ui.Wrap(t);
                Btn(_content, "DRetry", I18n.IsZh ? "重试" : "Retry", 30f, 140f, 110f, 36f, 0x2d6b96, 0x3987bc, 0x225474, 0xffffff, delegate { StartDetail(_detailId); }, 15);
                return 220f;
            }
            if (m == null) return BuildCentered(I18n.IsZh ? "找不到模组详情。" : "Mod details not available.", ColDim);

            float y = 4f;
            Text title = Ui.Txt(_content, "DTitle", m.name, 28, ColText, TextAnchor.UpperLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1500f, 68f);
            Ui.Wrap(title);
            y += Mathf.Max(44f, Mathf.Ceil((m.name ?? "").Length / 44f) * 34f);
            title.rectTransform.sizeDelta = new Vector2(1500f, Mathf.Max(36f, Mathf.Ceil((m.name ?? "").Length / 44f) * 34f));

            StoreInstalledMod ins = NexusStore.InstalledFor(m.modId);
            string curVer = NexusStore.InstalledVersionForMod(m);
            bool upd = NexusStore.StoreNeedsUpdate(m);
            bool installed = curVer.Length > 0;
            string meta = "";
            if (m.author.Length > 0) meta += m.author + "  ·  ";
            meta += "Nexus v" + (m.version.Length > 0 ? m.version : "?");
            if (m.category.Length > 0) meta += "  ·  " + m.category;
            if (m.updated.Length > 0) meta += "  ·  " + (I18n.IsZh ? "更新 " : "updated ") + FmtDate(m.updated);
            if (installed) meta += "  ·  " + (I18n.IsZh ? "已安装 v" : "installed v") + curVer;
            Text mt = Ui.Txt(_content, "DMeta", meta, 15, ColDim, TextAnchor.MiddleLeft);
            Ui.Place(mt.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1500f, 24f);
            y += 28f;
            string stats = I18n.IsZh
                ? "下载 " + FmtCount(m.downloads) + "  ·  点赞 " + FmtCount(m.endorsements) + "  ·  创建 " + FmtDate(m.created)
                : "Downloads " + FmtCount(m.downloads) + "  ·  Endorsements " + FmtCount(m.endorsements) + "  ·  Created " + FmtDate(m.created);
            Text st = Ui.Txt(_content, "DStats", stats, 14, 0x7f95aa, TextAnchor.MiddleLeft);
            Ui.Place(st.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1200f, 22f);
            y += 30f;
            if (upd)
            {
                Image ub = Ui.Rounded(_content, "DUpd", 0x3a2a12, .95f, 4);
                Ui.Place(ub.rectTransform, Ui.TL, Ui.TL, 8f, -y, 260f, 32f);
                Text ut = Ui.Txt(ub.transform, "T", I18n.IsZh ? "可更新至 v" + m.version : "Update available: v" + m.version, 14, 0xffd166, TextAnchor.MiddleLeft);
                Ui.Fill(ut.rectTransform, 12f, 0f, 12f, 0f); ut.raycastTarget = false;
                y += 40f;
            }

            // 统一操作栏：主文件安装只在下方文件行提供，避免同一文件两个安装入口；这里只放收藏/页面/本地安装。
            bool fav = NexusStore.IsFavorite(m.modId);
            float bx = 8f;
            Btn(_content, "DFav", fav ? (I18n.IsZh ? "已收藏" : "Favorited") : (I18n.IsZh ? "收藏" : "Favorite"), bx, y, 100f, 38f, fav ? 0x5a4a1c : 0x1d3349, fav ? 0x746021 : 0x2b4b68, fav ? 0x3f3413 : 0x142638, fav ? 0xffd166 : ColText, delegate
            {
                NexusStore.ToggleFavorite(m); RebuildContent();
            }, 15);
            bx += 110f;
            Btn(_content, "DNexus", I18n.IsZh ? "Nexus 页面" : "Nexus page", bx, y, 130f, 38f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate { OpenUrl(m.nexusUrl.Length > 0 ? m.nexusUrl : NexusStore.ModPageUrl(m.modId)); }, 15);
            bx += 140f;
            Btn(_content, "DLocal", I18n.IsZh ? "本地安装" : "Local install", bx, y, 112f, 38f, 0x1d3349, 0x2b4b68, 0x142638, ColText, delegate
            {
                string emsg;
                bool ok = NexusStore.EnqueueLocalInstall(m, files.Count > 0 ? files[0] : null, out emsg);
                _detailMsg = emsg;
                RebuildContent();
            }, 15);
            y += 52f;
            if (msg.Length > 0)
            {
                Text nt = Ui.Txt(_content, "DMsg", msg, 14, 0xffcf9a, TextAnchor.MiddleLeft);
                Ui.Place(nt.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1400f, 24f);
                nt.raycastTarget = false;
                y += 28f;
            }

            if (loading)
            {
                Text lt = Ui.Txt(_content, "DLoad", I18n.IsZh ? "正在读取文件列表与说明…" : "Loading files and description...", 15, ColDim, TextAnchor.MiddleLeft);
                Ui.Place(lt.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1000f, 26f);
                y += 32f;
            }
            if (err.Length > 0)
            {
                Text et = Ui.Txt(_content, "DErr2", err, 15, 0xffb3a8, TextAnchor.UpperLeft);
                Ui.Place(et.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1400f, 46f); Ui.Wrap(et);
                y += 54f;
            }

            if (files.Count > 0)
            {
                Text fh = Ui.Txt(_content, "FHead", I18n.IsZh ? "文件" : "Files", 18, ColText, TextAnchor.MiddleLeft, 1f, true);
                Ui.Place(fh.rectTransform, Ui.TL, Ui.TL, 8f, -y, 600f, 28f);
                y += 34f;
                for (int i = 0; i < files.Count; i++)
                {
                    NexusFileInfo f = files[i];
                    RectTransform fr = Ui.Node(_content, "File" + i);
                    fr.anchorMin = new Vector2(0f, 1f); fr.anchorMax = new Vector2(1f, 1f); fr.pivot = new Vector2(0.5f, 1f);
                    fr.anchoredPosition = new Vector2(0f, -y); fr.sizeDelta = new Vector2(0f, 58f);
                    Image fbg = Ui.Rounded(fr, "Bg", 0x121e27, .96f, 4); Ui.Fill(fbg.rectTransform);
                    Text fn = Ui.Txt(fr, "Name", Cut(f.name.Length > 0 ? f.name : f.fileName, 72), 16, ColText, TextAnchor.MiddleLeft, 1f, true);
                    Ui.Place(fn.rectTransform, Ui.TL, Ui.TL, 14f, -7f, 1100f, 24f);
                    fn.raycastTarget = false;
                    string fmeta = "v" + (f.version.Length > 0 ? f.version : "?") + "  ·  " + FmtSize(f.size) + (f.category.Length > 0 ? "  ·  " + f.category : "") + (f.uploaded.Length > 0 ? "  ·  " + FmtDate(f.uploaded) : "");
                    Text fm = Ui.Txt(fr, "Meta", fmeta, 13, ColDim, TextAnchor.MiddleLeft);
                    Ui.Place(fm.rectTransform, Ui.TL, Ui.TL, 14f, -31f, 1100f, 20f);
                    fm.raycastTarget = false;
                    NexusFileInfo ff = f; NexusModInfo mm = m;
                    string installLabel = (i == 0 && upd)
                        ? (I18n.IsZh ? "更新并安装" : "Update & install")
                        : (I18n.IsZh ? "下载安装" : "Install");
                    Btn(fr, "Install", installLabel, -14f, 0f, 146f, 34f, (i == 0 && upd) ? 0xa8641f : 0x2d6b96, (i == 0 && upd) ? 0xc57a2b : 0x3987bc, (i == 0 && upd) ? 0x7a4814 : 0x225474, 0xffffff, delegate
                    {
                        bool ok = NexusStore.EnqueueInstall(mm, ff);
                        _detailMsg = ok ? (I18n.IsZh ? "已加入下载队列，进度见页底。" : "Queued; see progress at the bottom.") : (I18n.IsZh ? "该文件已在下载队列中。" : "Already in queue.");
                        RebuildContent();
                    }, 14, true);
                    y += 64f;
                }
                y += 4f;
            }
            else if (!loading)
            {
                Text nf = Ui.Txt(_content, "NoFiles", I18n.IsZh ? "暂无可安装文件；可浏览器下载 zip 后点“本地安装”。" : "No files available; download a zip in a browser and use Local install.", 14, 0xffcf9a, TextAnchor.MiddleLeft);
                Ui.Place(nf.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1400f, 24f);
                nf.raycastTarget = false;
                y += 30f;
            }

            string desc = StripBBCode(m.description);
            if (desc.Length > 0)
            {
                Text dh = Ui.Txt(_content, "DHead", I18n.IsZh ? "说明" : "Description", 18, ColText, TextAnchor.MiddleLeft, 1f, true);
                Ui.Place(dh.rectTransform, Ui.TL, Ui.TL, 8f, -y - 8f, 600f, 28f);
                y += 30f;
                string shown = desc.Length > 9000 ? desc.Substring(0, 9000) + "\n…" : desc;
                Text dt = Ui.Txt(_content, "DDesc", shown, 15, 0xcfe0ee, TextAnchor.UpperLeft);
                Ui.Place(dt.rectTransform, Ui.TL, Ui.TL, 8f, -y, 1650f, 100f);
                Ui.Wrap(dt);
                dt.verticalOverflow = VerticalWrapMode.Overflow;
                float h = 100f;
                try { h = Mathf.Clamp(dt.preferredHeight + 8f, 40f, 9000f); } catch { h = 100f; }
                dt.rectTransform.sizeDelta = new Vector2(1650f, h);
                y += h + 14f;
            }
            else if (!loading)
            {
                Text nd = Ui.Txt(_content, "NoDesc", I18n.IsZh ? "该模组没有填写说明。" : "No description provided.", 14, ColDim, TextAnchor.MiddleLeft);
                Ui.Place(nd.rectTransform, Ui.TL, Ui.TL, 8f, -y, 800f, 24f);
                y += 30f;
            }
            return y;
        }

        // ------------------------------------------------------------------ helpers
        private static void OpenUrl(string url)
        {
            try { if (!string.IsNullOrEmpty(url)) Application.OpenURL(url); } catch { }
        }

        private static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }

        private static string StripBBCode(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try
            {
                s = s.Replace("\r\n", "\n").Replace('\r', '\n');
                // Nexus 描述里混入的 HTML / [br] / 实体：先把块级标签换成换行、行内标签去掉。
                // Nexus 常在行内 [code] 前插入 <br />（如 “GUID\n<br />[code]com...[/code]”），合并成空格而不是断行。
                s = Regex.Replace(s, @"\s*<br\s*/?>\s*(?=\[code\])", " ", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<li[^>]*>", "\n• ", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<hr[^>]*>", "\n", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<img[^>]*>", "", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<a\b[^>]*>(.*?)</a>", "$1", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"</?(p|div|tr|table|ul|ol|li|h[1-6]|blockquote)[^>]*>", "\n", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<[^>]{1,200}>", "", RegexOptions.Singleline);
                // BBCode：保留文字，去掉标签；块级标签转成段落。
                s = Regex.Replace(s, @"\[img\].*?\[/img\]", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[url=[^\]]*\](.*?)\[/url\]", "$1", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[url\](.*?)\[/url\]", "$1", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[code\](.*?)\[/code\]", "$1", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[heading\](.*?)\[/heading\]", "\n\n$1\n", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[/?(quote|list|table|tr|td|th|center|left|right|spoiler|youtube|video|hr|line)\]", "\n", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"\[\*\]", "• ", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"\[/?(b|i|u|s|sup|sub|size|color|font|abbr|acronym)[^\]]*\]", "", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"\[/?(email|user|img|url)\b[^\]]*\]", "", RegexOptions.IgnoreCase);
                s = s.Replace("[br]", "\n");
                s = Regex.Replace(s, @"\[[^\]]{1,40}\]", "");
                // HTML 实体（&#92; 等）
                s = System.Net.WebUtility.HtmlDecode(s);
                s = System.Net.WebUtility.HtmlDecode(s);
                // Markdown 残留：图片/链接/标题/引用/列表/粗斜体/行内代码。
                s = Regex.Replace(s, @"!\[([^\]]*)\]\([^)]*\)", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"(?m)^\s{0,3}#{1,6}\s+", "", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"(?m)^\s*>\s?", "", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"(?m)^\s*[-*+]\s+", "• ", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"\*\*(.+?)\*\*", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"__(.+?)__", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"~~(.+?)~~", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"`([^`]+)`", "$1", RegexOptions.Singleline);
                s = Regex.Replace(s, @"(?m)^\s*([-*_]\s*){3,}$", "", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"\\([\\`*_{}\[\]()#+\-.!])", "$1");
                // 空白整理：去掉行首尾空格、压缩空行。
                s = s.Replace("\t", " ");
                s = Regex.Replace(s, @"[ \t]+\n", "\n");
                s = Regex.Replace(s, @"\n[ \t]+", "\n");
                s = Regex.Replace(s, @"[ \t]{2,}", " ");
                s = Regex.Replace(s, @"\n{3,}", "\n\n");
                // 行内代码前的 <br /> 合并后可能留下“（ CSTCU.dll）”这种空格，顺手整理中文标点与间隔号。
                s = Regex.Replace(s, @"([（(\[])[ \t]+", "$1");
                s = Regex.Replace(s, @"[ \t]+([）)\]，。、；：！？])", "$1");
                s = Regex.Replace(s, @"[ \t]*·[ \t]*", " · ");
                return s.Trim();
            }
            catch { return s; }
        }

        private static string FmtCount(long n)
        {
            if (n >= 1000000) return (n / 1000000f).ToString("0.#") + "M";
            if (n >= 1000) return (n / 1000f).ToString("0.#") + "k";
            return n.ToString();
        }

        private static string FmtDate(string s)
        {
            if (string.IsNullOrEmpty(s)) return "—";
            return s.Length >= 10 ? s.Substring(0, 10) : s;
        }

        private static string FmtSize(long n)
        {
            if (n <= 0) return "—";
            if (n >= 1024L * 1024L * 1024L) return (n / (1024f * 1024f * 1024f)).ToString("0.##") + " GB";
            if (n >= 1024L * 1024L) return (n / (1024f * 1024f)).ToString("0.#") + " MB";
            if (n >= 1024L) return (n / 1024f).ToString("0.#") + " KB";
            return n + " B";
        }

        /// <summary>统一按钮：默认左上锚点；rightAnchor=true 时以右侧为锚（x 为距右边距，y 为中心偏移）。</summary>
        private static Button Btn(Transform parent, string name, string label, float x, float y, float w, float h, int rgb, int hov, int prs, int textRgb, Action onClick, int fontSize = 16, bool rightAnchor = false)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            if (rightAnchor)
            {
                rt.anchorMin = Ui.MR; rt.anchorMax = Ui.MR; rt.pivot = Ui.MR;
                rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            }
            else
            {
                rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
                rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            }
            Image bg = Ui.Rounded(rt, "Bg", rgb, 1f, 3); Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, fontSize, textRgb, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 3f, 0f, 3f, 0f);
            t.raycastTarget = false;
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(rgb); fx.hover = Theme.C(hov); fx.press = Theme.C(prs);
            fx.scaleTarget = rt; fx.hoverScale = 1.015f; fx.pressScale = .985f;
            fx.onClick = onClick;
            return b;
        }

        private static InputField MakeInput(Transform parent, string name, float x, float yTop, float w, float h, string value, int limit, Action<string> onEnd = null)
        {
            Image bg = Ui.Rounded(parent, name, 0x1d3040, 1f, 3);
            bg.raycastTarget = true;
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            InputField f = rt.gameObject.AddComponent<InputField>();
            f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.contentType = InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = limit;
            f.caretWidth = 2;
            f.caretColor = Theme.C(0x8fd4ff);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            Text t = Ui.Txt(rt, "Text", "", 15, 0xe8f0f8, TextAnchor.MiddleLeft);
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(t.rectTransform, 10f, 0f, 10f, 0f);
            f.textComponent = t;
            f.text = value ?? "";
            if (onEnd != null) f.onEndEdit.AddListener(delegate(string v) { onEnd(v); });
            return f;
        }
    }
}
