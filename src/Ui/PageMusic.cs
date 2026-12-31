using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>音乐盒装备页：方框列表（封面位：无封面显示「？」，同名多后缀显示「封面无法正常显示」）。</summary>
    public class PageMusic : PageBase
    {
        public override string Id { get { return MenuRoot.PageMusic; } }

        private RectTransform _viewport, _content;
        private WheelScroller _scroll;
        private Text _countLabel;
        private float _retryAt;

        private const float TileW = 176f, Cover = 176f, CellH = 232f, GapX = 12f, GapY = 12f;

        protected override void Build()
        {
            // 顶栏已显示「音乐盒装备」，这里不再重复标题；只保留一行数量。
            _countLabel = Ui.Txt(Root, "CountLabel", "", 17, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(_countLabel.rectTransform, Ui.TL, Ui.TL, 60f, -72f, 700f, 28f);

            _viewport = Ui.Node(Root, "Viewport");
            _viewport.anchorMin = new Vector2(0.5f, 0f); _viewport.anchorMax = new Vector2(0.5f, 1f); _viewport.pivot = new Vector2(0.5f, 0.5f);
            // 没有二级/三级菜单，列表直接占用上方空间：顶部只留一行数量，底部仅留 24px。
            _viewport.anchoredPosition = new Vector2(0f, -38f);
            _viewport.sizeDelta = new Vector2(1800f, -124f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = _viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0f); hit.raycastTarget = true;
            _scroll = _viewport.gameObject.AddComponent<WheelScroller>();
            _scroll.viewport = _viewport;
            _scroll.step = 110f;
            _scroll.barOffset = -6f; // 滚动条放在视口内侧右缘，避开右侧好友栏
            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero; _content.sizeDelta = new Vector2(0f, 100f);
            _scroll.content = _content;
        }

        public override void OnShow()
        {
            Rebuild();
        }

        public override void Tick()
        {
            if (_retryAt > 0f && Time.unscaledTime >= _retryAt) Rebuild();
        }

        private void Rebuild()
        {
            Ui.Clear(_content);
            SettingDropdown sd = GameBridge.MusicBoxDropdown;
            if (sd == null)
            {
                _countLabel.text = GameBridge.MusicBoxInstalled ? "" : I18n.T("tip.notinstalled");
                _retryAt = Time.unscaledTime + 1f;
                return;
            }
            _retryAt = 0f;
            string dataDir = GameBridge.MusicBoxDataDir();
            int count = sd.choices.Length;
            if (_countLabel != null)
                _countLabel.text = I18n.IsZh ? ("共 " + count + " 首音乐盒") : (count + " music kits");
            int cols = 9;
            float startX = 6f;
            float totalW = cols * TileW + (cols - 1) * GapX;
            float baseX = (1800f - totalW) * 0.5f;
            int equipped = Mathf.Clamp(sd.value, 0, count - 1);
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                int col = i % cols, row = i / cols;
                float x = baseX + col * (TileW + GapX);
                float y = row * (CellH + GapY);
                bool sel = i == equipped;
                string title = i == 0 ? I18n.T("music.default") : sd.choices[i];
                string folder = i == 0 || string.IsNullOrEmpty(dataDir) ? null : Path.Combine(dataDir, sd.choices[i]);
                BuildTile(_content, x, y, title, folder, sel, delegate { Equip(idx); });
            }
            int rows = (count + cols - 1) / cols;
            float contentH = rows * (CellH + GapY) + 10f;
            _content.sizeDelta = new Vector2(0f, contentH);
            _scroll.minY = 0f;
            _scroll.maxY = Mathf.Max(0f, contentH - _viewport.rect.height);
        }

        private void BuildTile(RectTransform parent, float x, float y, string title, string folder, bool equipped, Action onClick)
        {
            Button b = Ui.Area(parent, "Tile");
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(TileW, Cover);

            Image bg = Ui.Rounded(rt, "Bg", equipped ? 0x24303a : 0x171e24, 1f, 5);
            Ui.Fill(bg.rectTransform);

            // 封面判定（与音乐盒模组、主界面共用同一套缓存读取逻辑）
            int coverState = 0; // 0 无封面, 1 正常, 2 异常
            Texture2D tex = string.IsNullOrEmpty(folder) ? null : M.Art.Cover(folder, out coverState);

            RectTransform coverRt = Ui.Node(rt, "Cover");
            Ui.Fill(coverRt, 4f, 4f, 4f, 4f); // 封面在方框里居中铺满（原来底部多留 34px，导致封面/问号整体偏上）
            if (coverState == 1 && tex != null)
            {
                RawImage ri = coverRt.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                LobbyArt.Cover(ri); // 等比铺满（居中裁切）
            }
            else if (coverState == 2)
            {
                Text bad = Ui.Txt(coverRt, "Bad", I18n.T("music.coverbad"), 15, Theme.TextDim, TextAnchor.MiddleCenter);
                Ui.Fill(bad.rectTransform, 10f, 10f, 10f, 10f);
                Ui.Wrap(bad);
            }
            else
            {
                Image box = Ui.Rounded(coverRt, "Ph", 0x1e272e, 1f, 3);
                Ui.Fill(box.rectTransform, 6f, 6f, 6f, 6f);
                // 问号用固定正方形居中框（MC 锚点/轴心），不随 cover 文本行高偏移；避免全角“？”的左右留白造成视觉偏上/偏左。
                Text q = Ui.Txt(coverRt, "Q", "?", 64, Theme.TextDis, TextAnchor.MiddleCenter, 1f, true);
                Ui.Place(q.rectTransform, Ui.MC, Ui.MC, 0f, 0f, 96f, 96f);
                q.raycastTarget = false;
                q.horizontalOverflow = HorizontalWrapMode.Overflow;
                q.verticalOverflow = VerticalWrapMode.Overflow;
            }

            // 名称
            Text nm = Ui.Txt(rt, "Name", title, 15, equipped ? Theme.Text : Theme.TextDim, TextAnchor.UpperCenter, 1f, equipped);
            nm.rectTransform.anchorMin = new Vector2(0f, 0f); nm.rectTransform.anchorMax = new Vector2(1f, 0f);
            nm.rectTransform.pivot = new Vector2(0.5f, 0f);
            nm.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            nm.rectTransform.sizeDelta = new Vector2(4f, 28f);
            Ui.Wrap(nm);

            if (equipped)
            {
                // 选中高亮：描边（上/左/右/下四条）+ 勾
                Color acc = Theme.C(Theme.Accent2, 0.95f);
                // 选中描边：四边内缩 2px 且长度扣掉边框厚度，四角对齐不凸出（原来横线/竖线在角上伸出小角）。
                Image t1 = Ui.Img(rt, "B1", Theme.Accent2, 0.95f); Ui.Place(t1.rectTransform, Ui.TC, Ui.TC, 0f, -2f, TileW - 4f, 3f);
                Image t2 = Ui.Img(rt, "B2", Theme.Accent2, 0.95f); Ui.Place(t2.rectTransform, Ui.BC, Ui.BC, 0f, 2f, TileW - 4f, 3f);
                Image t3 = Ui.Img(rt, "B3", Theme.Accent2, 0.95f); Ui.Place(t3.rectTransform, Ui.ML, Ui.ML, 2f, 0f, 3f, Cover - 4f);
                Image t4 = Ui.Img(rt, "B4", Theme.Accent2, 0.95f); Ui.Place(t4.rectTransform, Ui.MR, Ui.MR, -2f, 0f, 3f, Cover - 4f);
                Image badge = Ui.Rounded(rt, "Badge", 0x141a1f, 0.92f, 4);
                Ui.Place(badge.rectTransform, Ui.TR, Ui.TR, -8f, -8f, 66f, 24f);
                Image ck = Ui.Icon(badge.transform, "Ck", "check", Theme.Accent2, 1f, 14f);
                Ui.Place(ck.rectTransform, Ui.ML, Ui.ML, 5f, 0f, 14f, 14f);
                Text bt = Ui.Txt(badge.transform, "T", I18n.T("music.equipped"), 13, Theme.Accent2, TextAnchor.MiddleLeft);
                Ui.Place(bt.rectTransform, Ui.ML, Ui.ML, 22f, 0f, 44f, 20f);
            }

            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(equipped ? 0x24303a : 0x171e24); fx.hover = Theme.C(equipped ? 0x2b3944 : 0x222d36); fx.press = Theme.C(0x141a1f);
            fx.scaleTarget = rt; fx.hoverScale = 1.035f; fx.pressScale = 0.975f;
            fx.onClick = onClick;
        }

        private void Equip(int idx)
        {
            SettingDropdown sd = GameBridge.MusicBoxDropdown;
            if (sd == null || sd.choices == null || idx < 0 || idx >= sd.choices.Length) return;
            bool ok = GameBridge.ApplyMusicBox(idx);
            if (!ok)
            {
                // 兜底：旧路径（部分版本里可能仍能应用）。
                try { sd.SetValue(idx); sd.Apply(); } catch (Exception e) { Log.Error("装备音乐盒失败", e); }
            }
            string name = idx == 0 ? I18n.T("music.default") : sd.choices[idx];
            Log.Info("装备音乐盒：" + name + (ok ? "（立即生效）" : "（回退路径）"));
            // 选中高亮/“已装备”徽标即时刷新，不再占用顶部文字行。
            Rebuild();
        }
    }
}