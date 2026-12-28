using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;

namespace UCCS2
{
    public class AppearanceData
    {
        public int character = 0;
        public int map = 0;
        public string[] weapons = new string[] { "none", "none", "none" };
        // 主界面外观（第七/八轮）：从加载/等待画面中选背景，并选择主界面展示角色。
        // 与旧版 appearance 的 character（真正的游戏角色）分开，避免改动游戏内角色选择。
        public string background = HomeLook.BgCave;
        public int homeCharacter = 0;
    }

    public class CustomDifficultyData
    {
        public string name = "";
        public string icon = "normal";   // 自定义难度卡片使用的原版难度图片（normal/relaxed/...）
        public string desc = "";         // 自定义简介（可留空；留空时各处不显示简介）
        public Dictionary<string, string> values = new Dictionary<string, string>();
    }

    /// <summary>本模组自己的持久化数据（外观选择、自定义难度）。不改动任何其它模组的数据。</summary>
    public static class Store
    {
        public const string CharIds0 = "exp";
        public const string CharIds1 = "milky";
        public const string CharIds2 = "dune";
        public static readonly string[] CharIds = { "exp", "milky", "dune" };
        public static readonly string[] CharKeys = { "Experiment", "Milky", "Dune" };
        public static readonly string[][] WeaponIds = {
            new string[] { "none", "pickaxe", "shovel", "pistol", "rifle", "shotgun", "machete" },
            new string[] { "none", "pickaxe", "shovel", "pistol", "rifle", "shotgun", "machete" },
            new string[] { "none", "pickaxe", "shovel", "pistol", "rifle", "shotgun", "machete" }
        };
        public static readonly string[] WeaponGroups = { "home.cat.tool", "home.cat.gun", "home.cat.melee" };
        public static readonly string[][] WeaponGroupsIds = {
            new string[] { "pickaxe", "shovel" },
            new string[] { "pistol", "rifle", "shotgun" },
            new string[] { "machete" }
        };

        private static string Dir { get { return Application.persistentDataPath; } }
        private static string AppPath { get { return Path.Combine(Dir, "uc2ui_appearance.json"); } }
        private static string DiffPath { get { return Path.Combine(Dir, "uc2ui_difficulties.json"); } }

        private static AppearanceData _app;
        private static List<CustomDifficultyData> _diffs;

        public static AppearanceData App
        {
            get
            {
                if (_app == null) LoadApp();
                return _app;
            }
        }

        private static void LoadApp()
        {
            _app = new AppearanceData();
            try
            {
                if (File.Exists(AppPath))
                {
                    AppearanceData d = JsonConvert.DeserializeObject<AppearanceData>(File.ReadAllText(AppPath));
                    if (d != null)
                    {
                        _app = d;
                        if (_app.weapons == null || _app.weapons.Length != 3) _app.weapons = new string[] { "none", "none", "none" };
                        _app.character = Mathf.Clamp(_app.character, 0, 2);
                        _app.map = Mathf.Clamp(_app.map, 0, 4);
                        _app.homeCharacter = Mathf.Clamp(_app.homeCharacter, 0, 2);
                        if (string.IsNullOrEmpty(_app.background) || Array.IndexOf(HomeLook.BackgroundIds, _app.background) < 0)
                            _app.background = HomeLook.BgCave;
                        for (int i = 0; i < 3; i++) if (string.IsNullOrEmpty(_app.weapons[i])) _app.weapons[i] = "none";
                    }
                }
            }
            catch (Exception e) { Log.Warn("读取外观数据失败：" + e.Message); _app = new AppearanceData(); }
        }

        public static void SaveApp()
        {
            try { File.WriteAllText(AppPath, JsonConvert.SerializeObject(App, Formatting.Indented)); }
            catch (Exception e) { Log.Warn("保存外观数据失败：" + e.Message); }
        }

        public static string WeaponOf(int character)
        {
            string w = App.weapons[Mathf.Clamp(character, 0, 2)];
            if (string.IsNullOrEmpty(w)) w = "none";
            return w;
        }

        public static void SetWeapon(int character, string weaponId)
        {
            App.weapons[Mathf.Clamp(character, 0, 2)] = weaponId;
            SaveApp();
        }

        /// <summary>当前选中的自定义难度索引（-1=使用预设难度）。记到 PlayerPrefs，主界面“当前难度”卡片才能同步自定义名称/图片/简介。</summary>
        public static int SelectedCustom
        {
            get { try { return PlayerPrefs.GetInt("cstcu_selected_custom", -1); } catch { return -1; } }
            set { try { PlayerPrefs.SetInt("cstcu_selected_custom", value); PlayerPrefs.Save(); } catch { } }
        }

        public static List<CustomDifficultyData> Diffs
        {
            get
            {
                if (_diffs == null) LoadDiffs();
                return _diffs;
            }
        }

        private static void LoadDiffs()
        {
            _diffs = new List<CustomDifficultyData>();
            try
            {
                if (File.Exists(DiffPath))
                {
                    List<CustomDifficultyData> d = JsonConvert.DeserializeObject<List<CustomDifficultyData>>(File.ReadAllText(DiffPath));
                    if (d != null) _diffs = d;
                }
            }
            catch (Exception e) { Log.Warn("读取自定义难度失败：" + e.Message); _diffs = new List<CustomDifficultyData>(); }
        }

        public static void SaveDiffs()
        {
            try { File.WriteAllText(DiffPath, JsonConvert.SerializeObject(Diffs, Formatting.Indented)); }
            catch (Exception e) { Log.Warn("保存自定义难度失败：" + e.Message); }
        }

        public static string F(float v) { return v.ToString("R", CultureInfo.InvariantCulture); }
        public static float PF(string s, float def) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def; }
        public static int PI(string s, int def) { int v; return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def; }
        public static bool PB(string s, bool def) { return s == "1" || s == "true" || s == "True"; }
    }
}