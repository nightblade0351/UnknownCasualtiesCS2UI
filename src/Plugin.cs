using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UCCS2
{
    [BepInPlugin(Guid, "CSTCU", Version)]
    public class Cs2UiPlugin : BaseUnityPlugin
    {
        public const string Guid = "com.everywhere.unknowncasualties.cs2ui";
        public const string Version = "0.2.2";

        public static Cs2UiPlugin Instance;
        public static string PendingPageAfterReload;
        public static bool Cs2UiEnabled = true;   // “是否启用CSTCU界面”：true=本模组 CS2 界面，false=原版界面（本次运行内切换，默认启用）
        private static bool _handedOver;
        public static bool IsHandedOver { get { return _handedOver; } }

        private GameObject _canvasGo;
        private MenuRoot _root;
        private int _lastPreId;
        private bool _building;
        private float _nextTry;
        private float _nextCstcuSync;
        private bool _introWaitLogged;
        internal static ConfigEntry<string> DisplayName;
        internal static ConfigEntry<string> FontOverride;
        internal static ConfigEntry<string> LastDirectIp;
        internal static ConfigEntry<string> NexusApiKey;
        internal static ConfigEntry<string> NexusApiBase;
        internal static ConfigEntry<string> NexusGameDomain;
        internal static ConfigEntry<bool> EnableCstcuUi;
        private bool _uiModeLoaded;
        private bool _uiModeConfigExisted;
        private string _lastLangName;

        /// <summary>记住上次直连 IP，退出/重建界面/重启后不被联机模组重置回旧值。</summary>
        internal static void RememberDirectIp(string v)
        {
            try
            {
                v = (v ?? "").Trim();
                if (v.Length == 0) return;
                if (v.IndexOf(':') < 0 && v.IndexOf('.') < 0) return;
                if (LastDirectIp == null) return;
                if (LastDirectIp.Value == v) return;
                LastDirectIp.Value = v;
                LastDirectIp.ConfigFile.Save();
            }
            catch { }
        }

        /// <summary>切换“是否启用CSTCU界面”，在两个界面之间渐隐渐显（原版设置→视频和本模组设置→视频共用此开关）。</summary>
        public static void SetCs2UiEnabled(bool enabled)
        {
            if (Cs2UiEnabled == enabled)
            {
                GameBridge.SyncCstcuSetting(enabled);
                return;
            }
            Cs2UiEnabled = enabled;
            try
            {
                if (EnableCstcuUi != null && EnableCstcuUi.Value != enabled)
                {
                    EnableCstcuUi.Value = enabled;
                    EnableCstcuUi.ConfigFile.Save();
                }
            }
            catch { }
            GameBridge.SyncCstcuSetting(enabled);
            Log.Info("CSTCU 界面开关：" + (enabled ? "启用 CS2 界面" : "关闭 CS2 界面，渐隐到原版界面"));
            if (Instance != null && Instance._root != null)
                Instance._root.SetModUiEnabled(enabled, true);
        }

        private void Awake()
        {
            Instance = this;
            Log.Init(Logger);
            try { GameBridge.ProcessPendingDeletes(); } catch { }
            I18n.ResetCache();
            GameBridge.ResetHiddenState();
            GameBridge.ForceRescanTogether();
            DisplayName = Config.Bind("Lobby", "DisplayName", "", "Local display only. Empty uses the multiplayer username.");
            FontOverride = Config.Bind("General", "Font", "", "UI 字体名（如 unifont-17.0.04 / RetroGaming_100）；留空跟随游戏当前字体。");
            LastDirectIp = Config.Bind("Multiplayer", "LastDirectIp", "", "上次直连的 IP:端口；退出/重进后保留。");
            NexusApiKey = Config.Bind("Store", "NexusApiKey", "", "Nexus Mods API Key（https://www.nexusmods.com/users/myaccount?tab=api）；商城读取未知伤亡（scavprototype）模组用。也可用环境变量 NEXUS_API_KEY。");
            NexusApiBase = Config.Bind("Store", "NexusApiBase", NexusStore.DefaultApiBase, "Nexus API 根地址，默认 https://api.nexusmods.com/v1；本地测试可指向 mock。");
            NexusGameDomain = Config.Bind("Store", "NexusGameDomain", NexusStore.DefaultGameDomain, "Nexus 游戏域；未知伤亡为 scavprototype。");
            try
            {
                _uiModeConfigExisted = System.IO.File.Exists(Config.ConfigFilePath)
                    && System.IO.File.ReadAllText(Config.ConfigFilePath).Contains("EnableCstcuUi");
            }
            catch { _uiModeConfigExisted = false; }
            EnableCstcuUi = Config.Bind("General", "EnableCstcuUi", true, "记住界面模式：true=CSTCU 界面，false=原版界面（Ctrl+F9 可切回）。");
            try
            {
                // 选角返回流程中拦截误触发的 PreRunScript.StartRun（例如确认角色后同一/下一帧又触发开始）。
                Harmony h = new Harmony("com.everywhere.unknowncasualties.cs2ui.startguard");
                h.PatchAll(Assembly.GetExecutingAssembly());
                Log.Info("StartRun 保护补丁已应用。");
                TryPatchWorldLoadGuard(h);
                TryPatchOfficialOverlayGuard(h);
            }
            catch (Exception e) { Log.Warn("StartRun 保护补丁应用失败：" + e); }
            Log.Info("CSTCU " + Version + " 已加载。");
        }

        public static void NotifyHandedOver()
        {
            _handedOver = true;
        }

        /// <summary>原版角色选择页点“返回”后，本模组重新接管菜单。</summary>
        public static void NotifyReturnedToMenu()
        {
            _handedOver = false;
        }

        private Harmony _harmony;
        private bool _worldLoadGuardPatched;
        private bool _officialOverlayPatched;
        private bool _storeAutoRefreshed;

        /// <summary>官方版：隐藏 Together 的 IMGUI 左侧/主联机面板（聊天保留）。修饰版不处理。</summary>
        private void TryPatchOfficialOverlayGuard(Harmony h)
        {
            if (_officialOverlayPatched || h == null) return;
            _harmony = h;
            try
            {
                Type ui = null;
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length && ui == null; i++)
                {
                    try { ui = asms[i].GetType("Together.UIMainMenu", false); } catch { }
                }
                if (ui == null) return;
                // 官方版隐藏官方 IMGUI 面板；修饰版隐藏原生主菜单/设置，但把控制权交还原生联机页时放行。
                Type guard = TogetherApi.Coop ? typeof(TogetherChromeGuard) : typeof(OfficialOverlayGuard);
                MethodInfo prefix = guard.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (prefix == null) return;
                int patched = 0;
                string[] names = { "_GUI_DrawSideMenuWithPlayerList", "_GUI_DrawMPMainMenu" };
                for (int i = 0; i < names.Length; i++)
                {
                    MethodInfo m = ui.GetMethod(names[i], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m == null) continue;
                    h.Patch(m, prefix: new HarmonyMethod(prefix));
                    patched++;
                }
                if (TogetherApi.Coop)
                {
                    try
                    {
                        Type cl = null;
                        for (int i = 0; i < asms.Length && cl == null; i++)
                        {
                            try { cl = asms[i].GetType("Together.CharacterLobby", false); } catch { }
                        }
                        MethodInfo rp = cl != null ? cl.GetMethod("ReopenPanel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) : null;
                        if (rp != null)
                        {
                            MethodInfo cprefix = typeof(TogetherChromeGuard).GetMethod("PrefixCharacterPanel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                            if (cprefix != null) h.Patch(rp, prefix: new HarmonyMethod(cprefix));
                        }
                    }
                    catch (Exception ex) { Log.Warn("拦截主机自动角色页补丁应用失败：" + ex.Message); }
                }
                if (patched > 0)
                {
                    _officialOverlayPatched = true;
                    Log.Info(TogetherApi.Coop
                        ? "修饰版原生联机菜单拦截补丁已应用（保留更新弹窗与原生联动，隐藏会闪现的设置界面）。"
                        : "官方版联机 IMGUI 面板拦截补丁已应用（左侧玩家/联机面板隐藏，聊天窗口保留）。");
                }
            }
            catch (Exception e) { Log.Warn("联机原生 IMGUI 面板拦截补丁应用失败：" + e.Message); }
        }

        /// <summary>给 Together.WorldMP.LoadVanillaGeneratedWorld 加保护（Together 程序集不在编译引用里，运行时反射打补丁）。</summary>
        private void TryPatchWorldLoadGuard(Harmony h)
        {
            if (_worldLoadGuardPatched || h == null) return;
            _harmony = h;
            try
            {
                Type wmp = null;
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length && wmp == null; i++)
                {
                    try { wmp = asms[i].GetType("Together.WorldMP", false); } catch { }
                }
                if (wmp == null) return;
                MethodInfo m = wmp.GetMethod("LoadVanillaGeneratedWorld", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(bool) }, null);
                if (m == null) return;
                MethodInfo prefix = typeof(WorldLoadGuard).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (prefix == null) return;
                h.Patch(m, prefix: new HarmonyMethod(prefix));
                _worldLoadGuardPatched = true;
                Log.Info("WorldMP.LoadVanillaGeneratedWorld 保护补丁已应用。");
            }
            catch (Exception e) { Log.Warn("WorldMP 保护补丁应用失败：" + e.Message); }
        }

        /// <summary>启动时恢复上次的界面模式（CSTCU/原版），并迁移旧版只存在原版 Settings 里的选择。</summary>
        private void LoadUiModeOnce()
        {
            if (_uiModeLoaded) return;
            _uiModeLoaded = true;
            bool enabled = EnableCstcuUi == null || EnableCstcuUi.Value;
            if (!_uiModeConfigExisted)
            {
                bool? native = GameBridge.TryReadCstcuSetting();
                if (native.HasValue) enabled = native.Value;
                try
                {
                    if (EnableCstcuUi != null)
                    {
                        EnableCstcuUi.Value = enabled;
                        EnableCstcuUi.ConfigFile.Save();
                    }
                }
                catch { }
            }
            Cs2UiEnabled = enabled;
            Log.Info("界面模式：启动时" + (enabled ? "恢复 CSTCU 界面" : "恢复原版界面（恢复条/Ctrl+F9 可切回）"));
        }

        private void Update()
        {
            try
            {
                if (!_uiModeLoaded) LoadUiModeOnce();
                // 游戏内切换语言可能重载场景，也可能只改 Locale；两种都保证重建菜单并刷新语言缓存。
                try
                {
                    string langNow = GameBridge.CurrentLanguageRef();
                    if (_lastLangName == null) _lastLangName = langNow;
                    else if (!string.Equals(_lastLangName, langNow, StringComparison.OrdinalIgnoreCase))
                    {
                        _lastLangName = langNow;
                        I18n.ResetCache();
                        if (_canvasGo != null)
                        {
                            DestroyMenu();
                            _lastPreId = 0;
                            _handedOver = false;
                        }
                    }
                }
                catch { }
                if (!_worldLoadGuardPatched && _harmony != null) TryPatchWorldLoadGuard(_harmony);
                if (!_officialOverlayPatched && _harmony != null) TryPatchOfficialOverlayGuard(_harmony);
                if (!_storeAutoRefreshed)
                {
                    _storeAutoRefreshed = true;
                    NexusStore.AutoRefreshLatest();
                }
                if (Time.unscaledTime >= _nextCstcuSync)
                {
                    _nextCstcuSync = Time.unscaledTime + 1f;
                    GameBridge.EnsureCstcuSetting();
                }
                // 大逃杀退出地图后关闭 Together 的 AutoContinue，避免 20 秒后自动重新进图。
                TogetherApi.TickBattleRoyaleGuard();
                bool ready = GameBridge.MenuReady;
                if (!ready)
                {
                    if (_canvasGo != null) DestroyMenu();
                    _handedOver = false;
                    _lastPreId = 0;
                    _introWaitLogged = false;
                    GameBridge.ResetHiddenState();
                    return;
                }
                int id = PreRunScript.instance.GetInstanceID();
                if (id != _lastPreId)
                {
                    // 菜单实例换了（例如切换语言导致场景重载）
                    _lastPreId = id;
                    _handedOver = false;
                    _introWaitLogged = false;
                    if (_canvasGo != null) DestroyMenu();
                    GameBridge.ResetHiddenState();
                }
                if (_handedOver) return;
                // 开场内容警告（“本游戏包含暴力…”）以及原版开场文本必须由玩家点击关闭。
                // 在玩家关掉它们之前不要隐藏原版界面、也不要构建本模组菜单，避免自动跳过。
                if (_canvasGo == null && GameBridge.IntroPending)
                {
                    if (!_introWaitLogged) { Log.Info("检测到开场内容警告/开场文本，等待玩家点击关闭后再构建主界面。"); _introWaitLogged = true; }
                    GameBridge.ResetHiddenState();
                    return;
                }
                // 玩家刚点掉开场警告：同一帧直接构建并以黑幕覆盖，避免原版主菜单在“警告→模组界面”之间闪一下。
                // （首次无警告启动仍走 BuildNextFrame 等待游戏自己的 Start 流程走完。）
                if (_introWaitLogged && _canvasGo == null && !_building && Time.unscaledTime >= _nextTry)
                {
                    _introWaitLogged = false;
                    try
                    {
                        if (GameBridge.MenuReady && _canvasGo == null && !_handedOver) BuildMenu();
                    }
                    catch (System.Exception e)
                    {
                        Log.Error("构建主界面失败", e);
                        DestroyMenu();
                        GameBridge.RestoreOriginal();
                        _nextTry = Time.unscaledTime + 5f;
                    }
                    return;
                }
                _introWaitLogged = false;
                if (_canvasGo == null && !_building && Time.unscaledTime >= _nextTry)
                {
                    StartCoroutine(BuildNextFrame());
                }
            }
            catch (System.Exception e)
            {
                Log.Error("Update 异常", e);
            }
        }

        private IEnumerator BuildNextFrame()
        {
            _building = true;
            yield return null;   // 等游戏自身的 Start 流程走完
            yield return null;
            try
            {
                if (GameBridge.MenuReady && _canvasGo == null && !_handedOver)
                    BuildMenu();
            }
            catch (System.Exception e)
            {
                Log.Error("构建主界面失败", e);
                DestroyMenu();
                GameBridge.RestoreOriginal();
                _nextTry = Time.unscaledTime + 5f;
            }
            _building = false;
        }

        private void BuildMenu()
        {
            I18n.ResetCache();
            GameBridge.HideOriginal();
            EnsureEventSystem();

            _canvasGo = new GameObject("UC2UI_Canvas");
            Canvas canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3000;
            CanvasScaler scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;
            _canvasGo.AddComponent<GraphicRaycaster>();

            _root = _canvasGo.AddComponent<MenuRoot>();
            _root.Canvas = canvas;
            _root.Build((RectTransform)_canvasGo.transform);

            string page = PendingPageAfterReload ?? MenuRoot.PageHome;
            PendingPageAfterReload = null;
            ShowInitialPage(page);
            if (!Cs2UiEnabled)
            {
                // 上次选择的是原版界面：重新构建菜单（如从一局返回主菜单/重开游戏）时继续保持原版，只留恢复条。
                _root.SetModUiEnabled(false, false);
                Log.Info("界面模式：按上次选择保持原版界面（未切回 CSTCU）。");
            }
            else
            {
                _root.FadeIn(1.1f);
            }
        }

        private void ShowInitialPage(string page)
        {

            _root.ForceSwitch(page);
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject es = new GameObject("UC2UI_EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void DestroyMenu()
        {
            if (_canvasGo != null) Destroy(_canvasGo);
            _canvasGo = null;
            _root = null;
        }

        private void OnDestroy()
        {
            DestroyMenu();
        }
    }
}