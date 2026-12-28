using System.Reflection;

namespace UCCS2
{
    /// <summary>选角返回流程的兜底保护：Together 的 StartRun 补丁链在确认角色后可能直接调用 WorldMP.LoadVanillaGeneratedWorld，
    /// 仅靠 StartRun 前缀拦不住。这里在“房主/客机刚选完角色、正在/刚渐隐回 CSTCU”的短暂窗口内直接拦下地图加载。
    /// 已选角色后玩家自己再次点开始（不在窗口内）不受影响。</summary>
    internal static class WorldLoadGuard
    {
        public static bool Prefix()
        {
            try
            {
                // 官方版由 CharacterSelectWait 在所有玩家 Ready 后自行开始/加载，不能拦截。
                if (!TogetherApi.Coop) return true;
                if (MenuRoot.CharFlowBlockingStart && TogetherApi.LocalPlayerChosen)
                {
                    Log.Info("选角返回窗口内：拦截自动加载地图（WorldMP.LoadVanillaGeneratedWorld）。");
                    return false;
                }
            }
            catch { }
            return true;
        }
    }
}
