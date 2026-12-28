using UnityEngine;
using UnityEngine.EventSystems;

namespace UCCS2
{
    /// <summary>设置项整行悬停触发器：鼠标停在标签/控件/空白处时显示该设置的说明副文本（2 秒后出现，沿用全局 tooltip 规则）。</summary>
    public class SettingTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string text;
        public MenuRoot menu;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (menu != null && !string.IsNullOrEmpty(text)) menu.SetTip(text);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (menu != null && !string.IsNullOrEmpty(text)) menu.ClearTip(text);
        }

        private void OnDisable()
        {
            if (menu != null && !string.IsNullOrEmpty(text)) menu.ClearTip(text);
        }
    }
}
