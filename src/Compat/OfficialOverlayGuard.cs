namespace UCCS2
{
    /// <summary>
    /// 官方版 Together 的联机界面是 IMGUI（UIBullshit.OnGUI 每帧绘制）：
    /// - 左侧/主联机面板：UIMainMenu._GUI_DrawSideMenuWithPlayerList / _GUI_DrawMPMainMenu；
    /// - 右上角聊天：Chat._GUI_DrawChat（独立绘制，保留，位置/开关遵循官方聊天设置）。
    /// 官方版只要“在菜单里且联机运行”就会画左侧面板，即使 UIMainMenu 已关闭（IsInPauseMenuOrMainMenu 为 true），
    /// 因此仅 CloseTogetherMenu 不够；这里在本模组界面接管时跳过这两个 IMGUI 面板，聊天保持不动。
    /// 原版模式/更新弹窗/世界内不拦截。
    /// </summary>
    internal static class OfficialOverlayGuard
    {
        public static bool Prefix()
        {
            try
            {
                if (TogetherApi.Coop) return true;
                return !MenuRoot.ShouldHideOfficialOverlay;
            }
            catch { return true; }
        }
    }
}
