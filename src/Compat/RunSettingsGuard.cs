using UnityEngine;

namespace UCCS2
{
    /// <summary>
    /// 挂在原版 PreRunScript.runSettingsScreen 上。
    /// 我们的 CS2 主界面盖在最上层时，联机模组（Together）会在后台把原版“角色选择”页激活；
    /// 音乐盒模组只要看到 runSettingsScreen 激活就会切到“角色选择音乐”，于是点“启动服务器”时会莫名切歌。
    /// 这里在它被激活的瞬间再关掉（页面里的角色选择状态由联机模组保留，稍后点“开始”时再显示），
    /// 音乐盒就仍按大厅/主菜单音乐播放；点“开始”渐隐到角色选择页前会把 SuppressOriginalRunSettings 置为 false。
    /// </summary>
    public class RunSettingsGuard : MonoBehaviour
    {
        private void OnEnable()
        {
            if (MenuRoot.SuppressOriginalRunSettings)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
