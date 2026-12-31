namespace UCCS2
{
    /// <summary>
    /// 修饰版 Together 的联机主菜单/设置是 IMGUI。CSTCU 接管界面时隐藏原版菜单；
    /// 打开原生更新弹窗时也隐藏主菜单，让 UpdateChecker 的弹窗直接叠在 CSTCU 上。
    /// </summary>
    internal static class TogetherChromeGuard
    {
        public static bool Prefix()
        {
            try { return !MenuRoot.ShouldHideTogetherChrome; }
            catch { return true; }
        }

        /// <summary>主机在 CSTCU 联机页刚开局时，Together 会自动 ReopenPanel 弹出 Stock 角色页；
        /// 主机没有点“开始/选择角色”前不应自动弹出，否则会误播角色选择音乐。交接时（_handoverPending/_handedOver）放行。</summary>
        public static bool PrefixCharacterPanel()
        {
            try { return !MenuRoot.ShouldBlockAutoHostCharacterPanel; }
            catch { return true; }
        }
    }
}
