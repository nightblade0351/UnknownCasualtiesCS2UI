using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UCCS2
{
    public class ModEntry
    {
        public string guid, name, version, location;
        public bool isSelf;
        public bool disabled;
        public bool pendingRestart;
    }

    public class SaveEntry
    {
        public string path;
        public int biome, character, cId;
        public float runTime;
        public int totalTraveled;
        public bool cheated;
        public DateTime mtime;
        // 联机存档（按版本分开展示；只读）
        public bool multiplayer;
        public string title = "", source = "", host = "";
        public int players;
        public int slot;       // 联机槽位号（官方 slotN / 修饰 .coop manifest.slot）；0=旧版会话
    }

    /// <summary>与原版游戏以及其它模组打交道的桥接层（只读原版数据 / 调用原版公开流程）。</summary>
    public static class GameBridge
    {
        // ---- 原版菜单显隐 ----
        private static readonly List<GameObject> Hidden = new List<GameObject>();
        private static readonly List<bool> HiddenWasActive = new List<bool>();
        private static bool _hiddenNow;

        public static PreRunScript Pre { get { return PreRunScript.instance; } }

        public static bool MenuReady
        {
            get { return PreRunScript.instance != null && PreRunScript.instance.mainCanvas != null; }
        }

        /// <summary>开场内容警告 / 教程警告 / 开场文本是否仍在显示。玩家必须自己点击关闭，本模组不应代为隐藏。</summary>
        public static bool IntroPending
        {
            get
            {
                try
                {
                    PreRunScript p = PreRunScript.instance;
                    if (p == null) return false;
                    if (p.contentWarning != null && p.contentWarning.activeInHierarchy) return true;
                    if (p.tutorialWarning != null && p.tutorialWarning.activeInHierarchy) return true;
                    Type st = typeof(PreRunScript).Assembly.GetType("ScrollableText");
                    if (st != null)
                    {
                        System.Reflection.PropertyInfo pi = st.GetProperty("textExists", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                        if (pi != null && (bool)pi.GetValue(null, null)) return true;
                    }
                    return false;
                }
                catch { return false; }
            }
        }

        /// <summary>隐藏原版主菜单 Canvas 的全部子物体（保留 Canvas 本体，避免它的 Update 停摆影响其它模组）。</summary>
        public static void HideOriginal()
        {
            if (_hiddenNow) return;
            RestoreCharOnlySiblings();
            // 官方版的“多人模式”左/右 IMGUI 菜单（UIMainMenu）不随原版 canvas 隐藏；
            // 本模组界面接管时关掉它（官方聊天窗口 Chat 不受影响，保留并按聊天设置显示）。
            CloseTogetherMenu();
            Transform root = PreRunScript.instance.mainCanvas.transform;
            Hidden.Clear(); HiddenWasActive.Clear();
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject go = root.GetChild(i).gameObject;
                Hidden.Add(go); HiddenWasActive.Add(go.activeSelf);
                if (go.activeSelf) go.SetActive(false);
            }
            _hiddenNow = true;
            InstallRunSettingsGuard();
        }

        /// <summary>安装“后台角色选择页守卫”：我们的 CS2 菜单在最上层时，联机模组在后台打开的原版角色选择页先不激活，
        /// 避免音乐盒误判为“角色选择界面”而切歌；点击开始/交还原版后由 HandOverToOriginal 关闭守卫再显示。</summary>
        public static void InstallRunSettingsGuard()
        {
            try
            {
                // 官方版联机：CharacterSelectWait 会在准备阶段主动打开原版角色页/CharSelect；
                // 若 RunSettingsGuard 把它关闭，官方会误判“不在角色页”并 AbortLobbyGate，导致准备阶段被取消。
                if (!TogetherApi.Coop) return;
                PreRunScript p = PreRunScript.instance;
                if (p == null || p.runSettingsScreen == null) return;
                if (p.runSettingsScreen.GetComponent<RunSettingsGuard>() == null)
                    p.runSettingsScreen.AddComponent<RunSettingsGuard>();
            }
            catch (Exception e) { Log.Warn("安装角色选择页守卫失败：" + e.Message); }
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform r = FindDeepChild(c, name);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>进入原版“角色选择 / 难度”界面。
        /// 本模组的开始页已经承担了难度/预设选择，所以这里直接切到原版 RunSettings 下的 CharSelect（角色选择）
        /// 子页：隐藏 Presets / CustomSettings / SelectOutline，显示 CharSelect（等价于点原版“下一步”）。
        /// 跳过内容警告、清掉开场黑幕；联机大厅在后台准备好的角色选择页也会直接显示。</summary>
        public static void OpenRunSettings()
        {
            try
            {
                PreRunScript p = PreRunScript.instance;
                if (p == null) return;
                // 内容警告 / 教程警告只能由玩家点击关闭，这里不再自动隐藏。
                if (p.cover != null)
                {
                    Color c = p.cover.color; c.a = 0f; p.cover.color = c;
                }
                if (p.runSettingsScreen == null) return;
                p.runSettingsScreen.SetActive(true);

                // 直接进入角色选择子页（原版 Presets 页的“下一步”）。找不到时保留默认 Presets 页。
                Transform rs = p.runSettingsScreen.transform;
                Transform cs = FindDeepChild(rs, "CharSelect");
                if (cs != null)
                {
                    for (int i = 0; i < rs.childCount; i++)
                    {
                        Transform ch = rs.GetChild(i);
                        if (ch == null || ch == cs) continue;
                        if (ch.name == "Presets" || ch.name == "CustomSettings" || ch.name == "SelectOutline")
                            ch.gameObject.SetActive(false);
                    }
                    if (!cs.gameObject.activeSelf) cs.gameObject.SetActive(true);
                }
                HookCharacterSelectBack();
            }
            catch (Exception e) { Log.Error("打开原版角色选择界面失败", e); }
        }

        /// <summary>给原版角色选择页的“返回”按钮挂上我们的监听：点返回时恢复 CS2 开始页，而不是回原版页面。</summary>
        public static void HookCharacterSelectBack()
        {
            try
            {
                PreRunScript p = PreRunScript.instance;
                if (p == null || p.runSettingsScreen == null) return;
                Transform cs = FindDeepChild(p.runSettingsScreen.transform, "CharSelect");
                if (cs == null) return;
                Transform back = FindDeepChild(cs, "Back");
                if (back == null) return;
                RunSettingsBackHook hook = back.GetComponent<RunSettingsBackHook>();
                if (hook == null) hook = back.gameObject.AddComponent<RunSettingsBackHook>();
                hook.Hook();
            }
            catch (Exception e) { Log.Warn("挂接角色选择返回按钮失败：" + e.Message); }
        }

        /// <summary>恢复原版主菜单子物体（回到「原来的角色显示界面」）。
        /// 若联机模组在我们隐藏期间动态打开了某个原版页面（如角色选择页），保留其激活状态；不能一律按启动时的状态覆盖。</summary>
        public static void RestoreOriginal()
        {
            RestoreCharOnlySiblings();
            if (!_hiddenNow) return;
            for (int i = 0; i < Hidden.Count; i++)
            {
                if (Hidden[i] == null) continue;
                bool current = Hidden[i].activeSelf;
                Hidden[i].SetActive(HiddenWasActive[i] || current);
            }
            Hidden.Clear(); HiddenWasActive.Clear();
            _hiddenNow = false;
        }

        public static bool OriginalHidden { get { return _hiddenNow; } }

        private static readonly List<GameObject> _charOnlyHidden = new List<GameObject>();
        private static void RestoreCharOnlySiblings()
        {
            for (int i = 0; i < _charOnlyHidden.Count; i++)
                if (_charOnlyHidden[i] != null) _charOnlyHidden[i].SetActive(true);
            _charOnlyHidden.Clear();
        }

        /// <summary>只显示原版“角色选择/难度”页，原版主菜单与其它原版层保持隐藏，避免点开始后闪一下原版主界面。
        /// 返回时 RestoreMenuFromOriginal 会调用 HideOriginal 记录并隐藏全部原版层。</summary>
        public static void OpenOriginalCharacterSelectOnly()
        {
            try
            {
                PreRunScript p = PreRunScript.instance;
                if (p == null || p.runSettingsScreen == null || p.mainCanvas == null) { OpenRunSettings(); return; }
                RestoreOriginal();
                Transform root = p.mainCanvas.transform;
                Transform keep = p.runSettingsScreen.transform;
                while (keep.parent != null && keep.parent != root) keep = keep.parent;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform ch = root.GetChild(i);
                    if (ch == null || ch == keep) continue;
                    if (ch.gameObject.activeSelf) { _charOnlyHidden.Add(ch.gameObject); ch.gameObject.SetActive(false); }
                }
                OpenRunSettings();
            }
            catch (Exception e) { Log.Error("只显示原版角色选择页失败", e); try { OpenRunSettings(); } catch { } }
        }

        /// <summary>CSTCU 接管菜单时隐藏原版 RunSettings/角色选择根面板；进入原版角色页前会由交接流程重新打开。</summary>
        public static void HideRunSettingsScreen()
        {
            try
            {
                PreRunScript p = PreRunScript.instance;
                if (p != null && p.runSettingsScreen != null && p.runSettingsScreen.activeSelf)
                    p.runSettingsScreen.SetActive(false);
            }
            catch { }
        }

        /// <summary>本模组界面在场时，原版新手教程提示不应把界面切回原版：直接隐藏并标记已处理，改由 CSTCU 自己的教程提示/入口接管。</summary>
        public static bool SuppressNativeTutorialWarning()
        {
            try
            {
                PreRunScript p = PreRunScript.instance;
                if (p == null || p.tutorialWarning == null || !p.tutorialWarning.activeInHierarchy) return false;
                // 原版 StartRun/LoadRun 显示教程提示时会顺手关掉 runSettingsScreen；若当前在原版角色页流程中，把它恢复，避免黑屏。
                if (p.runSettingsScreen != null && !p.runSettingsScreen.activeSelf && GameBridge.OriginalHidden == false && Cs2UiPlugin.IsHandedOver)
                    p.runSettingsScreen.SetActive(true);
                MarkTutorialCompleted();
                Log.Info("已拦截原版新手教程提示（不切回原版界面）；改由 CSTCU 的教程提示/入口处理。");
                return true;
            }
            catch { return false; }
        }

        /// <summary>场景重载后清空“已隐藏”记录（旧的 GameObject 已被销毁）。</summary>
        public static void ResetHiddenState()
        {
            Hidden.Clear(); HiddenWasActive.Clear(); _hiddenNow = false;
            _charOnlyHidden.Clear();
        }

        // ---- 设置项（仅原版，不含其它模组注入的项） ----
        public static readonly string[] VanillaSettingNames = new string[]
        {
            "reswidth", "resheight", "fullscreen", "vsync", "framerate", "pixelate", "darkerbackground", "fastcamera",
            "bloom", "filmgrain", "brightness", "lineofsightcount", "screenshake",
            "censorpain", "censormood", "alwaysexpand", "showhiddenmoodles", "itemfloating", "clearerrecipes",
            "inventoryuseleniency", "autocolorfavourite", "skipintro", "rpc", "hidemenuprogression", "units",
            "mastervolume", "musicvolume", "dronevolume", "trackinterval", "sadnessdistortion",
            "autojump", "togglelabels", "jump", "left", "right", "down", "up", "attack", "iteminteract", "throw",
            "switchhands", "ragdoll", "woundview", "craft", "favourite", "customizeitem", "toggleinventory",
            "speed1", "speed2", "speed3", "expanddesc", "altview", "bark", "console", "pause", "marksmanrack", "marksmanunload"
        };

        public static Setting LiveSetting(string name)
        {
            List<Setting> list = Settings.settings;
            if (list == null) { Settings.EnsureLoaded(); list = Settings.settings; }
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].name == name) return list[i];
            return null;
        }

        public static List<Setting> VanillaSettings(Setting.SettingCategory cat)
        {
            List<Setting> res = new List<Setting>();
            Settings.EnsureLoaded();
            for (int i = 0; i < VanillaSettingNames.Length; i++)
            {
                Setting s = LiveSetting(VanillaSettingNames[i]);
                if (s != null && s.category == cat) res.Add(s);
            }
            return res;
        }

        /// <summary>设置页可见项：原版项（按固定顺序）+ 其它模组注入到原版设置里的项（如音乐盒的“音乐盒”和各个音量）。
        /// 排除由本模组/联机页单独接管的 cstcu_enabled 与 casualtiestogether_*，避免重复。</summary>
        public static List<Setting> VisibleSettings(Setting.SettingCategory cat)
        {
            List<Setting> res = new List<Setting>();
            HashSet<string> seen = new HashSet<string>();
            Settings.EnsureLoaded();
            if (cat == Setting.SettingCategory.Audio) EnsureMusicBoxDropdown();
            for (int i = 0; i < VanillaSettingNames.Length; i++)
            {
                Setting s = LiveSetting(VanillaSettingNames[i]);
                if (s != null && s.category == cat) { res.Add(s); seen.Add(s.name); }
            }
            try
            {
                List<Setting> all = Settings.GetAllSettings();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        Setting s = all[i];
                        if (s == null || s.category != cat) continue;
                        string n = s.name ?? "";
                        if (seen.Contains(n)) continue;
                        if (n == CstcuSettingName) continue;
                        if (n.StartsWith("casualtiestogether_")) continue;
                        res.Add(s);
                        seen.Add(n);
                    }
                }
            }
            catch (Exception e) { Log.Warn("读取模组注入的设置项失败：" + e.Message); }
            return res;
        }

        public static readonly string[] TogetherKeybindNames = new string[]
        {
            "casualtiestogether_chat", "casualtiestogether_voicechat"
        };

        /// <summary>联机模组注册到原版 Settings 里的“聊天/语音”快捷键条目（若存在）。</summary>
        public static List<Setting> TogetherKeybindSettings()
        {
            List<Setting> list = new List<Setting>();
            try
            {
                for (int i = 0; i < TogetherKeybindNames.Length; i++)
                {
                    Setting s = LiveSetting(TogetherKeybindNames[i]);
                    if (s is SettingKeybind) list.Add(s);
                }
            }
            catch (Exception e) { Log.Warn("读取联机快捷键条目失败：" + e.Message); }
            return list;
        }

        public const string CstcuSettingName = "cstcu_enabled";

        /// <summary>读取原版设置里已保存的“是否启用CSTCU界面”值（尚未注册时返回 null）。</summary>
        public static bool? TryReadCstcuSetting()
        {
            try
            {
                Settings.EnsureLoaded();
                List<Setting> list = Settings.settings;
                if (list == null) return null;
                for (int i = 0; i < list.Count; i++)
                {
                    SettingBool b = list[i] as SettingBool;
                    if (b != null && b.name == CstcuSettingName) return b.value;
                }
            }
            catch { }
            return null;
        }

        /// <summary>把“是否启用CSTCU界面”注册进原版 Settings（视频分类），这样切到原版界面后仍可在原版设置→视频里切回。</summary>
        public static void EnsureCstcuSetting()
        {
            try
            {
                Settings.EnsureLoaded();
                List<Setting> list = Settings.settings;
                if (list == null) return;
                SettingBool s = null;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && list[i].name == CstcuSettingName) { s = list[i] as SettingBool; break; }
                }
                if (s == null)
                {
                    s = new SettingBool();
                    s.name = CstcuSettingName;
                    s.value = Cs2UiPlugin.Cs2UiEnabled;
                    s.category = Setting.SettingCategory.Video;
                    list.Add(s);
                }
                else if (s.value != Cs2UiPlugin.Cs2UiEnabled)
                {
                    // 保证原版设置里的开关与当前界面状态一致（避免原版显示“是”而实际已在原版界面）。
                    s.value = Cs2UiPlugin.Cs2UiEnabled;
                }
                SettingBool cap = s;
                s.apply = delegate { Cs2UiPlugin.SetCs2UiEnabled(cap.value); };
                if (Locale.currentLang == null) Locale.GetOther("gamesetcstcu_enabled");
                Language lang = Locale.currentLang;
                if (lang != null && lang.other != null)
                {
                    // 原版这一行也只显示名称，不再注入/显示下面的说明文字。
                    lang.other["gameset" + CstcuSettingName] = I18n.IsZh ? "是否启用CSTCU界面" : "Enable CSTCU UI";
                }
            }
            catch (Exception e) { Log.Warn("注册 CSTCU 界面开关失败：" + e.Message); }
        }

        /// <summary>同步原版设置里的开关值（不触发 apply），并写盘，保证原版设置重新打开时显示一致。</summary>
        public static void SyncCstcuSetting(bool value)
        {
            try
            {
                Settings.EnsureLoaded();
                List<Setting> list = Settings.settings;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        SettingBool b = list[i] as SettingBool;
                        if (b != null && b.name == CstcuSettingName) { b.value = value; break; }
                    }
                }
                // 关键：切到原版界面时我们的 PageSettings.OnHide 不会触发，这里主动保存，否则原版设置/重载会读回旧的 true。
                Settings.SaveSettings();
            }
            catch { }
        }

        /// <summary>原版设置菜单还开着时（从原版设置勾选切回 CSTCU 后它只是被隐藏），切回原版前把其中的
        /// “是否启用CSTCU界面” Toggle 就地刷新为最新值：不重建整页、不重置滚动位置。
        /// 否则它的 Toggle 界面仍保留上次点击的“是”，即使 SettingBool.value 已被同步为 false。</summary>
        public static void RefreshNativeSettingsIfOpen()
        {
            try
            {
                if (SettingsMenu.instance == null) return;
                RectTransform content = SettingsMenu.instance.content;
                if (content != null)
                {
                    for (int i = 0; i < content.childCount; i++)
                    {
                        Transform row = content.GetChild(i);
                        if (row == null) continue;
                        bool ours = false;
                        Component[] comps = row.GetComponentsInChildren<Component>(true);
                        for (int c = 0; c < comps.Length; c++)
                        {
                            Component comp = comps[c];
                            if (comp == null) continue;
                            Type ct = comp.GetType();
                            if (ct.Name != "TextMeshProUGUI") continue;
                            try
                            {
                                System.Reflection.PropertyInfo tp = ct.GetProperty("text", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                                string txt = tp != null ? (tp.GetValue(comp, null) as string) : null;
                                if (!string.IsNullOrEmpty(txt) && txt.IndexOf("CSTCU", StringComparison.OrdinalIgnoreCase) >= 0) { ours = true; break; }
                            }
                            catch { }
                        }
                        if (!ours) continue;
                        UnityEngine.UI.Toggle tg = row.GetComponentInChildren<UnityEngine.UI.Toggle>(true);
                        if (tg != null)
                        {
                            tg.SetIsOnWithoutNotify(Cs2UiPlugin.Cs2UiEnabled);
                            return;
                        }
                    }
                }
                // 找不到行时退回重建视频页（会重置滚动位置，属兜底）。
                SettingsMenu.instance.SelectTab(Setting.SettingCategory.Video);
            }
            catch (Exception e) { Log.Warn("刷新原版设置页失败：" + e.Message); }
        }

        public static void ResetVanillaSettingsToDefault()
        {
            try
            {
                List<Setting> defs = Settings.DefaultSettings();
                List<Setting> all = null;
                try { all = Settings.GetAllSettings(); } catch { }
                if (all == null) all = Settings.settings;
                if (all == null || defs == null) return;
                for (int i = 0; i < all.Count; i++)
                {
                    Setting live = all[i];
                    if (live == null) continue;
                    string n = live.name ?? "";
                    if (n == CstcuSettingName || n.StartsWith("casualtiestogether_")) continue;
                    Setting dv = null;
                    for (int j = 0; j < defs.Count; j++) if (defs[j] != null && defs[j].name == n) { dv = defs[j]; break; }
                    if (dv == null) continue;
                    try { live.SetValue(dv.GetValue()); live.Apply(); }
                    catch (Exception se) { Log.Warn("重置设置 " + n + " 失败：" + se.Message); }
                }
                Settings.SaveSettings();
            }
            catch (Exception e) { Log.Error("重置默认设置失败", e); }
        }

        public static void SaveSettings()
        {
            try { Settings.SaveSettings(); } catch (Exception e) { Log.Warn("保存设置失败：" + e.Message); }
        }

        // ---- 语言 ----
        public static List<MiniLang> Languages()
        {
            try { return Locale.GetAllLanguages(); } catch { return new List<MiniLang>(); }
        }

        public static string CurrentLanguageRef()
        {
            if (!string.IsNullOrEmpty(Locale.currentLangName)) return Locale.currentLangName;
            return PlayerPrefs.GetString("locale", "");
        }

        public static void ChangeLanguage(string reference)
        {
            Locale.ChangeLanguage(reference);
            I18n.ResetCache();
        }

        // ---- 存档 ----
        public static List<SaveEntry> GetSaves()
        {
            List<SaveEntry> list = new List<SaveEntry>();
            try
            {
                string dir = Application.persistentDataPath;
                if (!Directory.Exists(dir)) return list;
                string[] files = Directory.GetFiles(dir, "*.sv");
                Array.Sort(files, delegate (string a, string b) { return File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)); });
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        string json = SaveSystem.Unzip(File.ReadAllBytes(files[i]));
                        JObject o = JObject.Parse(json);
                        SaveEntry e = new SaveEntry();
                        e.path = files[i];
                        e.biome = (int)o["biome"]; e.character = (int)o["character"]; e.cId = (int)o["cId"];
                        e.runTime = (float)o["runTime"]; e.totalTraveled = (int)o["totalTraveled"];
                        e.cheated = o["cheatedSave"] != null && (bool)o["cheatedSave"];
                        e.mtime = File.GetLastWriteTime(files[i]);
                        list.Add(e);
                    }
                    catch (Exception ex) { Log.Warn("跳过损坏存档 " + Path.GetFileName(files[i]) + "：" + ex.Message); }
                }
            }
            catch (Exception e) { Log.Warn("读取存档列表失败：" + e.Message); }
            return list;
        }

        // ---- 联机存档：官方版只读 mp_saves，修饰版只读 mp_save；两边不混列 ----
        /// <summary>按当前运行的联机版本返回对应的联机存档（官方 5.5.11 → mp_saves；修饰 5.5.9-Coop1 → mp_save）。
        /// 这些槽位只用于展示；读取需在联机模式或存档模组中进行。</summary>
        public static List<SaveEntry> GetEditionMultiplayerSaves()
        {
            List<SaveEntry> list = new List<SaveEntry>();
            try
            {
                if (TogetherApi.Coop) FillCoopMultiplayerSaves(list);
                else FillOfficialMultiplayerSaves(list);
            }
            catch (Exception e) { Log.Warn("读取本版本联机存档失败：" + e.Message); }
            list.Sort(delegate (SaveEntry a, SaveEntry b) { return b.mtime.CompareTo(a.mtime); });
            return list;
        }

        private static void FillOfficialMultiplayerSaves(List<SaveEntry> list)
        {
            string dir = Path.Combine(Application.persistentDataPath, "mp_saves");
            if (!Directory.Exists(dir)) return;
            for (int n = 1; n <= 9; n++)
            {
                string slot = "slot" + n;
                string path = Path.Combine(dir, slot + ".sv");
                if (!File.Exists(path)) continue;
                SaveEntry e = new SaveEntry();
                if (!FillMultiplayerWorld(path, e)) continue;
                e.multiplayer = true; e.source = "official-mp"; e.title = B("槽位 " + n, "Slot " + n); e.slot = n;
                try
                {
                    string mpPath = Path.Combine(dir, slot, "mp.json");
                    if (File.Exists(mpPath))
                    {
                        JObject mp = JObject.Parse(File.ReadAllText(mpPath));
                        JObject chars = mp["PLRCHARS"] as JObject;
                        if (chars != null) e.players = chars.Count;
                        e.host = DecodePlayerId(mp["HOST"] != null ? mp["HOST"].ToString() : "");
                        if (mp["CHEATED"] != null && mp["CHEATED"].Type == JTokenType.Boolean && (bool)mp["CHEATED"]) e.cheated = true;
                    }
                }
                catch (Exception ex) { Log.Warn("读取官方联机槽位 " + slot + " 元数据失败：" + ex.Message); }
                list.Add(e);
            }
        }

        private static void FillCoopMultiplayerSaves(List<SaveEntry> list)
        {
            string root = Path.Combine(Application.persistentDataPath, "mp_save");
            if (!Directory.Exists(root)) return;
            string coopRoot = Path.Combine(root, "coop4");
            HashSet<string> covered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<int> seenCid = new HashSet<int>();

            // 修饰版新槽位：mp_save/coop4/coop4-*.coop/manifest.json
            if (Directory.Exists(coopRoot))
            {
                string[] dirs = Directory.GetDirectories(coopRoot, "coop4-*.coop");
                for (int i = 0; i < dirs.Length; i++)
                {
                    try
                    {
                        string mf = Path.Combine(dirs[i], "manifest.json");
                        if (!File.Exists(mf)) continue;
                        JObject man = JObject.Parse(File.ReadAllText(mf));
                        JObject meta = man["meta"] as JObject;
                        string dest = man["destination"] != null ? man["destination"].ToString() : "";
                        if (dest.Length > 0) covered.Add(dest);
                        SaveEntry e = new SaveEntry();
                        string world = dest.Length > 0 ? Path.Combine(coopRoot, dest) : "";
                        if (world.Length > 0 && !File.Exists(world))
                        {
                            string host = Path.Combine(dirs[i], "host_save.sv");
                            if (File.Exists(host)) world = host;
                        }
                        bool ok = world.Length > 0 && File.Exists(world) && FillMultiplayerWorld(world, e);
                        if (!ok) { e.biome = meta != null && meta["layer"] != null ? (int)meta["layer"] : 0; e.mtime = File.GetLastWriteTime(dirs[i]); }
                        e.multiplayer = true; e.source = "coop-mp";
                        e.slot = man["slot"] != null ? (int)man["slot"] : 0;
                        e.title = meta != null && meta["name"] != null ? meta["name"].ToString().Trim() : B("联机存档", "Multiplayer save");
                        if (e.title.Length == 0) e.title = B("联机存档", "Multiplayer save");
                        e.host = meta != null && meta["hostName"] != null ? meta["hostName"].ToString().Trim() : "";
                        e.players = meta != null && meta["playerCount"] != null ? (int)meta["playerCount"] : 0;
                        if (meta != null && meta["savedAtUnix"] != null)
                        {
                            long sec = 0; try { sec = (long)meta["savedAtUnix"]; } catch { }
                            if (sec > 0) e.mtime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sec).ToLocalTime();
                        }
                        e.cId = e.cId > 0 ? e.cId : 0;
                        if (e.cId > 0) seenCid.Add(e.cId);
                        list.Add(e);
                    }
                    catch (Exception ex) { Log.Warn("读取修饰版联机槽位失败：" + ex.Message); }
                }
            }

            // 修饰版旧版世界存档：mp_save/coop4/coop4-*.sv（已有 manifest 指向的跳过）
            if (Directory.Exists(coopRoot))
            {
                string[] files = Directory.GetFiles(coopRoot, "coop4-*.sv");
                for (int i = 0; i < files.Length; i++)
                {
                    string fn = Path.GetFileName(files[i]);
                    if (covered.Contains(fn)) continue;
                    SaveEntry e = new SaveEntry();
                    if (!FillMultiplayerWorld(files[i], e)) continue;
                    e.multiplayer = true; e.source = "coop-mp"; e.title = B("旧版联机存档", "Legacy multiplayer save");
                    if (e.cId > 0) { if (seenCid.Contains(e.cId)) continue; seenCid.Add(e.cId); }
                    list.Add(e);
                }
            }
            AddCoopLegacy(list, seenCid, Path.Combine(root, "_session", "save.sv"), B("当前会话", "Current session"));
            AddCoopLegacy(list, seenCid, Path.Combine(root, "_session.previous", "save.sv"), B("上一会话", "Previous session"));
            AddCoopLegacy(list, seenCid, Path.Combine(root, "save.sv"), B("旧版会话", "Legacy session"));
        }

        private static void AddCoopLegacy(List<SaveEntry> list, HashSet<int> seenCid, string path, string title)
        {
            if (!File.Exists(path)) return;
            SaveEntry e = new SaveEntry();
            if (!FillMultiplayerWorld(path, e)) return;
            if (e.cId > 0) { if (seenCid.Contains(e.cId)) return; seenCid.Add(e.cId); }
            e.multiplayer = true; e.source = "coop-mp"; e.title = title;
            list.Add(e);
        }

        private static bool FillMultiplayerWorld(string path, SaveEntry e)
        {
            try
            {
                string json = SaveSystem.Unzip(File.ReadAllBytes(path));
                JObject o = JObject.Parse(json);
                e.path = path;
                e.biome = o["biome"] != null ? (int)o["biome"] : 0;
                e.character = o["character"] != null ? (int)o["character"] : 0;
                e.cId = o["cId"] != null ? (int)o["cId"] : 0;
                e.runTime = o["runTime"] != null ? (float)o["runTime"] : 0f;
                e.totalTraveled = o["totalTraveled"] != null ? (int)o["totalTraveled"] : 0;
                e.cheated = o["cheatedSave"] != null && o["cheatedSave"].Type == JTokenType.Boolean && (bool)o["cheatedSave"];
                e.mtime = File.GetLastWriteTime(path);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("跳过无法解析的联机存档 " + Path.GetFileName(path) + "：" + ex.Message);
                return false;
            }
        }

        private static string DecodePlayerId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            id = id.Trim();
            if (id.StartsWith("NAME_", StringComparison.OrdinalIgnoreCase) && id.Length > 10)
            {
                try
                {
                    string hex = id.Substring(5);
                    if ((hex.Length & 1) == 0)
                    {
                        byte[] b = new byte[hex.Length / 2];
                        for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                        string s = Encoding.UTF8.GetString(b).Trim();
                        if (s.Length > 0) return s;
                    }
                }
                catch { }
                return B("玩家", "Player");
            }
            if (id.StartsWith("STEAM_", StringComparison.OrdinalIgnoreCase)) return B("Steam 玩家", "Steam player");
            return id;
        }

        /// <summary>从 CSTCU 直接读取联机槽位：先已启动本机主机，再调用对应版本 Together 的槽位加载入口。</summary>
        public static bool LoadMultiplayerSlot(int slot)
        {
            try
            {
                if (slot <= 0) return false;
                TogetherInfo t = Together();
                if (t == null || !t.installed || t.asm == null) return false;
                if (!TogetherApi.NetRunning || !TogetherApi.NetServer) return false;
                if (TogetherApi.Coop)
                {
                    Type ss = t.asm.GetType("Together.SaveSlots");
                    if (ss == null) return false;
                    MethodInfo start = ss.GetMethod("StartPreparedSlot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(int) }, null);
                    if (start == null) return false;
                    start.Invoke(null, new object[] { slot });
                    Log.Info("CSTCU：请求修饰版读取联机槽位 " + slot);
                    return true;
                }
                Type sp = t.asm.GetType("Together.SavesystemPatch");
                MethodInfo select = sp != null ? sp.GetMethod("TrySelectSlot", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(int) }, null) : null;
                if (select == null) return false;
                object ok = select.Invoke(null, new object[] { slot });
                if (ok is bool && !(bool)ok) return false;
                Type cs = t.asm.GetType("Together.CharacterSelectWait");
                MethodInfo host = cs != null ? cs.GetMethod("HostBeginLoadRun", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) : null;
                if (host == null) return false;
                host.Invoke(null, null);
                Log.Info("CSTCU：请求官方版读取联机槽位 " + slot);
                return true;
            }
            catch (Exception e) { Log.Warn("读取联机槽位失败：" + e.Message); return false; }
        }

        public static void LoadRun(SaveEntry s)
        {
            try { if (PreRunScript.instance != null) PreRunScript.instance.LoadRun(s.path, s.character); }
            catch (Exception e) { Log.Error("读取存档失败", e); }
        }

        public static void StartTutorial()
        {
            try
            {
                // 修饰版主机：原版 StartTutorial 会被 Together 的 CharacterReadyGate 拦截（主机未选角/客机未准备）。
                // 原版主机教程实际走 WorldMP.LoadVanillaTutorialWorld（沙盒/教程世界），这里直接调用同一入口。
                if (TogetherApi.Coop && TogetherApi.NetRunning)
                {
                    if (!TogetherApi.NetServer) { Log.Info("新手教程：仅主机可启动联机教程/沙盒。"); return; }
                    if (TogetherApi.LoadHostTutorialWorld()) return;
                }
                if (PreRunScript.instance != null) PreRunScript.instance.StartTutorial();
            }
            catch (Exception e) { Log.Error("启动新手教程失败", e); }
        }

        /// <summary>按原版语义完成/跳过首次教程提示：调用 MarkTutorialCompleted（写 pref + 隐藏原生面板）并落盘。</summary>
        public static void MarkTutorialCompleted()
        {
            try
            {
                if (PreRunScript.instance != null) PreRunScript.instance.MarkTutorialCompleted();
                PlayerPrefs.SetInt("didbasiccourse", 1);
                PlayerPrefs.Save();
            }
            catch (Exception e) { Log.Warn("标记新手教程已处理失败：" + e.Message); }
        }

        // ---- 音乐盒模组 ----
        public const string MusicBoxGuid = "com.everywhere.unknowncasualties.musicbox";

        // CSTCUMB 和旧版 UnknownCasualtiesMusicBox 共用 GUID。残留 data 目录不是加载证据。
        private static PluginInfo FindMusicBoxPlugin()
        {
            PluginInfo pi;
            if (Chainloader.PluginInfos.TryGetValue(MusicBoxGuid, out pi) && pi != null && pi.Instance != null) return pi;
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                string name = info.Metadata == null ? null : info.Metadata.Name;
                if (string.Equals(name, "CSTCUMB", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "UnknownCasualtiesMusicBox", StringComparison.OrdinalIgnoreCase)
                    || info.Instance.GetType().FullName == "UCMB.MusicBoxPlugin") return info;
            }
            return null;
        }

        public static bool MusicBoxInstalled { get { return FindMusicBoxPlugin() != null; } }

        private static float _nextBoxRepair;
        private static bool _boxRepairWarned;
        private static SettingDropdown EnsureMusicBoxDropdown()
        {
            PluginInfo plugin = FindMusicBoxPlugin();
            if (plugin == null) return null;
            try
            {
                Settings.EnsureLoaded();
                SettingDropdown box = LiveSetting("ucmb.box") as SettingDropdown;
                if (box != null) return box.choices != null && box.choices.Length > 0 ? box : null;
                if (Time.unscaledTime < _nextBoxRepair) return null;
                _nextBoxRepair = Time.unscaledTime + 1f;

                // 全新安装时原版可能在 CSTCUMB 首次注入与配置对账之间重建 settings。
                // 补回插件自己的控件和回调，再由插件恢复当前选曲及音量，不写默认值。
                Type type = plugin.Instance.GetType();
                Type ui = type.Assembly.GetType("UCMB.SettingsUi", true);
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Type[] signature = { type };
                MethodInfo inject = ui.GetMethod("EnsureInjected", flags, null, signature, null);
                MethodInfo sync = ui.GetMethod("ReconcileFromCfg", flags, null, signature, null);
                if (inject == null || sync == null) throw new MissingMethodException("UCMB.SettingsUi");
                object[] args = { plugin.Instance };
                inject.Invoke(null, args);
                sync.Invoke(null, args);
                box = LiveSetting("ucmb.box") as SettingDropdown;
                if (box != null && box.choices != null && box.choices.Length > 0)
                {
                    _nextBoxRepair = 0f;
                    _boxRepairWarned = false;
                    Log.Info("已恢复 CSTCUMB 音频设置，音乐盒数量：" + (box.choices.Length - 1));
                    return box;
                }
            }
            catch (Exception e)
            {
                if (!_boxRepairWarned) Log.Warn("恢复 CSTCUMB 音频设置失败：" + e.GetBaseException().Message);
                _boxRepairWarned = true;
            }
            return null;
        }

        public static SettingDropdown MusicBoxDropdown { get { return EnsureMusicBoxDropdown(); } }

        /// <summary>立即切换音乐盒：直接调用音乐盒模组自己的 SetMusicBox（写配置并触发立即重播）。
        /// 不能只调用 SettingDropdown.Apply：音乐盒模组要求原版设置页处于打开状态，否则会忽略变更。</summary>
        public static bool ApplyMusicBox(int index)
        {
            try
            {
                SettingDropdown sd = MusicBoxDropdown;
                if (sd == null || sd.choices == null || sd.choices.Length == 0) return false;
                index = Mathf.Clamp(index, 0, sd.choices.Length - 1);
                string name = index == 0 ? null : sd.choices[index];
                PluginInfo pi = FindMusicBoxPlugin();
                if (pi == null || pi.Instance == null)
                {
                    Log.Warn("未找到音乐盒模组实例，无法立即切换。");
                    return false;
                }
                MethodInfo m = pi.Instance.GetType().GetMethod("SetMusicBox",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                    new Type[] { typeof(string), typeof(bool) }, null);
                if (m == null)
                {
                    Log.Warn("音乐盒模组没有提供 SetMusicBox，无法立即切换。");
                    return false;
                }
                m.Invoke(pi.Instance, new object[] { name, true });
                sd.value = index;
                try { Settings.SaveSettings(); } catch { }
                // 立刻落盘音乐盒模组自己的配置文件（它使用私有字段 _cfg 单独创建的 ConfigFile，
                // 不是 BaseUnityPlugin.Config），避免强退或下次启动时恢复成旧音乐盒。
                try
                {
                    Type pt = pi.Instance.GetType();
                    FieldInfo cf = pt.GetField("_cfg", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    BepInEx.Configuration.ConfigFile cfg = cf != null ? cf.GetValue(pi.Instance) as BepInEx.Configuration.ConfigFile : null;
                    if (cfg == null)
                    {
                        PropertyInfo cp = pt.GetProperty("Config", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (cp != null) cfg = cp.GetValue(pi.Instance, null) as BepInEx.Configuration.ConfigFile;
                    }
                    if (cfg != null) { cfg.Save(); Log.Info("音乐盒模组配置已写入：" + cfg.ConfigFilePath); }
                }
                catch (Exception ce) { Log.Warn("写入音乐盒模组配置失败：" + ce.Message); }
                Log.Info("音乐盒已立即切换：index=" + index + " name=" + (name ?? "游戏默认"));
                return true;
            }
            catch (Exception e) { Log.Error("立即切换音乐盒失败", e); return false; }
        }

        /// <summary>联机模组自己的主菜单是否处于打开状态。</summary>
        public static bool TogetherUiOpen()
        {
            try
            {
                TogetherInfo t = Together();
                if (t == null || !t.installed || t.asm == null) return false;
                Type ui = t.asm.GetType("Together.UIMainMenu");
                if (ui == null) return false;
                MethodInfo m = ui.GetMethod("IsOpen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null)
                {
                    object v = m.Invoke(null, null);
                    return v is bool && (bool)v;
                }
            }
            catch { }
            return false;
        }

        /// <summary>联机模组的更新/版本弹窗是否仍处于打开状态（UpdateChecker.PopupOpen）。</summary>
        public static bool UpdatePopupOpen()
        {
            try
            {
                TogetherInfo t = Together();
                if (t == null || !t.installed || t.asm == null) return false;
                Type uc = t.asm.GetType("Together.UpdateChecker");
                if (uc == null) return false;
                PropertyInfo p = uc.GetProperty("PopupOpen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null)
                {
                    object v = p.GetValue(null, null);
                    return v is bool && (bool)v;
                }
                FieldInfo f = uc.GetField("PopupOpen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    object v = f.GetValue(null);
                    return v is bool && (bool)v;
                }
            }
            catch { }
            return false;
        }

        /// <summary>关闭联机模组自己的 UIMainMenu（UpdateChecker.OpenPopup 会顺手打开它；弹窗关闭后它仍留在原版联机界面上）。</summary>
        public static void CloseTogetherMenu()
        {
            try
            {
                TogetherInfo t = Together();
                if (t == null || !t.installed || t.asm == null) return;
                Type ui = t.asm.GetType("Together.UIMainMenu");
                if (ui == null) return;
                MethodInfo m = ui.GetMethod("SetOpen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) return;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 1) m.Invoke(null, new object[] { false });
                else m.Invoke(null, null);
            }
            catch (Exception e) { Log.Warn("关闭联机模组主菜单失败：" + e.Message); }
        }

        public static string MusicBoxDataDir()
        {
            PluginInfo pi = FindMusicBoxPlugin();
            if (pi == null) return "";
            try
            {
                // CSTCUMB 按插件名定位 data，并不要求 DLL 和 data 同级。
                string name = pi.Metadata.Name;
                if (name == "CSTCUMB" || name == "UnknownCasualtiesMusicBox")
                {
                    string dir = Path.Combine(Paths.PluginPath, name, "data");
                    if (Directory.Exists(dir)) return dir;
                }
                string location = pi.Location;
                if (!string.IsNullOrEmpty(location))
                {
                    string beside = Path.Combine(Path.GetDirectoryName(location), "data");
                    if (Directory.Exists(beside)) return beside;
                }
            }
            catch { }
            return "";
        }

        private static string B(string zh, string en) { return I18n.IsZh ? zh : en; }

        // ---- 已加载模组 / 禁用列表（支持 .disabled 后缀与重启后清理） ----
        private static readonly HashSet<string> _pendingEnabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> _pendingDeleted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static string SelfPath { get { try { return typeof(Cs2UiPlugin).Assembly.Location ?? ""; } catch { return ""; } } }
        private static string PluginRoot() { try { return BepInEx.Paths.PluginPath ?? ""; } catch { return ""; } }
        private static string PatcherRoot() { try { return BepInEx.Paths.PatcherPluginPath ?? ""; } catch { return ""; } }
        private static string GameRoot() { try { return Path.GetDirectoryName(Application.dataPath) ?? ""; } catch { return ""; } }
        private static string ConfigRoot() { try { return BepInEx.Paths.ConfigPath ?? ""; } catch { return ""; } }
        private static string StripDisabled(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            return path.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) ? path.Substring(0, path.Length - 9) : path;
        }
        private static bool PathEq(string a, string b)
        {
            try { return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }
        private static bool PathUnder(string child, string root)
        {
            try
            {
                string c = Path.GetFullPath(child).TrimEnd('\\', '/');
                string r = Path.GetFullPath(root).TrimEnd('\\', '/');
                return c.Length > r.Length && c.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
        private static bool IsSelfPath(string basePath)
        {
            string self = SelfPath;
            return self.Length > 0 && PathEq(basePath, self);
        }
        private static bool IsLoadedPath(string basePath)
        {
            try
            {
                foreach (KeyValuePair<string, PluginInfo> kv in Chainloader.PluginInfos)
                    if (kv.Value != null && kv.Value.Location != null && PathEq(StripDisabled(kv.Value.Location), basePath)) return true;
            }
            catch { }
            return false;
        }
        private static void InspectAssembly(string file, out string name, out string version)
        {
            name = ""; version = "";
            try
            {
                AssemblyName an = AssemblyName.GetAssemblyName(file);
                if (an != null) { name = an.Name ?? ""; version = an.Version != null ? an.Version.ToString() : ""; }
            }
            catch { }
            if (name.Length == 0)
            {
                name = Path.GetFileNameWithoutExtension(StripDisabled(file));
                name = name.TrimEnd('.');
            }
        }

        public static List<ModEntry> LoadedMods()
        {
            List<ModEntry> list = new List<ModEntry>();
            HashSet<string> loadedBase = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (KeyValuePair<string, PluginInfo> kv in Chainloader.PluginInfos)
                {
                    PluginInfo pi = kv.Value;
                    if (pi == null) continue;
                    ModEntry e = new ModEntry();
                    e.guid = pi.Metadata.GUID;
                    e.name = pi.Metadata.Name;
                    e.version = pi.Metadata.Version != null ? pi.Metadata.Version.ToString() : "";
                    e.location = pi.Location != null ? pi.Location : "";
                    string basePath = StripDisabled(e.location);
                    loadedBase.Add(basePath);
                    if (_pendingDeleted.Contains(basePath)) continue; // 本次已删除、重启后消失的文件不再列出
                    e.isSelf = e.guid == Cs2UiPlugin.Guid || IsSelfPath(basePath);
                    if (e.location.Length > 0 && !File.Exists(e.location) && File.Exists(basePath + ".disabled"))
                    {
                        e.disabled = true; e.pendingRestart = true; e.location = basePath + ".disabled";
                    }
                    list.Add(e);
                }
            }
            catch (Exception e) { Log.Warn("读取模组列表失败：" + e.Message); }

            // 扫描未加载的 .dll.disabled：让禁用模组在重启后仍在列表里，可重新启用或删除。
            try
            {
                string[] roots = new string[] { PluginRoot(), PatcherRoot() };
                for (int r = 0; r < roots.Length; r++)
                {
                    if (string.IsNullOrEmpty(roots[r]) || !Directory.Exists(roots[r])) continue;
                    string[] files = Directory.GetFiles(roots[r], "*.dll.disabled", SearchOption.AllDirectories);
                    for (int i = 0; i < files.Length; i++)
                    {
                        string basePath = StripDisabled(files[i]);
                        if (loadedBase.Contains(basePath) || _pendingDeleted.Contains(basePath)) continue;
                        bool exists = false;
                        for (int k = 0; k < list.Count; k++) { if (PathEq(StripDisabled(list[k].location), basePath)) { exists = true; break; } }
                        if (exists) continue;
                        ModEntry e = new ModEntry();
                        e.location = files[i]; e.disabled = true; e.isSelf = IsSelfPath(basePath);
                        InspectAssembly(files[i], out e.name, out e.version);
                        list.Add(e);
                    }
                }
            }
            catch (Exception e) { Log.Warn("扫描已禁用模组失败：" + e.Message); }

            // 本次会话点过“启用”、但插件尚未加载的文件：保留在列表里显示“待重启”。
            try
            {
                List<string> pending = new List<string>(_pendingEnabled);
                for (int i = 0; i < pending.Count; i++)
                {
                    string basePath = pending[i];
                    if (!File.Exists(basePath)) { _pendingEnabled.Remove(basePath); continue; }
                    if (loadedBase.Contains(basePath) || _pendingDeleted.Contains(basePath)) continue;
                    bool exists = false;
                    for (int k = 0; k < list.Count; k++) { if (PathEq(StripDisabled(list[k].location), basePath)) { exists = true; break; } }
                    if (exists) continue;
                    ModEntry e = new ModEntry();
                    e.location = basePath; e.pendingRestart = true; e.isSelf = IsSelfPath(basePath);
                    InspectAssembly(basePath, out e.name, out e.version);
                    list.Add(e);
                }
            }
            catch { }

            list.Sort(delegate (ModEntry a, ModEntry b)
            {
                int c = a.disabled.CompareTo(b.disabled);
                if (c != 0) return c;
                return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        /// <summary>禁用/启用：禁用时给主 DLL 追加 .disabled；启用时去掉。重启后生效。</summary>
        public static bool SetModDisabled(ModEntry m, bool disable, out string msg)
        {
            msg = "";
            if (m == null || string.IsNullOrEmpty(m.location)) { msg = B("找不到模组文件", "Mod file not found"); return false; }
            if (m.isSelf || IsSelfPath(StripDisabled(m.location))) { msg = B("CSTCU 本体不可禁用", "CSTCU itself cannot be disabled"); return false; }
            string basePath = StripDisabled(m.location);
            string disabledPath = basePath + ".disabled";
            try
            {
                if (disable)
                {
                    if (!File.Exists(basePath))
                    {
                        if (File.Exists(disabledPath)) { m.disabled = true; m.location = disabledPath; msg = B("已经处于禁用状态", "Already disabled"); return true; }
                        msg = B("找不到模组文件", "Mod file not found"); return false;
                    }
                    if (File.Exists(disabledPath)) File.Delete(disabledPath);
                    File.Move(basePath, disabledPath);
                    _pendingEnabled.Remove(basePath);
                    bool loaded = IsLoadedPath(basePath);
                    m.disabled = true; m.location = disabledPath; m.pendingRestart = loaded;
                    msg = loaded ? B("已禁用，重启游戏后生效", "Disabled; takes effect after restart") : B("已禁用", "Disabled");
                    return true;
                }
                if (!File.Exists(disabledPath))
                {
                    if (File.Exists(basePath)) { m.disabled = false; m.location = basePath; msg = B("已经处于启用状态", "Already enabled"); return true; }
                    msg = B("找不到已禁用的模组文件", "Disabled mod file not found"); return false;
                }
                if (File.Exists(basePath)) { msg = B("目标文件已存在，无法启用", "Target file already exists; cannot enable"); return false; }
                File.Move(disabledPath, basePath);
                bool loadedNow = IsLoadedPath(basePath);
                m.disabled = false; m.location = basePath; m.pendingRestart = !loadedNow;
                if (!loadedNow) _pendingEnabled.Add(basePath);
                msg = loadedNow ? B("已启用", "Enabled") : B("已启用，重启游戏后生效", "Enabled; takes effect after restart");
                return true;
            }
            catch (Exception e) { msg = B("操作失败：", "Operation failed: ") + e.Message; return false; }
        }

        private static bool IsDedicatedDir(string dir, string basePath)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
                string plugins = PluginRoot(), patchers = PatcherRoot();
                bool under = PathUnder(dir, plugins) || PathUnder(dir, patchers);
                if (!under || PathEq(dir, plugins) || PathEq(dir, patchers)) return false;
                string bep = "";
                try { bep = BepInEx.Paths.BepInExRootPath ?? ""; } catch { }
                if (bep.Length > 0 && PathUnder(dir, Path.Combine(bep, "core"))) return false;
                foreach (KeyValuePair<string, PluginInfo> kv in Chainloader.PluginInfos)
                {
                    PluginInfo pi = kv.Value;
                    if (pi == null || pi.Location == null) continue;
                    string other = StripDisabled(pi.Location);
                    string od = Path.GetDirectoryName(other) ?? "";
                    if (PathEq(od, dir) && !PathEq(other, basePath)) return false;
                }
                return true;
            }
            catch { return false; }
        }

        private static bool IsProtectedPath(string path, HashSet<string> protectedPaths, string basePath)
        {
            try
            {
                string full = Path.GetFullPath(path);
                if (protectedPaths.Contains(full)) return true;
                string self = SelfPath;
                if (self.Length > 0 && PathEq(full, self)) return true;
                if (PathEq(full, PluginRoot()) || PathEq(full, PatcherRoot()) || PathEq(full, GameRoot()) || PathEq(full, ConfigRoot())) return true;
                string bep = "";
                try { bep = BepInEx.Paths.BepInExRootPath ?? ""; } catch { }
                if (bep.Length > 0 && PathUnder(full, Path.Combine(bep, "core"))) return true;
                return false;
            }
            catch { return true; }
        }

        private static void RemoveFileSafe(string path, List<string> pending, List<string> failures, ref int removed)
        {
            try
            {
                if (!File.Exists(path)) return;
                try { File.Delete(path); removed++; }
                catch
                {
                    string moved = path + ".delete-pending";
                    try
                    {
                        if (File.Exists(moved)) File.Delete(moved);
                        File.Move(path, moved);
                        pending.Add(moved);
                    }
                    catch (Exception ex) { failures.Add(Path.GetFileName(path) + "：" + ex.Message); }
                }
            }
            catch (Exception e) { failures.Add(Path.GetFileName(path) + "：" + e.Message); }
        }

        private static void RemovePathSafe(string path, HashSet<string> protectedPaths, string basePath, List<string> pending, List<string> failures, ref int removed)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string full = Path.GetFullPath(path);
                if (IsProtectedPath(full, protectedPaths, basePath)) return;
                if (File.Exists(full)) { RemoveFileSafe(full, pending, failures, ref removed); return; }
                if (!Directory.Exists(full)) return;
                // 先删文件（已加载 DLL 会改成 .delete-pending，重启后清掉），再删目录。
                string[] files = null;
                try { files = Directory.GetFiles(full, "*", SearchOption.AllDirectories); } catch { files = null; }
                if (files != null) for (int i = 0; i < files.Length; i++) RemoveFileSafe(files[i], pending, failures, ref removed);
                string[] dirs = null;
                try { dirs = Directory.GetDirectories(full, "*", SearchOption.AllDirectories); } catch { dirs = null; }
                if (dirs != null)
                {
                    Array.Sort(dirs, delegate (string a, string b) { return b.Length.CompareTo(a.Length); });
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        try { Directory.Delete(dirs[i], false); } catch { if (!pending.Contains(dirs[i])) pending.Add(dirs[i]); }
                    }
                }
                try { Directory.Delete(full, true); removed++; }
                catch { if (!pending.Contains(full)) pending.Add(full); }
            }
            catch (Exception e) { failures.Add(Path.GetFileName(path) + "：" + e.Message); }
        }

        private static void AppendPendingDelete(List<string> pending)
        {
            if (pending == null || pending.Count == 0) return;
            try
            {
                string cfg = ConfigRoot(); if (cfg.Length == 0) return;
                string file = Path.Combine(cfg, "CSTCU_pending_delete.txt");
                HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(file)) foreach (string line in File.ReadAllLines(file)) if (line.Trim().Length > 0) set.Add(line.Trim());
                for (int i = 0; i < pending.Count; i++) if (!string.IsNullOrEmpty(pending[i])) set.Add(pending[i]);
                File.WriteAllLines(file, new List<string>(set).ToArray());
            }
            catch (Exception e) { Log.Warn("写入待删除列表失败：" + e.Message); }
        }

        /// <summary>启动时清理上次因 DLL 被占用而延迟删除的文件/目录。</summary>
        public static void ProcessPendingDeletes()
        {
            try
            {
                string cfg = ConfigRoot(); if (cfg.Length == 0) return;
                string file = Path.Combine(cfg, "CSTCU_pending_delete.txt");
                if (!File.Exists(file)) return;
                string[] lines = File.ReadAllLines(file);
                List<string> remain = new List<string>();
                // 先文件，再目录。
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string p = (lines[i] ?? "").Trim();
                        if (p.Length == 0 || remain.Contains(p)) continue;
                        try
                        {
                            if (pass == 0)
                            {
                                if (File.Exists(p)) File.Delete(p);
                            }
                            else
                            {
                                if (Directory.Exists(p)) Directory.Delete(p, true);
                            }
                        }
                        catch { remain.Add(p); }
                    }
                }
                if (remain.Count == 0) File.Delete(file);
                else File.WriteAllLines(file, remain.ToArray());
            }
            catch (Exception e) { Log.Warn("清理延迟删除失败：" + e.Message); }
        }

        /// <summary>删除模组：清理主文件、专属目录、配置与其它目录残留；占用文件改 .delete-pending，重启后清理。</summary>
        public static bool DeleteMod(ModEntry m, out string msg)
        {
            msg = "";
            if (m == null || string.IsNullOrEmpty(m.location)) { msg = B("找不到模组文件", "Mod file not found"); return false; }
            string basePath = StripDisabled(m.location);
            if (m.isSelf || IsSelfPath(basePath)) { msg = B("CSTCU 本体不可删除", "CSTCU itself cannot be deleted"); return false; }
            string disabledPath = basePath + ".disabled";
            if (!File.Exists(basePath) && !File.Exists(disabledPath)) { msg = B("找不到模组文件", "Mod file not found"); return false; }
            string dir = Path.GetDirectoryName(basePath) ?? "";
            string stem = Path.GetFileNameWithoutExtension(basePath);
            string guid = m.guid ?? "";
            string modName = (m.name ?? "").Trim();

            HashSet<string> protectedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (KeyValuePair<string, PluginInfo> kv in Chainloader.PluginInfos)
                    if (kv.Value != null && kv.Value.Location != null)
                    {
                        string p = Path.GetFullPath(StripDisabled(kv.Value.Location));
                        if (!PathEq(p, basePath)) protectedPaths.Add(p);
                    }
            }
            catch { }

            List<string> tokens = new List<string>();
            if (stem.Length >= 3) tokens.Add(stem);
            if (guid.Length >= 3) tokens.Add(guid);

            List<string> pending = new List<string>();
            List<string> failures = new List<string>();
            int removed = 0;

            bool dedicated = IsDedicatedDir(dir, basePath);
            if (dedicated) RemovePathSafe(dir, protectedPaths, basePath, pending, failures, ref removed);
            else
            {
                RemovePathSafe(basePath, protectedPaths, basePath, pending, failures, ref removed);
                RemovePathSafe(disabledPath, protectedPaths, basePath, pending, failures, ref removed);
                RemovePathSafe(Path.ChangeExtension(basePath, ".pdb"), protectedPaths, basePath, pending, failures, ref removed);
                RemovePathSafe(Path.ChangeExtension(basePath, ".xml"), protectedPaths, basePath, pending, failures, ref removed);
            }

            // 配置：guid.cfg / 程序集名.cfg / 同名数据目录。
            string cfgRoot = ConfigRoot();
            if (cfgRoot.Length > 0)
            {
                for (int t = 0; t < tokens.Count; t++)
                {
                    RemovePathSafe(Path.Combine(cfgRoot, tokens[t] + ".cfg"), protectedPaths, basePath, pending, failures, ref removed);
                    RemovePathSafe(Path.Combine(cfgRoot, tokens[t]), protectedPaths, basePath, pending, failures, ref removed);
                }
                if (modName.Length >= 4)
                {
                    RemovePathSafe(Path.Combine(cfgRoot, modName + ".cfg"), protectedPaths, basePath, pending, failures, ref removed);
                    RemovePathSafe(Path.Combine(cfgRoot, modName), protectedPaths, basePath, pending, failures, ref removed);
                }
            }

            // 其它文件夹里的同名 DLL / 补丁 / 残留。
            string[] roots = new string[] { PluginRoot(), PatcherRoot() };
            for (int r = 0; r < roots.Length; r++)
            {
                string root = roots[r];
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                if (!dedicated && PathUnder(root, dir) && PathEq(root, dir)) { }
                string[] files = null;
                try { files = Directory.GetFiles(root, "*", SearchOption.AllDirectories); } catch { files = null; }
                if (files != null)
                {
                    for (int f = 0; f < files.Length; f++)
                    {
                        string fn = Path.GetFileName(files[f]);
                        bool hit = fn.Equals(stem + ".dll", StringComparison.OrdinalIgnoreCase)
                            || fn.Equals(stem + ".dll.disabled", StringComparison.OrdinalIgnoreCase)
                            || fn.Equals(stem + ".pdb", StringComparison.OrdinalIgnoreCase)
                            || fn.Equals(stem + ".xml", StringComparison.OrdinalIgnoreCase);
                        if (!hit) continue;
                        if (PathEq(files[f], basePath) || PathEq(files[f], disabledPath)) continue;
                        RemovePathSafe(files[f], protectedPaths, basePath, pending, failures, ref removed);
                    }
                }
                // 其它位置同名模组目录（仅 plugins/patchers 下，且不能是当前专属目录）。
                string[] dirs = null;
                try { dirs = Directory.GetDirectories(root, "*", SearchOption.TopDirectoryOnly); } catch { dirs = null; }
                if (dirs != null)
                {
                    for (int d = 0; d < dirs.Length; d++)
                    {
                        string dn = Path.GetFileName(dirs[d]);
                        if (dn.Equals(stem, StringComparison.OrdinalIgnoreCase) || (guid.Length >= 3 && dn.Equals(guid, StringComparison.OrdinalIgnoreCase)))
                            RemovePathSafe(dirs[d], protectedPaths, basePath, pending, failures, ref removed);
                    }
                }
            }

            // 游戏根目录散落的同名文件/文件夹（只做精确匹配，不动游戏本体）。
            string gameRoot = GameRoot();
            if (gameRoot.Length > 0 && Directory.Exists(gameRoot))
            {
                string[] exactFiles = new string[] { stem + ".dll", stem + ".dll.disabled", stem + ".pdb", stem + ".xml" };
                for (int i = 0; i < exactFiles.Length; i++) RemovePathSafe(Path.Combine(gameRoot, exactFiles[i]), protectedPaths, basePath, pending, failures, ref removed);
                if (stem.Length >= 3) RemovePathSafe(Path.Combine(gameRoot, stem), protectedPaths, basePath, pending, failures, ref removed);
                if (guid.Length >= 3) RemovePathSafe(Path.Combine(gameRoot, guid), protectedPaths, basePath, pending, failures, ref removed);
            }

            _pendingEnabled.Remove(basePath);
            _pendingDeleted.Add(basePath);
            if (pending.Count > 0) AppendPendingDelete(pending);
            if (removed == 0 && pending.Count == 0) msg = failures.Count > 0 ? B("删除失败", "Delete failed") : B("已删除", "Deleted");
            else msg = pending.Count > 0 ? B("已删除，重启后清理残留", "Deleted; residuals cleaned after restart") : B("已删除", "Deleted");
            Log.Info("模组删除：" + m.name + "（" + stem + "）→ " + msg);
            return true;
        }

        // ---- CuSaveManager 完整原生界面 ----
        public const string SaveManagerGuid = "com.casualtiesUnknown.saveManager";

        public static bool OpenSaveManagerUi()
        {
            try
            {
                PluginInfo pi = null;
                foreach (KeyValuePair<string, PluginInfo> kv in Chainloader.PluginInfos)
                {
                    if (kv.Value != null && string.Equals(kv.Key, SaveManagerGuid, StringComparison.OrdinalIgnoreCase)) { pi = kv.Value; break; }
                }
                if (pi == null || pi.Instance == null) return false;
                object inst = pi.Instance;
                Type t = inst.GetType();
                FieldInfo af = t.GetField("_openPanelAction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Action open = af != null ? af.GetValue(inst) as Action : null;
                if (open != null) { open(); return true; }
                FieldInfo wf = t.GetField("_window", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object w = wf != null ? wf.GetValue(inst) : null;
                if (w != null)
                {
                    MethodInfo m = w.GetType().GetMethod("OpenPanel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    if (m != null) { m.Invoke(w, null); return true; }
                }
            }
            catch (Exception e) { Log.Warn("打开 CuSaveManager 界面失败：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); }
            return false;
        }

        // ---- 联机模组（Together / CasualtiesMP） ----
        public class TogetherInfo
        {
            public bool installed;
            public bool coopEdition;   // true = 修饰版（含 ModSync 的 coop 版），false = 官方版
            public string version = "";
            public bool running, isServer, isClient, connected;
            public int maxPlayers = 6;   // 联机规则“玩家人数上限”，好友栏加号数量跟随它
            public List<string> players = new List<string>();
            public Assembly asm;
            public object pluginInstance;
        }

        private static TogetherInfo _together;
        private static float _nextTogetherPoll;
        private static float _nextTogetherScan;

        public static TogetherInfo Together()
        {
            if (_together == null || (Time.unscaledTime > _nextTogetherScan && !_together.installed))
            {
                _nextTogetherScan = Time.unscaledTime + 2f;
                ScanTogether();
            }
            if (_together != null && _together.installed && Time.unscaledTime > _nextTogetherPoll)
            {
                _nextTogetherPoll = Time.unscaledTime + 0.25f;
                PollTogether(_together);
            }
            return _together;
        }

        private static void ScanTogether()
        {
            TogetherInfo t = new TogetherInfo();
            try
            {
                PluginInfo pi;
                if (Chainloader.PluginInfos.TryGetValue("CasualtiesMP", out pi) && pi.Instance != null)
                {
                    t.installed = true;
                    t.asm = pi.Instance.GetType().Assembly;
                    t.pluginInstance = pi.Instance;
                    t.version = pi.Metadata.Version != null ? pi.Metadata.Version.ToString() : "";
                    t.coopEdition = t.asm.GetType("Together.ModSync") != null;
                    Log.Info("检测到联机模组：" + (t.coopEdition ? "修饰版" : "官方版") + " v" + t.version);
                }
                else
                {
                    // 兜底：磁盘上存在插件但未加载，也视为“已安装”但不可用
                    Log.Info("未检测到联机模组（CasualtiesMP / Together）。");
                }
            }
            catch (Exception e) { Log.Warn("检测联机模组失败：" + e.Message); }
            _together = t;
        }

        public static void ForceRescanTogether()
        {
            _together = null; _nextTogetherScan = 0f;
        }

        private static void PollTogether(TogetherInfo t)
        {
            try
            {
                Type net = t.asm.GetType("Together.Net");
                if (net != null)
                {
                    t.running = GetStaticBool(net, "IsRunning");
                    t.isServer = GetStaticBool(net, "IsServer");
                    t.isClient = GetStaticBool(net, "IsClient");
                    t.connected = GetStaticBool(net, "IsConnected");
                }
                try
                {
                    Type mp = t.asm.GetType("Together.Multiplayer");
                    FieldInfo rf = mp != null ? mp.GetField("rules", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                    object rules = rf != null ? rf.GetValue(null) : null;
                    if (rules != null)
                    {
                        Type rt = rules.GetType();
                        string[] names = { "PLAYER_COUNT_LIMIT", "MaxPlayers", "MAX_PLAYERS", "maxPlayers" };
                        for (int i = 0; i < names.Length; i++)
                        {
                            FieldInfo f = rt.GetField(names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (f == null) continue;
                            object v = f.GetValue(rules);
                            if (v is byte) { t.maxPlayers = Mathf.Clamp((int)(byte)v, 1, 200); break; }
                            if (v is sbyte) { t.maxPlayers = Mathf.Clamp((int)(sbyte)v, 1, 200); break; }
                            if (v is short) { t.maxPlayers = Mathf.Clamp((int)(short)v, 1, 200); break; }
                            if (v is int) { t.maxPlayers = Mathf.Clamp((int)v, 1, 200); break; }
                            if (v is float) { t.maxPlayers = Mathf.Clamp(Mathf.RoundToInt((float)v), 1, 200); break; }
                        }
                    }
                }
                catch { }
                t.players.Clear();
                Type scav = t.asm.GetType("Together.ScavPlayer");
                if (scav != null)
                {
                    FieldInfo dictF = scav.GetField("ClientIdToPlayerDict", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (dictF != null)
                    {
                        IDictionary dict = dictF.GetValue(null) as IDictionary;
                        if (dict != null)
                        {
                            foreach (object p in dict.Values)
                            {
                                if (p == null) continue;
                                Type pt = p.GetType();
                                object nm = GetMember(pt, p, "playerName");
                                string name = nm != null ? nm.ToString() : "?";
                                object local = GetMember(pt, p, "IsLocal");
                                bool isLocal = local is bool && (bool)local;
                                object host = GetMember(pt, p, "IsHost");
                                bool isHost = host is bool && (bool)host;
                                t.players.Add(isLocal ? name + " ★" : name);
                            }
                        }
                    }
                }
            }
            catch (Exception e) { Log.Warn("读取联机状态失败：" + e.Message); }
        }

        private static bool GetStaticBool(Type t, string prop)
        {
            try
            {
                PropertyInfo p = t.GetProperty(prop, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null) { object v = p.GetValue(null, null); return v is bool && (bool)v; }
                FieldInfo f = t.GetField(prop, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) { object v = f.GetValue(null); return v is bool && (bool)v; }
            }
            catch { }
            return false;
        }

        private static object GetMember(Type t, object o, string name)
        {
            try
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null) return p.GetValue(o, null);
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.GetValue(o);
            }
            catch { }
            return null;
        }

        /// <summary>请求联机模组打开它自己的房间/服务器界面（仅调用，不修改其代码）。</summary>
        public static bool OpenTogetherLobby()
        {
            TogetherInfo t = Together();
            if (t == null || !t.installed || t.asm == null) return false;
            try
            {
                Type ui = t.asm.GetType("Together.UIMainMenu");
                if (ui != null)
                {
                    MethodInfo m = ui.GetMethod("SetOpen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m != null)
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 1) { m.Invoke(null, new object[] { true }); return true; }
                        m.Invoke(null, null); return true;
                    }
                }
                Type mp = t.asm.GetType("Together.Multiplayer");
                if (mp != null)
                {
                    MethodInfo m = mp.GetMethod("OpenMultiplayerMenu", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m != null) { m.Invoke(null, null); return true; }
                }
            }
            catch (Exception e) { Log.Warn("调用联机模组界面失败：" + e.Message); }
            return false;
        }

        /// <summary>联机模组 ConfigFile 的条目快照（只读展示）。</summary>
        public static List<string[]> TogetherConfigEntries()
        {
            List<string[]> res = new List<string[]>();
            try
            {
                TogetherInfo t = Together();
                if (t == null || !t.installed) return res;
                PluginInfo pi;
                if (!Chainloader.PluginInfos.TryGetValue("CasualtiesMP", out pi) || pi.Instance == null) return res;
                BepInEx.Configuration.ConfigFile cfg = null;
                try
                {
                    PropertyInfo cp = pi.Instance.GetType().GetProperty("Config", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (cp != null) cfg = cp.GetValue(pi.Instance, null) as BepInEx.Configuration.ConfigFile;
                    if (cfg == null)
                    {
                        FieldInfo cf = pi.Instance.GetType().GetField("Config", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (cf != null) cfg = cf.GetValue(pi.Instance) as BepInEx.Configuration.ConfigFile;
                    }
                }
                catch { }
                if (cfg == null) return res;
                foreach (KeyValuePair<BepInEx.Configuration.ConfigDefinition, BepInEx.Configuration.ConfigEntryBase> kv in cfg)
                {
                    string sec = kv.Key.Section ?? "";
                    string key = kv.Key.Key ?? "";
                    string val = "";
                    try { val = kv.Value.BoxedValue != null ? kv.Value.BoxedValue.ToString() : ""; } catch { }
                    if (val.Length > 60) val = val.Substring(0, 60) + "…";
                    res.Add(new string[] { sec, key, val });
                }
            }
            catch (Exception e) { Log.Warn("读取联机模组设置失败：" + e.Message); }
            return res;
        }
    }
}