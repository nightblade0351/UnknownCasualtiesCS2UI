using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>
    /// 挂在原版角色选择页的“返回”按钮上。
    /// 修饰版：直接接管返回（回 CSTCU，并关闭 Together 待确认/房间界面）。
    /// 官方版：保留 Together 自己的 Back 监听（主机按返回会 AbortLobbyGate 取消准备阶段），再追加我们的返回，
    /// 避免覆盖官方监听导致准备阶段无法取消。
    /// </summary>
    public class RunSettingsBackHook : MonoBehaviour
    {
        private bool _officialHooked;

        public void Hook()
        {
            Button b = GetComponent<Button>();
            if (b == null) b = GetComponentInParent<Button>();
            if (b == null) b = GetComponentInChildren<Button>();
            if (b == null) return;
            if (!TogetherApi.Coop)
            {
                if (_officialHooked) return;
                _officialHooked = true;
                if (b.onClick == null) b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(OnBack);
                return;
            }
            _officialHooked = false;
            // 修饰版：不执行原版“返回原版主菜单/原版联机界面”的监听，直接回 CSTCU。
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(OnBack);
        }

        private void OnBack()
        {
            if (MenuRoot.Instance != null) MenuRoot.Instance.ReturnFromOriginal();
        }
    }
}
