using UnityEngine;
using UnityEngine.EventSystems;

namespace UCCS2
{
    /// <summary>鼠标左键按住/拖动自动生成的竖向滚动条（点击轨道任意位置也会跳到对应位置）。</summary>
    public class ScrollBarHandle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public WheelScroller target;
        public RectTransform track;

        public void OnPointerDown(PointerEventData e) { Apply(e); }
        public void OnBeginDrag(PointerEventData e) { Apply(e); }
        public void OnDrag(PointerEventData e) { Apply(e); }
        public void OnPointerUp(PointerEventData e) { if (target != null) target.EndDrag(); }
        public void OnEndDrag(PointerEventData e) { if (target != null) target.EndDrag(); }

        private void Apply(PointerEventData e)
        {
            if (target == null || track == null || e == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out local)) return;
            float h = track.rect.height;
            if (h <= 0.01f) return;
            float t = Mathf.InverseLerp(track.rect.yMin, track.rect.yMax, local.y); // 0=底部，1=顶部
            target.DragTo(1f - t);
        }
    }
}
