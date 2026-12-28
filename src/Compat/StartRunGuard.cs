using HarmonyLib;

namespace UCCS2
{
    /// <summary>选角返回流程保护：角色已确认后，若同一流程中又触发 PreRunScript.StartRun（误触/联机模组补丁链），
    /// 直接拦截，等我们渐隐回 CSTCU 界面后由玩家自己决定接下来的操作（选大逃杀或再次点开始）。
    /// 第一次确认（尚未选角）不拦截，仍交给 Together 的 StockCharacterSelectUI 补丁去确认角色。</summary>
    [HarmonyPatch(typeof(PreRunScript), "StartRun")]
    internal static class StartRunGuard
    {
        [HarmonyPriority(950)]
        private static bool Prefix()
        {
            try
            {
                // 官方版：StartRun 是官方“准备/Ready”流程入口（CharacterSelectWait.OnStartOrLoadClicked），不能拦截。
                if (!TogetherApi.Coop) return true;
                if (MenuRoot.CharFlowBlockingStart)
                {
                    bool chosen = TogetherApi.LocalPlayerChosen;
                    Log.Info("StartRun 保护检查：CharFlowBlockingStart=true, chosen=" + chosen + (chosen ? " → 拦截" : " → 放行首次确认"));
                    if (chosen) return false;
                }
            }
            catch { }
            return true;
        }
    }
}
