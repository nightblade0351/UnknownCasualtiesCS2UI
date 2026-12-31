using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>「开始」页 —— 难度界面：左侧自定义难度侧栏，右侧预设难度方块，右下角开始按钮；
    /// 左下角保留「继续冒险（读档）」与「新手教程」。</summary>
    public class PageStart : PageBase
    {
        public override string Id { get { return MenuRoot.PageStart; } }

        private const float SideW = 400f;
        private RectTransform _sideView, _sideContent;
        private WheelScroller _sideScroll;
        private RectTransform _gridView, _gridContent;
        private WheelScroller _gridScroll;
        private Text _toast;
        private float _toastT;
        private int _selectedCustom = -1;   // 选中的自定义难度（null = 预设）
        private GameObject _savesDialog;
        private GameObject _tutorialDialog;
        private Action _tutorialProceed;
        private Text _sideTitle;
        private float _sideH;
        private RectTransform _saveRt, _overwriteRt;
        private Text _saveLabel;
        private Image _sideLock, _gridLock, _bottomLock;
        private Text _clientHint;
        private Button _startBtn;
        private Text _startLabel;
        private Image _startBg;
        private HoverFx _startFx;
        private bool _clientMode, _clientChosen, _clientConnected, _clientUiInit;
        private string _clientSideSig = "";
        private int _pendingMpSlot;
        private float _pendingMpAt;
        private bool _pendingMpStarted;

        private GameObject _editDialog;
        private RectTransform _editThumbs;
        private InputField _editNameInput, _editDescInput;
        private Text _editDeleteLabel;
        private Button _editDeleteBtn;
        private int _editIndex = -1;
        private string _editIcon = "normal";
        private bool _editDeleteArmed;
        private bool _editNew;                 // true=正在“保存为新难度”（尚未加入列表）
        private CustomDifficultyData _newDraft; // 新难度草稿（取消即丢弃）

        private const int PresetCols = 7;
        private const float TileW = 186f, TileH = 430f, TileGap = 12f, RowPitch = TileH + TileGap;
        private static readonly string[] PresetKeys = { "normal", "relaxed", "paradise", "desolate", "unchipped", "endless" };
        private static readonly int[] PresetTint = { 0x3f5c78, 0x3f6a52, 0x6b5b32, 0x6b3f3a, 0x4a516e, 0x50406a };

        protected override void Build()
        {
            // ---------------- 左侧：自定义难度 ----------------
            // 左侧栏从顶栏下方一直铺到屏幕底部，并贴住屏幕左边缘（和 CS2 左侧栏一样，底下不留空）。
            RectTransform side = Ui.Node(Root, "Sidebar");
            side.anchorMin = new Vector2(0f, 0f); side.anchorMax = new Vector2(0f, 1f); side.pivot = new Vector2(0f, 0.5f);
            side.offsetMin = new Vector2(0f, 0f); side.offsetMax = new Vector2(SideW, -64f);
            Image sbg = Ui.Rounded(side, "Bg", 0x131a1f, 0.94f, 0);
            Ui.Fill(sbg.rectTransform);
            Image sline = Ui.Img(side, "TopLine", Theme.Accent, 0.9f);
            Ui.Place(sline.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, SideW - 24f, 2f);
            _sideTitle = Ui.Txt(side, "Title", I18n.T("start.custom"), 24, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(_sideTitle.rectTransform, Ui.TL, Ui.TL, 28f, -10f, 300f, 36f);

            _sideView = Ui.Node(side, "View");
            Ui.Fill(_sideView, 16f, 54f, 12f, 108f);
            _sideView.gameObject.AddComponent<RectMask2D>();
            Image sh = _sideView.gameObject.AddComponent<Image>(); sh.color = new Color(0, 0, 0, 0f); sh.raycastTarget = true;
            _sideScroll = _sideView.gameObject.AddComponent<WheelScroller>();
            _sideScroll.viewport = _sideView; _sideScroll.step = 80f;
            _sideContent = Ui.Node(_sideView, "Content");
            _sideContent.anchorMin = new Vector2(0f, 1f); _sideContent.anchorMax = new Vector2(1f, 1f); _sideContent.pivot = new Vector2(0.5f, 1f);
            _sideContent.anchoredPosition = Vector2.zero; _sideContent.sizeDelta = new Vector2(0f, 100f);
            _sideScroll.content = _sideContent;

            // 保存为新自定义难度 / 覆盖当前选中的自定义难度（选中自定义时才显示后者）
            Button save = Ui.Area(side, "SaveBtn");
            _saveRt = save.GetComponent<RectTransform>();
            Ui.Place(_saveRt, Ui.BL, Ui.BL, 30f, 12f, SideW - 44f, 40f);
            Image svbg = Ui.Rounded(_saveRt, "Bg", 0x26323c, 1f, 4);
            Ui.Fill(svbg.rectTransform);
            _saveLabel = Ui.Txt(_saveRt, "T", I18n.T("start.save"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(_saveLabel.rectTransform);
            HoverFx sfx = save.GetComponent<HoverFx>();
            sfx.tint = svbg; sfx.normal = Theme.C(0x26323c); sfx.hover = Theme.C(0x354652); sfx.press = Theme.C(0x1b232a);
            sfx.onClick = SaveCustom;

            Button over = Ui.Area(side, "OverwriteBtn");
            _overwriteRt = over.GetComponent<RectTransform>();
            Ui.Place(_overwriteRt, Ui.BL, Ui.BL, 212f, 12f, 174f, 40f);
            Image ovbg = Ui.Rounded(_overwriteRt, "Bg", 0x2d6b96, 1f, 4);
            Ui.Fill(ovbg.rectTransform);
            Text ovt = Ui.Txt(_overwriteRt, "T", I18n.T("start.overwrite"), 16, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(ovt.rectTransform, 4f, 0f, 4f, 0f);
            HoverFx ofx = over.GetComponent<HoverFx>();
            ofx.tint = ovbg; ofx.normal = Theme.C(0x2d6b96); ofx.hover = Theme.C(0x3987bc); ofx.press = Theme.C(0x225474);
            ofx.onClick = OverwriteSelectedCustom;
            _overwriteRt.gameObject.SetActive(false);

            // 复制到剪贴板 / 从剪贴板读取（复用原版 PreRunScript 的压缩格式，和原版完全互通）
            SideButton(side, "CopyBtn", "start.copy", 30f, 58f, 174f, 36f, CopyDifficultyToClipboard);
            SideButton(side, "PasteBtn", "start.paste", 212f, 58f, 174f, 36f, PasteDifficultyFromClipboard);

            // 客机模式：整条左侧栏（难度控件/复制/保存/覆盖）置灰并挡住点击；滚轮仍可滚动查看（WheelScroller 的 Input 兜底）。
            _sideLock = Ui.Img(side, "ClientSideLock", 0x05090d, .52f);
            Ui.Fill(_sideLock.rectTransform);
            _sideLock.raycastTarget = true;
            _sideLock.gameObject.SetActive(false);

            // ---------------- 右侧：预设难度 ----------------
            Text ptitle = Ui.Txt(Root, "PresetTitle", I18n.T("start.presets"), 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(ptitle.rectTransform, Ui.TL, Ui.TL, 448f, -74f, 400f, 38f);
            _clientHint = Ui.Txt(Root, "ClientHint", I18n.IsZh ? "已连接主机：难度跟随房主，预设与左侧已锁定" : "Connected to host: difficulty follows the host; presets and left side locked", 16, Theme.Accent2, TextAnchor.MiddleRight, 1f);
            Ui.Place(_clientHint.rectTransform, Ui.TR, Ui.TR, -100f, -76f, 760f, 34f);
            _clientHint.gameObject.SetActive(false);
            _gridView = Ui.Node(Root, "PresetView");
            _gridView.anchorMin = new Vector2(0f, 0f); _gridView.anchorMax = new Vector2(1f, 1f); _gridView.pivot = new Vector2(0.5f, 0.5f);
            _gridView.offsetMin = new Vector2(448f, 104f); _gridView.offsetMax = new Vector2(-90f, -122f); // 右侧给好友栏/滚动条留位
            _gridView.gameObject.AddComponent<RectMask2D>();
            Image gh = _gridView.gameObject.AddComponent<Image>(); gh.color = new Color(0, 0, 0, 0f); gh.raycastTarget = true;
            _gridScroll = _gridView.gameObject.AddComponent<WheelScroller>();
            _gridScroll.viewport = _gridView; _gridScroll.step = RowPitch; _gridScroll.snapStep = RowPitch;
            _gridContent = Ui.Node(_gridView, "Content");
            _gridContent.anchorMin = new Vector2(0f, 1f); _gridContent.anchorMax = new Vector2(1f, 1f); _gridContent.pivot = new Vector2(0.5f, 1f);
            _gridContent.anchoredPosition = Vector2.zero; _gridContent.sizeDelta = new Vector2(0f, 100f);
            _gridScroll.content = _gridContent;

            // 客机模式下预设卡片（含自定义卡片的“编辑”按钮）置灰并锁定，仍可滚轮浏览。
            _gridLock = Ui.Img(_gridView, "ClientGridLock", 0x05090d, .58f);
            Ui.Fill(_gridLock.rectTransform);
            _gridLock.raycastTarget = true;
            _gridLock.gameObject.SetActive(false);

            // ---------------- 底部：继续冒险 / 新手教程（放在左侧栏右边，不再跑到屏幕外） ----------------
            Button cont = BottomButton(Root, "ContinueBtn", "start.continue", 448f, 26f, 190f, delegate { OpenSavesDialog(); });
            Button tut = BottomButton(Root, "TutorialBtn", "start.tutorial", 650f, 26f, 170f, delegate { Tutorial(); });
            // 客机模式不允许读档/开教程，避免在别人房间里启动单人流程。
            _bottomLock = Ui.Img(Root, "ClientBottomLock", 0x05090d, .50f);
            Ui.Place(_bottomLock.rectTransform, Ui.BL, Ui.BL, 440f, 16f, 390f, 64f);
            _bottomLock.raycastTarget = true;
            _bottomLock.gameObject.SetActive(false);

            // ---------------- 右下角：开始 ----------------
            Button start = Ui.Area(Root, "StartBtn");
            RectTransform brt = start.GetComponent<RectTransform>();
            Ui.Place(brt, Ui.BR, Ui.BR, -120f, 22f, 250f, 64f); // 右侧给全局好友栏留位，右缘对齐 1800
            Image bbg = Ui.Rounded(brt, "Bg", Theme.Green, 1f, 5);
            Ui.Fill(bbg.rectTransform);
            Text bt = Ui.Txt(brt, "T", I18n.T("start.begin"), 28, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(bt.rectTransform);
            HoverFx bfx = start.GetComponent<HoverFx>();
            bfx.tint = bbg; bfx.normal = Theme.C(Theme.Green); bfx.hover = Theme.C(Theme.Green2); bfx.press = Theme.C(Theme.GreenDk);
            bfx.scaleTarget = brt; bfx.hoverScale = 1.03f; bfx.pressScale = 0.98f;
            bfx.onClick = BeginRun;
            _startBtn = start; _startLabel = bt; _startBg = bbg; _startFx = bfx;

            _toast = Ui.Txt(Root, "Toast", "", 19, Theme.Accent2, TextAnchor.MiddleRight);
            Ui.Place(_toast.rectTransform, Ui.BR, Ui.BR, -380f, 104f, 560f, 30f);
            _toast.color = new Color(Theme.C(Theme.Accent2).r, Theme.C(Theme.Accent2).g, Theme.C(Theme.Accent2).b, 0f);
        }

        private Button BottomButton(RectTransform parent, string name, string key, float x, float y, float w, Action onClick)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.BL, Ui.BL, x, y, w, 46f);
            Image bg = Ui.Rounded(rt, "Bg", 0x1c242b, 0.95f, 4);
            Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", I18n.T(key), 20, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(0x1c242b, 0.95f); fx.hover = Theme.C(0x2c3843); fx.press = Theme.C(0x151b20);
            fx.scaleTarget = rt; fx.hoverScale = 1.03f; fx.pressScale = 0.97f;
            fx.onClick = onClick;
            return b;
        }

        private Button SideButton(RectTransform parent, string name, string key, float x, float y, float w, float h, Action onClick)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            Ui.Place(rt, Ui.BL, Ui.BL, x, y, w, h);
            Image bg = Ui.Rounded(rt, "Bg", 0x1b252d, 1f, 4);
            Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", I18n.T(key), 15, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 4f, 0f, 4f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(0x1b252d); fx.hover = Theme.C(0x2b3a45); fx.press = Theme.C(0x131a20);
            fx.onClick = onClick;
            return b;
        }

        // ------------------------------------------------------------------
        public override void OnShow()
        {
            EnsureRunSettings();
            CloseEditDialog();
            _selectedCustom = -1;
            RebuildSide();
            RebuildPresets();
            // 恢复上次选中的自定义难度；主界面“当前难度”也据此显示自定义名称/图片/简介。
            int sc = Store.SelectedCustom;
            if (sc >= 0 && sc < Store.Diffs.Count)
            {
                SelectCustom(sc);
            }
            UpdateClientUi(true);
        }

        // ------------------------------------------------------------------ 客机模式
        // 正在连接也算客机模式（锁定界面），但只有真正连上才允许去选角色；连接失败/中止后自动恢复。
        // 官方版没有修饰版的客机待确认/Stock 流程：官方由主机开启准备阶段（CharacterSelectWait）后自动显示角色页，
        // 因此官方版客户端不锁定开始页，也不要求先选角色。
        private bool IsClientLobby { get { return TogetherApi.Coop && TogetherApi.NetRunning && TogetherApi.NetClient; } }

        private string ClientSideSignature()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                Dictionary<string, object> rs = RS;
                List<RunSetting> types = RunSettings.settingTypes;
                for (int i = 0; i < types.Count; i++)
                {
                    RunSetting st = types[i];
                    object v;
                    if (rs != null && rs.TryGetValue(st.name, out v))
                        sb.Append(st.name).Append('=').Append(Convert.ToString(v)).Append(';');
                }
                return sb.ToString();
            }
            catch { return ""; }
        }

        private void UpdateClientUi(bool force)
        {
            bool client = IsClientLobby;
            bool connected = client && TogetherApi.ClientConnected;
            bool chosen = connected && TogetherApi.LocalPlayerChosen;
            bool stateChanged = force || !_clientUiInit || client != _clientMode || chosen != _clientChosen || connected != _clientConnected;
            _clientUiInit = true;

            if (stateChanged)
            {
                _clientMode = client;
                _clientChosen = chosen;
                _clientConnected = connected;
                if (_sideLock != null) _sideLock.gameObject.SetActive(client);
                if (_gridLock != null) _gridLock.gameObject.SetActive(client);
                if (_bottomLock != null) _bottomLock.gameObject.SetActive(client);
                if (_clientHint != null)
                {
                    _clientHint.gameObject.SetActive(client);
                    if (client)
                        _clientHint.text = connected
                            ? (I18n.IsZh ? "已连接主机：难度跟随房主，预设与左侧已锁定" : "Connected to host: difficulty follows the host; presets and left side locked")
                            : (I18n.IsZh ? "正在连接主机…" : "Connecting to host...");
                }
                UpdateStartButton(client, chosen, connected);
            }

            if (client)
            {
                // 左侧难度列表跟随房主：轮询 runSettings，变化时重建（控件被遮罩锁定，只读）。
                string sig = ClientSideSignature();
                if (sig != _clientSideSig || stateChanged)
                {
                    _clientSideSig = sig;
                    RebuildSide();
                }
            }
            else if (_clientSideSig.Length > 0)
            {
                _clientSideSig = "";
                RebuildSide();
            }
        }

        private void UpdateStartButton(bool client, bool chosen, bool connected)
        {
            if (_startBtn == null || _startLabel == null || _startBg == null || _startFx == null) return;
            if (client && !connected)
            {
                // 正在连接主机：按钮置灰显示“连接中…”，连接成功后才变为“选择角色”；连接失败/中止会恢复普通状态。
                _startLabel.text = I18n.T("start.connecting");
                _startLabel.color = Theme.C(0x9aa7b2);
                _startBg.color = Theme.C(0x434d56);
                _startFx.tint = _startBg;
                _startFx.normal = Theme.C(0x434d56);
                _startFx.hover = Theme.C(0x434d56);
                _startFx.press = Theme.C(0x434d56);
                _startFx.whiteHover = false;
                _startFx.hoverScale = 1f; _startFx.pressScale = 1f;
                _startFx.onClick = delegate { };
                _startFx.onEnter = delegate { M.SetTip(I18n.IsZh ? "正在连接主机…" : "Connecting to host..."); };
                _startFx.onExit = delegate { M.ClearTip(I18n.IsZh ? "正在连接主机…" : "Connecting to host..."); };
                _startFx.interactable = true;
            }
            else if (client && !chosen)
            {
                // 客机尚未选角色：开始按钮变为“选择角色”，点击渐隐到原版角色选择页；选完回到这里。
                _startLabel.text = I18n.T("start.choosechar");
                _startLabel.color = Theme.C(Theme.Text);
                _startBg.color = Theme.C(Theme.Green);
                _startFx.tint = _startBg;
                _startFx.normal = Theme.C(Theme.Green);
                _startFx.hover = Theme.C(Theme.Green2);
                _startFx.press = Theme.C(Theme.GreenDk);
                _startFx.whiteHover = true;
                _startFx.hoverScale = 1.03f; _startFx.pressScale = 0.98f;
                _startFx.onClick = delegate { M.StartClientCharacterSelect(Id); };
                _startFx.onEnter = null; _startFx.onExit = null;
                _startFx.interactable = true;
            }
            else if (client && chosen)
            {
                // 客机已选角色：开始按钮置灰，悬停提示“请等待房主配置”；点击不生效。
                _startLabel.text = I18n.T("start.begin");
                _startLabel.color = Theme.C(0x9aa7b2);
                _startBg.color = Theme.C(0x434d56);
                _startFx.tint = _startBg;
                _startFx.normal = Theme.C(0x434d56);
                _startFx.hover = Theme.C(0x434d56);
                _startFx.press = Theme.C(0x434d56);
                _startFx.whiteHover = false;
                _startFx.hoverScale = 1f; _startFx.pressScale = 1f;
                _startFx.onClick = delegate { };
                _startFx.onEnter = delegate { M.SetTip(I18n.T("start.wait.host")); };
                _startFx.onExit = delegate { M.ClearTip(I18n.T("start.wait.host")); };
                _startFx.interactable = true;
            }
            else
            {
                _startLabel.text = I18n.T("start.begin");
                _startLabel.color = Theme.C(Theme.Text);
                _startBg.color = Theme.C(Theme.Green);
                _startFx.tint = _startBg;
                _startFx.normal = Theme.C(Theme.Green);
                _startFx.hover = Theme.C(Theme.Green2);
                _startFx.press = Theme.C(Theme.GreenDk);
                _startFx.whiteHover = true;
                _startFx.hoverScale = 1.03f; _startFx.pressScale = 0.98f;
                _startFx.onClick = BeginRun;
                _startFx.onEnter = null; _startFx.onExit = null;
                _startFx.interactable = true;
            }
        }

        private Dictionary<string, object> RS
        {
            get
            {
                EnsureRunSettings();
                return PreRunScript.instance.runSettings;
            }
        }

        private void EnsureRunSettings()
        {
            if (PreRunScript.instance != null && PreRunScript.instance.runSettings == null)
                PreRunScript.instance.runSettings = new Dictionary<string, object>(RunSettings.GetPreset("normal").presetValues);
        }

        private int CurrentPreset
        {
            get { return PreRunScript.instance != null ? PreRunScript.instance.currentPreset : 0; }
            set { if (PreRunScript.instance != null) PreRunScript.instance.currentPreset = value; }
        }

        private void MarkCustom()
        {
            // 修改左侧栏数值后：如果当前选中的是自定义难度，保持选中（之后可点「覆盖当前配置」写回）；
            // 如果只是从预设改出来的临时配置，则保持“未选自定义”的状态。
            // 关键：只在“选中态”真正变化时重建右侧网格；否则每拖一下滑块都重建 WheelScroller，
            // 会把右侧滚动条销毁再创建，表现为持续闪烁并丢失滚动位置。
            int oldPreset = CurrentPreset;
            int oldCustom = _selectedCustom;
            if (_selectedCustom >= Store.Diffs.Count) _selectedCustom = -1;
            CurrentPreset = 6;
            if (oldPreset != 6 || oldCustom != _selectedCustom) RebuildPresets();
        }

        private void UpdateSaveButtons()
        {
            bool has = _selectedCustom >= 0 && _selectedCustom < Store.Diffs.Count;
            if (_overwriteRt != null) _overwriteRt.gameObject.SetActive(has);
            if (_saveRt != null) Ui.Place(_saveRt, Ui.BL, Ui.BL, 30f, 12f, has ? 174f : SideW - 44f, 40f);
            if (_saveLabel != null)
            {
                _saveLabel.text = has ? I18n.T("start.save.new") : I18n.T("start.save");
                _saveLabel.fontSize = has ? 16 : 18;
            }
        }

        // ------------------------------------------------------------------
        //  左侧：全部自定义难度项
        // ------------------------------------------------------------------
        private void RebuildSide()
        {
            Ui.Clear(_sideContent);
            Dictionary<string, object> rs = RS;
            float y = 0f;
            List<RunSetting> types = RunSettings.settingTypes;
            for (int i = 0; i < types.Count; i++)
            {
                RunSetting st = types[i];
                if (!string.IsNullOrEmpty(st.divider))
                {
                    string div = st.divider;
                    Text dh = Ui.Txt(_sideContent, "Div_" + div, Locale.GetOther("rundiv" + div), 18, Theme.Accent2, TextAnchor.LowerLeft, 1f, true);
                    dh.rectTransform.anchorMin = new Vector2(0f, 1f); dh.rectTransform.anchorMax = new Vector2(1f, 1f); dh.rectTransform.pivot = new Vector2(0.5f, 1f);
                    dh.rectTransform.anchoredPosition = new Vector2(0f, -y - 4f);
                    dh.rectTransform.sizeDelta = new Vector2(-16f, 30f);
                    Image dl = Ui.Img(dh.transform, "Line", Theme.Line, 0.8f);
                    Ui.Place(dl.rectTransform, Ui.BC, Ui.BC, 0f, 0f, 360f, 1f);
                    y += 38f;
                }
                if (st is RunSettingBool) y = AddBoolRow((RunSettingBool)st, rs, y);
                else if (st is RunSettingFloat) y = AddFloatRow((RunSettingFloat)st, rs, y);
                else if (st is RunSettingDropdown) y = AddDropRow((RunSettingDropdown)st, rs, y);
            }
            _sideH = y + 10f;
            _sideContent.sizeDelta = new Vector2(0f, _sideH);
            _sideScroll.minY = 0f;
            _sideScroll.maxY = Mathf.Max(0f, _sideH - _sideView.rect.height);
        }

        private RectTransform SideRow(string name, float y, float h)
        {
            RectTransform row = Ui.Node(_sideContent, name);
            row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -y);
            row.sizeDelta = new Vector2(-14f, h);
            return row;
        }

        private float AddBoolRow(RunSettingBool st, Dictionary<string, object> rs, float y)
        {
            float h = 44f;
            RectTransform row = SideRow("B_" + st.name, y, h);
            Text lab = Ui.Txt(row, "L", Locale.GetOther("runset" + st.name), 17, Theme.Text, TextAnchor.MiddleLeft);
            Ui.Place(lab.rectTransform, Ui.ML, Ui.ML, 14f, 0f, 290f, 26f);
            Ui.Fit(lab, 11);
            bool cur = rs.ContainsKey(st.name) && rs[st.name] is bool && (bool)rs[st.name];
            string key = st.name;
            Image block; RawImage ck;
            RectTransform tog = GameToggle.Create(row, M, cur, delegate(bool v) { rs[key] = v; MarkCustom(); }, out block, out ck, 24f, 40f);
            Ui.Place(tog, Ui.MR, Ui.MR, -2f, 0f, 40f, 40f);
            return y + h;
        }

        private float AddFloatRow(RunSettingFloat st, Dictionary<string, object> rs, float y)
        {
            float h = 54f;
            RectTransform row = SideRow("F_" + st.name, y, h);
            Text lab = Ui.Txt(row, "L", Locale.GetOther("runset" + st.name), 17, Theme.Text, TextAnchor.MiddleLeft);
            Ui.Place(lab.rectTransform, Ui.TL, Ui.TL, 14f, -2f, 280f, 24f);
            Ui.Fit(lab, 11);
            float val = 0f;
            if (rs.ContainsKey(st.name) && rs[st.name] != null) { try { val = Convert.ToSingle(rs[st.name]); } catch { } }
            val = Mathf.Clamp(val, st.limits.min, st.limits.max);
            if (st.wholeNum) val = Mathf.Round(val);
            string key = st.name;
            Slider sl = MakeMiniSlider(row, st.limits.min, st.limits.max, st.wholeNum);
            sl.value = val;
            EditableNumber ed = null;
            sl.onValueChanged.AddListener(delegate (float v)
            {
                rs[key] = v;
                if (ed != null) ed.SetDisplay(FormatFloat(st, v));
                MarkCustom();
            });
            // 点击数值可编辑；输入纯数字自动带回到原后缀（x / % / m / °C 等）。
            ed = EditableNumber.Create(row, "V", Ui.TR, Ui.TR, -8f, -2f, 100f, 24f, FormatFloat(st, val), 16, Theme.Accent2, TextAnchor.MiddleRight,
                delegate (float parsed)
                {
                    float nv = Mathf.Clamp(st.wholeNum ? Mathf.Round(parsed) : parsed, st.limits.min, st.limits.max);
                    rs[key] = nv;
                    if (sl != null) sl.SetValueWithoutNotify(nv);
                    MarkCustom();
                    return FormatFloat(st, nv);
                });
            return y + h;
        }

        private string FormatFloat(RunSettingFloat st, float v)
        {
            string num = (v >= 10f || v < 0f) ? v.ToString("0.#") : v.ToString("0.##");
            return num + (st.postfix ?? "");
        }

        private float AddDropRow(RunSettingDropdown st, Dictionary<string, object> rs, float y)
        {
            float h = 44f;
            RectTransform row = SideRow("D_" + st.name, y, h);
            Text lab = Ui.Txt(row, "L", Locale.GetOther("runset" + st.name), 17, Theme.Text, TextAnchor.MiddleLeft);
            Ui.Place(lab.rectTransform, Ui.ML, Ui.ML, 14f, 0f, 240f, 26f);
            Ui.Fit(lab, 11);
            int val = 0;
            if (rs.ContainsKey(st.name) && rs[st.name] != null) { try { val = Convert.ToInt32(rs[st.name]); } catch { } }
            val = Mathf.Clamp(val, 0, st.choices.Length - 1);
            Text vt = Ui.Txt(row, "V", Locale.GetOther("runset" + st.name + st.choices[val]), 16, Theme.Accent2, TextAnchor.MiddleRight);
            Ui.Place(vt.rectTransform, Ui.MR, Ui.MR, -8f, 0f, 110f, 24f);
            Ui.Fit(vt, 10);
            Button hit = Ui.Area(row, "Cyc");
            RectTransform hr = hit.GetComponent<RectTransform>();
            Ui.Place(hr, Ui.MR, Ui.MR, -4f, 0f, 118f, 38f);
            hit.GetComponent<HoverFx>().onClick = delegate
            {
                int cur = 0;
                if (rs.ContainsKey(st.name) && rs[st.name] != null) { try { cur = Convert.ToInt32(rs[st.name]); } catch { } }
                cur = (cur + 1) % st.choices.Length;
                rs[st.name] = cur;
                vt.text = Locale.GetOther("runset" + st.name + st.choices[cur]);
                MarkCustom();
            };
            return y + h;
        }

        private Slider MakeMiniSlider(RectTransform row, float min, float max, bool whole)
        {
            Slider sl = Ui.Node(row, "S").gameObject.AddComponent<Slider>();
            RectTransform rt = (RectTransform)sl.transform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(12f, 6f); rt.offsetMax = new Vector2(-10f, 24f);
            // 整条滑轨都可点击定位：透明命中区覆盖整个滑条，点击任意位置握把会直接跳过去。
            Image slHit = Ui.Img(rt, "HitArea", 0x000000, 0f);
            Ui.Fill(slHit.rectTransform);
            slHit.raycastTarget = true;

            RectTransform bg = Ui.Node(rt, "Bg");
            bg.anchorMin = new Vector2(0, 0.5f); bg.anchorMax = new Vector2(1, 0.5f); bg.pivot = new Vector2(0.5f, 0.5f);
            bg.sizeDelta = new Vector2(0f, 4f);
            Image bgi = bg.gameObject.AddComponent<Image>(); bgi.color = Theme.C(0x39454f); bgi.raycastTarget = false;

            RectTransform fillArea = Ui.Node(rt, "FillArea");
            fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 4f);
            RectTransform fill = Ui.Node(fillArea, "Fill");
            fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(1, 1);
            fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            Image fimg = fill.gameObject.AddComponent<Image>(); fimg.color = Theme.C(Theme.Accent); fimg.raycastTarget = false;

            RectTransform handleArea = Ui.Node(rt, "HandleArea");
            handleArea.anchorMin = new Vector2(0, 0); handleArea.anchorMax = new Vector2(1, 1);
            handleArea.offsetMin = Vector2.zero; handleArea.offsetMax = Vector2.zero;
            RectTransform handle = Ui.Node(handleArea, "Handle");
            // Slider 将 Handle 上下锚点拉满 HandleArea（高 18）；0 → 实际高度 18。
            handle.sizeDelta = new Vector2(10f, 0f);
            Image himg = handle.gameObject.AddComponent<Image>();
            himg.sprite = SpriteBank.Rounded(3); himg.type = Image.Type.Sliced; himg.color = Theme.C(Theme.Text);

            sl.fillRect = fill; sl.handleRect = handle; sl.targetGraphic = himg;
            sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = min; sl.maxValue = max; sl.wholeNumbers = whole;
            return sl;
        }

        // ------------------------------------------------------------------
        //  右侧：预设方块
        // ------------------------------------------------------------------
        private void RebuildPresets()
        {
            Ui.Clear(_gridContent);
            List<RunSettingsPreset> presets = RunSettings.presets;
            List<CustomDifficultyData> customs = Store.Diffs;
            int total = presets.Count + customs.Count;
            int cols = PresetCols;
            float baseX = 4f;
            for (int i = 0; i < total; i++)
            {
                int col = i % cols, row = i / cols;
                float x = baseX + col * (TileW + TileGap);
                float y = row * RowPitch;
                bool sel;
                if (i < presets.Count)
                {
                    sel = CurrentPreset == i && _selectedCustom < 0;
                    int presetIdx = i;   // 闭包必须捕获每轮独立的索引，否则点击时会拿到循环结束后的 i（导致 currentPreset 越界，主界面显示“自定义”）
                    string pname = presets[i].presetName;
                    string title = Locale.GetOther("preset" + pname);
                    string desc = Locale.GetOther("preset" + pname + "dsc");
                    string artKey = Array.IndexOf(PresetKeys, pname) >= 0 ? pname : PresetKeys[i % PresetKeys.Length];
                    BuildPresetTile(x, y, TileW, TileH, title, desc, artKey, PresetTint[i % PresetTint.Length], sel, false,
                        delegate { SelectPreset(presetIdx, pname); }, -1);
                }
                else
                {
                    int ci = i - presets.Count;
                    sel = _selectedCustom == ci;
                    CustomDifficultyData cd = customs[ci];
                    string artKey = (!string.IsNullOrEmpty(cd.icon) && Array.IndexOf(PresetKeys, cd.icon) >= 0) ? cd.icon : "normal";
                    // 自定义简介：有就显示，没有就留空（不再回退成固定说明文字）。
                    BuildPresetTile(x, y, TileW, TileH, cd.name, string.IsNullOrEmpty(cd.desc) ? "" : cd.desc, artKey, 0x3a5a6a, sel, true,
                        delegate { SelectCustom(ci); }, ci);
                }
            }
            int rows = (total + cols - 1) / cols;
            float contentH = rows * RowPitch + 10f;
            _gridContent.sizeDelta = new Vector2(0f, contentH);
            _gridScroll.step = RowPitch;
            _gridScroll.snapStep = RowPitch;
            _gridScroll.minY = 0f;
            _gridScroll.maxY = Mathf.Max(0f, contentH - _gridView.rect.height);
            UpdateSaveButtons();
        }

        private void BuildPresetTile(float x, float y, float w, float h, string title, string desc, string artKey, int tint, bool selected, bool custom, Action onClick, int editIndex)
        {
            Button b = Ui.Area(_gridContent, "Tile");
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);

            Image bg = Ui.Rounded(rt, "Bg", 0x101820, 0.98f, 5);
            Ui.Fill(bg.rectTransform);

            // 卡面：对应色调的渐变底 + 光晕 + 原版难度人物图画（不再用简单图标代替）。
            Image grad = Ui.Sprite(rt, "Grad", SpriteBank.VGrad(tint, 0x0c1218, 0.82f, 0.98f), 0xffffff, 1f);
            Ui.Fill(grad.rectTransform, 2f, 2f, 2f, 2f);
            Image glow = Ui.Sprite(rt, "Glow", SpriteBank.Glow(), 0xffffff, 0.22f);
            Ui.Place(glow.rectTransform, Ui.TC, Ui.TC, 0f, -102f, 256f, 256f);
            RawImage art = null;
            try { art = M.Art.Image(rt, artKey); }
            catch { art = M.Art.Image(rt, "normal"); }
            // 人物图略上移，给下方标题留出空隙（原来标题压在图片下缘上）。
            Ui.Place(art.rectTransform, Ui.TC, Ui.TC, 0f, -90f, 182f, 182f);

            // 底部渐变压暗，保证名称/介绍文字清晰且不溢出卡片。
            Image shade = Ui.Sprite(rt, "Shade", SpriteBank.VGrad(0x050b12, 0x050b12, 0.02f, 0.97f), 0xffffff, 1f);
            Ui.Fill(shade.rectTransform, 2f, 2f, 2f, 2f);

            // 自定义难度：左上角“编辑”按钮（改名/换图/删除），右上角仍是选中勾。
            if (custom)
            {
                Button eb = Ui.Area(rt, "EditBtn");
                RectTransform ert = eb.GetComponent<RectTransform>();
                Ui.Place(ert, Ui.TL, Ui.TL, 8f, -8f, 58f, 28f);
                Image ebg = Ui.Rounded(ert, "Bg", 0x0b131a, 0.92f, 3);
                Ui.Fill(ebg.rectTransform);
                Text et = Ui.Txt(ert, "T", I18n.T("start.edit"), 14, Theme.Accent2, TextAnchor.MiddleCenter, 1f, true);
                Ui.Fill(et.rectTransform);
                HoverFx efx = eb.GetComponent<HoverFx>();
                efx.autoTint = true; efx.tint = ebg;
                efx.normal = Theme.C(0x0b131a, 0.92f); efx.hover = Theme.C(0x1f3342, 0.96f); efx.press = Theme.C(0x081018, 0.96f);
                int ci2 = editIndex;
                efx.onClick = delegate { OpenCustomEditor(ci2); };
            }

            // 选中：白框 + 勾
            if (selected)
            {
                // 选中描边：内缩 1.5px 并扣掉边框厚度，四角齐平不凸出（修掉卡片角上的白色小凸起）。
                Image t1 = Ui.Img(rt, "B1", 0xffffff, 0.95f); Ui.Place(t1.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, w - 3f, 3f);
                Image t2 = Ui.Img(rt, "B2", 0xffffff, 0.95f); Ui.Place(t2.rectTransform, Ui.BC, Ui.BC, 0f, 1.5f, w - 3f, 3f);
                Image t3 = Ui.Img(rt, "B3", 0xffffff, 0.95f); Ui.Place(t3.rectTransform, Ui.ML, Ui.ML, 1.5f, 0f, 3f, h - 3f);
                Image t4 = Ui.Img(rt, "B4", 0xffffff, 0.95f); Ui.Place(t4.rectTransform, Ui.MR, Ui.MR, -1.5f, 0f, 3f, h - 3f);
                Image cb = Ui.Rounded(rt, "CkBox", 0xffffff, 0.95f, 4);
                Ui.Place(cb.rectTransform, Ui.TR, Ui.TR, -8f, -8f, 28f, 28f);
                Image ck = Ui.Icon(cb.transform, "Ck", "check", 0x1a2229, 1f, 20f);
                Ui.Place(ck.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 20f, 20f);
            }

            // 名称 & 介绍：都严格放在卡片内（描述用固定高度 + 截断，底边距 10px）。
            // 名称与介绍整体下移：标题不再与人物图重叠；描述区缩短以让出标题空间。
            Text nt = Ui.Txt(rt, "Name", title, 22, Theme.Text, TextAnchor.UpperLeft, 1f, true);
            Ui.Place(nt.rectTransform, Ui.BL, Ui.BL, 14f, 104f, w - 28f, 40f);
            Ui.Wrap(nt);
            nt.verticalOverflow = VerticalWrapMode.Truncate;
            nt.lineSpacing = 0.9f;
            if (!string.IsNullOrEmpty(desc))
            {
                // 简介字号放大，并给每张卡片独立的纵向滚动区域（滚轮/触摸拖动/右侧细滚动条）。
                RectTransform dv = Ui.Node(rt, "DescView");
                Ui.Place(dv, Ui.BL, Ui.BL, 12f, 8f, w - 24f, 90f);
                dv.gameObject.AddComponent<RectMask2D>();
                Image dvHit = dv.gameObject.AddComponent<Image>();
                dvHit.color = new Color(0f, 0f, 0f, 0f);
                dvHit.raycastTarget = true;
                WheelScroller dws = dv.gameObject.AddComponent<WheelScroller>();
                dws.viewport = dv;
                dws.step = 28f;
                dws.smoothTime = .12f;
                dws.barOffset = -2f;
                RectTransform dc = Ui.Node(dv, "DescContent");
                dc.anchorMin = new Vector2(0f, 1f); dc.anchorMax = new Vector2(1f, 1f); dc.pivot = new Vector2(0.5f, 1f);
                dc.anchoredPosition = Vector2.zero; dc.sizeDelta = new Vector2(0f, 100f);
                float descW = w - 40f;
                Text dt = Ui.Txt(dc, "Desc", desc, 13, 0xc6d4e1, TextAnchor.UpperLeft);
                dt.rectTransform.anchorMin = new Vector2(0f, 1f); dt.rectTransform.anchorMax = new Vector2(0f, 1f); dt.rectTransform.pivot = new Vector2(0f, 1f);
                dt.rectTransform.anchoredPosition = new Vector2(0f, 0f);
                dt.rectTransform.sizeDelta = new Vector2(descW, 100f);
                Ui.Wrap(dt);
                dt.verticalOverflow = VerticalWrapMode.Overflow;
                dt.lineSpacing = 1.06f;
                float textH = 90f;
                try { textH = Mathf.Max(30f, dt.preferredHeight + 6f); } catch { }
                dt.rectTransform.sizeDelta = new Vector2(descW, textH);
                dc.sizeDelta = new Vector2(0f, textH);
                dws.content = dc;
                dws.minY = 0f;
                dws.maxY = Mathf.Max(0f, textH - 90f);
            }

            // 悬停/按下时整卡轻微提亮 + 缩放（原 bg 被渐变遮住，用独立高亮层做反馈）。
            Image hl = Ui.Img(rt, "HoverHL", 0xffffff, 0f);
            Ui.Fill(hl.rectTransform);
            hl.raycastTarget = false;
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = hl; fx.autoTint = true; fx.whiteHover = false;
            fx.normal = new Color(1f, 1f, 1f, 0f); fx.hover = new Color(1f, 1f, 1f, 0.10f); fx.press = new Color(1f, 1f, 1f, 0.18f);
            fx.onClick = onClick;
        }

        private void SelectPreset(int idx, string presetName)
        {
            try
            {
                PreRunScript.instance.ApplyPreset(presetName);
                // 以预设名重新定位索引（同名顺序变化/闭包问题都不会让 currentPreset 越界）。
                int real = idx;
                List<RunSettingsPreset> presets = RunSettings.presets;
                for (int k = 0; k < presets.Count; k++)
                {
                    if (presets[k].presetName == presetName) { real = k; break; }
                }
                CurrentPreset = Mathf.Clamp(real, 0, Mathf.Max(0, presets.Count - 1));
                Log.Info("选择预设：" + presetName + " index=" + CurrentPreset + "（传入 " + idx + "）");
            }
            catch (Exception e) { Log.Error("应用预设失败", e); }
            _selectedCustom = -1;
            Store.SelectedCustom = -1;
            RebuildSide();
            RebuildPresets();
        }

        private void SelectCustom(int ci)
        {
            List<CustomDifficultyData> customs = Store.Diffs;
            if (ci < 0 || ci >= customs.Count) return;
            CustomDifficultyData cd = customs[ci];
            Dictionary<string, object> rs = RS;
            List<RunSetting> types = RunSettings.settingTypes;
            for (int i = 0; i < types.Count; i++)
            {
                RunSetting st = types[i];
                string sv;
                if (!cd.values.TryGetValue("v." + st.name, out sv)) continue;
                if (st is RunSettingBool) rs[st.name] = Store.PB(sv, false);
                else if (st is RunSettingFloat) rs[st.name] = Store.PF(sv, 0f);
                else if (st is RunSettingDropdown) rs[st.name] = Store.PI(sv, 0);
            }
            CurrentPreset = 6;
            _selectedCustom = ci;
            Store.SelectedCustom = ci;
            RebuildSide();
            RebuildPresets();
        }

        private void WriteCurrentDifficultyValues(CustomDifficultyData cd)
        {
            cd.values.Clear();
            Dictionary<string, object> rs = RS;
            List<RunSetting> types = RunSettings.settingTypes;
            for (int i = 0; i < types.Count; i++)
            {
                RunSetting st = types[i];
                if (!rs.ContainsKey(st.name)) continue;
                object v = rs[st.name];
                if (st is RunSettingBool) cd.values["v." + st.name] = ((bool)v) ? "1" : "0";
                else if (st is RunSettingFloat) cd.values["v." + st.name] = Store.F(Convert.ToSingle(v));
                else if (st is RunSettingDropdown) cd.values["v." + st.name] = Convert.ToInt32(v).ToString();
            }
        }

        /// <summary>点“保存自定义难度/保存为新难度”：先弹出编辑窗口填写名称、图片、简介，确认后再落盘。</summary>
        private void SaveCustom()
        {
            CustomDifficultyData draft = new CustomDifficultyData();
            draft.name = I18n.F("start.customname", Store.Diffs.Count + 1);
            int cur = CurrentPreset;
            draft.icon = (cur >= 0 && cur < PresetKeys.Length) ? PresetKeys[cur] : "normal";
            draft.desc = "";
            OpenCustomEditor(-1, true, draft);
        }

        /// <summary>覆盖当前选中的自定义难度：把左侧栏当前数值写入该条目，保留名称/图片。</summary>
        private void OverwriteSelectedCustom()
        {
            List<CustomDifficultyData> customs = Store.Diffs;
            if (_selectedCustom < 0 || _selectedCustom >= customs.Count)
            {
                Toast(I18n.T("start.overwrite.none"));
                return;
            }
            CustomDifficultyData cd = customs[_selectedCustom];
            WriteCurrentDifficultyValues(cd);
            Store.SaveDiffs();
            Store.SelectedCustom = _selectedCustom;
            CurrentPreset = 6;
            RebuildPresets();
            Toast(I18n.F("start.overwrite.done", cd.name));
            Log.Info("覆盖自定义难度配置：" + cd.name + " index=" + _selectedCustom);
        }

        // ------------------------------------------------------------------
        //  复制 / 读取难度到剪贴板（与游戏原版 PreRunScript.CopyToClipboard / PasteFromClipboard 互通）
        // ------------------------------------------------------------------
        private void CopyDifficultyToClipboard()
        {
            try
            {
                PreRunScript.instance.CopyToClipboard();
                Toast(I18n.T("start.copied"));
            }
            catch (Exception e)
            {
                Log.Warn("复制难度到剪贴板失败：" + e.Message);
                Toast(I18n.IsZh ? "复制失败：剪贴板不可用" : "Copy failed");
            }
        }

        private void PasteDifficultyFromClipboard()
        {
            try
            {
                string clip = GUIUtility.systemCopyBuffer;
                if (string.IsNullOrEmpty(clip)) { Toast(I18n.T("start.pastefail")); return; }
                // 先用原版同样的压缩格式校验，避免无效剪贴板内容被误报成功。
                string raw = PreRunScript.DecompressString(clip);
                if (string.IsNullOrEmpty(raw) || raw.TrimStart().Length == 0 || raw.TrimStart()[0] != '[') { Toast(I18n.T("start.pastefail")); return; }
                PreRunScript.instance.PasteFromClipboard();
                _selectedCustom = -1;
                CurrentPreset = 6;
                RebuildSide();
                RebuildPresets();
                Toast(I18n.T("start.pasteok"));
            }
            catch (Exception e)
            {
                Log.Warn("从剪贴板读取难度失败：" + e.Message);
                Toast(I18n.T("start.pastefail"));
            }
        }

        // ------------------------------------------------------------------
        //  自定义难度管理：重命名 / 换图 / 删除
        // ------------------------------------------------------------------
        private InputField NameInput(Transform parent, float x, float yTop, float w, float h, string value, int limit)
        {
            Image bg = Ui.Rounded(parent, "NameInput", 0x122238, 1f, 3);
            bg.raycastTarget = true;
            RectTransform rt = bg.rectTransform;
            Ui.Place(rt, Ui.TL, Ui.TL, x, -yTop, w, h);
            InputField f = rt.gameObject.AddComponent<InputField>();
            f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.contentType = InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = limit;
            f.caretWidth = 2;
            f.customCaretColor = true;
            f.caretColor = Theme.C(Theme.Accent2);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            Text t = Ui.Txt(rt, "Text", "", 19, Theme.Text, TextAnchor.MiddleLeft);
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(t.rectTransform, 10f, 0f, 10f, 0f);
            f.textComponent = t;
            Text ph = Ui.Txt(rt, "Ph", I18n.IsZh ? "输入名称…" : "Enter a name...", 19, 0x6d8298, TextAnchor.MiddleLeft);
            ph.supportRichText = false;
            Ui.Fill(ph.rectTransform, 10f, 0f, 10f, 0f);
            f.placeholder = ph;
            f.text = value ?? "";
            return f;
        }

        private InputField DescInput(Transform parent, float x, float yTop, float w, float h, string value, int limit)
        {
            Image bg = Ui.Rounded(parent, "DescInput", 0x122238, 1f, 3);
            bg.raycastTarget = true;
            RectTransform rt = bg.rectTransform;
            Ui.Place(rt, Ui.TL, Ui.TL, x, -yTop, w, h);
            InputField f = rt.gameObject.AddComponent<InputField>();
            f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.contentType = InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.MultiLineNewline;
            f.characterLimit = limit;
            f.caretWidth = 2;
            f.customCaretColor = true;
            f.caretColor = Theme.C(Theme.Accent2);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            Text t = Ui.Txt(rt, "Text", "", 16, Theme.Text, TextAnchor.UpperLeft);
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(t.rectTransform, 10f, 7f, 10f, 7f);
            f.textComponent = t;
            Text ph = Ui.Txt(rt, "Ph", I18n.IsZh ? "输入简介（可留空）…" : "Description (optional)...", 16, 0x6d8298, TextAnchor.UpperLeft);
            ph.supportRichText = false;
            Ui.Fill(ph.rectTransform, 10f, 7f, 10f, 7f);
            f.placeholder = ph;
            f.text = value ?? "";
            return f;
        }

        private void OpenCustomEditor(int ci, bool isNew = false, CustomDifficultyData draft = null)
        {
            List<CustomDifficultyData> customs = Store.Diffs;
            CloseEditDialog();
            CustomDifficultyData cd;
            if (isNew)
            {
                _editNew = true;
                _editIndex = -1;
                _newDraft = draft ?? new CustomDifficultyData();
                cd = _newDraft;
            }
            else
            {
                if (ci < 0 || ci >= customs.Count) return;
                _editNew = false;
                _editIndex = ci;
                _newDraft = null;
                cd = customs[ci];
            }
            _editIcon = (!string.IsNullOrEmpty(cd.icon) && Array.IndexOf(PresetKeys, cd.icon) >= 0) ? cd.icon : "normal";
            _editDeleteArmed = false;

            Image dim = Ui.Img(Root, "CustomEditDim", 0x000000, 0.62f);
            Ui.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            _editDialog = dim.gameObject;
            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 0f, 920f, 600f);
            Image bg = Ui.Rounded(box, "Bg", 0x18222b, 0.99f, 6);
            Ui.Fill(bg.rectTransform);

            Text title = Ui.Txt(box, "Title", _editNew ? I18n.T("start.save.dialog.title") : I18n.T("start.edit.title"), 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 28f, -18f, 500f, 38f);
            Button close = Ui.Area(box, "Close");
            RectTransform crt = close.GetComponent<RectTransform>();
            Ui.Place(crt, Ui.TR, Ui.TR, -18f, -16f, 40f, 40f);
            Image cbg = Ui.Rounded(crt, "Bg", 0x2a343d, 1f, 4);
            Ui.Fill(cbg.rectTransform);
            Ui.Place(Ui.Icon(crt, "I", "close", Theme.Text, 1f, 18).rectTransform, Ui.MC, Ui.MC, 0f, 0f, 18f, 18f);
            HoverFx cfx = close.GetComponent<HoverFx>();
            cfx.tint = cbg; cfx.normal = Theme.C(0x2a343d); cfx.hover = Theme.C(0x3b4a56); cfx.press = Theme.C(0x1c242a);
            cfx.onClick = CloseEditDialog;

            Text nl = Ui.Txt(box, "NameLabel", I18n.T("start.edit.name"), 18, 0xb6dcf6, TextAnchor.MiddleLeft);
            Ui.Place(nl.rectTransform, Ui.TL, Ui.TL, 32f, -84f, 100f, 40f);
            Ui.Fit(nl, 11);
            _editNameInput = NameInput(box, 132f, 82f, 720f, 42f, cd.name, 24);

            Text il = Ui.Txt(box, "ImageLabel", I18n.T("start.edit.image"), 18, 0xb6dcf6, TextAnchor.MiddleLeft);
            Ui.Place(il.rectTransform, Ui.TL, Ui.TL, 32f, -146f, 100f, 40f);
            Ui.Fit(il, 11);
            _editThumbs = Ui.Node(box, "Thumbs");
            Ui.Place(_editThumbs, Ui.TL, Ui.TL, 132f, -146f, 760f, 160f);
            BuildEditThumbs();

            Text dl = Ui.Txt(box, "DescLabel", I18n.T("start.edit.desc"), 18, 0xb6dcf6, TextAnchor.MiddleLeft);
            Ui.Place(dl.rectTransform, Ui.TL, Ui.TL, 32f, -330f, 100f, 40f);
            Ui.Fit(dl, 11);
            _editDescInput = DescInput(box, 132f, 326f, 720f, 82f, cd.desc, 160);
            Text hint = Ui.Txt(box, "Hint", I18n.IsZh ? "图片选自原版难度图；简介留空则不在卡片/主界面显示；保存后立即同步。" : "Pick an original artwork; an empty description is hidden on cards and home; changes apply on save.", 13, 0x8fa9bf, TextAnchor.MiddleLeft);
            Ui.Place(hint.rectTransform, Ui.TL, Ui.TL, 132f, -418f, 740f, 24f);
            Text vh = Ui.Txt(box, "ValueHint", I18n.T("start.edit.valuehint"), 13, 0x8fa9bf, TextAnchor.MiddleLeft);
            Ui.Place(vh.rectTransform, Ui.TL, Ui.TL, 132f, -446f, 760f, 24f);

            Button save = Ui.Area(box, "Save");
            RectTransform srt = save.GetComponent<RectTransform>();
            Ui.Place(srt, Ui.BL, Ui.BL, 28f, 24f, 190f, 44f);
            Image sbg2 = Ui.Rounded(srt, "Bg", 0x2d6b96, 1f, 4);
            Ui.Fill(sbg2.rectTransform);
            Ui.Fill(Ui.Txt(srt, "T", _editNew ? I18n.T("start.save.dialog.confirm") : I18n.T("start.edit.save"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
            HoverFx sfx2 = save.GetComponent<HoverFx>();
            sfx2.tint = sbg2; sfx2.normal = Theme.C(0x2d6b96); sfx2.hover = Theme.C(0x3987bc); sfx2.press = Theme.C(0x225474);
            sfx2.onClick = SaveEdit;

            Button del = Ui.Area(box, "Delete");
            RectTransform drt = del.GetComponent<RectTransform>();
            Ui.Place(drt, Ui.BL, Ui.BL, 232f, 24f, 230f, 44f);
            Image dbg = Ui.Rounded(drt, "Bg", 0x6a2f2c, 1f, 4);
            Ui.Fill(dbg.rectTransform);
            _editDeleteLabel = Ui.Txt(drt, "T", I18n.T("start.edit.delete"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(_editDeleteLabel.rectTransform);
            HoverFx dfx = del.GetComponent<HoverFx>();
            dfx.tint = dbg; dfx.normal = Theme.C(0x6a2f2c); dfx.hover = Theme.C(0x8a3c37); dfx.press = Theme.C(0x4e211f);
            dfx.onClick = DeleteEdit;
            _editDeleteBtn = del;
            if (_editNew) del.gameObject.SetActive(false);

            Button cancel = Ui.Area(box, "Cancel");
            RectTransform xrt = cancel.GetComponent<RectTransform>();
            Ui.Place(xrt, Ui.BR, Ui.BR, -28f, 24f, 140f, 44f);
            Image xbg = Ui.Rounded(xrt, "Bg", 0x26323c, 1f, 4);
            Ui.Fill(xbg.rectTransform);
            Ui.Fill(Ui.Txt(xrt, "T", I18n.T("start.edit.cancel"), 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
            HoverFx xfx = cancel.GetComponent<HoverFx>();
            xfx.tint = xbg; xfx.normal = Theme.C(0x26323c); xfx.hover = Theme.C(0x354652); xfx.press = Theme.C(0x1b232a);
            xfx.onClick = CloseEditDialog;
        }

        private void BuildEditThumbs()
        {
            if (_editThumbs == null) return;
            Ui.Clear(_editThumbs);
            for (int i = 0; i < PresetKeys.Length; i++)
            {
                string key = PresetKeys[i];
                bool sel = key == _editIcon;
                Button b = Ui.Area(_editThumbs, "Pick" + i);
                RectTransform rt = b.GetComponent<RectTransform>();
                Ui.Place(rt, Ui.TL, Ui.TL, i * 122f, 0f, 110f, 150f);
                Image bg = Ui.Rounded(rt, "Bg", sel ? 0x263c50 : 0x111a21, 1f, 4);
                Ui.Fill(bg.rectTransform);
                RawImage art = null;
                try { art = M.Art.Image(rt, key); } catch { }
                if (art != null) Ui.Place(art.rectTransform, Ui.TC, Ui.TC, 0f, -22f, 96f, 96f);
                Text lab = Ui.Txt(rt, "L", Locale.GetOther("preset" + key), 15, sel ? Theme.Text : 0xb6c6d4, TextAnchor.MiddleCenter, 1f, sel);
                Ui.Place(lab.rectTransform, Ui.BC, Ui.BC, 0f, 8f, 104f, 24f);
                if (sel)
                {
                    Image t1 = Ui.Img(rt, "B1", 0xffffff, 0.95f); Ui.Place(t1.rectTransform, Ui.TC, Ui.TC, 0f, -1.5f, 107f, 3f);
                    Image t2 = Ui.Img(rt, "B2", 0xffffff, 0.95f); Ui.Place(t2.rectTransform, Ui.BC, Ui.BC, 0f, 1.5f, 107f, 3f);
                    Image t3 = Ui.Img(rt, "B3", 0xffffff, 0.95f); Ui.Place(t3.rectTransform, Ui.ML, Ui.ML, 1.5f, 0f, 3f, 147f);
                    Image t4 = Ui.Img(rt, "B4", 0xffffff, 0.95f); Ui.Place(t4.rectTransform, Ui.MR, Ui.MR, -1.5f, 0f, 3f, 147f);
                }
                HoverFx fx = b.GetComponent<HoverFx>();
                fx.tint = bg; fx.normal = Theme.C(sel ? 0x263c50 : 0x111a21); fx.hover = Theme.C(0x263c50); fx.press = Theme.C(0x1b2a36);
                string k2 = key;
                fx.onClick = delegate { _editIcon = k2; BuildEditThumbs(); };
            }
        }

        private void SaveEdit()
        {
            List<CustomDifficultyData> customs = Store.Diffs;
            if (_editNew)
            {
                // 保存为新难度：把当前左侧数值 + 名称/图片/简介写入新条目。
                CustomDifficultyData cdNew = _newDraft ?? new CustomDifficultyData();
                cdNew.name = _editNameInput != null ? (_editNameInput.text ?? "").Trim() : "";
                if (cdNew.name.Length == 0) cdNew.name = I18n.F("start.customname", customs.Count + 1);
                if (cdNew.name.Length > 24) cdNew.name = cdNew.name.Substring(0, 24);
                cdNew.icon = _editIcon;
                cdNew.desc = _editDescInput != null ? (_editDescInput.text ?? "").Trim() : "";
                if (cdNew.desc.Length > 160) cdNew.desc = cdNew.desc.Substring(0, 160);
                WriteCurrentDifficultyValues(cdNew);
                customs.Add(cdNew);
                Store.SaveDiffs();
                Store.SelectedCustom = customs.Count - 1;
                _selectedCustom = customs.Count - 1;
                CurrentPreset = 6;
                CloseEditDialog();
                RebuildSide();
                RebuildPresets();
                Toast(I18n.F("start.saved", cdNew.name) + I18n.T("start.saved.hint"));
                Log.Info("保存自定义难度：" + cdNew.name + "（条目数=" + customs.Count + "）");
                return;
            }
            if (_editIndex < 0 || _editIndex >= customs.Count) { CloseEditDialog(); return; }
            int idx = _editIndex;
            bool wasSelected = _selectedCustom == idx;
            CustomDifficultyData cd = customs[idx];
            string nm = _editNameInput != null ? (_editNameInput.text ?? "").Trim() : "";
            if (nm.Length == 0) nm = cd.name;
            if (nm.Length > 24) nm = nm.Substring(0, 24);
            cd.name = nm;
            cd.icon = _editIcon;
            cd.desc = _editDescInput != null ? (_editDescInput.text ?? "").Trim() : "";
            if (cd.desc.Length > 160) cd.desc = cd.desc.Substring(0, 160);
            Store.SaveDiffs();
            CloseEditDialog();
            if (wasSelected)
            {
                // 正在编辑当前选中的自定义难度：保留左侧栏里尚未覆盖的数值修改。
                CurrentPreset = 6;
                RebuildPresets();
            }
            else
            {
                // 编辑的是别的自定义难度：切到它并载入它保存的数值，避免“选中了但它和左侧栏不一致”。
                SelectCustom(idx);
            }
            Toast(I18n.F("start.edit.saved", cd.name));
        }

        private void DeleteEdit()
        {
            List<CustomDifficultyData> customs = Store.Diffs;
            if (_editIndex < 0 || _editIndex >= customs.Count) { CloseEditDialog(); return; }
            if (!_editDeleteArmed)
            {
                _editDeleteArmed = true;
                if (_editDeleteLabel != null) _editDeleteLabel.text = I18n.T("start.edit.deleteconfirm");
                return;
            }
            string nm = customs[_editIndex].name;
            customs.RemoveAt(_editIndex);
            Store.SaveDiffs();
            if (_selectedCustom == _editIndex) { _selectedCustom = -1; Store.SelectedCustom = -1; }
            else if (_selectedCustom > _editIndex) { _selectedCustom--; Store.SelectedCustom = _selectedCustom; }
            CurrentPreset = 6;
            CloseEditDialog();
            RebuildPresets();
            Toast(I18n.F("start.edit.deleted", nm));
        }

        private void CloseEditDialog()
        {
            if (_editDialog != null)
            {
                UnityEngine.Object.Destroy(_editDialog);
                _editDialog = null;
            }
            _editThumbs = null; _editNameInput = null; _editDescInput = null; _editDeleteLabel = null; _editDeleteBtn = null;
            _editIndex = -1; _editDeleteArmed = false; _editNew = false; _newDraft = null;
        }

        private void Toast(string s) { _toast.text = s; _toastT = 2.5f; }

        // ------------------------------------------------------------------
        //  继续冒险（读档）
        // ------------------------------------------------------------------
        private void OpenSavesDialog()
        {
            if (_savesDialog != null) return;
            Image dim = Ui.Img(Root, "SavesDim", 0x000000, 0.55f);
            Ui.Fill(dim.rectTransform);
            dim.raycastTarget = true;
            _savesDialog = dim.gameObject;

            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 0f, 820f, 640f);
            Image bg = Ui.Rounded(box, "Bg", 0x1b232a, 0.98f, 6);
            Ui.Fill(bg.rectTransform);
            Text title = Ui.Txt(box, "Title", I18n.IsZh ? "存档列表" : "Saves", 26, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 26f, -16f, 400f, 36f);

            Button close = Ui.Area(box, "Close");
            RectTransform crt = close.GetComponent<RectTransform>();
            Ui.Place(crt, Ui.TR, Ui.TR, -18f, -14f, 40f, 40f);
            Image cbg = Ui.Rounded(crt, "Bg", 0x2a343d, 1f, 4);
            Ui.Fill(cbg.rectTransform);
            Image ci = Ui.Icon(crt, "I", "close", Theme.Text, 1f, 18f);
            Ui.Place(ci.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 18f, 18f);
            HoverFx cfx = close.GetComponent<HoverFx>();
            cfx.tint = cbg; cfx.normal = Theme.C(0x2a343d); cfx.hover = Theme.C(0x3b4a56); cfx.press = Theme.C(0x1c242a);
            cfx.onClick = CloseSavesDialog;

            // 列表区域
            RectTransform view = Ui.Node(box, "View");
            Ui.Fill(view, 16f, 64f, 16f, 16f);
            view.gameObject.AddComponent<RectMask2D>();
            Image vh = view.gameObject.AddComponent<Image>(); vh.color = new Color(0, 0, 0, 0f); vh.raycastTarget = true;
            WheelScroller sc = view.gameObject.AddComponent<WheelScroller>();
            sc.viewport = view; sc.step = 80f;
            RectTransform content = Ui.Node(view, "Content");
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0f, 100f);
            sc.content = content;

            List<SaveEntry> sp = GameBridge.GetSaves();
            List<SaveEntry> mp = GameBridge.GetEditionMultiplayerSaves();
            float y = 0f;

            y = SaveSectionHeader(content, (I18n.IsZh ? "单机存档（两版共用）" : "Single-player saves (shared)") + "  (" + sp.Count + ")", y);
            if (sp.Count == 0) y = SaveEmptyHint(content, I18n.IsZh ? "没有可继续的单机存档" : "No single-player saves found", y);
            else
            {
                for (int i = 0; i < sp.Count; i++)
                {
                    BuildSpSaveRow(content, sp[i], i, y);
                    y += 72f;
                }
            }
            y += 8f;
            string mpTitle = I18n.IsZh
                ? (TogetherApi.Coop ? "修饰版联机存档" : "官方版联机存档")
                : (TogetherApi.Coop ? "Co-op multiplayer saves" : "Official multiplayer saves");
            y = SaveSectionHeader(content, mpTitle + "  (" + mp.Count + ")", y);
            if (mp.Count == 0) y = SaveEmptyHint(content, I18n.IsZh ? "当前版本没有联机存档" : "No multiplayer saves for this edition", y);
            else
            {
                for (int i = 0; i < mp.Count; i++)
                {
                    BuildMpSaveRow(content, mp[i], i, y);
                    y += 72f;
                }
            }
            content.sizeDelta = new Vector2(0f, y + 8f);
            sc.minY = 0f;
            sc.maxY = Mathf.Max(0f, (y + 8f) - view.rect.height);
        }

        private static float SaveSectionHeader(RectTransform content, string label, float y)
        {
            Text sh = Ui.Txt(content, "SecH " + Mathf.RoundToInt(y), label, 17, Theme.Accent2, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(sh.rectTransform, Ui.TL, Ui.TL, 6f, -y - 2f, 700f, 28f);
            sh.raycastTarget = false;
            return y + 36f;
        }

        private static float SaveEmptyHint(RectTransform content, string text, float y)
        {
            Text e = Ui.Txt(content, "SecEmpty " + Mathf.RoundToInt(y), text, 17, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(e.rectTransform, Ui.TL, Ui.TL, 8f, -y - 2f, 700f, 28f);
            e.raycastTarget = false;
            return y + 48f;
        }

        private void BuildSpSaveRow(RectTransform content, SaveEntry se, int i, float y)
        {
            Button b = Ui.Area(content, "Save" + i);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(-8f, 64f);
            Image rbg = Ui.Rounded(rt, "Bg", 0x222c34, 1f, 4);
            Ui.Fill(rbg.rectTransform);
            Image badge = Ui.Rounded(rt, "Badge", 0x2f3d49, 1f, 4);
            Ui.Place(badge.rectTransform, Ui.ML, Ui.ML, 10f, 0f, 62f, 44f);
            Text depth = Ui.Txt(badge.transform, "D", (se.biome + 1).ToString(), 24, Theme.Accent2, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(depth.rectTransform);
            string charName = Locale.GetOther("char" + se.character + "short");
            if (charName == "char" + se.character + "short") charName = Store.CharKeys[Mathf.Clamp(se.character, 0, 2)];
            Text cn = Ui.Txt(rt, "Char", charName, 21, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(cn.rectTransform, Ui.ML, Ui.ML, 84f, 8f, 260f, 28f);
            TimeSpan ts = TimeSpan.FromSeconds(se.runTime);
            Text info = Ui.Txt(rt, "Info", I18n.T("start.saves.time") + " " + ts.ToString("hh\\:mm\\:ss") + "   ·   " + I18n.T("start.saves.dist") + " " + se.totalTraveled + "m   ·   " + se.mtime.ToString("yyyy-MM-dd HH:mm"), 14, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(info.rectTransform, Ui.ML, Ui.ML, 84f, -18f, 560f, 22f);
            if (se.cheated)
            {
                Text ch = Ui.Txt(rt, "Cheat", I18n.T("start.saves.cheat"), 14, Theme.Yellow, TextAnchor.MiddleRight);
                Ui.Place(ch.rectTransform, Ui.MR, Ui.MR, -14f, 0f, 120f, 24f);
            }
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = rbg; fx.normal = Theme.C(0x222c34); fx.hover = Theme.C(0x31404d); fx.press = Theme.C(0x1a2229);
            SaveEntry captured = se;
            fx.onClick = delegate
            {
                Log.Info("读取存档：" + System.IO.Path.GetFileName(captured.path));
                CloseSavesDialog();
                if (PlayerPrefs.GetInt("didbasiccourse", 0) == 0)
                    ShowTutorialPrompt(delegate { GameBridge.LoadRun(captured); }, TogetherApi.NetRunning);
                else
                    GameBridge.LoadRun(captured);
            };
        }

        private void BuildMpSaveRow(RectTransform content, SaveEntry se, int i, float y)
        {
            Button b = Ui.Area(content, "MpSave" + i);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(-8f, 64f);
            Image rbg = Ui.Rounded(rt, "Bg", 0x17242f, 1f, 4);
            Ui.Fill(rbg.rectTransform);
            Image badge = Ui.Rounded(rt, "Badge", 0x27384a, 1f, 4);
            Ui.Place(badge.rectTransform, Ui.ML, Ui.ML, 10f, 0f, 62f, 44f);
            Text depth = Ui.Txt(badge.transform, "D", (se.biome + 1).ToString(), 24, Theme.Accent2, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(depth.rectTransform);
            Text cn = Ui.Txt(rt, "Name", se.title.Length > 0 ? se.title : (I18n.IsZh ? "联机存档" : "Multiplayer save"), 20, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(cn.rectTransform, Ui.ML, Ui.ML, 84f, 8f, 480f, 28f);
            cn.raycastTarget = false;
            StringBuilder sb = new StringBuilder();
            sb.Append(I18n.IsZh ? "第 " : "Depth ").Append(se.biome + 1).Append(I18n.IsZh ? " 层" : "");
            if (se.runTime > 0f)
            {
                TimeSpan ts = TimeSpan.FromSeconds(se.runTime);
                sb.Append("  ·  ").Append(I18n.T("start.saves.time")).Append(" ").Append(ts.ToString("hh\\:mm\\:ss"));
            }
            if (se.totalTraveled > 0) sb.Append("  ·  ").Append(I18n.T("start.saves.dist")).Append(" ").Append(se.totalTraveled).Append("m");
            if (se.players > 0) sb.Append("  ·  ").Append(se.players).Append(I18n.IsZh ? " 人" : " players");
            if (se.host.Length > 0) sb.Append("  ·  ").Append(I18n.IsZh ? "主机 " : "Host ").Append(se.host.Length > 16 ? se.host.Substring(0, 15) + "…" : se.host);
            sb.Append("  ·  ").Append(se.mtime.ToString("yyyy-MM-dd HH:mm"));
            Text info = Ui.Txt(rt, "Info", sb.ToString(), 13, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(info.rectTransform, Ui.ML, Ui.ML, 84f, -18f, 520f, 20f);
            info.raycastTarget = false;
            string tagText = (I18n.IsZh ? "联机" : "MP") + (se.slot > 0 ? "" : (I18n.IsZh ? " · 旧版" : " · legacy")) + (se.cheated ? (I18n.IsZh ? " · 作弊" : " · cheated") : "");
            Text tag = Ui.Txt(rt, "Tag", tagText, 13, 0x9fb3c6, TextAnchor.MiddleRight);
            Ui.Place(tag.rectTransform, Ui.MR, Ui.MR, -14f, 10f, 170f, 22f);
            tag.raycastTarget = false;
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = rbg; fx.normal = Theme.C(0x17242f); fx.hover = Theme.C(0x25384b); fx.press = Theme.C(0x101c27);
            SaveEntry captured = se;
            fx.onClick = delegate { RequestMpLoad(captured); };
        }

        private void RequestMpLoad(SaveEntry se)
        {
            if (se == null) return;
            CloseSavesDialog();
            if (se.slot <= 0)
            {
                Log.Info("读取旧版联机会话：" + System.IO.Path.GetFileName(se.path));
                GameBridge.LoadRun(se);
                return;
            }
            _pendingMpSlot = se.slot; _pendingMpStarted = false;
            _pendingMpAt = Time.unscaledTime + 1.8f;
            if (!TogetherApi.NetRunning)
            {
                bool ok = TogetherApi.Host();
                if (!ok) { _pendingMpSlot = 0; Toast(I18n.IsZh ? "启动主机失败，请在联机页手动读取" : "Failed to start host; load from Multiplayer."); return; }
            }
            Toast(I18n.IsZh ? "正在启动主机并读取联机存档…" : "Starting host and loading multiplayer save...");
        }

        private void CloseSavesDialog()
        {
            if (_savesDialog != null) { UnityEngine.Object.Destroy(_savesDialog); _savesDialog = null; }
        }

        private void Tutorial()
        {
            Log.Info("开始新手教程。");
            GameBridge.StartTutorial();
        }

        /// <summary>首次启动的教程提示集成在 CSTCU 内：不显示原版“在你走之前…”面板，也不把界面切回原版。
        /// proceed 为跳过教程后要继续执行的动作（开始/读档）；联机房间中仅提供“跳过教程并继续”。</summary>
        private void ShowTutorialPrompt(Action proceed, bool lobbyOnlySkip)
        {
            if (_tutorialDialog != null) { _tutorialProceed = proceed; return; }
            GameBridge.SuppressNativeTutorialWarning();
            _tutorialProceed = proceed;
            Image dim = Ui.Img(Root, "TutorialDim", 0x000000, 0.68f);
            Ui.Fill(dim.rectTransform); dim.raycastTarget = true;
            _tutorialDialog = dim.gameObject;
            RectTransform box = Ui.Node(dim.transform, "Box");
            Ui.Place(box, Ui.MC, Ui.MC, 0f, 0f, 820f, 390f);
            Image bg = Ui.Rounded(box, "Bg", 0x18222b, 0.99f, 6); Ui.Fill(bg.rectTransform);
            Image line = Ui.Img(box, "TopLine", 0x5ca8d8, .8f);
            Ui.Place(line.rectTransform, Ui.TC, Ui.TC, 0f, 0f, 820f, 2f);
            Text title = Ui.Txt(box, "Title", I18n.IsZh ? "在你走之前…" : "Before you go...", 28, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 30f, -22f, 700f, 42f);
            string body = lobbyOnlySkip
                ? (I18n.IsZh
                    ? "首次冒险：联机房间中不能开始新手教程。可先跳过，之后在“开始”页左下角点“新手教程”。\n\n跳过并继续？"
                    : "First run: the tutorial can't start in a multiplayer room. Skip for now; start it later from Tutorial at the bottom-left of the Start page.\n\nSkip the tutorial and continue?")
                : (I18n.IsZh
                    ? "首次冒险：可先完成新手教程（移动、拾取、生存），也可跳过。\n\n之后可在“开始”页左下角点“新手教程”。"
                    : "First run: the tutorial covers movement, items and survival, or skip it.\n\nStart it later from Tutorial at the bottom-left of the Start page.");
            Text b = Ui.Txt(box, "Body", body, 18, 0xd2dfeb, TextAnchor.UpperLeft);
            Ui.Place(b.rectTransform, Ui.TL, Ui.TL, 30f, -84f, 760f, 180f);
            Ui.Wrap(b); b.lineSpacing = 1.18f;
            if (!lobbyOnlySkip)
            {
                Button tut = Ui.Area(box, "TutorialBtn");
                RectTransform trt = tut.GetComponent<RectTransform>();
                Ui.Place(trt, Ui.BL, Ui.BL, 30f, 28f, 250f, 48f);
                Image tbg = Ui.Rounded(trt, "Bg", 0x2d6b96, 1f, 4); Ui.Fill(tbg.rectTransform);
                Ui.Fill(Ui.Txt(trt, "T", I18n.IsZh ? "开始教程" : "Start Tutorial", 19, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
                HoverFx tfx = tut.GetComponent<HoverFx>();
                tfx.tint = tbg; tfx.normal = Theme.C(0x2d6b96); tfx.hover = Theme.C(0x3987bc); tfx.press = Theme.C(0x225474);
                tfx.onClick = ConfirmTutorialStart;
            }
            Button skip = Ui.Area(box, "SkipBtn");
            RectTransform srt = skip.GetComponent<RectTransform>();
            Ui.Place(srt, Ui.BR, Ui.BR, -30f, 28f, 270f, 48f);
            Image sbg = Ui.Rounded(srt, "Bg", 0x26323c, 1f, 4); Ui.Fill(sbg.rectTransform);
            Ui.Fill(Ui.Txt(srt, "T", I18n.IsZh ? "跳过教程" : "Skip Tutorial", 18, Theme.Text, TextAnchor.MiddleCenter, 1f, true).rectTransform);
            HoverFx sfx = skip.GetComponent<HoverFx>();
            sfx.tint = sbg; sfx.normal = Theme.C(0x26323c); sfx.hover = Theme.C(0x354652); sfx.press = Theme.C(0x1b232a);
            sfx.onClick = ConfirmTutorialSkip;
        }

        private void ConfirmTutorialStart()
        {
            Log.Info("CSTCU 教程提示：开始新手教程。");
            CloseTutorialPrompt();
            _tutorialProceed = null;
            GameBridge.StartTutorial();
        }

        private void ConfirmTutorialSkip()
        {
            Log.Info("CSTCU 教程提示：跳过教程并继续。");
            GameBridge.MarkTutorialCompleted();
            Action a = _tutorialProceed;
            CloseTutorialPrompt();
            if (a != null) a();
        }

        private void CloseTutorialPrompt()
        {
            if (_tutorialDialog != null) { UnityEngine.Object.Destroy(_tutorialDialog); _tutorialDialog = null; }
            _tutorialProceed = null;
        }

        private void BeginRun()
        {
            if (PlayerPrefs.GetInt("didbasiccourse", 0) == 0)
            {
                // 客机不能自己开教程；主机开服后可以走沙盒/教程世界，因此首次提示也应允许主机“开始教程”。
                ShowTutorialPrompt(BeginRunProceed, TogetherApi.NetRunning && !TogetherApi.NetServer);
                return;
            }
            BeginRunProceed();
        }

        private void BeginRunProceed()
        {
            Log.Info("开始：渐隐到原版角色选择界面（当前预设 index=" + CurrentPreset + "）。");
            GameBridge.SaveSettings();
            M.HandOverToOriginal();
        }

        public override void Tick()
        {
            UpdateClientUi(false);
            if (_pendingMpSlot > 0)
            {
                if (!_pendingMpStarted && Time.unscaledTime >= _pendingMpAt)
                {
                    if (TogetherApi.NetRunning && TogetherApi.NetServer)
                    {
                        _pendingMpStarted = true;
                        int slot = _pendingMpSlot; _pendingMpSlot = 0;
                        if (!GameBridge.LoadMultiplayerSlot(slot)) Toast(I18n.IsZh ? "联机存档读取失败" : "Could not load multiplayer save");
                    }
                    else if (Time.unscaledTime > _pendingMpAt + 20f)
                    {
                        _pendingMpSlot = 0;
                        Toast(I18n.IsZh ? "启动主机超时，请在联机页手动读取" : "Host timed out; load from Multiplayer.");
                    }
                }
            }
            if (_toastT > 0f)
            {
                _toastT -= Time.unscaledDeltaTime;
                Color c = _toast.color; c.a = Mathf.Clamp01(_toastT * 2f); _toast.color = c;
            }
        }

        public override void OnHide()
        {
            _pendingMpSlot = 0;
            CloseSavesDialog();
            CloseEditDialog();
            CloseTutorialPrompt();
        }
    }
}