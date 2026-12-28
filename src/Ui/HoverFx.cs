using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>悬停 / 按下反馈：颜色过渡、缩放弹跳、点击回调与 UI 音效。</summary>
    public class HoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Graphic tint;
        public Color normal = new Color(1, 1, 1, 1);
        public Color hover = new Color(1, 1, 1, 1);
        public Color press = new Color(1, 1, 1, 1);
        public bool autoTint = true;
        public Transform scaleTarget;
        public float hoverScale = 1f;
        public float pressScale = 0.96f;
        /// <summary>悬停时叠加一层白色高亮（0.10）替代缩放；已有自定义高亮层的按钮可设为 false。</summary>
        public bool whiteHover = true;
        public float whiteHoverAlpha = 0.12f;
        public float whitePressAlpha = 0.20f;
        private Image _white;
        public float speed = 16f;
        public Action onEnter;
        public Action onExit;
        public Action onClick;
        public bool interactable = true;
        public bool hovered;
        public bool pressed;
        public bool instant;

        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            if (onEnter != null) onEnter();
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false; pressed = false;
            if (onExit != null) onExit();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!interactable) return;
            pressed = true;
            // 触屏没有真实 hover：按下给高亮，抬手后清掉，避免手指离开后按钮一直亮着。
            if (e != null && e.pointerId >= 0) hovered = true;
        }

        public void OnPointerUp(PointerEventData e)
        {
            pressed = false;
            if (e != null && e.pointerId >= 0) hovered = false;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable) return;
            // 触屏指针 button 可能不是 Left；鼠标仍只接受左键。
            if (e != null && e.button != PointerEventData.InputButton.Left && e.pointerId < 0) return;
            PlayClick();
            if (onClick != null) onClick();
        }

        public static void PlayClick()
        {
            try { PlayerCamera.PlayUISound("miniclick", 1f); } catch { }
        }

        public static void PlayBigClick()
        {
            try { PlayerCamera.PlayUISound("click", 1f); } catch { }
        }

        private void Start()
        {
            if (!whiteHover) return;
            RectTransform rt = transform as RectTransform;
            if (rt == null) return;
            // 挂在最上层（raycastTarget=false，不拦截点击）；悬停/按下时只是叠加白色高亮，不再缩放按钮。
            Image im = Ui.Img(rt, "HoverWhite", 0xffffff, 0f);
            Ui.Fill(im.rectTransform);
            im.raycastTarget = false;
            im.transform.SetAsLastSibling();
            _white = im;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (autoTint && tint != null)
            {
                Color target = !interactable ? normal : (pressed ? press : (hovered ? hover : normal));
                tint.color = instant ? target : Color.Lerp(tint.color, target, 1f - Mathf.Exp(-speed * dt));
            }
            if (_white != null)
            {
                float target = !interactable ? 0f : (pressed ? whitePressAlpha : (hovered ? whiteHoverAlpha : 0f));
                Color c = _white.color;
                c.a = instant ? target : Mathf.Lerp(c.a, target, 1f - Mathf.Exp(-speed * dt));
                _white.color = c;
            }
            // 按反馈：不再对按钮做悬停/按下缩放；缩放反馈统一改为白色高亮。
        }

        private void OnDisable()
        {
            hovered = false; pressed = false;
        }
    }
}