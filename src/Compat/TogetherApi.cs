using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace UCCS2
{
    public class MpRuleField
    {
        public FieldInfo field; public string name, label, desc, postfix = "";
        public int kind; // 0 bool, 1 byte, 2 float, 3 int/ushort, 4 other
        public float min, max;
    }
    public class MpRuleCategory { public string id, title; public List<MpRuleField> fields = new List<MpRuleField>(); }
    public class MpSettingField
    {
        public FieldInfo field; public string label, desc, postfix = ""; public int kind; // 0 bool, 1 float, 2 choice, 3 other
        public float min, max; public string[] choices; public string[] choiceLabels; public object attr; public object value;
    }
    public class MpSettingGroup { public string key, title; public Type origin; public object tab; public List<MpSettingField> fields = new List<MpSettingField>(); }
    public class MpPlayer
    {
        public string name; public bool host, local;
        public int character; public bool hasCharacter;
        public bool characterChosen;
        public bool ready;                // lobbyReady（房主不需要准备）
        public bool selectingCharacter;   // 已进房间但还没选角色（待选/待准入）
        public bool pending;              // 还在 PendingCharacterAdmission 里、尚未创建 ScavPlayer
        public bool unchipped; public bool hasChipInfo;
        public bool hasColor; public byte r, g, b;
        public int playerId; public ulong steamId; public object raw;  // 管理操作（踢出/封禁/信任）用
    }
    public class MpServer { public object raw; public string name, version; public int players, max, layer, ping; public bool password, locked, steam; }
    public class MpTrustEntry { public string key, display, notes; public object value, raw; }
    public class MpBanEntry { public object raw; public string name, ip, text, reason; public ulong steamId; }

    /// <summary>对联机模组 (Together / CasualtiesMP) 的只读+操作映射层。全部走反射，联机模组未安装时不影响本模组加载。</summary>
    internal static class TogetherApi
    {
        private const BindingFlags AllStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AllInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static Assembly _asm;
        private static readonly Dictionary<string, Type> TypeCache = new Dictionary<string, Type>();

        private static Assembly Asm
        {
            get
            {
                if (_asm == null)
                {
                    GameBridge.TogetherInfo tg = GameBridge.Together();
                    if (tg != null && tg.installed) _asm = tg.asm;
                }
                return _asm;
            }
        }
        internal static bool Available { get { return Asm != null; } }
        private static Type T(string fullName)
        {
            if (Asm == null || string.IsNullOrEmpty(fullName)) return null;
            Type t;
            if (TypeCache.TryGetValue(fullName, out t)) return t;
            try { t = Asm.GetType(fullName, false); } catch { t = null; }
            TypeCache[fullName] = t;
            return t;
        }
        private static object MemberOf(object target, string name)
        {
            if (target == null) return null;
            try
            {
                Type t = target as Type ?? target.GetType();
                FieldInfo f = t.GetField(name, AllInstance);
                if (f != null) return f.GetValue(target is Type ? null : target);
                PropertyInfo p = t.GetProperty(name, AllInstance);
                if (p != null) return p.GetValue(target is Type ? null : target, null);
            }
            catch { }
            return null;
        }
        private static object Static(string typeName, string member)
        {
            Type t = T(typeName);
            if (t == null) return null;
            try
            {
                FieldInfo f = t.GetField(member, AllStatic);
                if (f != null) return f.GetValue(null);
                PropertyInfo p = t.GetProperty(member, AllStatic);
                if (p != null) return p.GetValue(null, null);
            }
            catch { }
            return null;
        }
        private static void SetStatic(string typeName, string member, object value)
        {
            Type t = T(typeName);
            if (t == null) return;
            try
            {
                FieldInfo f = t.GetField(member, AllStatic);
                if (f != null) { f.SetValue(null, value); return; }
                PropertyInfo p = t.GetProperty(member, AllStatic);
                if (p != null && p.CanWrite) p.SetValue(null, value, null);
            }
            catch (Exception e) { Log.Warn("联机模组字段写入失败 " + typeName + "." + member + "：" + e.Message); }
        }
        private static object CallStatic(string typeName, string method, params object[] args)
        {
            Type t = T(typeName);
            if (t == null) return null;
            try
            {
                MethodInfo[] ms = t.GetMethods(AllStatic);
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name == method && ms[i].GetParameters().Length == (args == null ? 0 : args.Length))
                        return ms[i].Invoke(null, args);
                }
            }
            catch (Exception e) { Log.Warn("联机模组调用失败 " + typeName + "." + method + "：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); }
            return null;
        }
        private static object CallOn(object target, string method, params object[] args)
        {
            if (target == null) return null;
            try
            {
                MethodInfo[] ms = target.GetType().GetMethods(AllInstance);
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name == method && ms[i].GetParameters().Length == (args == null ? 0 : args.Length))
                        return ms[i].Invoke(target, args);
                }
            }
            catch (Exception e) { Log.Warn("联机模组对象调用失败 " + target.GetType().Name + "." + method + "：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); }
            return null;
        }
        private static string Str(object o) { return o == null ? "" : Convert.ToString(o, CultureInfo.InvariantCulture); }
        private static bool Bool(object o) { return o is bool && (bool)o; }

        // 官方版 zh-CN 缺这些 mmct_ 键，官方 Lang 会回退英文；中文界面下由本模组直接覆盖，避免 Profile/规则中英混排。
        private static readonly Dictionary<string, string> ZhKeys = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "mmct_profile", "资料" },
            { "mmct_profile_playstyle", "玩法偏好" },
            { "mmct_profile_sleep", "允许睡眠" },
            { "mmct_profile_whitelist", "自动同意白名单" },
            { "mmct_profile_strangers", "陌生人" },
            { "mmct_profile_trusted", "信任的玩家" },
            { "mmct_trusted_players", "信任的玩家" },
            { "mmct_trusted_nobody", "没有信任的玩家。" },
            { "mmct_profile_banned", "已封禁的玩家" },
            { "mmct_profile_nobodybanned", "没有已封禁的玩家。" },
            { "mmct_profile_unban", "解除封禁" },
            { "mmct_offline_hint", "Steam 未加载：无法浏览大厅列表，仍可 IP 直连；创建 IP 房间见「连接」。" },
            { "mmct_preset_none", "无预设" },
            { "mmct_allow_existing", "仅已存在" },
            { "mmct_allow_always", "始终允许" },
            { "mmct_allow_unconscious", "仅失去意识时" },
            { "mmct_allow_infected", "仅感染时" },
            { "mmct_allow_never", "从不" },
            { "mmct_allow_prompt", "询问" },
            { "mmct_sleep_host", "由房主决定" },
            { "mmct_sleep_enabled", "启用" },
            { "mmct_sleep_disabled", "禁用" },
            { "mmct_profile_pickup", "允许抱起你" },
            { "mmct_profile_feed", "允许喂食/抽血" },
            { "mmct_profile_inject", "允许注射" },
            { "mmct_profile_topical", "允许外敷药物" },
            { "mmct_profile_push", "允许推你" },
            { "mmct_profile_throw", "允许扔你" },
            { "mmct_profile_dunebite", "允许沙虫咬你" },
            { "mmct_profile_hug", "允许拥抱你" },
            { "mmct_profile_pat", "允许摸头" },
            { "mmct_profile_amputate", "允许截肢" },
            { "rule_name_LobbyTimeoutSeconds", "大厅超时（秒）" },
        };
        public static string L(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            if (I18n.IsZh)
            {
                string z;
                if (ZhKeys.TryGetValue(key, out z)) return z;
            }
            object v = CallStatic("Together.Lang", "Get", key, true);
            string s = v as string;
            if (!string.IsNullOrEmpty(s) && !s.StartsWith("ERROR_NO_LOCALE")) return s;
            return fallback ?? key;
        }
        private static string Desc(string key, string fallback) { return L(key, fallback ?? ""); }

        // ------------------------------------------------------------------ 网络/直连
        public static bool NetRunning { get { return Bool(Static("Together.Net", "IsRunning")); } }
        public static float UiScale { get { try { object v = Static("Together.UIBullshit", "uiScale"); return v is float ? (float)v : 1f; } catch { return 1f; } } }
        public static bool NetServer { get { return Bool(Static("Together.Net", "IsServer")); } }
        public static bool NetClient { get { return Bool(Static("Together.Net", "IsClient")); } }
        public static bool NetConnecting { get { return Bool(Static("Together.Net", "IsConnecting")); } }
        public static bool NetConnected { get { return Bool(Static("Together.Net", "IsConnected")); } }
        /// <summary>最近一次断开是否由玩家点击“中止连接/断开连接/停止服务器”触发（用于日志区分取消与失败）。</summary>
        public static bool LastDisconnectWasUser { get; private set; }

        /// <summary>true = 修饰版（含 ModSync，带 CharacterLobby/StockCharacterSelectUI/BattleRoyale 等）；false = 官方版。</summary>
        public static bool Coop
        {
            get { try { GameBridge.TogetherInfo tg = GameBridge.Together(); return tg != null && tg.installed && tg.coopEdition; } catch { return false; } }
        }

        /// <summary>官方版：主机已开启“准备/Ready”阶段（CharacterSelectWait.Waiting）。官方版没有 Stock/待准入，需要按官方流程进角色页准备。</summary>
        public static bool OfficialWait
        {
            get { try { return !Coop && Bool(Static("Together.CharacterSelectWait", "Waiting")); } catch { return false; } }
        }

        /// <summary>打开对应版本 Together 的图形皮肤界面（叠加在当前界面上）。</summary>
        public static bool OpenSkinUi()
        {
            try
            {
                if (Asm == null) { Log.Warn("皮肤界面：Together 未加载"); return false; }
                if (Coop)
                {
                    Type ui = T("SkinMenuUI");
                    if (ui == null) { Log.Warn("皮肤界面：未找到 SkinMenuUI"); return false; }
                    MethodInfo ensure = ui.GetMethod("EnsureCanvas", AllStatic, null, Type.EmptyTypes, null);
                    if (ensure != null) { try { ensure.Invoke(null, null); } catch (Exception e) { Log.Warn("皮肤界面：EnsureCanvas " + e.Message); } }
                    // 优先打开皮肤槽选择弹窗（本地默认 + 1~9 槽位卡片）；不行再退到皮肤目录。
                    MethodInfo popup = ui.GetMethod("OpenPopup", AllStatic, null, Type.EmptyTypes, null);
                    if (popup != null) { try { popup.Invoke(null, null); } catch (Exception e) { Log.Warn("皮肤界面：OpenPopup " + e.Message); } }
                    if (SkinUiOpen()) { Log.Info("皮肤界面：已打开皮肤槽弹窗"); return true; }
                    MethodInfo catalog = ui.GetMethod("OpenCatalogFromMenu", AllStatic, null, Type.EmptyTypes, null);
                    if (catalog != null) { try { catalog.Invoke(null, null); } catch (Exception e) { Log.Warn("皮肤界面：OpenCatalogFromMenu " + e.Message); } }
                    if (SkinUiOpen()) { Log.Info("皮肤界面：已打开皮肤目录"); return true; }
                    Log.Warn("皮肤界面：调用后仍未检测到界面打开");
                    return false;
                }
                Type cb = T("Together.SkinCatalogBrowser");
                if (cb == null) cb = T("SkinCatalogBrowser");
                MethodInfo open = cb != null ? cb.GetMethod("Open", AllStatic, null, Type.EmptyTypes, null) : null;
                if (open != null)
                {
                    open.Invoke(null, null);
                    if (SkinUiOpen()) { Log.Info("皮肤界面：已打开皮肤目录"); return true; }
                }
                Log.Warn("皮肤界面：官方版皮肤目录未打开");
            }
            catch (Exception e) { Log.Warn("打开皮肤界面失败：" + e.Message); }
            return false;
        }

        private static bool SkinUiOpen()
        {
            try
            {
                foreach (string tn in new string[] { "SkinMenuUI", "SkinCatalogBrowser", "Together.SkinCatalogBrowser" })
                {
                    Type t = T(tn);
                    if (t == null) continue;
                    object v = MemberOf(t, "IsPopupOpen"); if (v is bool && (bool)v) return true;
                    v = MemberOf(t, "IsFolderBrowserOpen"); if (v is bool && (bool)v) return true;
                    v = MemberOf(t, "IsOpen"); if (v is bool && (bool)v) return true;
                }
            }
            catch { }
            return false;
        }

        /// <summary>官方版：打开官方自己的 MP Gamemodes 菜单（Imposter / Prop Hunt / PvP 等，主机可用）。</summary>
        public static bool OpenOfficialMpGamemodes()
        {
            try
            {
                if (Coop) return false;
                CallStatic("Together.MpGamemodesMenu", "OpenIfHost");
                Log.Info("官方版：打开 MP Gamemodes 菜单。");
                return true;
            }
            catch (Exception e) { Log.Warn("打开官方 MP Gamemodes 菜单失败：" + e.Message); return false; }
        }
        public static bool SteamLoaded { get { return Bool(Static("Together.KSteam", "Loaded")); } }
        public static bool IsClientAndNetwork { get { return Bool(CallStatic("Together.Multiplayer", "IsNetworkActiveAndIsClient")); } }
        public static string MyServerName { get { return Str(MemberOf(Static("Together.Net", "MyServerInfo"), "name")); } }
        public static string CurrentServerName { get { return Str(MemberOf(Static("Together.Net", "CurrentServerInfo"), "name")); } }
        public static string StatusMessage { get { return Str(Static("Together.Multiplayer", "multiplayerStatusMessage")); } }
        public static string IpPort { get { return Str(Static("Together.UIMainMenu", "USERINPUT_IPPORT")); } }
        public static string UserName { get { return Str(Static("Together.UIMainMenu", "USERINPUT_NAME")); } }
        public static string Password { get { return Str(Static("Together.Multiplayer", "INPUT_PASSWORD")); } }
        public static string ColorHex { get { return Str(Static("Together.UIMainMenu", "INPUT_COLORHEX")); } }
        public static bool Dedicated { get { return Bool(Static("Together.Multiplayer", "SERVER_TOGGLE_SHOULD_HOST_DEDICATED")); } }

        public static void SetIpPort(string v)
        {
            v = (v ?? "").Trim();
            SetStatic("Together.UIMainMenu", "USERINPUT_IPPORT", v);
            CallStatic("Together.UIMainMenu", "EditHostIpPort", v);
        }

        /// <summary>设置页/连接页显示用的直连 IP：优先本模组记住的上次 IP；若联机模组把它重置回旧值，则写回上次 IP。</summary>
        public static string PreferredIpPort()
        {
            try
            {
                string saved = "";
                if (Cs2UiPlugin.LastDirectIp != null) saved = (Cs2UiPlugin.LastDirectIp.Value ?? "").Trim();
                string cur = IpPort ?? "";
                if (saved.Length > 0)
                {
                    if (cur != saved) SetIpPort(saved);
                    return saved;
                }
                return cur;
            }
            catch { return IpPort ?? ""; }
        }

        /// <summary>记住当前直连 IP（连接/断开/离开页面时调用），供退出后恢复显示。</summary>
        public static void RememberCurrentIp()
        {
            try
            {
                string cur = IpPort ?? "";
                if (cur.Trim().Length > 0) Cs2UiPlugin.RememberDirectIp(cur);
            }
            catch { }
        }

        public static void RememberIp(string v)
        {
            try { Cs2UiPlugin.RememberDirectIp(v); } catch { }
        }
        public static void SetServerName(string v)
        {
            if (NetRunning && !NetServer) return;
            CallStatic("Together.Multiplayer", "SetServerName", v ?? "");
        }
        public static void SetUserName(string v)
        {
            v = v ?? "";
            SetStatic("Together.UIMainMenu", "USERINPUT_NAME", v);
            SetStatic("Together.Multiplayer", "ExplicitSessionName", true);
        }
        public static void SetPassword(string v) { SetStatic("Together.Multiplayer", "INPUT_PASSWORD", v ?? ""); }
        public static void SetColorHex(string v)
        {
            v = (v ?? "").Trim();
            SetStatic("Together.UIMainMenu", "INPUT_COLORHEX", v);
        }
        public static void SetDedicated(bool v) { SetStatic("Together.Multiplayer", "SERVER_TOGGLE_SHOULD_HOST_DEDICATED", v); }

        private static bool IsLocalHostPart(string host)
        {
            try
            {
                IPAddress ip;
                if (!IPAddress.TryParse(host, out ip)) return false; // 域名 = FRP/公网地址
                if (IPAddress.IsLoopback(ip)) return true;
                byte[] b = ip.GetAddressBytes();
                if (b.Length == 4)
                {
                    if (b[0] == 0 || b[0] == 10) return true;
                    if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
                    if (b[0] == 192 && b[1] == 168) return true;
                    if (b[0] == 169 && b[1] == 254) return true;
                    if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return true; // CGNAT / 虚拟局域网
                    return false;
                }
                if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) return true;
                return (b[0] & 0xfe) == 0xfc;
            }
            catch { return false; }
        }

        /// <summary>主机实际监听地址：Together 的 Host 会按字段里的端口绑定。若主机把 FRP 公网地址
        /// （如 frp-ski.com:64715）填在主机字段里，直接绑 64715 会让 FRP 本地 7790 落空；
        /// 这里对“非本机/局域网地址且端口不是 7790”的情况，自动按 FRP/端口映射常规监听 0.0.0.0:7790。</summary>
        public static string HostBindIpPort()
        {
            try
            {
                string target = IpPort;
                int idx = target.LastIndexOf(':');
                if (idx > 0)
                {
                    string host = target.Substring(0, idx).Trim();
                    if (host.StartsWith("[") && host.EndsWith("]")) host = host.Substring(1, host.Length - 2);
                    int port;
                    if (int.TryParse(target.Substring(idx + 1).Trim(), out port) && port > 0 && port != 7790 && !IsLocalHostPart(host))
                        return "0.0.0.0:7790";
                }
            }
            catch { }
            return IpPort;
        }

        public static bool Host()
        {
            try
            {
                LastDisconnectWasUser = false;
                string target = IpPort;
                string bind = HostBindIpPort();
                if (bind != target)
                    Log.Info("启动主机：字段 " + target + " 是 FRP/公网地址，主机实际监听 " + bind + "（FRP 本地端口请填 7790；公网地址只给客机填）。");
                SetIpPort(bind);
                Type net = T("Together.Net");
                if (net == null) return false;
                Type nt = net.GetNestedType("NetType", BindingFlags.Public | BindingFlags.NonPublic);
                if (nt == null) return false;
                object kind = Enum.Parse(nt, Dedicated ? "DedicatedServer" : "Host");
                Log.Info("启动主机：监听 " + bind + (Dedicated ? "（专用服务器）" : ""));
                object ok = CallStatic("Together.TransportLiteNetLib", "OnWantToConnect", bind, kind);
                // 保留玩家填的 FRP/公网地址（给客机看的），不覆盖输入框；实际监听已由 Transport 使用 bind。
                SetIpPort(target);
                return !(ok is bool) || (bool)ok;
            }
            catch (Exception e) { Log.Error("启动联机主机失败", e); return false; }
        }
        public static bool ConnectClient()
        {
            if (NetRunning) return false;
            LastDisconnectWasUser = false;
            string target = IpPort;
            Log.Info("连接客机：目标 " + target);
            SetIpPort(IpPort);
            object r = CallStatic("Together.UIMainMenu", "ConnectClientViaIp");
            bool starting = NetRunning || NetConnecting || r != null;
            Log.Info("连接客机结果：started=" + starting + " 目标=" + target + "（连接成功后才会自动进入角色页）");
            return starting;
        }
        public static void Disconnect()
        {
            LastDisconnectWasUser = true;
            CallStatic("Together.Multiplayer", "ShutdownNetwork");
            CallStatic("Together.Multiplayer", "DoMultiplayerStatusMessageLog", "Disconnected by the user.");
        }
        public static string NetStateLabel()
        {
            if (NetRunning) return NetServer ? (Dedicated ? (I18n.IsZh ? "专用服务器" : "Dedicated server") : (I18n.IsZh ? "主机" : "Host")) : (NetConnecting ? (I18n.IsZh ? "连接中…" : "Connecting...") : (I18n.IsZh ? "客户端" : "Client"));
            return I18n.IsZh ? "离线" : "Offline";
        }
        public static List<MpPlayer> GetPlayers()
        {
            List<MpPlayer> list = new List<MpPlayer>();
            try
            {
                object dictObj = Static("Together.ScavPlayer", "ClientIdToPlayerDict");
                IDictionary dict = dictObj as IDictionary;
                if (dict != null)
                {
                    foreach (DictionaryEntry de in dict)
                    {
                        object p = de.Value; if (p == null) continue;
                        MpPlayer mp = new MpPlayer();
                        mp.name = Str(MemberOf(p, "playerName"));
                        mp.host = Bool(MemberOf(p, "IsHost"));
                        mp.local = Bool(MemberOf(p, "IsLocal"));
                        mp.raw = p;
                        try { mp.playerId = ToI(MemberOf(p, "playerId")); } catch { }
                        try
                        {
                            object sid = MemberOf(p, "SteamId");
                            if (sid == null) sid = MemberOf(p, "steamId");
                            if (sid != null) { try { mp.steamId = Convert.ToUInt64(sid, CultureInfo.InvariantCulture); } catch { } }
                        }
                        catch { }
                        try
                        {
                            object ch = MemberOf(p, "characterSelected");
                            if (ch == null) ch = MemberOf(p, "selectedCharacter");
                            object chosenObj = MemberOf(p, "characterChosen");
                            bool chosen = chosenObj is bool ? (bool)chosenObj : true;
                            mp.characterChosen = chosen;
                            object readyObj = MemberOf(p, "lobbyReady");
                            mp.ready = readyObj is bool && (bool)readyObj;
                            mp.selectingCharacter = !chosen;
                            if (ch != null) { mp.character = Mathf.Clamp(ToI(ch), 0, 2); mp.hasCharacter = chosen; }
                            object un = MemberOf(p, "modUnchipped");
                            if (!(un is bool)) un = MemberOf(p, "unchipped");
                            if (!(un is bool)) un = CallOn(p, "IsUnchipped");
                            if (un is bool) { mp.unchipped = (bool)un; mp.hasChipInfo = true; }
                            object col = MemberOf(p, "playerColor");
                            if (col != null)
                            {
                                object rr = MemberOf(col, "r"), gg = MemberOf(col, "g"), bb = MemberOf(col, "b");
                                if (rr != null && gg != null && bb != null)
                                {
                                    mp.r = (byte)Mathf.Clamp(ToI(rr), 0, 255);
                                    mp.g = (byte)Mathf.Clamp(ToI(gg), 0, 255);
                                    mp.b = (byte)Mathf.Clamp(ToI(bb), 0, 255);
                                    mp.hasColor = true;
                                }
                            }
                        }
                        catch { }
                        list.Add(mp);
                    }
                }
            }
            catch { }
            // 刚加入、还在角色准入队列里的玩家尚未生成 ScavPlayer；主机侧可从 PendingCharacterAdmission 拿到名字，
            // 先以“？”+ 正在选择角色 的形式显示，选完/准入后自动变为正式成员。
            try
            {
                object snap = CallStatic("Together.PendingCharacterAdmission", "Snapshot");
                IEnumerable en = snap as IEnumerable;
                if (en != null)
                {
                    foreach (object it in en)
                    {
                        if (it == null) continue;
                        object nm = MemberOf(it, "Item2");
                        if (nm == null) nm = MemberOf(it, "name");
                        string s = Str(nm);
                        if (string.IsNullOrEmpty(s)) continue;
                        bool exists = false;
                        for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].name == s) { exists = true; break; }
                        if (exists) continue;
                        MpPlayer mp = new MpPlayer();
                        mp.name = s; mp.pending = true; mp.selectingCharacter = true; mp.characterChosen = false; mp.hasCharacter = false;
                        list.Add(mp);
                    }
                }
            }
            catch { }
            if (list.Count == 0)
            {
                GameBridge.TogetherInfo tg = GameBridge.Together();
                if (tg != null && tg.players != null)
                    for (int i = 0; i < tg.players.Count; i++)
                    {
                        string s = tg.players[i] ?? ""; MpPlayer mp = new MpPlayer();
                        mp.local = s.EndsWith("★"); mp.name = s.TrimEnd('★', ' ');
                        list.Add(mp);
                    }
            }
            return list;
        }

        // ------------------------------------------------------------------ 客户端角色流程
        public static bool ClientConnected
        {
            get
            {
                try
                {
                    // 必须真正连上（Net.IsConnected）才算客机已连接；IsConnecting 在握手期间可能已经是 false，
                    // 之前导致连接失败/尚未连上时也自动切角色页（页面无 Stock 面板，开始/返回都无效）。
                    return NetRunning && NetClient && NetConnected && !NetConnecting;
                }
                catch { return false; }
            }
        }

        /// <summary>Together 当前客机会话里本地是否已发送“确认选角”（chosen=true）。
        /// 重连/待准入时旧 ScavPlayer 可能仍保留 characterChosen=true，但本会话尚未确认；不能只信旧玩家对象。</summary>
        public static bool LocalChosen
        {
            get { try { return Bool(Static("Together.CharacterLobby", "LocalChosen")); } catch { return false; } }
        }

        /// <summary>客机已进入本会话但尚未确认角色（等待主机准入/确认）。</summary>
        public static bool ClientNeedsConfirm
        {
            get
            {
                try
                {
                    return NetRunning && NetClient && !InWorld
                        && Bool(Static("Together.CharacterLobby", "ClientSession"))
                        && !LocalChosen;
                }
                catch { return false; }
            }
        }

        public static bool LocalPlayerChosen
        {
            get
            {
                try
                {
                    // 官方版没有 CharacterLobby/待确认/选角确认机制；大厅里本地玩家存在即视为已加入/已选角。
                    // 不能用修饰版的 ScavPlayer.characterChosen（官方版该字段可能不存在）。
                    if (!Coop) return Static("Together.ScavPlayer", "LocalPlayer") != null;
                    // 客机在大厅内以本会话的 LocalChosen 为准：重连后旧 ScavPlayer 仍可能是 chosen=true，
                    // 导致“客机显示已选角色、主机却等待确认；客机成员列表也还没有主机”。
                    if (NetRunning && NetClient && !InWorld)
                    {
                        if (Bool(Static("Together.CharacterLobby", "ClientSession"))) return LocalChosen;
                        return false;
                    }
                    object p = Static("Together.ScavPlayer", "LocalPlayer");
                    object v = MemberOf(p, "characterChosen");
                    return v is bool && (bool)v;
                }
                catch { return false; }
            }
        }

        public static bool LocalPlayerReady
        {
            get
            {
                try
                {
                    object p = Static("Together.ScavPlayer", "LocalPlayer");
                    object v = MemberOf(p, "lobbyReady");
                    return v is bool && (bool)v;
                }
                catch { return false; }
            }
        }

        public static bool TogetherMenuOpen
        {
            get { try { return Bool(CallStatic("Together.UIMainMenu", "IsOpen")); } catch { return false; } }
        }

        public static bool StockCharacterVisible
        {
            get { try { return Bool(Static("Together.StockCharacterSelectUI", "IsVisible")); } catch { return false; } }
        }

        /// <summary>Together 的 StockCharacterSelectUI 是否真正接管了角色页（shown=true，已挂“确认/芯片/返回”）。
        /// IsVisible 只代表 CharSelect 处于激活，普通原版角色页也是 true，不能用来判断能否确认角色。</summary>
        public static bool StockCharacterShown
        {
            get { try { object v = Static("Together.StockCharacterSelectUI", "shown"); return v is bool && (bool)v; } catch { return false; } }
        }

        /// <summary>确保客机的 Together 原版角色页已经真正打开（带“确认/无芯片/有芯片”与返回钩子）。
        /// 仅打开原版 CharSelect 时，客户机点“开始冒险”会被 Together 的客户端保护拒绝且无法确认角色，因此必须让 StockCharacterSelectUI 接管。</summary>
        public static bool EnsureCharPanel()
        {
            try
            {
                if (!NetRunning || Dedicated) return false;
                if (StockCharacterShown) return true;
                object r = CallStatic("Together.CharacterLobby", "ReopenPanel");
                bool ok = StockCharacterShown;
                Log.Info("确保 Together 角色面板接管：" + (ok ? "成功" : "尚未生效") + "（ReopenPanel=" + (r == null ? "null" : r.ToString()) + "）");
                return ok;
            }
            catch { return false; }
        }

        public static bool EnsureClientCharPanel()
        {
            try { if (!NetClient) return false; return EnsureCharPanel(); }
            catch { return false; }
        }

        /// <summary>关闭 Together 的角色选择面板（返回/取消时调用），使 PanelRequested 复位、按钮恢复；之后可重新打开。</summary>
        public static void DismissCharacterPanel()
        {
            try
            {
                if (!NetRunning || Dedicated) return;
                CallStatic("Together.CharacterLobby", "DismissPanel");
                CallStatic("Together.StockCharacterSelectUI", "Hide");
            }
            catch { }
        }

        /// <summary>客机选好角色后自动标记准备，房主即可开始；已准备时不重复调用（避免切回未准备）。</summary>
        public static bool EnsureClientReady()
        {
            try
            {
                if (!ClientConnected || !LocalPlayerChosen || LocalPlayerReady) return true;
                CallStatic("Together.CharacterLobby", "ToggleReady");
                return true;
            }
            catch { return false; }
        }

        /// <summary>成员列表签名：名字/角色/芯片/颜色/在线状态变化时用于自动刷新大厅成员与玩家页。</summary>
        public static string PlayersSignature()
        {
            try
            {
                List<MpPlayer> ps = GetPlayers();
                StringBuilder sb = new StringBuilder();
                sb.Append(NetRunning ? "1" : "0").Append('|');
                for (int i = 0; i < ps.Count; i++)
                {
                    MpPlayer p = ps[i];
                    sb.Append(p.name).Append(',').Append(p.host ? '1' : '0').Append(p.local ? '1' : '0').Append(',')
                      .Append(p.pending ? "P" : (p.selectingCharacter ? "S" : "C")).Append(',')
                      .Append(p.hasCharacter ? p.character.ToString() : "-").Append(',')
                      .Append(p.hasChipInfo ? (p.unchipped ? "1" : "0") : "-").Append(',')
                      .Append(p.hasColor ? p.r + ":" + p.g + ":" + p.b : "-").Append(';');
                }
                return sb.ToString();
            }
            catch { return ""; }
        }

        // ------------------------------------------------------------------ 联机游戏模式（修饰版 P6：合作 / 大逃杀）
        public static bool GamemodeSelectable
        {
            get
            {
                try
                {
                    GameBridge.TogetherInfo tg = GameBridge.Together();
                    return NetRunning && NetServer && !Dedicated && tg != null && tg.installed;
                }
                catch { return false; }
            }
        }

        public static bool InWorld
        {
            get { try { return Bool(CallStatic("CasualtiesTogetherUtils.Util", "IsInWorld")); } catch { return false; } }
        }

        private static void SetAutoContinue(bool value)
        {
            try
            {
                object rules = GetRules();
                if (rules == null) return;
                FieldInfo f = rules.GetType().GetField("AutoContinue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) f.SetValue(rules, value);
            }
            catch { }
        }

        /// <summary>大逃杀切换前置条件：房主已选角色，所有客机已选角色且已准备，无待准入玩家。
        /// Together 的 ServerMain 自动开局只检查“待准入”，不检查房主/客机是否选角；不满足时切大逃杀会被
        /// AutoContinue 自动开局并把房主自动确认成默认角色。</summary>
        public static bool GamemodeReady(out string reason)
        {
            reason = "";
            try
            {
                if (!NetRunning || !NetServer || Dedicated)
                {
                    reason = I18n.IsZh ? "仅主机可在房间内切换。" : "Only the host can switch inside a room.";
                    return false;
                }
                List<MpPlayer> ps = GetPlayers();
                bool hasHost = false, hostChosen = false;
                string notChosen = null, notReady = null;
                for (int i = 0; i < ps.Count; i++)
                {
                    MpPlayer p = ps[i];
                    if (p == null) continue;
                    if (p.pending)
                    {
                        reason = I18n.IsZh ? "有玩家正在选角，待其完成后再切换。" : "A player is choosing a character; try again when they finish.";
                        return false;
                    }
                    if (p.host)
                    {
                        hasHost = true;
                        hostChosen = p.characterChosen;
                    }
                    else
                    {
                        if (!p.characterChosen && notChosen == null) notChosen = p.name;
                        else if (p.characterChosen && !p.ready && notReady == null) notReady = p.name;
                    }
                }
                if (!hasHost || !hostChosen)
                {
                    reason = I18n.IsZh ? "房主尚未选角，需先选角。" : "The host has not chosen a character yet.";
                    return false;
                }
                if (notChosen != null)
                {
                    reason = I18n.IsZh ? "玩家 " + notChosen + " 尚未选角。" : notChosen + " has not chosen a character yet.";
                    return false;
                }
                if (notReady != null)
                {
                    reason = I18n.IsZh ? "玩家 " + notReady + " 尚未准备。" : notReady + " is not ready yet.";
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                reason = (I18n.IsZh ? "读取房间准备状态失败：" : "Failed to read room readiness: ") + e.Message;
                return false;
            }
        }

        /// <summary>重新启用大逃杀的自动开局（约 20 秒计时；退出地图后本模组会再次关闭，避免反复自动重进）。</summary>
        public static void EnableBattleRoyaleAutoStart()
        {
            try
            {
                if (!GamemodeIsBattle) return;
                SetAutoContinue(true);
                SetStatic("Together.ServerMain", "_ded_server_switch_counter", 0f);
            }
            catch { }
        }

        private static bool _brSawWorld;
        private static float _brNextGuard;

        /// <summary>退出大逃杀地图回到主菜单后，关闭 Together 的 AutoContinue，避免 20 秒后自动重新进图。
        /// 在 Plugin.Update 里持续调用（菜单重建/进入地图期间也要生效）。</summary>
        public static void TickBattleRoyaleGuard()
        {
            try
            {
                // 官方版没有大逃杀/联机游戏模式，不执行修饰版专用守卫。
                if (!Coop) { _brSawWorld = false; return; }
                if (!NetRunning || !NetServer || Dedicated) { _brSawWorld = false; return; }
                // 进图/加载时 PreRunScript 菜单不可用（MenuReady=false），以此作为“已离开主菜单”的可靠信号。
                bool inWorld = InWorld || !GameBridge.MenuReady;
                if (inWorld) { _brSawWorld = true; return; }
                if (!_brSawWorld) return;
                if (Time.unscaledTime < _brNextGuard) return;
                _brNextGuard = Time.unscaledTime + .3f;
                _brSawWorld = false;
                if (GamemodeIsBattle)
                {
                    SetAutoContinue(false);
                    Log.Info("大逃杀：已退出地图回到主菜单，关闭 AutoContinue，避免自动重新进入地图。");
                }
            }
            catch { }
        }

        public static bool GamemodeIsBattle
        {
            get
            {
                try
                {
                    object g = CallStatic("CasualtiesMultiplayerAPI.GamemodeManager", "GetGamemode");
                    return g != null && g.GetType().Name == "BattleRoyale";
                }
                catch { return false; }
            }
        }

        /// <summary>切换联机游戏模式：false=合作模式（无 gamemode），true=大逃杀（BattleRoyale）。仅主机可用。</summary>
        public static bool SetGamemode(bool battle)
        {
            try
            {
                if (!GamemodeSelectable) return false;
                if (battle)
                {
                    string why;
                    if (!GamemodeReady(out why)) { Log.Info("暂不能切换大逃杀：" + why); return false; }
                    Type br = T("CasualtiesMultiplayerAPI.BattleRoyale");
                    if (br == null) return false;
                    object inst = CallStatic("CasualtiesMultiplayerAPI.GamemodeManager", "SetGamemode", br);
                    if (inst == null) return false;
                    CallOn(inst, "Init", new object[] { new string[0] });
                    CallStatic("Together.Multiplayer", "ApplyGameRules");
                    // BattleRoyale.Awake 会把 AutoContinue 设为 true；重置计时器，让它至少等约 20 秒，而不是因为旧计时器立即开局。
                    SetAutoContinue(true);
                    SetStatic("Together.ServerMain", "_ded_server_switch_counter", 0f);
                    Log.Info("已切换为大逃杀：房主/客机均已选角并准备；AutoContinue 自动开局约 20 秒后触发。");
                    return true;
                }
                else
                {
                    CallStatic("CasualtiesMultiplayerAPI.GamemodeManager", "DeleteGamemode");
                }
                CallStatic("Together.Multiplayer", "ApplyGameRules");
                return true;
            }
            catch (Exception e)
            {
                Log.Warn("切换联机游戏模式失败：" + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------ 规则
        private static Type RulesType { get { return T("Together.MultiplayerGameRules"); } }
        public static object GetRules() { return Static("Together.Multiplayer", "rules"); }
        private static void SetRules(object rules) { SetStatic("Together.Multiplayer", "rules", rules); }
        private static bool IsRuleDefault(FieldInfo f)
        {
            object rules = GetRules();
            object v = f.GetValue(rules);
            object r = CallStatic("Together.RuleCategories", "IsDefault", f, v);
            return Bool(r);
        }
        private static MpRuleField MakeRule(FieldInfo f)
        {
            MpRuleField r = new MpRuleField();
            r.field = f; r.name = f.Name;
            r.label = L("rule_name_" + f.Name, f.Name);
            r.desc = Desc("rule_desc_" + f.Name, "");
            Type ft = f.FieldType;
            r.min = 0f; r.max = 0f;
            object[] attrs = f.GetCustomAttributes(false);
            string bytePost = "", floatPost = "";
            for (int i = 0; i < attrs.Length; i++)
            {
                string an = attrs[i].GetType().Name;
                if (ft == typeof(byte) && an == "MultiplayerRuleByteAttribute")
                {
                    r.min = Convert.ToSingle(MemberOf(attrs[i], "min"), CultureInfo.InvariantCulture);
                    r.max = Convert.ToSingle(MemberOf(attrs[i], "limit"), CultureInfo.InvariantCulture);
                    bytePost = Str(MemberOf(attrs[i], "postfix"));
                }
                if (ft == typeof(float) && an == "MultiplayerRuleFloatAttribute")
                {
                    r.min = Convert.ToSingle(MemberOf(attrs[i], "mi"), CultureInfo.InvariantCulture);
                    r.max = Convert.ToSingle(MemberOf(attrs[i], "ma"), CultureInfo.InvariantCulture);
                    floatPost = Str(MemberOf(attrs[i], "postfix"));
                }
            }
            if (ft == typeof(bool)) r.kind = 0;
            else if (ft == typeof(byte)) { r.kind = 1; r.postfix = bytePost; if (r.max <= 0f) r.max = 255f; }
            else if (ft == typeof(float)) { r.kind = 2; r.postfix = floatPost; if (r.max <= r.min) { r.min = 0f; r.max = 10f; } }
            else if (ft == typeof(int) || ft == typeof(ushort) || ft == typeof(uint) || ft == typeof(short)) { r.kind = 3; r.min = 0f; r.max = ft == typeof(ushort) ? 65535f : 100000f; }
            else r.kind = 4;
            return r;
        }
        public static List<MpRuleCategory> GetRuleCategories()
        {
            List<MpRuleCategory> cats = new List<MpRuleCategory>();
            Type rt = RulesType; if (rt == null) return cats;
            FieldInfo[] all = rt.GetFields(BindingFlags.Instance | BindingFlags.Public);
            Dictionary<string, FieldInfo> byName = new Dictionary<string, FieldInfo>();
            for (int i = 0; i < all.Length; i++) byName[all[i].Name] = all[i];
            HashSet<string> placed = new HashSet<string>();
            object allCats = Static("Together.RuleCategories", "All");
            IEnumerable ce = allCats as IEnumerable;
            if (ce != null)
            {
                foreach (object cat in ce)
                {
                    MpRuleCategory mc = new MpRuleCategory();
                    mc.id = Str(MemberOf(cat, "id"));
                    string en = Str(MemberOf(cat, "englishTitle"));
                    mc.title = L("rule_cat_" + mc.id, en);
                    string[] names = MemberOf(cat, "ruleNames") as string[];
                    if (names != null)
                        for (int i = 0; i < names.Length; i++)
                        {
                            FieldInfo f;
                            if (byName.TryGetValue(names[i], out f) && placed.Add(names[i])) mc.fields.Add(MakeRule(f));
                        }
                    if (mc.fields.Count > 0) cats.Add(mc);
                }
            }
            MpRuleCategory other = new MpRuleCategory();
            other.id = "other"; other.title = L("rule_cat_other", I18n.IsZh ? "其他" : "Other");
            for (int i = 0; i < all.Length; i++) if (!placed.Contains(all[i].Name)) other.fields.Add(MakeRule(all[i]));
            if (other.fields.Count > 0) cats.Add(other);
            return cats;
        }
        public static int ChangedCount(MpRuleCategory cat)
        {
            int n = 0;
            for (int i = 0; i < cat.fields.Count; i++) if (!IsRuleDefault(cat.fields[i].field)) n++;
            return n;
        }
        public static object GetRuleValue(MpRuleField r) { return r.field.GetValue(GetRules()); }
        public static void SetRuleValue(MpRuleField r, object value)
        {
            object rules = GetRules();
            object v = Convert.ChangeType(value, r.field.FieldType, CultureInfo.InvariantCulture);
            r.field.SetValue(rules, v);
            SetRules(rules);
            bool client = IsClientAndNetwork;
            if (client)
            {
                object can = CallStatic("Together.Con", "CanExecuteAdminCommands");
                if (Bool(can))
                {
                    string s = v is float ? ((float)v).ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture);
                    CallStatic("Together.Con", "ExecuteCommandAdminNoLog", "rule " + r.field.Name + " " + s);
                }
            }
            else CallStatic("Together.Multiplayer", "ApplyGameRules");
            CallStatic("Together.UIMainMenu", "RememberMenuRules");
        }
        public static string RulePresetName
        {
            get { return Str(Static("Together.UIMainMenu", "_GUI____RenderRuleField_PresetName")); }
            set { SetStatic("Together.UIMainMenu", "_GUI____RenderRuleField_PresetName", value ?? ""); }
        }
        public static List<string> GetPresets()
        {
            List<string> names = new List<string>();
            object saver = Static("Together.Multiplayer", "RulesSaver");
            IEnumerable e = CallOn(saver, "GetPresets", new object[0]) as IEnumerable;
            if (e != null) foreach (object o in e) if (o != null) names.Add(o.ToString());
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }
        public static void SavePreset(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            object saver = Static("Together.Multiplayer", "RulesSaver");
            CallOn(saver, "SetData", name, GetRules());
            CallOn(saver, "Save", new object[0]);
            RulePresetName = name;
            RememberRulePreset(name);
        }
        public static void DeletePreset(string name)
        {
            object saver = Static("Together.Multiplayer", "RulesSaver");
            CallOn(saver, "DeleteKey", name);
            CallOn(saver, "Save", new object[0]);
            if (RulePresetName == name) { RulePresetName = ""; CallStatic("Together.UIMainMenu", "RememberRulePreset", ""); }
        }
        public static void LoadPreset(string name)
        {
            object saver = Static("Together.Multiplayer", "RulesSaver");
            object r = CallOn(saver, "GetData", name);
            if (r == null) return;
            SetRules(r);
            CallStatic("Together.Multiplayer", "ApplyGameRules");
            RulePresetName = name;
            CallStatic("Together.UIMainMenu", "RememberRulePreset", name);
        }
        public static void RememberRulePreset(string name)
        {
            try { CallStatic("Together.UIMainMenu", "RememberRulePreset", name ?? ""); } catch { }
        }
        public static void ResetRules()
        {
            Type rt = RulesType; if (rt == null) return;
            SetRules(Activator.CreateInstance(rt));
            CallStatic("Together.Multiplayer", "ApplyGameRules");
            CallStatic("Together.UIMainMenu", "RememberMenuRules");
            RulePresetName = "";
            CallStatic("Together.UIMainMenu", "RememberRulePreset", "");
        }

        // ------------------------------------------------------------------ 联机模组设置
        public static List<MpSettingGroup> GetSettingGroups()
        {
            List<MpSettingGroup> res = new List<MpSettingGroup>();
            IEnumerable tabs = Static("Together.UIMainMenu", "ALL_SETTINGS") as IEnumerable;
            if (tabs == null) return res;
            foreach (object tab in tabs)
            {
                MpSettingGroup g = new MpSettingGroup(); g.tab = tab;
                g.key = Str(MemberOf(tab, "name"));
                g.title = L(g.key, g.key);
                g.origin = MemberOf(tab, "settings_origin") as Type;
                if (g.origin != null)
                {
                    IEnumerable fields = CallStatic("Together.UIMainMenu", "GetSettingsFromStaticClass", g.origin) as IEnumerable;
                    if (fields != null)
                        foreach (object fo in fields)
                        {
                            FieldInfo f = fo as FieldInfo; if (f == null) continue;
                            MpSettingField sf = MakeSetting(f);
                            if (sf != null) g.fields.Add(sf);
                        }
                }
                res.Add(g);
            }
            return res;
        }
        private static MpSettingField MakeSetting(FieldInfo f)
        {
            object[] attrs = f.GetCustomAttributes(false);
            object attr = null;
            for (int i = 0; i < attrs.Length; i++)
            {
                string an = attrs[i].GetType().Name;
                if (an.StartsWith("SettingDeclarerThingy")) { attr = attrs[i]; break; }
            }
            if (attr == null) return null;
            MpSettingField s = new MpSettingField();
            s.field = f; s.attr = attr;
            string key = Str(MemberOf(attr, "n"));
            if (string.IsNullOrEmpty(key)) key = "setting_" + (f.DeclaringType != null ? f.DeclaringType.Name : "") + "_" + f.Name;
            s.label = L(key, f.Name);
            s.desc = Desc(key + "_desc", "");
            string an2 = attr.GetType().Name;
            if (an2 == "SettingDeclarerThingyBoolAttribute") s.kind = 0;
            else if (an2 == "SettingDeclarerThingyFloatAttribute")
            {
                s.kind = 1;
                s.min = ToF(MemberOf(attr, "mi"), 0f);
                s.max = ToF(MemberOf(attr, "ma"), 1f);
                s.postfix = Str(MemberOf(attr, "postfix"));
            }
            else if (an2 == "SettingDeclarerThingyChoiceAttribute")
            {
                s.kind = 2;
                s.choices = MemberOf(attr, "choices") as string[];
                if (s.choices != null)
                {
                    s.choiceLabels = new string[s.choices.Length];
                    for (int i = 0; i < s.choices.Length; i++) s.choiceLabels[i] = L(s.choices[i], s.choices[i]);
                }
            }
            else s.kind = 3;
            s.value = f.GetValue(null);
            return s;
        }
        private static float ToF(object o, float def) { try { return Convert.ToSingle(o, CultureInfo.InvariantCulture); } catch { return def; } }
        public static int SettingChoiceIndex(MpSettingField s)
        {
            if (s.choices == null || s.choices.Length == 0) return 0;
            int idx;
            try { idx = Convert.ToInt32(s.value, CultureInfo.InvariantCulture); } catch { idx = 0; }
            return Mathf.Clamp(idx, 0, s.choices.Length - 1);
        }
        public static void SetSetting(MpSettingField s, object value)
        {
            CallOn(s.attr, "Save", s.field, value);
            s.value = s.field.GetValue(null);
            if (s.field.DeclaringType != null && s.field.DeclaringType.Name == "SkinSettings")
                CallStatic("Together.UIMainMenu", "CommitSkinSetting", s.field);
            if (s.field.Name == "USE_DEFAULT_TALKER_FONT")
                CallStatic("Together.TalkerSpeciesFont", "RefreshAll");
            CallStatic("Together.SettingsJsonThing", "MarkDirty");
        }
        public static void ResetSettingGroup(MpSettingGroup g)
        {
            for (int i = 0; i < g.fields.Count; i++)
            {
                MpSettingField s = g.fields[i];
                CallOn(s.attr, "Save", s.field, MemberOf(s.attr, "default_value"));
                s.value = s.field.GetValue(null);
            }
            object reset = MemberOf(g.tab, "on_reset");
            Action a = reset as Action;
            if (a != null) { try { a(); } catch { } }
            CallStatic("Together.SettingsJsonThing", "FlushNow");
        }
        public static void SaveTogetherSettings() { CallStatic("Together.SettingsJsonThing", "FlushNow"); }

        // ------------------------------------------------------------------ 联机大厅列表
        public static List<MpServer> GetServers()
        {
            List<MpServer> list = new List<MpServer>();
            IEnumerable arr = Static("Together.UIServerBrowser", "CurServerList") as IEnumerable;
            if (arr == null) return list;
            foreach (object o in arr)
            {
                if (o == null) continue;
                MpServer s = new MpServer(); s.raw = o;
                s.name = Str(MemberOf(o, "name"));
                s.version = Str(MemberOf(o, "version"));
                s.players = ToI(MemberOf(o, "plr_count"));
                s.max = ToI(MemberOf(o, "plr_max"));
                s.layer = ToI(MemberOf(o, "cur_layer"));
                s.ping = ToI(MemberOf(o, "pingMs"));
                s.password = Bool(MemberOf(o, "haspassword"));
                s.locked = Bool(MemberOf(o, "midjoin_lock_active"));
                s.steam = MemberOf(o, "steam_lobby_info") != null;
                list.Add(s);
            }
            return list;
        }
        private static int ToI(object o)
        {
            if (o == null) return 0;
            try { if (o is IConvertible) return Convert.ToInt32(o, CultureInfo.InvariantCulture); } catch { }
            try { int n; if (int.TryParse(o.ToString(), out n)) return n; } catch { }
            try
            {
                Type t = o.GetType();
                FieldInfo f = t.GetField("id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return Convert.ToInt32(f.GetValue(o), CultureInfo.InvariantCulture);
                PropertyInfo p = t.GetProperty("id", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null) return Convert.ToInt32(p.GetValue(o, null), CultureInfo.InvariantCulture);
            }
            catch { }
            return 0;
        }
        public static void RefreshServers() { CallStatic("Together.UIServerBrowser", "ReloadList"); }
        public static void ReloadUiTextures() { CallStatic("Together.UIBullshit", "ResizeGUITextures"); }
        public static bool JoinServer(MpServer s)
        {
            if (s == null || s.raw == null || s.password) return false;
            Type t = T("Together.UIServerBrowser");
            if (t == null) return false;
            try
            {
                MethodInfo[] ms = t.GetMethods(AllStatic);
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name == "JoinSteamLobby" && ms[i].GetParameters().Length == 1)
                    {
                        ms[i].Invoke(null, new object[] { s.raw });
                        return true;
                    }
                }
            }
            catch (Exception e) { Log.Warn("加入联机大厅失败：" + e.Message); }
            return false;
        }

        // ------------------------------------------------------------------ 更新检查（修饰版）
        private static bool TryCallStatic(string typeName, string method, params object[] args)
        {
            Type t = T(typeName);
            if (t == null) return false;
            try
            {
                MethodInfo[] ms = t.GetMethods(AllStatic);
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i].Name == method && ms[i].GetParameters().Length == (args == null ? 0 : args.Length))
                    {
                        ms[i].Invoke(null, args);
                        return true;
                    }
                }
            }
            catch (Exception e) { Log.Warn("联机模组更新调用失败 " + typeName + "." + method + "：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); }
            return false;
        }
        public static bool UpdateUiAvailable { get { return T("Together.UpdateChecker") != null; } }
        public static string UpdateStateText()
        {
            object v = CallStatic("Together.UpdateChecker", "StateText");
            string s = v as string;
            return string.IsNullOrEmpty(s) ? (I18n.IsZh ? "检查更新" : "Check for updates") : s;
        }
        public static bool UpdateClickable { get { return Bool(Static("Together.UpdateChecker", "Clickable")); } }
        public static string UpdateStateName()
        {
            object v = Static("Together.UpdateChecker", "CurrentState");
            return v == null ? "" : v.ToString();
        }
        public static bool UpdateHasUpdate { get { return UpdateStateName() == "HasUpdate"; } }
        public static bool UpdateFailed { get { return UpdateStateName() == "Failed"; } }
        public static void UpdateEnsure(bool force) { TryCallStatic("Together.UpdateChecker", "EnsureChecked", force); }
        public static bool OpenUpdatePopup() { return TryCallStatic("Together.UpdateChecker", "OpenPopup"); }

        // ------------------------------------------------------------------ 资料 / 玩法偏好
        public static string[] ProfileRowKeys = { "pickup", "feed", "inject", "topical", "push", "throw", "dunebite", "hug", "pat", "amputate" };
        // 官方版资料页用 ProfileConsent（结构体 Data + PlayerPrefs JSON）；修饰版用 ProfilePreferences。
        private static readonly string[] OfficialProfileProps = { "Pickup", "FeedBlood", "Inject", "Topical", "Push", "Throw", "DuneBite", "Hug", "Pat", "Amputate" };
        private static readonly int[][] OfficialProfileOptions = new int[][]
        {
            new int[] { 0, 1, 3 },       // pickup: Always / UnconsciousOnly / Never
            new int[] { 4, 0, 1, 3 },    // feed: Prompt / Always / UnconsciousOnly / Never
            new int[] { 0, 1, 3 },       // inject
            new int[] { 0, 1, 3 },       // topical
            new int[] { 0, 3 },          // push: Always / Never
            new int[] { 0, 1, 3 },       // throw
            new int[] { 4, 0, 1, 3 },    // dune bite
            new int[] { 4, 0, 3 },       // hug: Prompt / Always / Never
            new int[] { 0, 1, 3 },       // pat
            new int[] { 0, 1, 2, 3 },    // amputate: Always / UnconsciousOnly / InfectedOnly / Never
        };
        private static object OfficialData()
        {
            Static("Together.ProfileConsent", "Sleep"); // 触发 Load()
            return Static("Together.ProfileConsent", "_data");
        }
        private static void SaveOfficialProfile(Action<object> mutate)
        {
            object data = OfficialData();
            if (data == null) return;
            try
            {
                mutate(data);
                SetStatic("Together.ProfileConsent", "_data", data);
                CallStatic("Together.ProfileConsent", "Save");
            }
            catch (Exception e) { Log.Warn("保存官方资料偏好失败：" + e.Message); }
        }
        private static string OfficialAllowLabel(int value)
        {
            string key;
            switch (value)
            {
                case 0: key = "mmct_allow_always"; break;
                case 1: key = "mmct_allow_unconscious"; break;
                case 2: key = "mmct_allow_infected"; break;
                case 3: key = "mmct_allow_never"; break;
                case 4: key = "mmct_allow_prompt"; break;
                default: key = "mmct_allow_always"; break;
            }
            return L(key, key);
        }
        public static int GetSleep()
        {
            if (!Coop)
            {
                object v = Static("Together.ProfileConsent", "Sleep");
                return v == null ? 0 : Convert.ToInt32(v, CultureInfo.InvariantCulture);
            }
            object pv = Static("Together.ProfilePreferences", "Sleep");
            return pv == null ? 0 : (int)pv;
        }
        public static void SetSleep(int value)
        {
            int v = Mathf.Clamp(value, 0, 2);
            if (!Coop)
            {
                SaveOfficialProfile(delegate(object data)
                {
                    FieldInfo f = data.GetType().GetField("Sleep");
                    if (f != null) f.SetValue(data, Enum.ToObject(f.FieldType, v));
                });
                return;
            }
            Type t = T("Together.ProfileSleep");
            if (t == null) return;
            CallStatic("Together.ProfilePreferences", "SetSleep", Enum.ToObject(t, v));
        }
        public static string[] SleepLabels()
        {
            return new string[] { L("mmct_sleep_host", I18n.IsZh ? "由房主决定" : "Host decision"), L("mmct_sleep_enabled", I18n.IsZh ? "启用" : "Enabled"), L("mmct_sleep_disabled", I18n.IsZh ? "禁用" : "Disabled") };
        }
        public static int GetProfileActionCount()
        {
            if (!Coop) return OfficialProfileProps.Length;
            Array a = Static("Together.ProfilePreferences", "Actions") as Array;
            return a == null ? 0 : a.Length;
        }
        public static string ActionLabel(int index)
        {
            if (index < 0 || index >= ProfileRowKeys.Length) return "?";
            return L("mmct_profile_" + ProfileRowKeys[index], ProfileRowKeys[index]);
        }
        private static string ChoiceLabel(int value)
        {
            string key;
            switch (value)
            {
                case 0: key = "mmct_allow_existing"; break;
                case 1: key = "mmct_allow_always"; break;
                case 2: key = "mmct_allow_unconscious"; break;
                case 3: key = "mmct_allow_infected"; break;
                case 4: key = "mmct_allow_never"; break;
                case 5: key = "mmct_allow_prompt"; break;
                default: key = "mmct_allow_prompt"; break;
            }
            return L(key, key);
        }
        private static object ProfileAction(int index)
        {
            Type t = T("Together.ConsentAction"); if (t == null) return null;
            return Enum.ToObject(t, index);
        }
        private static object TrustEnum(bool trusted)
        {
            Type t = T("Together.TrustLevel"); if (t == null) return null;
            return Enum.Parse(t, trusted ? "Trusted" : "Neutral");
        }
        private static object CurrentChoices(bool trusted)
        {
            object level = TrustEnum(trusted);
            return CallStatic("Together.ProfilePreferences", "For", level);
        }
        public static int GetConsent(int action, bool trusted)
        {
            if (!Coop)
            {
                if (action < 0 || action >= OfficialProfileProps.Length) return 0;
                object data = OfficialData();
                if (data == null) return 0;
                FieldInfo f = data.GetType().GetField(OfficialProfileProps[action]);
                if (f == null) return 0;
                object choice = f.GetValue(data);
                object side = MemberOf(choice, trusted ? "Trusted" : "Strangers");
                return side == null ? 0 : Convert.ToInt32(side, CultureInfo.InvariantCulture);
            }
            object a = ProfileAction(action); object choices = CurrentChoices(trusted);
            if (a == null || choices == null) return 0;
            object r = CallStatic("Together.ProfilePreferences", "Get", choices, a);
            return r == null ? 0 : (int)r;
        }
        public static string ConsentLabel(int action, bool trusted)
        {
            if (!Coop) return OfficialAllowLabel(GetConsent(action, trusted));
            return ChoiceLabel(GetConsent(action, trusted));
        }
        public static int CycleConsent(int action, bool trusted, int dir)
        {
            if (!Coop)
            {
                if (action < 0 || action >= OfficialProfileOptions.Length) return 0;
                int[] opts = OfficialProfileOptions[action];
                int ocur = GetConsent(action, trusted);
                int oidx = Array.IndexOf(opts, ocur);
                int onext = opts[((oidx < 0 ? 0 : oidx) + dir + opts.Length) % opts.Length];
                SaveOfficialProfile(delegate(object data)
                {
                    FieldInfo f = data.GetType().GetField(OfficialProfileProps[action]);
                    if (f == null) return;
                    object choice = f.GetValue(data);
                    FieldInfo sf = choice.GetType().GetField(trusted ? "Trusted" : "Strangers");
                    if (sf != null) sf.SetValue(choice, Enum.ToObject(sf.FieldType, onext));
                    f.SetValue(data, choice);
                });
                return onext;
            }
            Type ct = T("Together.ConsentChoice"); Type at = T("Together.ConsentAction");
            if (ct == null || at == null) return 0;
            object a = ProfileAction(action);
            Array all = Enum.GetValues(ct);
            List<object> allowed = new List<object>();
            for (int i = 0; i < all.Length; i++)
            {
                object ok = CallStatic("Together.ProfilePreferences", "Supports", a, all.GetValue(i));
                if (Bool(ok)) allowed.Add(all.GetValue(i));
            }
            if (allowed.Count == 0) return 0;
            object cur = Enum.ToObject(ct, GetConsent(action, trusted));
            int idx = allowed.IndexOf(cur);
            int next = ((idx < 0 ? 0 : idx) + dir + allowed.Count) % allowed.Count;
            object chosen = allowed[next];
            CallStatic("Together.ProfilePreferences", "Set", a, trusted, chosen);
            return (int)chosen;
        }
        public static bool SupportsConsentChoice(int value)
        {
            Type ct = T("Together.ConsentChoice"); Type at = T("Together.ConsentAction");
            if (ct == null || at == null || value < 0) return false;
            object a = ProfileAction(0);
            return Bool(CallStatic("Together.ProfilePreferences", "Supports", a, Enum.ToObject(ct, value)));
        }
        public static List<MpTrustEntry> GetTrusted()
        {
            List<MpTrustEntry> list = new List<MpTrustEntry>();
            IEnumerable entries = Static("Together.TrustList", "Entries") as IEnumerable;
            if (entries == null) return list;
            if (Coop)
            {
                foreach (object kv in entries)
                {
                    string key = Str(MemberOf(kv, "Key"));
                    string level = Str(MemberOf(kv, "Value"));
                    if (level != "Trusted") continue;
                    MpTrustEntry e = new MpTrustEntry(); e.key = key; e.raw = key; e.value = MemberOf(kv, "Value");
                    e.display = DecodeNameKey(key);
                    list.Add(e);
                }
                return list;
            }
            // 官方版：TrustList.Entries 是 TrustEntry 对象列表（name / steamid / notes）。
            foreach (object o in entries)
            {
                if (o == null) continue;
                MpTrustEntry e = new MpTrustEntry();
                e.raw = o; e.value = o;
                e.display = Str(MemberOf(o, "name"));
                string notes = Str(MemberOf(o, "notes")); e.notes = notes;
                ulong sid = 0; try { object so = MemberOf(o, "steamid"); if (so != null) sid = Convert.ToUInt64(so, CultureInfo.InvariantCulture); } catch { }
                if (e.display.Length == 0) e.display = sid != 0 ? sid.ToString(CultureInfo.InvariantCulture) : "";
                e.key = sid != 0 ? "STEAM_" + sid.ToString(CultureInfo.InvariantCulture) : "NAME_" + e.display;
                list.Add(e);
            }
            return list;
        }
        private static string DecodeNameKey(string key)
        {
            if (key != null && key.StartsWith("NAME_"))
            {
                try
                {
                    string hex = key.Substring(5); byte[] bytes = new byte[hex.Length / 2];
                    for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                    return Encoding.UTF8.GetString(bytes);
                }
                catch { }
            }
            return key;
        }
        public static void RemoveTrusted(string key)
        {
            // 兼容旧调用：修饰版用 key；官方版重载会按条目移除。
            if (Coop) CallStatic("Together.TrustList", "Set", key, null);
            else CallStatic("Together.TrustList", "Remove", key);
        }

        public static void RemoveTrusted(MpTrustEntry e)
        {
            if (e == null) return;
            if (Coop) { CallStatic("Together.TrustList", "Set", e.key, null); return; }
            CallStatic("Together.TrustList", "Remove", e.raw);
        }

        public static bool IsTrusted(MpPlayer p)
        {
            if (p == null) return false;
            try
            {
                if (Coop)
                {
                    object idObj = CallStatic("Together.TrustList", "IdFor", p.raw);
                    string key = Str(idObj);
                    if (key.Length == 0 && p.steamId != 0) key = "STEAM_" + p.steamId.ToString(CultureInfo.InvariantCulture);
                    IDictionary d = Static("Together.TrustList", "Entries") as IDictionary;
                    if (d == null || key.Length == 0 || !d.Contains(key)) return false;
                    return Str(d[key]) == "Trusted";
                }
                return Bool(CallStatic("Together.TrustList", "IsTrusted", p.steamId, p.name));
            }
            catch { return false; }
        }

        public static bool TrustPlayer(MpPlayer p)
        {
            if (p == null) return false;
            try
            {
                if (Coop)
                {
                    object idObj = CallStatic("Together.TrustList", "IdFor", p.raw);
                    string key = Str(idObj);
                    if (key.Length == 0 && p.steamId != 0) key = "STEAM_" + p.steamId.ToString(CultureInfo.InvariantCulture);
                    if (key.Length == 0) return false;
                    Type tl = T("Together.TrustLevel"); if (tl == null) return false;
                    object trusted = Enum.Parse(tl, "Trusted");
                    return Bool(CallStatic("Together.TrustList", "Set", key, trusted));
                }
                CallStatic("Together.TrustList", "AddOrUpdate", p.name, p.steamId, "");
                Log.Info("联机管理：信任玩家 " + p.name);
                return true;
            }
            catch (Exception e) { Log.Warn("信任玩家失败：" + e.Message); return false; }
        }

        public static bool UntrustPlayer(MpPlayer p)
        {
            if (p == null) return false;
            try
            {
                if (Coop)
                {
                    object idObj = CallStatic("Together.TrustList", "IdFor", p.raw);
                    string key = Str(idObj);
                    if (key.Length == 0 && p.steamId != 0) key = "STEAM_" + p.steamId.ToString(CultureInfo.InvariantCulture);
                    if (key.Length == 0) return false;
                    return Bool(CallStatic("Together.TrustList", "Set", key, null));
                }
                object entry = CallStatic("Together.TrustList", "Get", p.steamId, p.name);
                if (entry == null) return false;
                bool ok = Bool(CallStatic("Together.TrustList", "Remove", entry));
                if (ok) Log.Info("联机管理：取消信任 " + p.name);
                return ok;
            }
            catch (Exception e) { Log.Warn("取消信任失败：" + e.Message); return false; }
        }

        /// <summary>主机进入新手教程/沙盒时先确认本地角色，避免 Together 的 CharacterReadyGate 阻断。</summary>
        public static bool ChooseHostCharacter()
        {
            try
            {
                if (!Coop || !NetRunning || !NetServer) return false;
                if (LocalPlayerChosen) return true;
                Type t = T("Together.CharacterSelection");
                if (t == null) return false;
                int chr = 0;
                try { object local = Static("Together.CharacterSelection", "Local"); if (local != null) chr = Convert.ToInt32(local, CultureInfo.InvariantCulture); } catch { }
                MethodInfo choose = t.GetMethod("Choose", AllStatic, null, new Type[] { typeof(int) }, null);
                if (choose == null) return false;
                object r = choose.Invoke(null, new object[] { Mathf.Clamp(chr, 0, 2) });
                bool ok = !(r is bool) || (bool)r;
                if (ok) Log.Info("主机教程：已确认本地角色 " + Mathf.Clamp(chr, 0, 2));
                return ok;
            }
            catch (Exception e) { Log.Warn("主机教程确认角色失败：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); return false; }
        }

        /// <summary>修饰版主机直接进入原版教程/沙盒世界（绕过角色/准备门槛，等价于原版沙盒入口）。</summary>
        public static bool LoadHostTutorialWorld()
        {
            try
            {
                if (!Coop || !NetRunning || !NetServer) return false;
                ChooseHostCharacter();
                Type w = T("Together.WorldMP");
                if (w == null) return false;
                MethodInfo m = w.GetMethod("LoadVanillaTutorialWorld", AllStatic, null, new Type[] { typeof(bool) }, null);
                if (m == null) return false;
                m.Invoke(null, new object[] { true });
                Log.Info("主机教程：已直接加载沙盒/教程世界。");
                return true;
            }
            catch (Exception e) { Log.Warn("主机教程加载沙盒世界失败：" + (e.InnerException != null ? e.InnerException.Message : e.Message)); return false; }
        }

        public static bool CanManagePlayers
        {
            get
            {
                try
                {
                    if (!NetRunning || !NetServer) return false;
                    object can = CallStatic("Together.Con", "CanExecuteAdminCommands");
                    if (can is bool && (bool)can) return true;
                    // 主机拥有房间管理权（部分版本/配置下控制台管理员标志尚未同步）。
                    return NetServer && !Dedicated;
                }
                catch { return false; }
            }
        }

        public static bool KickPlayer(MpPlayer p)
        {
            if (p == null || p.local || p.playerId <= 0 || !CanManagePlayers) return false;
            try
            {
                CallStatic("Together.Con", "ExecuteCommandAdminNoLog", "kick id:" + p.playerId.ToString(CultureInfo.InvariantCulture));
                Log.Info("联机管理：踢出 " + p.name + "（id=" + p.playerId + "）");
                return true;
            }
            catch (Exception e) { Log.Warn("踢出玩家失败：" + e.Message); return false; }
        }

        public static bool BanPlayer(MpPlayer p)
        {
            if (p == null || p.local || p.playerId <= 0 || !CanManagePlayers) return false;
            try
            {
                CallStatic("Together.Con", "ExecuteCommandAdminNoLog", "ban id:" + p.playerId.ToString(CultureInfo.InvariantCulture));
                Log.Info("联机管理：封禁 " + p.name + "（id=" + p.playerId + "）");
                return true;
            }
            catch (Exception e) { Log.Warn("封禁玩家失败：" + e.Message); return false; }
        }

        public static List<MpBanEntry> GetBans()
        {
            List<MpBanEntry> list = new List<MpBanEntry>();
            IEnumerable entries = Static("Together.BanList", "Entries") as IEnumerable;
            if (entries == null) return list;
            foreach (object o in entries)
            {
                if (o == null) continue;
                MpBanEntry b = new MpBanEntry(); b.raw = o;
                b.name = Str(MemberOf(o, "name")); b.ip = Str(MemberOf(o, "ip"));
                b.reason = Str(MemberOf(o, "reason"));
                try { object so = MemberOf(o, "steamid"); if (so != null) b.steamId = Convert.ToUInt64(so, CultureInfo.InvariantCulture); } catch { }
                b.text = b.name + (b.ip.Length > 0 ? "  " + b.ip : "");
                list.Add(b);
            }
            return list;
        }
        public static void Unban(MpBanEntry b) { CallStatic("Together.BanList", "Remove", b.raw); }
    }
}
