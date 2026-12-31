using System;
using System.Collections.Generic;
using UnityEngine;

namespace UCCS2
{
    /// <summary>模组设置入口注册表：为模组列表的“设置”按钮和后续适配预留统一接口。
    /// 适配某个模组时只需调用 Register(guid, 标题, builder)；builder 在模组设置页内容区绘制并返回占用高度。
    /// 没有注册的模组仍会显示“设置”按钮，点进去是占位说明（不会报错）。</summary>
    public static class ModSettingsRegistry
    {
        public class Provider
        {
            public string guid;
            public string title;
            public Func<RectTransform, MenuRoot, float> build;
        }

        private static readonly Dictionary<string, Provider> _map =
            new Dictionary<string, Provider>(StringComparer.OrdinalIgnoreCase);
        private static bool _builtins;

        public static void Register(string guid, string title, Func<RectTransform, MenuRoot, float> build)
        {
            if (string.IsNullOrEmpty(guid) || build == null) return;
            Provider p = new Provider();
            p.guid = guid;
            p.title = string.IsNullOrEmpty(title) ? guid : title;
            p.build = build;
            _map[guid] = p;
        }

        public static void EnsureBuiltins()
        {
            if (_builtins) return;
            _builtins = true;
            Register(Cs2UiPlugin.Guid, "CSTCU", PageModSettings.BuildCstcuSettings);
            // 音乐盒模组：设置主要在游戏设置→音频（已合并音乐盒/音量项）与音乐盒装备页。
            Register("com.everywhere.unknowncasualties.musicbox", "音乐盒", PageModSettings.BuildMusicBoxSettings);
        }

        public static Provider Get(string guid)
        {
            EnsureBuiltins();
            if (string.IsNullOrEmpty(guid)) return null;
            // CuSaveManager：不再用通用 Config 编辑器，打开其完整原生存档管理窗口并叠在模组设置上。
            if (string.Equals(guid, GameBridge.SaveManagerGuid, StringComparison.OrdinalIgnoreCase))
            {
                Provider sm = new Provider();
                sm.guid = guid;
                sm.title = "CuSaveManager";
                sm.build = delegate(RectTransform content, MenuRoot menu) { return PageModSettings.BuildSaveManagerSettings(content, menu); };
                return sm;
            }
            Provider p;
            if (_map.TryGetValue(guid, out p)) return p;
            // 兼容不同打包的 GUID：名称/GUID 含 musicbox 时归到音乐盒设置。
            if (guid.IndexOf("musicbox", StringComparison.OrdinalIgnoreCase) >= 0
                || guid.IndexOf("music-box", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (_map.TryGetValue("com.everywhere.unknowncasualties.musicbox", out p)) return p;
            }
            // 其它模组：若有 BepInEx ConfigFile（且包含可编辑的简单项），自动提供通用配置编辑器。
            Provider generic = PageModSettings.TryCreateGenericProvider(guid);
            if (generic != null)
            {
                _map[guid] = generic;
                return generic;
            }
            return null;
        }

        public static bool Has(string guid) { return Get(guid) != null; }

        public static List<Provider> All()
        {
            EnsureBuiltins();
            List<Provider> list = new List<Provider>();
            Provider self;
            if (_map.TryGetValue(Cs2UiPlugin.Guid, out self)) list.Add(self);
            foreach (KeyValuePair<string, Provider> kv in _map)
            {
                if (kv.Value == null) continue;
                if (string.Equals(kv.Key, Cs2UiPlugin.Guid, StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(kv.Value);
            }
            // 把当前已加载、带 BepInEx 配置的模组也纳入入口列表（自动适配）。
            try
            {
                List<ModEntry> mods = GameBridge.LoadedMods();
                for (int i = 0; i < mods.Count; i++)
                {
                    ModEntry me = mods[i];
                    if (me == null || string.IsNullOrEmpty(me.guid)) continue;
                    bool exists = false;
                    for (int k = 0; k < list.Count; k++) if (string.Equals(list[k].guid, me.guid, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                    if (exists) continue;
                    Provider gp = Get(me.guid);
                    if (gp != null) list.Add(gp);
                }
            }
            catch { }
            return list;
        }
    }
}
