using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    /// <summary>模组设置页：从模组列表的“设置”按钮或“模组设置”入口进入。
    /// 内容由 ModSettingsRegistry 注册的 Provider 绘制；未适配的模组显示占位说明，接口已预留。</summary>
    public class PageModSettings : PageBase
    {
        public override string Id { get { return MenuRoot.PageModSettings; } }

        private string _guid = "";
        private RectTransform _viewport, _content;
        private WheelScroller _scroller;
        private Text _sub;
        private bool _built;

        protected override void Build()
        {
            MakeButton(Root, "Back", I18n.T("common.back"), 60f, 80f, 104f, 38f, delegate { M.ShowPage(MenuRoot.PageMods); }, false);
            Text title = Ui.Txt(Root, "Title", I18n.IsZh ? "模组设置" : "Mod Settings", 34, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
            Ui.Place(title.rectTransform, Ui.TL, Ui.TL, 188f, -76f, 600f, 46f);
            _sub = Ui.Txt(Root, "Sub", "", 17, Theme.TextDim, TextAnchor.MiddleLeft);
            Ui.Place(_sub.rectTransform, Ui.TL, Ui.TL, 190f, -122f, 1100f, 26f);
            Text hint = Ui.Txt(Root, "Hint", I18n.IsZh ? "模组列表 → 设置" : "Mod list → Settings", 16, Theme.TextDis, TextAnchor.MiddleRight);
            Ui.Place(hint.rectTransform, Ui.TR, Ui.TR, -80f, -124f, 600f, 26f);
            Image line = Ui.Img(Root, "Line", Theme.Line, 0.8f);
            Ui.Place(line.rectTransform, Ui.TC, Ui.TC, -30f, -156f, 1740f, 1.5f);

            _viewport = Ui.Node(Root, "Viewport");
            _viewport.anchorMin = new Vector2(0.5f, 0f); _viewport.anchorMax = new Vector2(0.5f, 1f); _viewport.pivot = new Vector2(0.5f, 0.5f);
            _viewport.anchoredPosition = new Vector2(-30f, -92f);
            _viewport.sizeDelta = new Vector2(1740f, -270f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = _viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0f); hit.raycastTarget = true;
            _scroller = _viewport.gameObject.AddComponent<WheelScroller>();
            _scroller.viewport = _viewport;
            _content = Ui.Node(_viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero; _content.sizeDelta = new Vector2(0f, 100f);
            _scroller.content = _content;
            _built = true;
        }

        public void Open(string guid)
        {
            _guid = guid ?? "";
            if (_built && _content != null) Rebuild();
        }

        public override void OnShow()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            if (_content == null) return;
            Ui.Clear(_content);
            string modName = "";
            try
            {
                List<ModEntry> mods = GameBridge.LoadedMods();
                for (int i = 0; i < mods.Count; i++)
                    if (string.Equals(mods[i].guid, _guid, StringComparison.OrdinalIgnoreCase)) { modName = mods[i].name; break; }
            }
            catch { }
            if (_sub != null)
                _sub.text = string.IsNullOrEmpty(_guid)
                    ? (I18n.IsZh ? "选择要配置的模组" : "Choose a mod to configure")
                    : ((modName.Length > 0 ? modName + "  ·  " : "") + _guid);

            float y = 0f;
            if (string.IsNullOrEmpty(_guid))
                y = BuildChooser(y);
            else
            {
                ModSettingsRegistry.Provider p = ModSettingsRegistry.Get(_guid);
                if (p != null)
                    y = p.build(_content, M);
                else
                    y = BuildPlaceholder(modName, y);
            }
            _content.sizeDelta = new Vector2(0f, y + 20f);
            if (_scroller != null)
            {
                float viewH = _viewport.rect.height;
                _scroller.minY = 0f;
                _scroller.maxY = Mathf.Max(0f, (y + 20f) - viewH);
            }
        }

        // ------------------------------------------------------------------ chooser / placeholder
        private float BuildChooser(float y)
        {
            AddText(_content, I18n.IsZh ? "已适配设置的模组" : "Mods with settings", 22, Theme.Text, 0f, y + 8f, 900f, 32f, true);
            y += 50f;
            List<ModSettingsRegistry.Provider> all = ModSettingsRegistry.All();
            for (int i = 0; i < all.Count; i++)
            {
                ModSettingsRegistry.Provider p = all[i];
                RectTransform row = Ui.Node(_content, "Provider" + i);
                row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, -y); row.sizeDelta = new Vector2(0f, 70f);
                Image bg = Ui.Rounded(row, "Bg", 0x182026, 0.9f, 4); Ui.Fill(bg.rectTransform);
                Image ic = Ui.Icon(row, "Icon", "cube", Theme.Accent2, 1f, 26f);
                Ui.Place(ic.rectTransform, Ui.ML, Ui.ML, 22f, 0f, 26f, 26f);
                string pTitle = p.title;
                if (!I18n.IsZh && string.Equals(pTitle, "音乐盒", StringComparison.Ordinal)) pTitle = "Music Box";
                Text nm = Ui.Txt(row, "Name", pTitle, 20, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
                Ui.Place(nm.rectTransform, Ui.ML, Ui.ML, 62f, 12f, 600f, 28f);
                Text gd = Ui.Txt(row, "Guid", p.guid, 14, Theme.TextDim, TextAnchor.MiddleLeft);
                Ui.Place(gd.rectTransform, Ui.ML, Ui.ML, 62f, -16f, 800f, 22f);
                Button open = MakeButton(row, "Open", I18n.IsZh ? "打开设置" : "Open", 1580f, 19f, 140f, 34f, delegate
                {
                    Open(p.guid);
                    Rebuild();
                }, true);
                y += 78f;
            }
            y += 6f;
            AddText(_content, I18n.IsZh
                ? "未适配的模组点“设置”会显示占位说明；适配由模组作者注册。"
                : "Unadapted mods show a placeholder under Settings; mod authors can register support.",
                15, Theme.TextDim, 0f, y + 6f, 1500f, 64f, false, TextAnchor.UpperLeft);
            return y + 82f;
        }

        private float BuildPlaceholder(string modName, float y)
        {
            AddText(_content, modName.Length > 0 ? modName : _guid, 24, Theme.Text, 0f, y + 10f, 1000f, 34f, true);
            AddText(_content, I18n.IsZh ? "该模组暂未适配设置界面。" : "This mod has no settings page yet.", 19, 0xffcf9a, 0f, y + 58f, 1200f, 30f, true);
            AddText(_content, I18n.IsZh
                ? "适配后可从模组列表的“设置”直接进入。当前可用：CSTCU 设置、音乐盒设置。"
                : "Once adapted, it opens from Settings in the mod list. Available now: CSTCU settings, Music Box settings.",
                15, Theme.TextDim, 0f, y + 100f, 1500f, 70f, false, TextAnchor.UpperLeft);
            MakeButton(_content, "ToMods", I18n.IsZh ? "返回列表" : "Back to list", 0f, y + 186f, 180f, 38f, delegate { M.ShowPage(MenuRoot.PageMods); }, true);
            MakeButton(_content, "ToGameSettings", I18n.IsZh ? "游戏设置" : "Game settings", 196f, y + 186f, 180f, 38f, delegate { M.ShowPage(MenuRoot.PageSettings); }, false);
            return y + 242f;
        }

        // ------------------------------------------------------------------ CSTCU settings
        public static float BuildCstcuSettings(RectTransform content, MenuRoot menu)
        {
            float y = 8f;
            AddText(content, I18n.IsZh ? "CSTCU 界面与连接" : "CSTCU UI & connection", 22, Theme.Text, 0f, y, 900f, 32f, true);
            y += 44f;
            AddText(content, I18n.IsZh ? "本模组自己的设置；游戏设置在“设置”页，联机规则在“联机游戏”页。" : "CSTCU options; game settings and multiplayer rules are on their own pages.", 14, Theme.TextDim, 0f, y, 1400f, 24f, false, TextAnchor.UpperLeft);
            y += 38f;

            y = FieldText(content, y, I18n.IsZh ? "玩家显示名（本地/大厅栏）" : "Display name (local / lobby)",
                I18n.IsZh ? "留空用联机用户名；仅本地显示，不改联机模组玩家名。" : "Empty = multiplayer username; local display only.",
                Cs2UiPlugin.DisplayName != null ? Cs2UiPlugin.DisplayName.Value : "", 16, delegate(string v)
                {
                    try
                    {
                        if (Cs2UiPlugin.DisplayName == null) return;
                        Cs2UiPlugin.DisplayName.Value = (v ?? "").Trim();
                        Cs2UiPlugin.DisplayName.ConfigFile.Save();
                        Log.Info("模组设置：玩家显示名已保存为 \"" + Cs2UiPlugin.DisplayName.Value + "\"");
                    }
                    catch { }
                });

            y = FieldText(content, y, I18n.IsZh ? "界面字体覆盖" : "UI font override",
                I18n.IsZh ? "留空跟随游戏字体；可填游戏内字体名（如 unifont-17.0.04 / RetroGaming_100）。重开菜单或重启后生效。" : "Empty = follow the game font; or enter an in-game font name. Reopen menu or restart to apply.",
                Cs2UiPlugin.FontOverride != null ? Cs2UiPlugin.FontOverride.Value : "", 40, delegate(string v)
                {
                    try
                    {
                        if (Cs2UiPlugin.FontOverride == null) return;
                        Cs2UiPlugin.FontOverride.Value = (v ?? "").Trim();
                        Cs2UiPlugin.FontOverride.ConfigFile.Save();
                        Ui.ResetFont();
                        Log.Info("模组设置：字体覆盖已保存为 \"" + Cs2UiPlugin.FontOverride.Value + "\"（重开菜单/重启后全部生效）");
                    }
                    catch { }
                });

            string curIp = "";
            try { curIp = TogetherApi.PreferredIpPort(); } catch { }
            y = FieldText(content, y, I18n.IsZh ? "直连 IP 记忆" : "Direct IP memory",
                I18n.IsZh ? "自动记住的 IP:端口；下次连接/开主机默认使用，不会立即重连。" : "Remembered IP:port for Host/Connect; used next time, no immediate reconnect.",
                curIp, 64, delegate(string v)
                {
                    try
                    {
                        string ip = (v ?? "").Trim();
                        if (ip.Length == 0 || ip.IndexOf(':') < 0) return;
                        Cs2UiPlugin.RememberDirectIp(ip);
                        TogetherApi.SetIpPort(ip);
                        Log.Info("模组设置：直连 IP 已保存为 " + ip);
                    }
                    catch { }
                });

            AddText(content, I18n.IsZh ? "快捷入口" : "Shortcuts", 19, Theme.Text, 0f, y + 6f, 600f, 28f, true);
            y += 46f;
            MakeButton(content, "OpenSettings", I18n.IsZh ? "游戏设置" : "Game Settings", 0f, y, 190f, 38f, delegate { menu.ShowPage(MenuRoot.PageSettings); }, false);
            MakeButton(content, "OpenMusic", I18n.IsZh ? "音乐盒" : "Music Box", 202f, y, 190f, 38f, delegate { menu.ShowPage(MenuRoot.PageMusic); }, false);
            MakeButton(content, "OpenMp", I18n.IsZh ? "联机游戏" : "Multiplayer", 404f, y, 190f, 38f, delegate { menu.ShowPage(MenuRoot.PageMultiplayer); }, false);
            y += 58f;

            AddText(content, I18n.IsZh
                ? "其它模组可通过 ModSettingsRegistry 注册设置，注册后会出现在模组列表的“设置”按钮中。"
                : "Other mods can register settings via ModSettingsRegistry; they then appear under Settings in the mod list.",
                14, Theme.TextDim, 0f, y, 1500f, 52f, false, TextAnchor.UpperLeft);
            return y + 66f;
        }

        // ------------------------------------------------------------------ Music Box settings
        public static float BuildMusicBoxSettings(RectTransform content, MenuRoot menu)
        {
            float y = 8f;
            AddText(content, I18n.IsZh ? "音乐盒模组设置" : "Music Box settings", 22, Theme.Text, 0f, y, 900f, 32f, true);
            y += 46f;
            AddText(content, I18n.IsZh
                ? "音乐盒与各场景音量已合并到“设置 → 音频”；曲目选择在“音乐盒”页。"
                : "Music Box and scene volumes are merged into Settings → Audio; pick kits on the Music Box page.",
                15, Theme.TextDim, 0f, y, 1500f, 60f, false, TextAnchor.UpperLeft);
            y += 76f;
            MakeButton(content, "OpenAudioSettings", I18n.IsZh ? "音频设置" : "Audio settings", 0f, y, 210f, 40f, delegate
            {
                PageSettings.PendingTab = 1;
                menu.ShowPage(MenuRoot.PageSettings);
            }, true);
            MakeButton(content, "OpenMusicBoxPage", I18n.IsZh ? "音乐盒" : "Music Box", 224f, y, 200f, 40f, delegate { menu.ShowPage(MenuRoot.PageMusic); }, false);
            MakeButton(content, "BackToMods", I18n.IsZh ? "返回列表" : "Back to list", 438f, y, 180f, 40f, delegate { menu.ShowPage(MenuRoot.PageMods); }, false);
            y += 64f;
            AddText(content, I18n.IsZh
                ? "新增独立设置项可在 ModSettingsRegistry 注册，无需改模组列表。"
                : "New standalone options can be registered in ModSettingsRegistry without touching the mod list.",
                14, Theme.TextDim, 0f, y, 1500f, 26f, false, TextAnchor.UpperLeft);
            return y + 40f;
        }

        // ------------------------------------------------------------------ CuSaveManager full UI
        public static float BuildSaveManagerSettings(RectTransform content, MenuRoot menu)
        {
            // 存档管理器是完整 IMGUI 窗口：进入设置即打开原生界面覆盖在 CSTCU 上，关闭后保留此按钮可再次打开。
            GameBridge.OpenSaveManagerUi();
            MakeButton(content, "OpenSaveManagerFull", I18n.IsZh ? "打开完整存档管理器" : "Open full Save Manager", 0f, 8f, 340f, 44f, delegate
            {
                GameBridge.OpenSaveManagerUi();
            }, true);
            return 76f;
        }

        // ------------------------------------------------------------------ generic BepInEx config editor
        private static readonly Dictionary<string, bool> _sectionOpen = new Dictionary<string, bool>();

        /// <summary>为任何带 BepInEx ConfigFile 的已加载模组生成“通用配置编辑器”Provider。
        /// 只展示 bool/数值/字符串/枚举等简单项；颜色、按键组合、列表等复杂项留给模组原生界面。</summary>
        public static ModSettingsRegistry.Provider TryCreateGenericProvider(string guid)
        {
            try
            {
                if (string.IsNullOrEmpty(guid)) return null;
                PluginInfo pi;
                if (!Chainloader.PluginInfos.TryGetValue(guid, out pi) || pi == null || pi.Instance == null) return null;
                BaseUnityPlugin plugin = pi.Instance as BaseUnityPlugin;
                if (plugin == null || plugin.Config == null) return null;
                List<ConfigEntryBase> entries = SimpleConfigEntries(plugin.Config);
                if (entries.Count == 0) return null;
                ModSettingsRegistry.Provider p = new ModSettingsRegistry.Provider();
                p.guid = guid;
                p.title = (pi.Metadata != null && !string.IsNullOrEmpty(pi.Metadata.Name)) ? pi.Metadata.Name : guid;
                p.build = delegate(RectTransform content, MenuRoot menu) { return BuildGenericConfig(content, menu, guid); };
                return p;
            }
            catch { return null; }
        }

        private static bool IsSimpleConfigType(Type t)
        {
            if (t == typeof(bool) || t == typeof(string)) return true;
            if (t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong)
                || t == typeof(short) || t == typeof(ushort) || t == typeof(byte) || t == typeof(sbyte)
                || t == typeof(float) || t == typeof(double) || t == typeof(decimal)) return true;
            return t.IsEnum;
        }

        private static List<ConfigEntryBase> SimpleConfigEntries(ConfigFile cfg)
        {
            List<ConfigEntryBase> list = new List<ConfigEntryBase>();
            if (cfg == null) return list;
            try
            {
                foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> kv in cfg)
                {
                    ConfigEntryBase e = kv.Value;
                    if (e == null || !IsSimpleConfigType(e.SettingType)) continue;
                    list.Add(e);
                }
            }
            catch { }
            return list;
        }

        private static ConfigFile GetPluginConfig(string guid)
        {
            try
            {
                PluginInfo pi;
                if (!Chainloader.PluginInfos.TryGetValue(guid, out pi) || pi == null || pi.Instance == null) return null;
                BaseUnityPlugin plugin = pi.Instance as BaseUnityPlugin;
                return plugin != null ? plugin.Config : null;
            }
            catch { return null; }
        }

        private static float BuildGenericConfig(RectTransform content, MenuRoot menu, string guid)
        {
            ConfigFile cfg = GetPluginConfig(guid);
            List<ConfigEntryBase> entries = SimpleConfigEntries(cfg);
            if (entries.Count == 0)
            {
                AddText(content, I18n.IsZh ? "没有可显示的 BepInEx 配置项。" : "No BepInEx config entries to show.", 18, Theme.TextDim, 0f, 10f, 1200f, 30f);
                MakeButton(content, "BackToModsGeneric", I18n.IsZh ? "返回列表" : "Back to list", 0f, 60f, 180f, 38f, delegate { menu.ShowPage(MenuRoot.PageMods); }, true);
                return 110f;
            }
            string modName = guid;
            try { PluginInfo pi; if (Chainloader.PluginInfos.TryGetValue(guid, out pi) && pi.Metadata != null && !string.IsNullOrEmpty(pi.Metadata.Name)) modName = pi.Metadata.Name; } catch { }

            // 按 Section 分组并保持配置原始顺序。
            List<string> order = new List<string>();
            Dictionary<string, List<ConfigEntryBase>> groups = new Dictionary<string, List<ConfigEntryBase>>();
            for (int i = 0; i < entries.Count; i++)
            {
                ConfigEntryBase e = entries[i];
                string sec = (e.Definition.Section ?? "").Trim();
                if (sec.Length == 0) sec = "General";
                List<ConfigEntryBase> g;
                if (!groups.TryGetValue(sec, out g)) { g = new List<ConfigEntryBase>(); groups[sec] = g; order.Add(sec); }
                g.Add(e);
            }
            bool defaultOpen = entries.Count <= 40;

            float y = 8f;
            AddText(content, modName + (I18n.IsZh ? " · BepInEx 配置" : " · BepInEx config"), 22, Theme.Text, 0f, y, 1300f, 32f, true);
            y += 40f;
            AddText(content, I18n.IsZh
                ? "共 " + entries.Count + " 项 / " + order.Count + " 组；点分组标题展开/收起，修改立即写入 cfg（部分需重开界面、世界或重启）。\n颜色、按键组合、列表等复杂项不在此显示。"
                : entries.Count + " entries / " + order.Count + " sections; click a header to expand/collapse; changes save to cfg immediately (some need reopening menus/world or restart).\nComplex types (colors, key combos, lists) omitted.",
                14, Theme.TextDim, 0f, y, 1600f, 52f, false, TextAnchor.UpperLeft);
            y += 62f;
            if (string.Equals(guid, "CasualtiesMP", StringComparison.OrdinalIgnoreCase))
            {
                AddText(content, I18n.IsZh ? "联机连接、规则、聊天音量在“联机游戏”页；这里是 Together 的高级 BepInEx 选项（角色解锁、客户端功能、CPU 优化等）。" : "Connection, rules and chat volumes are on the Multiplayer page; these are Together's advanced BepInEx options (role unlocks, client features, CPU tweaks, etc.).", 14, 0xffcf9a, 0f, y, 1500f, 24f, false, TextAnchor.UpperLeft);
                y += 32f;
            }

            for (int si = 0; si < order.Count; si++)
            {
                string sec = order[si];
                List<ConfigEntryBase> g = groups[sec];
                string key = guid + "|" + sec;
                bool open = defaultOpen;
                if (_sectionOpen.TryGetValue(key, out open)) { }
                else open = defaultOpen;

                Button sb = Ui.Area(content, "Sec" + si);
                RectTransform sr = sb.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(0f, 1f); sr.anchorMax = new Vector2(1f, 1f); sr.pivot = new Vector2(.5f, 1f);
                sr.anchoredPosition = new Vector2(0f, -y); sr.sizeDelta = new Vector2(0f, 36f);
                Image sbg = Ui.Rounded(sr, "Bg", 0x182a3a, .92f, 3); Ui.Fill(sbg.rectTransform);
                string arrow = open ? "[-]" : "[+]";
                Text st = Ui.Txt(sr, "T", arrow + "  " + sec + "  (" + g.Count + ")", 17, Theme.Text, TextAnchor.MiddleLeft, 1f, true);
                Ui.Fill(st.rectTransform, 12f, 0f, 12f, 0f);
                st.raycastTarget = false;
                HoverFx sfx = sb.GetComponent<HoverFx>();
                sfx.tint = sbg; sfx.normal = Theme.C(0x182a3a); sfx.hover = Theme.C(0x24405a); sfx.press = Theme.C(0x10202e);
                sfx.scaleTarget = sr; sfx.hoverScale = 1f; sfx.pressScale = 1f;
                string secKey = key; bool secDefault = defaultOpen; string secGuid = guid;
                sfx.onClick = delegate
                {
                    bool cur;
                    if (!_sectionOpen.TryGetValue(secKey, out cur)) cur = secDefault;
                    _sectionOpen[secKey] = !cur;
                    menu.OpenModSettings(secGuid);
                };
                y += 40f;
                if (!open) continue;

                for (int ei = 0; ei < g.Count; ei++)
                {
                    ConfigEntryBase e = g[ei];
                    string k = e.Definition.Key ?? "";
                    string desc = "";
                    try { if (e.Description != null && e.Description.Description != null) desc = e.Description.Description.Replace("\r", " ").Replace("\n", " ").Trim(); } catch { }
                    float rowH = desc.Length > 0 ? 58f : 42f;
                    AddText(content, k, 17, Theme.Text, 8f, y, 1290f, 24f, true);
                    if (desc.Length > 0) AddText(content, desc, 13, Theme.TextDim, 8f, y + 23f, 1290f, 22f, false, TextAnchor.UpperLeft);
                    if (e.SettingType == typeof(bool))
                    {
                        bool bv = false;
                        try { object o = e.BoxedValue; bv = o is bool && (bool)o; } catch { }
                        ConfigEntryBase ce = e; string cg = guid;
                        Image block; RawImage ck;
                        RectTransform tr = GameToggle.Create(content, menu, bv, delegate(bool nv)
                        {
                            try
                            {
                                ce.BoxedValue = nv;
                                ce.ConfigFile.Save();
                                Log.Info("模组设置：[" + cg + "] " + ce.Definition.Section + "." + ce.Definition.Key + " = " + nv);
                            }
                            catch (Exception ex) { Log.Warn("写入模组配置失败：" + ex.Message); }
                        }, out block, out ck, 24f, 44f);
                        Ui.Place(tr, Ui.TL, Ui.TL, 1600f, -(y + 4f), 44f, 44f);
                    }
                    else
                    {
                        string sv = "";
                        try { sv = e.GetSerializedValue(); } catch { }
                        ConfigEntryBase ce = e; string cg = guid;
                        MakeInput(content, "Cfg" + si + "_" + ei, 1350f, y + 6f, 330f, 36f, sv, 200, delegate(string v)
                        {
                            try
                            {
                                string cur = "";
                                try { cur = ce.GetSerializedValue(); } catch { }
                                if (v == cur) return;
                                ce.SetSerializedValue(v ?? "");
                                ce.ConfigFile.Save();
                                Log.Info("模组设置：[" + cg + "] " + ce.Definition.Section + "." + ce.Definition.Key + " = " + (v ?? ""));
                            }
                            catch (Exception ex) { Log.Warn("写入模组配置失败：" + ex.Message); }
                        });
                    }
                    y += rowH;
                }
                y += 8f;
            }
            return y + 20f;
        }

        // ------------------------------------------------------------------ helpers
        private static Text AddText(RectTransform parent, string text, int size, int color, float x, float yTop, float w, float h,
                                    bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Text t = Ui.Txt(parent, "Text", text, size, color, align, 1f, bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Ui.Place(t.rectTransform, Ui.TL, Ui.TL, x, -yTop, w, h);
            return t;
        }

        private static Button MakeButton(Transform parent, string name, string label, float x, float yTop, float w, float h, Action onClick, bool primary)
        {
            Button b = Ui.Area(parent, name);
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            int rgb = primary ? 0x2d6b96 : 0x1d3349;
            int hov = primary ? 0x3987bc : 0x2b4b68;
            int prs = primary ? 0x225474 : 0x142638;
            Image bg = Ui.Rounded(rt, "Bg", rgb, 1f, 3); Ui.Fill(bg.rectTransform);
            Text t = Ui.Txt(rt, "T", label, 17, 0xffffff, TextAnchor.MiddleCenter, 1f, true);
            Ui.Fill(t.rectTransform, 4f, 0f, 4f, 0f);
            HoverFx fx = b.GetComponent<HoverFx>();
            fx.tint = bg; fx.normal = Theme.C(rgb); fx.hover = Theme.C(hov); fx.press = Theme.C(prs);
            fx.scaleTarget = rt; fx.hoverScale = 1.02f; fx.pressScale = .98f;
            fx.onClick = onClick;
            return b;
        }

        private static float FieldText(RectTransform parent, float y, string label, string desc, string value, int limit, Action<string> onEnd)
        {
            AddText(parent, label, 19, Theme.Text, 0f, y, 800f, 28f, true);
            AddText(parent, desc, 14, Theme.TextDim, 0f, y + 27f, 1200f, 22f, false, TextAnchor.UpperLeft);
            MakeInput(parent, "Input", 0f, y + 52f, 560f, 40f, value ?? "", limit, onEnd);
            return y + 104f;
        }

        private static InputField MakeInput(Transform parent, string name, float x, float yTop, float w, float h, string value, int limit, Action<string> onEnd)
        {
            Image bg = Ui.Rounded(parent, name, 0x122238, 1f, 3);
            bg.raycastTarget = true;
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = Ui.TL; rt.anchorMax = Ui.TL; rt.pivot = Ui.TL;
            rt.anchoredPosition = new Vector2(x, -yTop); rt.sizeDelta = new Vector2(w, h);
            InputField f = rt.gameObject.AddComponent<InputField>();
            f.targetGraphic = bg;
            f.transition = Selectable.Transition.None;
            f.contentType = InputField.ContentType.Standard;
            f.inputType = InputField.InputType.Standard;
            f.lineType = InputField.LineType.SingleLine;
            f.characterLimit = limit;
            f.caretWidth = 2;
            f.caretColor = Theme.C(0x8fd4ff);
            f.selectionColor = new Color(0.35f, 0.6f, 0.85f, .55f);
            Text t = Ui.Txt(rt, "Text", "", 17, 0xe8f0f8, TextAnchor.MiddleLeft);
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Fill(t.rectTransform, 10f, 0f, 10f, 0f);
            f.textComponent = t;
            f.text = value ?? "";
            if (onEnd != null) f.onEndEdit.AddListener(delegate(string v) { onEnd(v); });
            return f;
        }
    }
}
