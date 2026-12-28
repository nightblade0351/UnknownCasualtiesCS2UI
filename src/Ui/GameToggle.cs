using System;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>游戏原生风格的方形开关。
    /// 关闭（否）= 黑底白边方块（uiBlockSmall）；打开（是）= 反色白底黑边方块（gameblockon）。
    /// 按反馈：是的时候不再画勾，直接用整块白色表示“是”；白/黑对比明显。</summary>
    public static class GameToggle
    {
        public static RectTransform Create(Transform parent, MenuRoot menu, bool value, Action<bool> onChange,
            out Image block, out RawImage check, float boxSize = 28f, float hitSize = 42f)
        {
            Button b = Ui.Area(parent, "GameToggle");
            RectTransform root = b.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(hitSize, hitSize);
            Sprite offSprite = menu.Art.BlockSprite();
            Sprite onSprite = menu.Art.BlockOnSprite();
            Image blk = Ui.Sprite(root, "Block", offSprite, 0xffffff, 1f, Image.Type.Sliced);
            Ui.Place(blk.rectTransform, Ui.MC, Ui.MC, 0f, 0f, boxSize, boxSize);
            block = blk;
            RawImage ck = Ui.Node(root, "Check").gameObject.AddComponent<RawImage>();
            ck.texture = menu.Art.GameCheck();
            ck.raycastTarget = false;
            Ui.Place(ck.rectTransform, Ui.MC, Ui.MC, 0f, 0f, boxSize * .72f, boxSize * .72f);
            check = ck;

            bool on = value;
            Action apply = delegate
            {
                if (blk != null)
                {
                    blk.sprite = on ? onSprite : offSprite;
                    blk.color = Color.white;
                }
                if (ck != null)
                {
                    // 是/否开关不显示勾：白块即“是”，黑块即“否”。
                    ck.gameObject.SetActive(false);
                }
            };
            apply();

            HoverFx fx = b.GetComponent<HoverFx>();
            fx.autoTint = false;
            fx.scaleTarget = root;
            fx.hoverScale = 1.04f;
            fx.pressScale = .96f;
            fx.onEnter = delegate { if (blk != null) blk.color = Theme.C(0xbfe6ff); };
            fx.onExit = delegate { if (blk != null) blk.color = Color.white; };
            fx.onClick = delegate
            {
                on = !on;
                apply();
                if (onChange != null) onChange(on);
            };
            return root;
        }
    }
}
