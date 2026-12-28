using System;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>顶栏小图标按钮的悬停反馈（底色渐显 + 图标变亮 + 提示）。</summary>
    public class IconHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Image bg;
        public Image icon;
        public Image indicator;   // 当前页：底部细下划线（不再用常亮白色底块，避免看起来像悬停）
        public string tipKey;
        public Action<bool> SetTip;
        private bool _hover;
        private bool _active;
        private float _t;

        public void SetActiveState(bool on) { _active = on; }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e)
        {
            _hover = true;
            if (SetTip != null) SetTip(true);
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e)
        {
            _hover = false;
            if (SetTip != null) SetTip(false);
        }

        private void OnDisable() { _hover = false; if (SetTip != null) SetTip(false); }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            // 悬停才显示白色底块；当前页只让图标更亮并显示底部细下划线。
            // 这样左上角“主页/设置”不会一直像被鼠标悬停一样亮白。
            _t = Mathf.MoveTowards(_t, _hover ? 1f : 0f, dt * 8f);
            if (bg != null) bg.color = new Color(1f, 1f, 1f, 0.16f * _t);
            if (icon != null) icon.color = Color.Lerp(Theme.C(0xdfe8f2), Color.white, Mathf.Max(_t, _active ? 0.55f : 0f));
            if (indicator != null) indicator.color = new Color(1f, 1f, 1f, _active ? 0.92f : 0f);
        }
    }
}