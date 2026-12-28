using System;
using System.Collections.Generic;
using UnityEngine;

namespace UCCS2
{
    /// <summary>界面文案表：跟随游戏当前语言（简体中文 → zh，其余 → en）。</summary>
    public static class I18n
    {
        private static int _lang = -1; // 0 = zh, 1 = en
        private static readonly Dictionary<string, string[]> Map = Build();

        private static Dictionary<string, string[]> Build()
        {
            Dictionary<string, string[]> m = new Dictionary<string, string[]>();
            Add(m, "tab.mods", "模组列表", "Mod List");
            Add(m, "tab.mp", "联机游戏", "Play Online");
            Add(m, "tab.start", "开始", "Play");
            Add(m, "tab.music", "音乐盒装备", "Music Kits");
            Add(m, "tab.store", "商城", "Store");
            Add(m, "tab.home", "主界面", "Home");
            Add(m, "tip.home", "主界面", "Home");
            Add(m, "tip.settings", "设置", "Settings");
            Add(m, "tip.quit", "返回桌面", "Quit to Desktop");
            Add(m, "tip.notinstalled", "未安装该模组", "This mod is not installed");
            Add(m, "tip.notavailable", "暂不可用", "Not available yet");

            Add(m, "quit.title", "返回桌面？", "Quit to desktop?");
            Add(m, "quit.desc", "大厅与未保存的进度将丢失。", "Lobby and unsaved progress will be lost.");
            Add(m, "quit.cancel", "取消", "Cancel");
            Add(m, "quit.confirm", "返回桌面", "Quit");

            Add(m, "home.customize", "更改外观", "Change Appearance");
            Add(m, "home.character", "角色", "Character");
            Add(m, "home.map", "地图", "Map");
            Add(m, "home.weapon", "武器", "Weapons");
            Add(m, "home.cat.all", "全部", "All");
            Add(m, "home.cat.tool", "工具", "Tools");
            Add(m, "home.cat.gun", "枪械", "Firearms");
            Add(m, "home.cat.melee", "近战", "Melee");
            Add(m, "home.unarmed", "空手", "Unarmed");
            Add(m, "home.pickaxe", "十字镐", "Pickaxe");
            Add(m, "home.shovel", "金属铲", "Shovel");
            Add(m, "home.pistol", "手枪", "Pistol");
            Add(m, "home.rifle", "步枪", "Rifle");
            Add(m, "home.shotgun", "泵动霰弹枪", "Pump Shotgun");
            Add(m, "home.machete", "砍刀", "Machete");
            Add(m, "home.cur.difficulty", "当前难度", "Difficulty");
            Add(m, "home.cur.music", "音乐盒", "Music Kit");
            Add(m, "home.cur.character", "当前角色", "Operator");
            Add(m, "home.appearance.title", "更换背景与角色", "Background & Character");
            Add(m, "home.appearance.background", "背景", "Background");
            Add(m, "home.appearance.character", "角色", "Character");
            Add(m, "home.appearance.btn", "更改外观", "Change Appearance");
            Add(m, "home.appearance.hint", "更改即时生效。", "Changes apply immediately.");
            Add(m, "home.appearance.reset", "恢复默认", "Reset");
            Add(m, "home.appearance.done", "完成", "Done");
            Add(m, "home.bg.cave", "原版洞口", "Original cave");
            Add(m, "home.bg.loading", "加载画面 · 星舱", "Loading · Star pod");
            Add(m, "home.bg.wg2", "等待画面 · 荧光洞穴", "Wait · Glow cave");
            Add(m, "home.bg.wg3", "等待画面 · 沙地洞窟", "Wait · Sandy cave");
            Add(m, "home.bg.wg4", "等待画面 · 水泽树根", "Wait · Roots & water");
            Add(m, "home.bg.wg5", "等待画面 · 巨木森林", "Wait · Giant forest");
            Add(m, "home.bg.wg6", "等待画面 · 雪地营火", "Wait · Snow camp");
            Add(m, "home.bg.wg7", "等待画面 · 蘑菇林地", "Wait · Mushroom grove");
            Add(m, "home.bg.wg8", "等待画面 · 晶矿洞室", "Wait · Crystal mine");
            Add(m, "home.bg.wg9", "等待画面 · 熔岩洞窟", "Wait · Lava cave");
            Add(m, "home.bg.wg10", "等待画面 · 深蓝洞窟", "Wait · Deep blue cave");
            Add(m, "home.bg.wg11", "等待画面 · 赤红洞窟", "Wait · Red cavern");
            Add(m, "home.lobby", "大厅成员", "Lobby");
            Add(m, "home.solo", "单人游戏", "Single Player");
            Add(m, "home.paused", "未装备", "None");

            Add(m, "map.tundra", "苔原矿脉", "Tundra Vein");
            Add(m, "map.cavern", "幽邃洞穴", "Deep Caverns");
            Add(m, "map.frost", "寒霜冰原", "Frozen Wastes");
            Add(m, "map.lab", "遗忘实验室", "Forgotten Lab");
            Add(m, "map.woods", "荧光菌林", "Glowcap Woods");

            Add(m, "set.tab.video", "视频", "Video");
            Add(m, "set.tab.audio", "音频", "Audio");
            Add(m, "set.tab.game", "游戏", "Game");
            Add(m, "set.tab.input", "键盘 / 鼠标", "Keyboard / Mouse");
            Add(m, "set.tab.language", "语言", "Language");
            Add(m, "set.tab.credits", "制作人员", "Credits");
            Add(m, "set.reset", "恢复默认", "Restore Defaults");
            Add(m, "set.reset.done", "已恢复默认设置", "Defaults restored");
            Add(m, "set.presskey", "按下按键…", "Press a key…");
            Add(m, "set.saved", "设置已保存", "Settings saved");
            Add(m, "set.language.hint", "选择界面与游戏语言（切换后重载菜单）", "Choose interface and game language (menu reloads on switch)");
            Add(m, "set.cstcu", "是否启用CSTCU界面", "Enable CSTCU UI");
            Add(m, "set.empty", "该分类暂无可显示的设置项。", "No settings in this category.");

            Add(m, "credits.title", "CSTCU", "CSTCU");
            Add(m, "credits.body",
                "<b>Casualties Unknown</b>\n原版游戏：Orsoniks / ORO\n社区简体中文汉化：XiaoCai、Akiras、Lio_FX、Lexic、AlCl3 等\n\n<b>界面模组</b>\nCSTCU（未知伤亡 CS2 风格界面）\n主界面 / 等待界面 / 选择角色界面 均参考 Counter-Strike 2 的布局与动画\n3D 角色模型、骨骼动画与渲染由本模组程序化自建\n\n<b>特别感谢</b>\nEverywhere 模组开发指引 · BepInEx · HarmonyX · CUCoreLib",
                "<b>Casualties Unknown</b>\nOriginal game: Orsoniks / ORO\nCommunity Simplified Chinese localization: XiaoCai, Akiras, Lio_FX, Lexic, AlCl3 and others\n\n<b>UI Mod</b>\nCSTCU (Unknown Casualties CS2-style UI)\nMain menu / waiting screen / character select follow Counter-Strike 2 layouts and motion\n3D character models, skeletal animation and rendering are procedurally built by this mod\n\n<b>Thanks</b>\nEverywhere modding guide · BepInEx · HarmonyX · CUCoreLib");

            Add(m, "mods.title", "已安装模组", "Installed Mods");
            Add(m, "mods.count", "共 {0} 个已加载模组", "{0} plugins loaded");
            Add(m, "mods.hint", "本页只读：不会启用、禁用或修改模组。", "Read-only: no mod is enabled, disabled or modified here.");
            Add(m, "mods.self", "本模组", "This mod");

            Add(m, "mp.title", "联机游戏", "Play Online");
            Add(m, "mp.edition.official", "联机模组：官方版", "Multiplayer mod: Official");
            Add(m, "mp.edition.coop", "联机模组：修饰版", "Multiplayer mod: Coop edition");
            Add(m, "mp.server.off", "服务器未开启", "Server is offline");
            Add(m, "mp.server.on", "服务器运行中", "Server is running");
            Add(m, "mp.server.start", "开启服务器", "Start Server");
            Add(m, "mp.server.manage", "管理服务器", "Manage Server");
            Add(m, "mp.server.close", "关闭服务器", "Stop Server");
            Add(m, "mp.players", "大厅玩家", "Players in lobby");
            Add(m, "mp.empty", "暂无玩家", "No players yet");
            Add(m, "mp.hint", "未开启服务器时，「开始」将启动单人游戏。", "Without a running server, Play starts a single-player game.");
            Add(m, "mp.settings", "联机设置项", "Multiplayer settings");
            Add(m, "mp.cfg.loading", "正在读取联机模组设置…", "Reading multiplayer mod settings...");
            Add(m, "mp.noinstalled", "未安装联机模组", "Multiplayer mod not installed");
            Add(m, "mp.noinstalled.desc", "未检测到联机模组（官方版 / 修饰版）。", "No multiplayer mod (Official or Co-op edition) detected.");

            Add(m, "start.title", "开始", "Play");
            Add(m, "start.custom", "自定义难度", "Custom Difficulty");
            Add(m, "start.presets", "预设难度", "Presets");
            Add(m, "start.begin", "开始", "Start");
            Add(m, "start.choosechar", "选择角色", "Choose Character");
            Add(m, "start.connecting", "连接中…", "Connecting...");
            Add(m, "start.wait.host", "等待房主配置", "Waiting for the host to configure");
            Add(m, "start.continue", "继续冒险", "Continue");
            Add(m, "start.tutorial", "新手教程", "Tutorial");
            Add(m, "start.save", "保存难度", "Save Difficulty");
            Add(m, "start.save.new", "另存为", "Save as New");
            Add(m, "start.overwrite", "覆盖保存", "Overwrite");
            Add(m, "start.overwrite.done", "已覆盖：{0}", "Overwritten: {0}");
            Add(m, "start.overwrite.none", "先选择一个自定义难度", "Select a custom difficulty first");
            Add(m, "start.saved", "已保存自定义难度：{0}", "Saved custom difficulty: {0}");
            Add(m, "start.saved.hint", "（改数值后点「覆盖保存」；「编辑」可改名/换图/删除）", " (after editing values click Overwrite; Edit to rename/image/delete)");
            Add(m, "start.edit.valuehint", "左侧栏数值：新难度随保存写入，现有难度用「覆盖保存」。", "Left-sidebar values: Save writes new difficulties, Overwrite writes existing ones.");
            Add(m, "start.customname", "自定义难度 {0}", "Custom {0}");
            Add(m, "start.custom.tag", "自定义", "Custom");
            Add(m, "start.copy", "复制难度", "Copy difficulty");
            Add(m, "start.paste", "读取难度", "Paste difficulty");
            Add(m, "start.copied", "已复制当前难度到剪贴板", "Difficulty copied to clipboard");
            Add(m, "start.pasteok", "已从剪贴板读取难度", "Difficulty loaded from clipboard");
            Add(m, "start.pastefail", "剪贴板里没有可读取的难度", "No valid difficulty in clipboard");
            Add(m, "start.edit", "编辑", "Edit");
            Add(m, "start.edit.title", "编辑自定义难度", "Edit Custom Difficulty");
            Add(m, "start.edit.name", "名称", "Name");
            Add(m, "start.edit.image", "图片", "Image");
Add(m, "start.edit.desc", "简介", "Description");
Add(m, "start.save.dialog.title", "保存为新难度", "Save as New Difficulty");
Add(m, "start.save.dialog.confirm", "保存", "Save");
            Add(m, "start.edit.save", "保存修改", "Save Changes");
            Add(m, "start.edit.delete", "删除", "Delete");
            Add(m, "start.edit.deleteconfirm", "确认删除", "Confirm delete");
            Add(m, "start.edit.cancel", "取消", "Cancel");
            Add(m, "start.edit.saved", "已保存修改：{0}", "Changes saved: {0}");
            Add(m, "start.edit.deleted", "已删除自定义难度：{0}", "Deleted custom difficulty: {0}");
            Add(m, "start.custom.desc", "自定义难度 · 可改数值/改名/换图/删除", "Custom difficulty - edit values/rename/image/delete");
            Add(m, "start.loading", "正在载入…", "Loading...");
            Add(m, "start.nosaves", "没有可继续的存档", "No saved runs found");
            Add(m, "start.saves.title", "继续冒险", "Continue Run");
            Add(m, "start.saves.depth", "层数", "Depth");
            Add(m, "start.saves.char", "角色", "Operator");
            Add(m, "start.saves.time", "用时", "Time");
            Add(m, "start.saves.dist", "行程", "Distance");
            Add(m, "start.saves.cheat", "作弊存档", "Cheated");
            Add(m, "start.tutorial.confirm", "开始新手教程？", "Start the tutorial?");

            Add(m, "music.title", "音乐盒装备", "Music Kits");
            Add(m, "music.default", "游戏默认", "Game Default");
            Add(m, "music.equipped", "已装备", "Equipped");
            Add(m, "music.equip", "装备", "Equip");
            Add(m, "music.coverbad", "封面无法正常显示", "Cover unavailable");
            Add(m, "music.notitle", "无标题", "Untitled");
            Add(m, "music.hint", "点击方框装备音乐盒（立即生效）；封面取自音乐盒文件夹内的 cover 图。", "Click a tile to equip a music kit (immediate); covers are read from cover images in each kit folder.");

            Add(m, "store.title", "商城", "Store");
            Add(m, "store.coming", "商城暂未开放", "Store is not available");
            Add(m, "store.desc", "Nexus 模组商城将在后续版本开放。", "The Nexus mod store is coming in a future version.");

            Add(m, "common.back", "返回", "Back");
            Add(m, "common.ok", "确定", "OK");
            Add(m, "common.cancel", "取消", "Cancel");
            Add(m, "common.close", "关闭", "Close");
            Add(m, "common.delete", "删除", "Delete");
            return m;
        }

        private static void Add(Dictionary<string, string[]> m, string k, string zh, string en)
        {
            m[k] = new string[] { zh, en };
        }

        public static bool IsZh
        {
            get
            {
                if (_lang < 0)
                {
                    string n = Locale.currentLangName;
                    if (string.IsNullOrEmpty(n)) n = PlayerPrefs.GetString("locale", "");
                    bool zh;
                    if (string.IsNullOrEmpty(n))
                        zh = (Application.systemLanguage == SystemLanguage.Chinese || Application.systemLanguage == SystemLanguage.ChineseSimplified || Application.systemLanguage == SystemLanguage.ChineseTraditional);
                    else
                        zh = n.StartsWith("zh", StringComparison.OrdinalIgnoreCase) || n.IndexOf("中文", StringComparison.Ordinal) >= 0 || n.IndexOf("维基", StringComparison.Ordinal) >= 0;
                    _lang = zh ? 0 : 1;
                }
                return _lang == 0;
            }
        }

        public static void ResetCache() { _lang = -1; }

        public static string T(string key)
        {
            string[] v;
            if (Map.TryGetValue(key, out v)) return v[IsZh ? 0 : 1];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(T(key), args); } catch { return T(key); }
        }
    }
}