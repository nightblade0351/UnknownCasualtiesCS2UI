using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>主界面：原版 EXP 坐姿 + 原版等待画面洞口，配鼠标视差；左侧只保留“当前难度”和“音乐盒”两张卡。
    /// 好友/大厅成员栏已移到 LobbyRail，由 MenuRoot 全局显示。</summary>
    public class PageHome : PageBase
    {
        public override string Id { get { return MenuRoot.PageHome; } }

        private RawImage _actor, _shadow, _cover;
        private RawImage _glow, _overlayBack, _holidayLights, _holidayTree;
        private Text _difficulty, _music, _placeholder, _diffDesc, _diffHint;
        private Image _diffArrow, _musicArrow;
        private RawImage _badge;
        private string _charPrefix = "seat";
        private RectTransform _column;
        private readonly RectTransform[] _cards = new RectTransform[2];
        private Vector2 _actorBase, _shadowBase, _lastSize;
        private float _refreshT, _blinkWait, _blinkT;
        private int _blinkStep;
        private bool _blinking;
        private string _coverKey = "";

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

        protected override void Build()
        {
            // 原版主菜单的节日层（12/10–1/4 自动启用）：CaveBackground/ChristmasLights（彩灯）与
            // Floor/ChristmasLights（圣诞树/礼物）。之前提取背景时漏掉了它们，导致主界面少了暖光、显得更暗。
            bool holidays = false;
            try { holidays = SeasonalManager.GetSeasonalEvent() == SeasonalManager.SeasonalEventType.Holidays; } catch { }
            if (holidays)
            {
                _holidayLights = M.Art.Image(Root, "holidaylights");
                Ui.Fill(_holidayLights.rectTransform);
                _holidayTree = M.Art.Image(Root, "holidaytree");
                Ui.Fill(_holidayTree.rectTransform);
            }

            _shadow = M.Art.Image(Root, "shadow");
            _shadow.color = new Color(1f, 1f, 1f, .9f);
            _actor = M.Art.Image(Root, "seat0");

            // 原版 MenuBackground 在 Experiment 之上还有两层常驻叠加：Glow（back16，紫蓝色 0.48/0.37/1.0，α .69）
            // 与 Overlay（back18，蓝色）。它们同时影响背景和人物色调；之前没提取，所以主界面偏色、发暗。
            _glow = M.Art.Image(Root, "glow");
            Ui.Fill(_glow.rectTransform);
            _glow.color = new Color(0.48f, 0.37f, 1f, 0.69f);
            _overlayBack = M.Art.Image(Root, "overlayback");
            Ui.Fill(_overlayBack.rectTransform);
            _overlayBack.color = Color.white;

            // ---------- 左列卡片：只留“当前难度”和“音乐盒” ----------
            _column = Ui.Node(Root, "Cards");
            for (int i = 0; i < 2; i++)
            {
                int j = i;
                RectTransform r = _cards[i] = Hit(_column, "Card" + i, delegate
                {
                    if (j == 0) M.ShowPage(MenuRoot.PageStart);
                    else if (GameBridge.MusicBoxInstalled) M.ShowPage(MenuRoot.PageMusic);
                    else M.SetTip("tip.notinstalled", true);
                });
                Ui.Fill(Ui.Img(r, "Base", 0x142438).rectTransform);

                if (i == 0)
                {
                    _badge = M.Art.Image(r, "normal");
                    // 当前难度徽章：在标题栏与底部文字之间水平/垂直居中，避免之前靠右导致人物被卡片右缘裁切。
                    Ui.Place(_badge.rectTransform, Ui.TC, Ui.TC, 0f, -42f, 202f, 202f);
                    Ui.Fill(Ui.Sprite(r, "CaptionShade", SpriteBank.VGrad(0x05101c, 0x050f20, .05f, .99f), 0xffffff).rectTransform);
                }

                // 标题栏底条与卡片同宽（260），不再往右凸出。
                Ui.Place(Ui.Img(r, "HeaderShade", 0x061020, .42f).rectTransform, Ui.TL, Ui.TL, 0, 0, 260, 40);

                if (i == 0)
                {
                    Label(r, I18n.T("home.cur.difficulty"), 16, Ui.TL, 15, -5, 228, 30);
                    _difficulty = Label(r, "", 24, Ui.BL, 15, 40, 228, 44);
                    // 自定义简介：仅在自定义难度填写了简介时显示；否则显示“选择难度”提示。两者占同一块区域，避免与标题/图片重叠。
                    _diffDesc = Label(r, "", 12, Ui.BL, 15, 10, 207, 28, 0xc6d4e1, TextAnchor.UpperLeft);
                    _diffDesc.resizeTextForBestFit = false;
                    _diffDesc.fontSize = 12;
                    _diffDesc.lineSpacing = 0.9f;
                    _diffDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _diffDesc.verticalOverflow = VerticalWrapMode.Truncate;
                    _diffDesc.gameObject.SetActive(false);
                    _diffHint = Label(r, L("选择难度", "Choose difficulty"), 16, Ui.BL, 15, 14, 207, 28, 0xb6dcf6);
                    _diffArrow = Ui.Icon(r, "Arrow", "right", 0xd3edff, 1, 18);
                    Ui.Place(_diffArrow.rectTransform, Ui.BR, Ui.BR, -13, 19, 18, 18);
                    Tint(r);
                }
                else
                {
                    Label(r, L("音乐盒", "Music Box"), 16, Ui.TL, 15, -5, 228, 30);

                    // 小封面：108×108，居中放在卡片上部；封面外的深色底框保证无封面/异常时“？”也居中。
                    Image frame = Ui.Rounded(r, "CoverFrame", 0x0e1a26, 1f, 4);
                    Ui.Place(frame.rectTransform, Ui.TC, Ui.TC, 0f, -46f, 108f, 108f);
                    RectTransform coverRt = Ui.Node(frame.transform, "cover");
                    Ui.Fill(coverRt, 3f, 3f, 3f, 3f);
                    _cover = coverRt.gameObject.AddComponent<RawImage>();
                    _cover.raycastTarget = false; _cover.texture = null;
                    _cover.gameObject.SetActive(false);
                    // 固定正方形居中框 + 半角问号，避免全角问号/文本行高导致偏移（缺封面时问号必须居中）。
            _placeholder = Label(frame.transform, "?", 44, Ui.MC, 0f, 0f, 96f, 96f, 0xdcebf7, TextAnchor.MiddleCenter);
            _placeholder.horizontalOverflow = HorizontalWrapMode.Overflow;
            _placeholder.verticalOverflow = VerticalWrapMode.Overflow;

                    _music = Label(r, "", 16, Ui.TL, 14f, -158f, 232f, 36f, 0xf3f7fc, TextAnchor.MiddleCenter);
                    Label(r, L("打开音乐盒", "Open music kits"), 14, Ui.BL, 15, 12, 190, 22, 0xb6dcf6);
                    _musicArrow = Ui.Icon(r, "Arrow", "right", 0xd3edff, 1, 18);
                    Ui.Place(_musicArrow.rectTransform, Ui.BR, Ui.BR, -13, 18, 18, 18);
                    Tint(r);
                }
            }

            // 右下角白色按钮：打开“更换背景与角色”（设置仍在顶栏齿轮）。
            RectTransform lookBtn = Hit(Root, "LookBtn", delegate { M.ShowAppearanceDialog(); });
            Ui.Place(lookBtn, Ui.BR, Ui.BR, -98, 23, 42, 42);
            // 保持原来的白色圆形滑条图标（不改图标）；只是点击行为改为打开“更换背景与角色”。
            Ui.Fill(M.Art.Image(lookBtn, "sliders").rectTransform);
            HoverFx lfx = lookBtn.GetComponent<HoverFx>();
            // 悬停不再叠整块浅白方块；改为在白色圆圈内部叠一层圆形高亮（不超出圆圈）。
            lfx.whiteHover = false;
            Image hoverCircle = Ui.Sprite(lookBtn, "HoverCircle", SpriteBank.Circle(), 0xffffff, 0f);
            Ui.Place(hoverCircle.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 38f, 38f);
            hoverCircle.raycastTarget = false;
            lfx.tint = hoverCircle;
            lfx.autoTint = true;
            lfx.normal = new Color(1f, 1f, 1f, 0f);
            lfx.hover = new Color(1f, 1f, 1f, 0.16f);
            lfx.press = new Color(1f, 1f, 1f, 0.26f);
            lfx.onEnter = delegate { M.SetTip(I18n.T("home.appearance.btn")); };
            lfx.onExit = delegate { M.ClearTip(I18n.T("home.appearance.btn")); };

            ApplyLook();
            Layout();
        }

        /// <summary>应用主界面外观：背景是“原版洞口”时保留节日/Glow/Overlay 层，选加载/等待图时只留背景与角色；角色取设置里的展示角色。</summary>
        internal void ApplyLook()
        {
            _charPrefix = HomeLook.CharacterPrefix();
            _actor.texture = M.Art.Get(_charPrefix + "0");
            bool cave = HomeLook.IsCave;
            if (_glow != null) _glow.gameObject.SetActive(cave);
            if (_overlayBack != null) _overlayBack.gameObject.SetActive(cave);
            if (_holidayLights != null) _holidayLights.gameObject.SetActive(cave);
            if (_holidayTree != null) _holidayTree.gameObject.SetActive(cave);
            _blinking = false; _blinkStep = 0; _blinkT = 0f;
            _blinkWait = UnityEngine.Random.Range(3.5f, 7f);
            _lastSize = Vector2.zero;
            Layout();
        }

        private void Layout()
        {
            Vector2 size = Root.rect.size;
            if (size.y < 1f || (size - _lastSize).sqrMagnitude < .01f) return;
            _lastSize = size;
            float w = size.x, h = size.y, cx = w * 0.492f;
            // BC 锚点的 anchoredPosition.x 是相对屏幕中线的偏移，不是绝对画布坐标。
            float ax = cx - w * 0.5f;
            float ah = Mathf.Min(h * 0.53f, w * 0.41f);
            Texture2D at = _actor != null ? _actor.texture as Texture2D : null;
            float aspect = (at != null && at.height > 0) ? (float)at.width / at.height : (605f / 455f);
            float aw = ah * aspect;
            _actorBase = new Vector2(ax, h * 0.157f);
            Ui.Place(_actor.rectTransform, Ui.BC, Ui.BC, _actorBase.x, _actorBase.y, aw, ah);
            _shadowBase = new Vector2(ax, h * 0.138f);
            Ui.Place(_shadow.rectTransform, Ui.BC, Ui.BC, _shadowBase.x, _shadowBase.y, aw * .62f, h * .07f);

            // 当前难度 330 高；音乐盒 232 高（封面 108，比原来的整卡封面小很多）。
            // 两张卡片贴左下角摆放（不再占据左上角），底部留 24px。
            const float diffH = 330f, musicH = 232f, gap = 9f, bottom = 24f;
            Ui.Place(_column, Ui.BL, Ui.BL, 16f, bottom, 260f, diffH + gap + musicH);
            if (_cards[0] != null) Ui.Place(_cards[0], Ui.BL, Ui.BL, 0f, musicH + gap, 260f, diffH);
            if (_cards[1] != null) Ui.Place(_cards[1], Ui.BL, Ui.BL, 0f, 0f, 260f, musicH);
            if (_cover != null && _cover.gameObject.activeSelf) LobbyArt.Cover(_cover);
            if (_holidayLights != null) LobbyArt.Cover(_holidayLights);
            if (_holidayTree != null) LobbyArt.Cover(_holidayTree);
            if (_glow != null) LobbyArt.Cover(_glow);
            if (_overlayBack != null) LobbyArt.Cover(_overlayBack);
        }

        public override void OnShow()
        {
            _blinking = false; _blinkStep = 0;
            _blinkWait = UnityEngine.Random.Range(3.5f, 7f);
            _blinkT = 0f;
            _coverKey = "";
            _lastSize = Vector2.zero;
            ApplyLook();
            Refresh(true);
        }

        public override void OnHide()
        {
            _blinking = false;
            if (_actor != null) _actor.texture = M.Art.Get(_charPrefix + "0");
        }

        public override void Tick()
        {
            Layout();
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);

            // 鼠标视差：EV 角色与阴影比远景背景移动得少一点。
            Vector2 p = M.Parallax(.052f);
            _actor.rectTransform.anchoredPosition = _actorBase + p;
            _shadow.rectTransform.anchoredPosition = _shadowBase + p;

            // 原版大厅的偶尔眨眼。
            if (!_blinking)
            {
                _blinkWait -= dt;
                if (_blinkWait <= 0f) { _blinking = true; _blinkStep = 0; _blinkT = 0f; }
            }
            else
            {
                _blinkT -= dt;
                if (_blinkT <= 0f)
                {
                    _blinkStep++; _blinkT = .078f;
                    int[] seq = { 1, 2, 1, 0 };
                    if (_blinkStep >= seq.Length) { _blinking = false; _actor.texture = M.Art.Get(_charPrefix + "0"); _blinkWait = UnityEngine.Random.Range(4f, 8f); }
                    else _actor.texture = M.Art.Get(_charPrefix + seq[_blinkStep]);
                }
            }

            _refreshT -= dt;
            if (_refreshT <= 0f) Refresh(false);
        }

        private void Refresh(bool force)
        {
            _refreshT = .55f;
            RefreshDifficulty();

            // 音乐盒：卡片直接显示当前装备音乐盒的小封面与名称。
            SettingDropdown sd = GameBridge.MusicBoxDropdown;
            bool installed = sd != null || GameBridge.MusicBoxInstalled;
            _musicArrow.gameObject.SetActive(installed);
            int idx = -1; string kitName = ""; string folder = null;
            if (sd != null)
            {
                idx = Mathf.Clamp(sd.value, 0, sd.choices.Length - 1);
                kitName = idx == 0 ? L("游戏默认", "Game default") : sd.choices[idx];
                if (idx > 0)
                {
                    string dir = GameBridge.MusicBoxDataDir();
                    if (!string.IsNullOrEmpty(dir)) folder = Path.Combine(dir, sd.choices[idx]);
                }
                _music.text = kitName;
            }
            else
            {
                _music.text = installed ? "" : L("未安装音乐盒", "Music box mod missing");
            }
            string key = (folder ?? "") + "|" + idx + "|" + installed;
            if (force || key != _coverKey)
            {
                _coverKey = key;
                int coverState = 0;
                Texture2D tex = folder != null ? M.Art.Cover(folder, out coverState) : null;
                bool showCover = coverState == 1 && tex != null;
                _cover.gameObject.SetActive(showCover);
                if (showCover)
                {
                    _cover.texture = tex;
                    _cover.color = Color.white;
                    LobbyArt.Cover(_cover);
                }
                _placeholder.gameObject.SetActive(!showCover);
                string ph;
                int fs;
                if (!installed) { ph = L("未安装", "Missing"); fs = 15; }
                else if (coverState == 2) { ph = I18n.T("music.coverbad"); fs = 14; }
                else { ph = "?"; fs = 44; }
                _placeholder.text = ph;
                _placeholder.resizeTextMaxSize = fs;
                _placeholder.resizeTextMinSize = Mathf.Min(12, fs);
                _placeholder.fontSize = fs;
            }
        }

        private void RefreshDifficulty()
        {
            string diff = I18n.T("start.custom.tag");
            string key = "normal";
            bool custom = false;
            string customDesc = null;
            try
            {
                int ci = Store.SelectedCustom;
                List<CustomDifficultyData> diffs = Store.Diffs;
                if (ci >= 0 && ci < diffs.Count)
                {
                    // 主界面同步当前自定义难度：名称显示“自定义名称（自定义难度）”，图片用所选图片，简介有才显示。
                    CustomDifficultyData cd = diffs[ci];
                    custom = true;
                    string tag = I18n.T("start.custom");
                    diff = (cd.name ?? "") + (I18n.IsZh ? "（" + tag + "）" : " (" + tag + ")");
                    string k = (cd.icon ?? "normal").ToLowerInvariant();
                    if (Array.IndexOf(new string[] { "relaxed", "normal", "paradise", "desolate", "unchipped", "endless" }, k) >= 0) key = k;
                    customDesc = cd.desc;
                }
            }
            catch { }
            if (!custom)
            {
                try
                {
                    PreRunScript pre = GameBridge.Pre;
                    if (pre != null)
                    {
                        int pi = pre.currentPreset;
                        if (pi >= 0 && pi < RunSettings.presets.Count)
                        {
                            string id = RunSettings.presets[pi].presetName;
                            diff = Locale.GetOther("preset" + id);
                            string k = id.ToLowerInvariant();
                            if (Array.IndexOf(new string[] { "relaxed", "normal", "paradise", "desolate", "unchipped", "endless" }, k) >= 0) key = k;
                        }
                    }
                }
                catch { }
            }
            _difficulty.text = diff;
            if (_badge != null) _badge.texture = M.Art.Get(key);
            bool showDesc = custom && !string.IsNullOrEmpty(customDesc);
            if (_diffDesc != null)
            {
                _diffDesc.gameObject.SetActive(showDesc);
                if (showDesc) _diffDesc.text = customDesc;
            }
            if (_diffHint != null) _diffHint.gameObject.SetActive(!showDesc);
            if (_diffArrow != null) _diffArrow.gameObject.SetActive(!showDesc);
        }
    }
}
