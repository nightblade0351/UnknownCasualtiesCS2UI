using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>全局好友/大厅成员栏：在所有页面右侧显示，鼠标悬停展开；全屏弹窗时自动收起。
    /// 槽位数量严格跟随联机规则“玩家人数上限”（1..200）；本地玩家占第 1 个，其余为在线成员或“空位”。
    /// 成员/空位总高度超过可视区域时，展开后右侧出现滚动条，并支持滚轮与拖动；槽位不再固定 12 个。</summary>
    public class LobbyRail
    {
        private readonly MenuRoot M;
        private RectTransform _rail;
        private CanvasGroup _details;
        private Text _session, _count;

        private const int MaxSlots = 200;       // Together 的 PLAYER_COUNT_LIMIT 上限为 200
        private const float RowH = 60f;
        private const float RowStep = 66f;
        private const float ViewTop = 70f;      // 顶部成员按钮 64 + 6
        private const float ViewBottom = 128f;  // 会话文字 + 底部网络按钮区域

        private sealed class Row
        {
            public RectTransform root;
            public Text name, sub, plus, q;
            public Image bar;
            public RawImage avatar;
        }

        private readonly List<Row> _rows = new List<Row>();
        private RectTransform _viewport, _content, _scrollTrack, _scrollHandle;
        private float _scrollY, _maxScroll, _progress, _leave, _refreshT;
        private bool _suppressed;

        public LobbyRail(MenuRoot menu, RectTransform parent)
        {
            M = menu;
            Build(parent);
        }

        private static string L(string cn, string en) { return I18n.IsZh ? cn : en; }

        private static Text Label(Transform p, string s, int size, Vector2 anchor, float x, float y, float w, float h,
                                  int col = 0xf3f7fc, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text t = Ui.Txt(p, "Label", s, size, col, align);
            t.supportRichText = false;
            Ui.Place(t.rectTransform, anchor, anchor, x, y, w, h);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(13, size);
            t.resizeTextMaxSize = size;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private static RectTransform Hit(Transform p, string name, Action fn)
        {
            Button b = Ui.Area(p, name);
            HoverFx f = b.GetComponent<HoverFx>();
            f.onClick = fn; f.autoTint = false;
            return (RectTransform)b.transform;
        }

        private static void Tint(RectTransform r)
        {
            Image im = Ui.Img(r, "Highlight", 0xffffff, 0f);
            Ui.Fill(im.rectTransform);
            HoverFx f = r.GetComponent<HoverFx>();
            f.autoTint = true; f.tint = im;
            f.whiteHover = false;
            f.normal = new Color(1f, 1f, 1f, 0f);
            f.hover = new Color(1f, 1f, 1f, .10f);
            f.press = new Color(1f, 1f, 1f, .18f);
        }

        private void Build(RectTransform parent)
        {
            _rail = Ui.Node(parent, "LobbyRail");
            _rail.anchorMin = Ui.BR; _rail.anchorMax = Ui.TR; _rail.pivot = Ui.MR;
            _rail.anchoredPosition = new Vector2(0f, -32f); _rail.sizeDelta = new Vector2(64f, -MenuRoot.TopBarH);
            // 展开时完全遮住下面的页面，避免右侧面板文字透出来（如“v5.5.9 · 主机”叠在“大厅成员”上）。
            Image bg = Ui.Img(_rail, "Background", 0x091525, 1f);
            Ui.Fill(bg.rectTransform);
            bg.raycastTarget = true;

            RectTransform info = Ui.Fill(Ui.Node(_rail, "Details"), 65f, 0f, 0f, 0f);
            _details = Ui.Group(info.gameObject);
            _details.alpha = 0f; _details.blocksRaycasts = false;
            Label(info, I18n.T("home.lobby"), 22, Ui.TL, 7, -12, 240, 40);
            _session = Label(info, "", 15, Ui.BL, 7, 86, 240, 36, 0xb8d4e7);

            RectTransform head = Hit(_rail, "Members", delegate { M.ShowPage(MenuRoot.PageMultiplayer); });
            Ui.Place(head, Ui.TL, Ui.TL, 0f, 0f, 64f, 64f);
            Ui.Place(Ui.Icon(head, "Person", "person", 0xe6eef7, 1, 23).rectTransform, Ui.TC, Ui.TC, 0f, -6f, 23f, 23f);
            _count = Label(head, "1", 15, Ui.BC, 0, 7, 58, 22, 0xffffff, TextAnchor.MiddleCenter);
            Tint(head);

            // 可滚动成员区：同时容纳头像槽与展开后的名字/角色，超出高度由 RectMask2D 裁剪并出现滚动条。
            _viewport = Ui.Node(_rail, "MemberViewport");
            _viewport.anchorMin = new Vector2(0f, 0f); _viewport.anchorMax = new Vector2(1f, 1f);
            _viewport.pivot = new Vector2(.5f, .5f);
            _viewport.offsetMin = new Vector2(0f, ViewBottom);
            _viewport.offsetMax = new Vector2(0f, -ViewTop);
            RectMask2D mask = _viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;

            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = new Vector2(0f, 0f);

            // 滚动条（仅展开且内容超出时显示）：右侧细轨道 + 可拖动滑块。
            _scrollTrack = Ui.Img(_rail, "ScrollTrack", 0x1b3247, .92f).rectTransform;
            _scrollTrack.anchorMin = new Vector2(1f, 1f); _scrollTrack.anchorMax = new Vector2(1f, 1f);
            _scrollTrack.pivot = new Vector2(1f, 1f);
            _scrollTrack.anchoredPosition = new Vector2(-8f, -ViewTop);
            _scrollTrack.sizeDelta = new Vector2(8f, 100f);
            _scrollTrack.gameObject.SetActive(false);
            _scrollHandle = Ui.Img(_scrollTrack, "Handle", 0x6ea8d2, .96f).rectTransform;
            _scrollHandle.anchorMin = new Vector2(0f, 1f); _scrollHandle.anchorMax = new Vector2(1f, 1f);
            _scrollHandle.pivot = new Vector2(.5f, 1f);
            _scrollHandle.anchoredPosition = Vector2.zero;
            _scrollHandle.sizeDelta = new Vector2(0f, 36f);

            RectTransform net = Hit(_rail, "Network", delegate { M.ShowPage(MenuRoot.PageMultiplayer); });
            net.anchorMin = Ui.BL; net.anchorMax = Ui.BR; net.pivot = Ui.BL;
            net.anchoredPosition = new Vector2(0f, 12f); net.sizeDelta = new Vector2(0f, 60f);
            Ui.Place(Ui.Icon(net, "NetworkIcon", "globe", 0xc2e4fb, 1, 26).rectTransform, Ui.ML, Ui.ML, 19f, 0f, 26f, 26f);
            Label(info, I18n.T("tab.mp"), 19, Ui.BL, 7f, 12f, 230f, 60f);
            Tint(net);

            Refresh(true);
        }

        private Row CreateRow(int i)
        {
            int k = i;
            RectTransform r = Hit(_content, "Slot" + i, delegate
            {
                if (k > 0) M.ShowPage(MenuRoot.PageMultiplayer);
            });
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -i * RowStep);
            r.sizeDelta = new Vector2(0f, RowH);
            Ui.Place(Ui.Img(r, "Tile", 0x23384d, .95f).rectTransform, Ui.ML, Ui.ML, 9f, 0f, 46f, 46f);
            RawImage av = M.Art.Image(r, "charhead1");
            Ui.Place(av.rectTransform, Ui.ML, Ui.ML, 10f, 0f, 44f, 44f);
            if (i == 0)
                Ui.Place(Ui.Img(r, "Online", 0x86e2a9).rectTransform, Ui.ML, Ui.ML, 47f, -19f, 8f, 8f);
            Text plus = Label(r, "+", 25, Ui.ML, 9f, 0f, 46f, 46f, 0xacc4d9, TextAnchor.MiddleCenter);
            Text q = Label(r, "?", 26, Ui.ML, 9f, 0f, 46f, 46f, 0xdcebf7, TextAnchor.MiddleCenter);
            q.gameObject.SetActive(false);
            Image bar = Ui.Img(r, "PColor" + i, 0x9de3ff, 1f);
            Ui.Place(bar.rectTransform, Ui.TL, Ui.TL, 65f, -6f, 3f, 40f);
            Text name = Label(r, "", 17, Ui.TL, 76f, 1f, 226f, 26f, i == 0 ? 0x9de3ff : 0xd4e1ef);
            Text sub = Label(r, "", 12, Ui.TL, 76f, -26f, 226f, 22f, 0x8fa9bf);
            Tint(r);
            return new Row { root = r, name = name, sub = sub, plus = plus, q = q, bar = bar, avatar = av };
        }

        private void EnsureRows(int count)
        {
            count = Mathf.Clamp(count, 1, MaxSlots);
            while (_rows.Count < count)
            {
                int i = _rows.Count;
                _rows.Add(CreateRow(i));
            }
        }

        /// <summary>展开状态按 Esc：先收起成员栏，不切换页面。</summary>
        public bool Dismiss()
        {
            if (_leave > 0f || _progress > .02f)
            {
                _suppressed = true; _leave = 0f;
                return true;
            }
            return false;
        }

        public void Tick(float dt)
        {
            if (_rail == null) return;
            dt = Mathf.Min(dt, .05f);
            bool inside = Application.isFocused && !M.Modal &&
                          RectTransformUtility.RectangleContainsScreenPoint(_rail, Input.mousePosition, null);
            if (!inside) _suppressed = false;
            if (inside && !_suppressed) _leave = .16f;
            else _leave -= dt;
            _progress = Mathf.MoveTowards(_progress, _leave > 0f ? 1f : 0f, dt / .21f);
            float t = Mathf.SmoothStep(0f, 1f, _progress);
            _rail.sizeDelta = new Vector2(64f + 260f * t, -MenuRoot.TopBarH);
            _details.alpha = Mathf.InverseLerp(.74f, 1f, t);
            _details.blocksRaycasts = t > .74f;

            UpdateScroll(t);
            _refreshT -= dt;
            if (_refreshT <= 0f) Refresh(false);
        }

        private void UpdateScroll(float t)
        {
            if (_viewport == null || _content == null) return;
            float viewH = _viewport.rect.height;
            float contentH = _content.rect.height;
            float maxScroll = Mathf.Max(0f, contentH - viewH);
            _maxScroll = maxScroll;

            bool overRail = RectTransformUtility.RectangleContainsScreenPoint(_rail, Input.mousePosition, null);
            if (maxScroll > .5f && overRail)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > .01f) _scrollY -= wheel * 84f;
            }

            bool expanded = t > .5f;
            bool showBar = expanded && maxScroll > .5f;
            if (_scrollTrack != null)
            {
                if (_scrollTrack.gameObject.activeSelf != showBar) _scrollTrack.gameObject.SetActive(showBar);
                if (showBar)
                {
                    float trackH = Mathf.Max(40f, viewH);
                    _scrollTrack.sizeDelta = new Vector2(8f, trackH);
                    float handleH = Mathf.Clamp(trackH * viewH / Mathf.Max(1f, contentH), 28f, trackH);
                    if (_scrollHandle != null) _scrollHandle.sizeDelta = new Vector2(0f, handleH);
                    // 拖动/点击滚动条：按鼠标在轨道内的纵向位置映射滚动位置。
                    if (Input.GetMouseButton(0) && RectTransformUtility.RectangleContainsScreenPoint(_scrollTrack, Input.mousePosition, null))
                    {
                        Vector3[] c = new Vector3[4];
                        _scrollTrack.GetWorldCorners(c);
                        float top = Mathf.Max(c[1].y, c[2].y);
                        float bottom = Mathf.Min(c[0].y, c[3].y);
                        float norm = Mathf.InverseLerp(bottom, top, Input.mousePosition.y);
                        _scrollY = (1f - norm) * maxScroll;
                    }
                }
            }
            _scrollY = Mathf.Clamp(_scrollY, 0f, maxScroll);
            _content.anchoredPosition = new Vector2(0f, _scrollY);
            if (showBar && _scrollHandle != null && _scrollTrack != null)
            {
                float trackH = _scrollTrack.rect.height;
                float handleH = _scrollHandle.rect.height;
                float yy = maxScroll > .001f ? (_scrollY / maxScroll) * Mathf.Max(0f, trackH - handleH) : 0f;
                _scrollHandle.anchoredPosition = new Vector2(0f, -yy);
            }
        }

        private static Color ReadablePlayerColor(byte r, byte g, byte b)
        {
            Color c = new Color(r / 255f, g / 255f, b / 255f, 1f);
            float lum = .299f * c.r + .587f * c.g + .114f * c.b;
            if (lum < .42f)
            {
                float k = .42f - lum;
                c.r = Mathf.Clamp01(c.r + k); c.g = Mathf.Clamp01(c.g + k); c.b = Mathf.Clamp01(c.b + k);
            }
            return c;
        }

        private void Refresh(bool force)
        {
            _refreshT = .55f;
            // 大厅成员主名称用玩家名称（配置的本地显示名 -> 联机用户名），不再拿所选角色名当成成员名。
            string display = Cs2UiPlugin.DisplayName.Value.Trim();
            if (display.Length == 0) display = TogetherApi.UserName;
            if (display.Length == 0) display = L("玩家", "Player");

            GameBridge.TogetherInfo tg = GameBridge.Together();
            bool installed = tg != null && tg.installed;
            bool online = installed && tg.running;
            int selChar = 0;
            try { selChar = Mathf.Clamp(PreRunScript.characterSelected, 0, 2); } catch { }

            // 成员信息优先取联机模组的真实玩家对象（名字/角色/芯片/颜色），不再把其它成员一律画成 Experiment。
            List<MpPlayer> structured = online ? TogetherApi.GetPlayers() : new List<MpPlayer>();
            MpPlayer localInfo = null;
            List<MpPlayer> others = new List<MpPlayer>();
            for (int i = 0; i < structured.Count; i++)
            {
                MpPlayer p = structured[i];
                if (p == null) continue;
                if (localInfo == null && (p.local || string.Equals(p.name, display, StringComparison.OrdinalIgnoreCase)))
                {
                    localInfo = p;
                    continue;
                }
                others.Add(p);
            }
            if (localInfo == null && (!online || !TogetherApi.LocalPlayerChosen))
            {
                // 单人/未开房：显示玩家自己的名字，头像用当前所选角色；
                // 联机客户端尚未被准入/尚未选角色：显示“？”+ 正在选择角色。
                localInfo = new MpPlayer();
                localInfo.name = display;
                localInfo.local = true;
                localInfo.hasCharacter = false;
                localInfo.hasChipInfo = false;
                localInfo.hasColor = false;
                localInfo.selectingCharacter = online;
                localInfo.characterChosen = !online;
            }
            // 若拿不到结构化列表，退回旧的字符串列表（角色/颜色未知时按默认显示）。
            if (online && structured.Count == 0 && tg.players != null)
            {
                for (int i = 0; i < tg.players.Count; i++)
                {
                    string s = (tg.players[i] ?? "").Trim();
                    if (s.Length == 0) continue;
                    if (s.EndsWith("★") || s == display) continue;
                    MpPlayer mp = new MpPlayer(); mp.name = s.Replace('\n', ' ').Replace('\r', ' ');
                    others.Add(mp);
                }
            }

            // 槽位总数严格等于联机规则“玩家人数上限”；本地玩家占第 1 个，其余为在线成员或“空位”。
            int maxSlots = tg != null ? Mathf.Clamp(tg.maxPlayers, 1, MaxSlots) : 4;
            if (!installed) maxSlots = 4;
            EnsureRows(maxSlots);
            int n = Mathf.Min(maxSlots, 1 + others.Count);
            if (_count != null) _count.text = n.ToString();
            string state = online ? ((I18n.IsZh ? (tg.isServer ? "主机" : "客户端") : (tg.isServer ? "HOST" : "CLIENT")) + "  /  " + n + " / " + maxSlots)
                : installed ? L("单人游戏", "Single player") : L("未安装联机模组", "Multiplayer mod missing");
            if (_session != null) _session.text = state;

            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                if (row == null || row.root == null) continue;
                bool active = i < maxSlots;
                if (row.root.gameObject.activeSelf != active) row.root.gameObject.SetActive(active);
                if (!active) continue;
                bool local = i == 0;
                bool occupied = i < n;
                MpPlayer p = local ? localInfo : (i - 1 < others.Count ? others[i - 1] : null);

                bool selecting = occupied && p != null && p.selectingCharacter;
                if (row.avatar != null) row.avatar.gameObject.SetActive(occupied && !selecting);
                if (row.q != null) row.q.gameObject.SetActive(selecting);
                if (occupied && !selecting)
                {
                    int ch = 0;
                    if (local && (p == null || !p.hasCharacter)) ch = selChar;
                    else if (p != null && p.hasCharacter) ch = p.character;
                    ch = Mathf.Clamp(ch, 0, 2);
                    try { row.avatar.texture = M.Art.Get("charhead" + (ch + 1)); } catch { }
                }
                if (row.plus != null) row.plus.text = occupied ? "" : "+";

                string nm = local ? (p != null && !string.IsNullOrEmpty(p.name) ? p.name : display) : (p != null ? p.name : "");
                if (string.IsNullOrEmpty(nm)) nm = local ? display : "";
                nm = nm.Replace('\n', ' ').Replace('\r', ' ').Trim();
                if (row.name != null)
                {
                    row.name.text = occupied ? nm : L("空位", "Empty slot");
                    Color nameCol = local ? Theme.C(0x9de3ff) : occupied ? Theme.C(0xd4e1ef) : Theme.C(0x8fa3b8);
                    if (occupied && p != null && p.hasColor) nameCol = ReadablePlayerColor(p.r, p.g, p.b);
                    else if (local && occupied) nameCol = Theme.C(0x9de3ff);
                    row.name.color = nameCol;
                }

                if (row.bar != null)
                {
                    bool showBar = occupied && p != null && p.hasColor && !selecting;
                    row.bar.enabled = showBar;
                    if (showBar) row.bar.color = new Color(p.r / 255f, p.g / 255f, p.b / 255f, 1f);
                }
                if (row.sub != null)
                {
                    string sub = "";
                    if (selecting) sub = L("正在选择角色", "Choosing character...");
                    else if (occupied && p != null)
                    {
                        // 联机时第二行保留角色 + 芯片；单人时只显示“本地玩家”，不显示角色名。
                        if (p.hasCharacter) sub = Store.CharKeys[Mathf.Clamp(p.character, 0, 2)];
                        if (p.hasChipInfo) sub += (sub.Length > 0 ? "  ·  " : "") + (p.unchipped ? L("无芯片", "No chip") : L("有芯片", "Chip"));
                        else if (!online && local) sub += (sub.Length > 0 ? "  ·  " : "") + L("本地玩家", "Local player");
                    }
                    row.sub.text = occupied ? sub : "";
                }
            }
            if (_content != null) _content.sizeDelta = new Vector2(0f, Mathf.Max(1, maxSlots) * RowStep);
            _scrollY = Mathf.Clamp(_scrollY, 0f, Mathf.Max(0f, _maxScroll));
        }
    }
}
