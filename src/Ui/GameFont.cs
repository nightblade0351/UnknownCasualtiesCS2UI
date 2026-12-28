using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace UCCS2
{
    /// <summary>优先使用游戏当前字体；可通过 General.Font 配置覆盖。
    /// “当前字体”判定顺序：配置覆盖 → 语言强制 unifont → 游戏 TMP 默认字体/当前界面 TMP 字体对应的旧版 Font → 本机可用游戏字体兜底。</summary>
    internal static class GameFont
    {
        private const BindingFlags AllStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AllInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type FindType(string fullName)
        {
            try
            {
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    try
                    {
                        Type t = asms[i].GetType(fullName, false);
                        if (t != null) return t;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        /// <summary>读取游戏 TMP 默认字体、其源旧版字体名，以及当前界面 TMP 实际使用的字体名。</summary>
        private static void DetectTmpFont(out string tmpName, out string sourceName)
        {
            tmpName = ""; sourceName = "";
            try
            {
                Type settings = FindType("TMPro.TMP_Settings");
                object def = null;
                if (settings != null)
                {
                    PropertyInfo p = settings.GetProperty("defaultFontAsset", AllStatic);
                    if (p != null) def = p.GetValue(null, null);
                    if (def == null)
                    {
                        FieldInfo f = settings.GetField("s_defaultFontAsset", AllStatic);
                        if (f != null) def = f.GetValue(null);
                    }
                }
                string tmp = "", src = "";
                ReadTmpFont(def, out tmp, out src);
                // 默认字体源文件缺失时，从当前激活的游戏 TMP 文本里找实际字体（例如其它设备替换了字体/语言）。
                if (string.IsNullOrEmpty(src))
                {
                    Type uiType = FindType("TMPro.TextMeshProUGUI");
                    if (uiType != null)
                    {
                        UnityEngine.Object[] objs = Resources.FindObjectsOfTypeAll(uiType);
                        for (int i = 0; i < objs.Length && i < 400; i++)
                        {
                            Component c = objs[i] as Component;
                            if (c == null || !c.gameObject.activeInHierarchy) continue;
                            object font = null;
                            try { font = Member(c, "font"); } catch { }
                            string t2, s2;
                            ReadTmpFont(font, out t2, out s2);
                            if (t2.Length > 0 && tmp.Length == 0) tmp = t2;
                            if (s2.Length > 0) { src = s2; if (tmp.Length == 0) tmp = t2; break; }
                        }
                    }
                }
                tmpName = tmp; sourceName = src;
            }
            catch { }
        }

        private static object Member(object target, string name)
        {
            if (target == null) return null;
            try
            {
                Type t = target.GetType();
                PropertyInfo p = t.GetProperty(name, AllInstance);
                if (p != null) return p.GetValue(target, null);
                FieldInfo f = t.GetField(name, AllInstance);
                if (f != null) return f.GetValue(target);
            }
            catch { }
            return null;
        }

        private static void ReadTmpFont(object fontAsset, out string assetName, out string sourceName)
        {
            assetName = ""; sourceName = "";
            if (fontAsset == null) return;
            try
            {
                assetName = (Member(fontAsset, "name") as string) ?? "";
                object src = Member(fontAsset, "sourceFontFile");
                if (src is Font) { sourceName = ((Font)src).name ?? ""; return; }
                // 源文件为空时看 fallback 表（游戏中文/其他语言可能通过 fallback 使用 unifont）。
                object fb = Member(fontAsset, "fallbackFontAssetTable");
                IEnumerable en = fb as IEnumerable;
                if (en != null)
                {
                    foreach (object item in en)
                    {
                        if (item == null) continue;
                        object src2 = Member(item, "sourceFontFile");
                        if (src2 is Font) { sourceName = ((Font)src2).name ?? ""; return; }
                    }
                }
            }
            catch { }
        }

        public static Font Pick()
        {
            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            string report = "可用字体：";
            Font retro100 = null, retro200 = null, retroFixed = null, retroNamed = null, retroCjk = null, unifont = null, anyCjk = null, retro = null;
            for (int i = 0; i < fonts.Length; i++)
            {
                Font f = fonts[i];
                if (f == null) continue;
                bool cn = false, en = false;
                try { cn = f.HasCharacter('中') && f.HasCharacter('文'); en = f.HasCharacter('A'); } catch { }
                string n = (f.name ?? "").ToLowerInvariant();
                report += "[" + f.name + " 中文=" + cn + " A=" + en + "] ";
                if (n.Contains("retrogaming") || n.Contains("retro gaming"))
                {
                    if (n.Contains("100") && retro100 == null) retro100 = f;
                    if (n.Contains("200") && retro200 == null) retro200 = f;
                    if (n.Contains("fixed") && retroFixed == null) retroFixed = f;
                    if ((n == "retro gaming" || n == "retro gaming sdf") && retroNamed == null) retroNamed = f;
                    if (cn && retroCjk == null) retroCjk = f;
                    if (retro == null) retro = f;
                }
                if (n.Contains("unifont") && unifont == null) unifont = f;
                if (cn && en && anyCjk == null) anyCjk = f;
            }
            Log.Info(report);

            // 1) Our own explicit override (BepInEx config General.Font).
            string wanted = Cs2UiPlugin.FontOverride != null ? (Cs2UiPlugin.FontOverride.Value ?? "").Trim() : "";
            if (wanted.Length > 0)
            {
                for (int i = 0; i < fonts.Length; i++)
                {
                    Font f = fonts[i];
                    if (f != null && string.Equals(f.name, wanted, StringComparison.OrdinalIgnoreCase)) return f;
                }
                try
                {
                    Font os = Font.CreateDynamicFontFromOSFont(wanted, 32);
                    if (os != null) { Log.Info("UI 字体（配置）：" + wanted); return os; }
                }
                catch { }
            }

            // 2) The language setting may force unifont (same rule as the game's own UI).
            bool forceUnifont = false;
            try { if (Locale.currentLang != null) forceUnifont = Locale.currentLang.forceUnifont; } catch { }
            string tmpName = "", tmpSource = "";
            DetectTmpFont(out tmpName, out tmpSource);
            string target = (tmpSource + " " + tmpName).ToLowerInvariant();

            Font chosen = null;
            string how = "";
            if (forceUnifont && unifont != null) { chosen = unifont; how = "语言强制 unifont"; }
            else if (target.Contains("unifont") && unifont != null) { chosen = unifont; how = "游戏 TMP 使用 unifont"; }
            else if (tmpSource.Length > 0)
            {
                // 3) 直接按游戏 TMP 源字体名匹配旧版 Font（不同设备/字体模组会自动跟随）。
                for (int i = 0; i < fonts.Length; i++)
                {
                    Font f = fonts[i];
                    if (f != null && string.Equals(f.name, tmpSource, StringComparison.OrdinalIgnoreCase)) { chosen = f; how = "跟随游戏 TMP 源字体 " + tmpSource; break; }
                }
            }
            if (chosen == null)
            {
                if (target.Contains("200") && retro200 != null) { chosen = retro200; how = "跟随游戏 TMP 200 字体"; }
                else if (target.Contains("100") && retro100 != null) { chosen = retro100; how = "跟随游戏 TMP 100 字体"; }
                else if (target.Contains("fixed") && retroFixed != null) { chosen = retroFixed; how = "跟随游戏 TMP FIXED 字体"; }
                else if (target.Contains("retro") && retroNamed != null) { chosen = retroNamed; how = "跟随游戏 TMP Retro 字体"; }
            }
            if (chosen == null)
            {
                // 4) 兜底：优先游戏主字体（RetroGaming_100）；没有 TMP 信息时保持原行为。
                if (retro100 != null) { chosen = retro100; how = "兜底 RetroGaming_100"; }
                else if (retro200 != null) { chosen = retro200; how = "兜底 RetroGaming_200"; }
                else if (retroNamed != null) { chosen = retroNamed; how = "兜底 Retro Gaming"; }
                else if (retroCjk != null) { chosen = retroCjk; how = "兜底 CJK 字体"; }
                else if (unifont != null) { chosen = unifont; how = "兜底 unifont"; }
                else if (anyCjk != null) { chosen = anyCjk; how = "兜底 CJK 字体"; }
                else if (retro != null) { chosen = retro; how = "兜底 retro"; }
            }

            if (chosen != null)
            {
                Log.Info("UI 字体：使用 " + chosen.name + "（" + how + "；TMP='" + tmpName + "' 源='" + tmpSource + "'）");
                return chosen;
            }

            // 5) Last resort: system CJK font.
            string[] names = I18n.IsZh
                ? new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "SimSun", "Arial" }
                : new string[] { "Segoe UI", "Tahoma", "Arial" };
            Log.Warn("未找到可用的游戏字体，回退系统字体。");
            return Font.CreateDynamicFontFromOSFont(names, 32);
        }
    }
}
