using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>滚动一个顶部锚定的内容 RectTransform。
    /// 约定：minY = 0，maxY = max(0, 内容高度 - 视口高度)；内容向上移动（y 增大）露出下方条目。
    /// 滚轮向下时 scrollDelta.y 为负，因此目标 y -= scrollDelta.y * step。
    /// 带阻尼动画（SmoothDamp），并自动在视口右边缘生成可鼠标左键拖动的滚动条。</summary>
    public class WheelScroller : MonoBehaviour, IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform content;
        public RectTransform viewport;
        public float step = 90f;
        /// <summary>按行吸附：>0 时滚轮每次移动一整行（用于预设难度卡片网格）。</summary>
        public float snapStep = 0f;
        public float minY;
        public float maxY;
        /// <summary>滚动阻尼时间（秒），越大越“软”。</summary>
        public float smoothTime = 0.13f;
        /// <summary>滚动条相对视口右边缘的偏移：>0 放在视口外右侧；<0 放在视口内右侧（给好友栏留位时用）。</summary>
        public float barOffset = 6f;
        public bool barEnabled = true;

        private const float BarHitW = 20f;
        private int _lastFrame = -1;
        private float _targetY, _curY, _velY;
        private bool _dragging;
        private bool _touchDragging;
        private Vector2 _dragStartPointer, _dragLastPointer;
        private float _dragStartY, _dragLastTime, _dragVelocity;
        private RectTransform _bar, _barThumb;

        public void OnScroll(PointerEventData e)
        {
            if (e == null) return;
            ApplyWheel(e.scrollDelta.y);
        }

        public void ScrollBy(float deltaY) { ApplyWheel(deltaY); }

        private void ApplyWheel(float delta)
        {
            if (content == null) return;
            float max = Mathf.Max(minY, maxY);
            if (snapStep > 0.5f)
            {
                // 一次滚动一排：以当前行号为基准，滚轮方向决定上/下一排。
                float rows = delta < 0f ? Mathf.Ceil(-delta) : -Mathf.Ceil(delta);
                float curRow = Mathf.Round(_targetY / snapStep);
                _targetY = Mathf.Clamp((curRow + rows) * snapStep, minY, max);
            }
            else
            {
                _targetY = Mathf.Clamp(_targetY - delta * step, minY, max);
            }
            _lastFrame = Time.frameCount;
        }

        // ---- 触屏 / 鼠标按住拖动内容：手指上滑=内容向下滚动（y 增大）；松手可带一点惯性 ----
        public void OnBeginDrag(PointerEventData e)
        {
            if (e == null || content == null || !RectTransformUtility.RectangleContainsScreenPoint(viewport, e.position, e.pressEventCamera)) return;
            _touchDragging = true;
            _dragStartPointer = e.position;
            _dragLastPointer = e.position;
            _dragLastTime = Time.unscaledTime;
            _dragStartY = _targetY;
            _dragVelocity = 0f;
            _velY = 0f;
            _lastFrame = Time.frameCount;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_touchDragging || e == null || content == null) return;
            float max = Mathf.Max(minY, maxY);
            float dy = e.position.y - _dragStartPointer.y;
            _targetY = Mathf.Clamp(_dragStartY + dy, minY, max);
            _curY = _targetY;
            _velY = 0f;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, _curY);
            float now = Time.unscaledTime;
            float dt = now - _dragLastTime;
            if (dt > 0.008f)
            {
                float vy = (e.position.y - _dragLastPointer.y) / dt;
                _dragVelocity = Mathf.Lerp(_dragVelocity, vy, 0.45f);
                _dragLastPointer = e.position;
                _dragLastTime = now;
            }
            _lastFrame = Time.frameCount;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_touchDragging) return;
            _touchDragging = false;
            float max = Mathf.Max(minY, maxY);
            if (snapStep > 0.5f)
            {
                _targetY = Mathf.Clamp(Mathf.Round(_targetY / snapStep) * snapStep, minY, max);
                _curY = _targetY;
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, _curY);
            }
            else
            {
                _targetY = Mathf.Clamp(_targetY + _dragVelocity * 0.14f, minY, max);
                _velY = Mathf.Clamp(_dragVelocity * 0.25f, -2400f, 2400f);
            }
            _dragVelocity = 0f;
            _lastFrame = Time.frameCount;
        }

        public void CancelTouchDrag()
        {
            _touchDragging = false;
            _dragVelocity = 0f;
        }

        /// <summary>拖动滚动条：progress 0=顶部，1=底部。</summary>
        public void DragTo(float progress)
        {
            if (content == null) return;
            _targetY = Mathf.Clamp01(progress) * Mathf.Max(minY, maxY);
            _curY = _targetY;
            _velY = 0f;
            _dragging = true;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, _curY);
        }

        public void EndDrag()
        {
            _dragging = false;
            if (snapStep > 0.5f)
                _targetY = Mathf.Clamp(Mathf.Round(_targetY / snapStep) * snapStep, minY, Mathf.Max(minY, maxY));
        }

        private void Update()
        {
            if (content == null || viewport == null) return;
            float max = Mathf.Max(minY, maxY);

            // 外部重置（例如联机页重建后恢复滚动位置）时同步目标，避免从 0 平滑过去。
            float pos = content.anchoredPosition.y;
            if (!_dragging && !_touchDragging && Mathf.Abs(pos - _curY) > 1f && Mathf.Abs(pos - _targetY) > 1f)
            {
                _curY = pos; _targetY = pos; _velY = 0f;
            }

            // 兜底：即使指针在子按钮上，仍直接用 Input 滚轮数据。
            if (Time.frameCount != _lastFrame && !_touchDragging)
            {
                float d = Input.mouseScrollDelta.y;
                if (Mathf.Abs(d) >= 0.001f && RectTransformUtility.RectangleContainsScreenPoint(viewport, Input.mousePosition, null))
                    ApplyWheel(d);
            }

            _targetY = Mathf.Clamp(_targetY, minY, max);
            _curY = Mathf.Clamp(_curY, minY, max);
            if (!_dragging && Mathf.Abs(_curY - _targetY) > 0.02f)
            {
                _curY = Mathf.SmoothDamp(_curY, _targetY, ref _velY, Mathf.Max(0.01f, smoothTime), 5000f, Time.unscaledDeltaTime);
                if (Mathf.Abs(_curY - _targetY) < 0.08f) { _curY = _targetY; _velY = 0f; }
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, _curY);
            }
            else if (_dragging)
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, _curY);
            }

            UpdateBar();
        }

        private void BuildBar()
        {
            RectTransform parent = viewport != null ? viewport.parent as RectTransform : null;
            if (parent == null) return;
            _bar = Ui.Node(parent, "ScrollBar");
            _bar.anchorMin = _bar.anchorMax = new Vector2(0.5f, 0.5f);
            _bar.pivot = new Vector2(0.5f, 0.5f);
            Image hit = _bar.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f); hit.raycastTarget = true;

            Image track = Ui.Rounded(_bar, "Track", 0xffffff, .13f, 2);
            track.raycastTarget = false;
            RectTransform tr = track.rectTransform;
            tr.anchorMin = new Vector2(.5f, 0f); tr.anchorMax = new Vector2(.5f, 1f); tr.pivot = new Vector2(.5f, .5f);
            tr.anchoredPosition = Vector2.zero; tr.sizeDelta = new Vector2(4f, -8f);

            Image thumb = Ui.Rounded(_bar, "Thumb", 0xbcd6ea, .74f, 3);
            thumb.raycastTarget = false;
            _barThumb = thumb.rectTransform;
            _barThumb.anchorMin = new Vector2(.5f, 1f); _barThumb.anchorMax = new Vector2(.5f, 1f); _barThumb.pivot = new Vector2(.5f, 1f);
            _barThumb.anchoredPosition = new Vector2(0f, -4f); _barThumb.sizeDelta = new Vector2(6f, 40f);

            ScrollBarHandle h = _bar.gameObject.AddComponent<ScrollBarHandle>();
            h.target = this; h.track = _bar;
            _bar.SetAsLastSibling();
        }

        private static readonly Vector2[] _corners = new Vector2[4];

        private void UpdateBar()
        {
            if (!barEnabled)
            {
                if (_bar != null) _bar.gameObject.SetActive(false);
                return;
            }
            float vh = viewport.rect.height;
            float ch = content.rect.height;
            float max = Mathf.Max(minY, maxY);
            bool need = max > 0.5f && vh > 20f && ch > vh + 0.5f;
            if (!need)
            {
                if (_bar != null) _bar.gameObject.SetActive(false);
                return;
            }
            if (_bar == null) BuildBar();
            if (_bar == null) return;
            RectTransform parent = viewport.parent as RectTransform;
            if (parent == null) { _bar.gameObject.SetActive(false); return; }
            _bar.gameObject.SetActive(true);

            Vector3[] c = new Vector3[4];
            viewport.GetWorldCorners(c);
            Vector3 tr = parent.InverseTransformPoint(c[2]);
            Vector3 br = parent.InverseTransformPoint(c[3]);
            float height = Mathf.Abs(tr.y - br.y);
            float midY = (tr.y + br.y) * 0.5f;
            float x = barOffset >= 0f ? tr.x + barOffset + BarHitW * 0.5f : tr.x + barOffset - BarHitW * 0.5f;
            // 子物体以 (0.5,0.5) 锚定，父级 pivot 未必在中心，换算到父级中心。
            float ax = (0.5f - parent.pivot.x) * parent.rect.width;
            float ay = (0.5f - parent.pivot.y) * parent.rect.height;
            _bar.anchoredPosition = new Vector2(x - ax, midY - ay);
            _bar.sizeDelta = new Vector2(BarHitW, height);

            float trackH = Mathf.Max(1f, height - 8f);
            float ratio = Mathf.Clamp01(vh / Mathf.Max(vh, ch));
            float thumbH = Mathf.Clamp(trackH * ratio, 24f, trackH);
            float prog = max > 0.001f ? Mathf.Clamp01(_curY / max) : 0f;
            if (_barThumb != null)
            {
                _barThumb.sizeDelta = new Vector2(6f, thumbH);
                _barThumb.anchoredPosition = new Vector2(0f, -(4f + prog * (trackH - thumbH)));
            }
        }
    }
}
