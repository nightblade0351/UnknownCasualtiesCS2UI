using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UCCS2
{
    public class NexusModInfo
    {
        public int modId;
        public string name = "", summary = "", version = "", author = "", category = "";
        public string pictureUrl = "", thumbnailUrl = "", updated = "", created = "", nexusUrl = "";
        public long downloads, endorsements;
        public bool adult;
        public string description = "";
    }

    public class NexusFileInfo
    {
        public int fileId;
        public string name = "", version = "", fileName = "", category = "", uploaded = "";
        public long size;
    }

    public class StoreInstalledMod
    {
        public int modId;
        public string name = "", version = "", fileName = "", installedAt = "";
        public int fileId;
        public List<string> files = new List<string>();
    }

    public class StoreJobView
    {
        public int id;
        public string modName = "", fileName = "", stage = "";
        public float progress;
        public string error = "";
        public bool done, failed;
    }

    public class StoreListPage
    {
        public List<NexusModInfo> mods = new List<NexusModInfo>();
        public int total;
        public int offset;      // 下一次应请求的 offset（按接口原始条数计）
        public bool hasMore;
    }

    /// <summary>Nexus Mods 商城数据/下载/安装层（scavprototype = Casualties: Unknown 的 Nexus 游戏域）。
    /// API Key 来自 CSTCU 配置（Store.NexusApiKey）或环境变量 NEXUS_API_KEY；可用 Store.NexusApiBase 指向本地测试服务。
    /// 下载使用 4 个共享工作线程按 512KB 分块领取任务：任何空闲线程都会领取剩余分块（工作窃取式）。
    /// 安装仅支持 .zip（.7z/.rar 需手动解压）；免费 Nexus 账号可能无法通过 API 拿下载直链，可把 zip 放到
    /// BepInEx/config/CSTCU_store/downloads/ 后使用“本地安装”。</summary>
    public static class NexusStore
    {
        private static string B(string zh, string en) { return I18n.IsZh ? zh : en; }

        public const string DefaultApiBase = "https://api.nexusmods.com/v1";
        public const string DefaultGameDomain = "scavprototype";

        private static readonly object Gate = new object();
        private static readonly object NetGate = new object();
        private static StoreState _state;
        private static bool _stateLoaded;

        public class StoreState
        {
            public List<int> favorites = new List<int>();
            public List<NexusModInfo> favoriteMods = new List<NexusModInfo>();
            public List<StoreInstalledMod> installed = new List<StoreInstalledMod>();
            public List<NexusModInfo> latestMods = new List<NexusModInfo>();
        }

        private static string ConfigDir
        {
            get { try { return BepInEx.Paths.ConfigPath; } catch { return Path.Combine(Environment.CurrentDirectory, "BepInEx", "config"); } }
        }
        public static string StoreDir { get { return Path.Combine(ConfigDir, "CSTCU_store"); } }
        public static string DownloadsDir { get { return Path.Combine(StoreDir, "downloads"); } }
        public static string StagingDir { get { return Path.Combine(StoreDir, "staging"); } }
        public static string StatePath { get { return Path.Combine(ConfigDir, "CSTCU_store.json"); } }
        public static string GameDir
        {
            get
            {
                try { return Path.GetDirectoryName(Application.dataPath); }
                catch { return Environment.CurrentDirectory; }
            }
        }

        // ------------------------------------------------------------------ config
        public static string ApiBase
        {
            get
            {
                string v = "";
                try { if (Cs2UiPlugin.NexusApiBase != null) v = (Cs2UiPlugin.NexusApiBase.Value ?? "").Trim(); } catch { }
                if (v.Length == 0) v = DefaultApiBase;
                return v.TrimEnd('/');
            }
        }
        public static bool IsCustomApiBase
        {
            get { return ApiBase.IndexOf("api.nexusmods.com", StringComparison.OrdinalIgnoreCase) < 0; }
        }
        public static string GameDomain
        {
            get
            {
                string v = "";
                try { if (Cs2UiPlugin.NexusGameDomain != null) v = (Cs2UiPlugin.NexusGameDomain.Value ?? "").Trim(); } catch { }
                return v.Length > 0 ? v : DefaultGameDomain;
            }
        }
        public static string ApiKey
        {
            get
            {
                string v = "";
                try { if (Cs2UiPlugin.NexusApiKey != null) v = (Cs2UiPlugin.NexusApiKey.Value ?? "").Trim(); } catch { }
                if (v.Length == 0) { try { v = (Environment.GetEnvironmentVariable("NEXUS_API_KEY") ?? "").Trim(); } catch { } }
                return v;
            }
        }
        public static bool CanUseApi { get { return IsCustomApiBase || ApiKey.Length > 0; } }

        public static void EnsureDirs()
        {
            try { Directory.CreateDirectory(StoreDir); Directory.CreateDirectory(DownloadsDir); Directory.CreateDirectory(StagingDir); } catch { }
        }

        // ------------------------------------------------------------------ state
        private static void LoadState()
        {
            if (_stateLoaded) return;
            _stateLoaded = true;
            _state = null;
            try
            {
                if (File.Exists(StatePath)) _state = JsonConvert.DeserializeObject<StoreState>(File.ReadAllText(StatePath, Encoding.UTF8));
            }
            catch (Exception e) { Log.Warn("读取商城状态失败：" + e.Message); }
            if (_state == null) _state = new StoreState();
            if (_state.favorites == null) _state.favorites = new List<int>();
            if (_state.favoriteMods == null) _state.favoriteMods = new List<NexusModInfo>();
            if (_state.installed == null) _state.installed = new List<StoreInstalledMod>();
            if (_state.latestMods == null) _state.latestMods = new List<NexusModInfo>();
        }

        private static void SaveStateLocked()
        {
            try
            {
                EnsureDirs();
                File.WriteAllText(StatePath, JsonConvert.SerializeObject(_state, Formatting.Indented), Encoding.UTF8);
            }
            catch (Exception e) { Log.Warn("保存商城状态失败：" + e.Message); }
        }

        private static void RememberLatestLocked(NexusModInfo m, bool authoritative = false)
        {
            if (m == null || m.modId <= 0) return;
            for (int i = 0; i < _state.latestMods.Count; i++)
            {
                NexusModInfo ex = _state.latestMods[i];
                if (ex == null || ex.modId != m.modId) continue;
                bool replace = authoritative || ex.version.Length == 0 || CompareVersions(m.version, ex.version) > 0;
                if (replace)
                {
                    NexusModInfo merged = m;
                    long oldDownloads = ex.downloads, oldEndorsements = ex.endorsements;
                    if (!authoritative)
                    {
                        if (!string.IsNullOrEmpty(ex.description) && string.IsNullOrEmpty(merged.description)) merged.description = ex.description;
                        if (string.IsNullOrEmpty(merged.author)) merged.author = ex.author;
                        if (string.IsNullOrEmpty(merged.summary)) merged.summary = ex.summary;
                        if (string.IsNullOrEmpty(merged.category)) merged.category = ex.category;
                        if (string.IsNullOrEmpty(merged.updated)) merged.updated = ex.updated;
                        if (string.IsNullOrEmpty(merged.created)) merged.created = ex.created;
                    }
                    // v1 接口不返回 downloads；任何来源都不能用 0 覆盖已拿到的真实下载量。
                    if (merged.downloads <= 0) merged.downloads = oldDownloads;
                    if (merged.endorsements <= 0) merged.endorsements = oldEndorsements;
                    _state.latestMods[i] = merged;
                }
                else
                {
                    // 列表接口的版本可能比已缓存的最新版本旧（如热门列表滞后）：不降级版本，只补全/刷新非版本字段。
                    if (string.IsNullOrEmpty(ex.author) && !string.IsNullOrEmpty(m.author)) ex.author = m.author;
                    if (string.IsNullOrEmpty(ex.summary) && !string.IsNullOrEmpty(m.summary)) ex.summary = m.summary;
                    if (string.IsNullOrEmpty(ex.category) && !string.IsNullOrEmpty(m.category)) ex.category = m.category;
                    if (string.IsNullOrEmpty(ex.updated) && !string.IsNullOrEmpty(m.updated)) ex.updated = m.updated;
                    if (string.IsNullOrEmpty(ex.created) && !string.IsNullOrEmpty(m.created)) ex.created = m.created;
                    if (string.IsNullOrEmpty(ex.nexusUrl) && !string.IsNullOrEmpty(m.nexusUrl)) ex.nexusUrl = m.nexusUrl;
                    if (m.downloads > ex.downloads) ex.downloads = m.downloads;
                    if (m.endorsements > ex.endorsements) ex.endorsements = m.endorsements;
                }
                return;
            }
            _state.latestMods.Add(m);
        }

        public static void RememberLatest(NexusModInfo m)
        {
            lock (Gate) { LoadState(); RememberLatestLocked(m, true); SaveStateLocked(); }
        }

        public static void RememberLatestList(List<NexusModInfo> mods)
        {
            if (mods == null) return;
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < mods.Count; i++) RememberLatestLocked(mods[i], false);
                SaveStateLocked();
            }
        }

        public static bool IsFavorite(int modId)
        {
            lock (Gate) { LoadState(); return _state.favorites.Contains(modId); }
        }

        public static void ToggleFavorite(NexusModInfo mod)
        {
            if (mod == null) return;
            lock (Gate)
            {
                LoadState();
                if (_state.favorites.Contains(mod.modId))
                {
                    _state.favorites.Remove(mod.modId);
                    _state.favoriteMods.RemoveAll(delegate(NexusModInfo x) { return x != null && x.modId == mod.modId; });
                }
                else
                {
                    _state.favorites.Add(mod.modId);
                    _state.favoriteMods.RemoveAll(delegate(NexusModInfo x) { return x != null && x.modId == mod.modId; });
                    _state.favoriteMods.Add(mod);
                    RememberLatestLocked(mod);
                }
                SaveStateLocked();
            }
        }

        public static List<NexusModInfo> FavoriteMods()
        {
            lock (Gate)
            {
                LoadState();
                List<NexusModInfo> list = new List<NexusModInfo>(_state.favoriteMods);
                for (int i = 0; i < list.Count; i++)
                {
                    for (int k = 0; k < _state.latestMods.Count; k++)
                        if (_state.latestMods[k] != null && _state.latestMods[k].modId == list[i].modId)
                        { if (!string.IsNullOrEmpty(_state.latestMods[k].version)) list[i] = _state.latestMods[k]; break; }
                }
                return list;
            }
        }

        public static StoreInstalledMod InstalledFor(int modId)
        {
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < _state.installed.Count; i++)
                    if (_state.installed[i] != null && _state.installed[i].modId == modId) return _state.installed[i];
                return null;
            }
        }

        public static List<StoreInstalledMod> InstalledMods()
        {
            lock (Gate) { LoadState(); return new List<StoreInstalledMod>(_state.installed); }
        }

        public static NexusModInfo KnownMod(int modId)
        {
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < _state.latestMods.Count; i++)
                    if (_state.latestMods[i] != null && _state.latestMods[i].modId == modId) return _state.latestMods[i];
                return null;
            }
        }

        public static string InstalledVersion(int modId)
        {
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < _state.installed.Count; i++)
                    if (_state.installed[i] != null && _state.installed[i].modId == modId) return _state.installed[i].version ?? "";
                return "";
            }
        }

        public static bool VersionsEqual(string a, string b)
        {
            a = (a ?? "").Trim().TrimStart('v', 'V');
            b = (b ?? "").Trim().TrimStart('v', 'V');
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>版本比较：按数字段（1.13.0.0 &lt; 9.9.9）比较，非数字段/后缀用忽略大小写字符串比较。返回 &lt;0、0、&gt;0。</summary>
        public static int CompareVersions(string a, string b)
        {
            a = (a ?? "").Trim().TrimStart('v', 'V');
            b = (b ?? "").Trim().TrimStart('v', 'V');
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return 0;
            if (a.Length == 0) return b.Length == 0 ? 0 : -1;
            if (b.Length == 0) return 1;
            char[] seps = { '.', '-', '_', ' ' };
            string[] pa = a.Split(seps, StringSplitOptions.RemoveEmptyEntries);
            string[] pb = b.Split(seps, StringSplitOptions.RemoveEmptyEntries);
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                string xa = i < pa.Length ? pa[i] : "0";
                string xb = i < pb.Length ? pb[i] : "0";
                long la, lb;
                bool oka = long.TryParse(xa, out la);
                bool okb = long.TryParse(xb, out lb);
                if (oka && okb)
                {
                    if (la != lb) return la < lb ? -1 : 1;
                }
                else
                {
                    int c = string.Compare(xa, xb, StringComparison.OrdinalIgnoreCase);
                    if (c != 0) return c < 0 ? -1 : 1;
                }
            }
            return 0;
        }

        public static bool UpdateAvailable(NexusModInfo mod)
        {
            if (mod == null) return false;
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < _state.installed.Count; i++)
                {
                    StoreInstalledMod ins = _state.installed[i];
                    if (ins != null && ins.modId == mod.modId) return mod.version.Length > 0 && CompareVersions(mod.version, ins.version) > 0;
                }
            }
            return false;
        }

        /// <summary>某 Nexus 模组当前已安装的版本：优先商城安装记录，其次按名称匹配已加载的 BepInEx 插件（手动安装的模组也能识别更新）。</summary>
        public static string InstalledVersionForMod(NexusModInfo mod)
        {
            if (mod == null) return "";
            StoreInstalledMod ins = InstalledFor(mod.modId);
            if (ins != null) return ins.version ?? "";
            string nn = NormName(mod.name);
            if (nn.Length >= 4)
            {
                try
                {
                    List<ModEntry> mods = GameBridge.LoadedMods();
                    for (int i = 0; i < mods.Count; i++)
                    {
                        ModEntry me = mods[i];
                        if (me == null) continue;
                        if (NamesMatch(nn, NormName(me.name))) return me.version ?? "";
                    }
                }
                catch { }
            }
            return "";
        }

        /// <summary>商城列表/详情用：已安装（含手动安装）且与 Nexus 最新版本不同 → 显示更新按钮。</summary>
        public static bool StoreNeedsUpdate(NexusModInfo mod)
        {
            if (mod == null || string.IsNullOrEmpty(mod.version)) return false;
            if (UpdateAvailable(mod)) return true;
            string cur = InstalledVersionForMod(mod);
            return cur.Length > 0 && CompareVersions(mod.version, cur) > 0;
        }

        private static string NormName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.ToLowerInvariant().Replace("casualties: unknown", "").Replace("casualties unknown", "");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c > 127) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>插件名与 Nexus 模组名匹配：完全相同（≥4 字符）或较短名≥8 且包含关系；避免 "CSTCU" 命中 "CSTCU Store Test Mod" 这类误报。</summary>
        private static bool NamesMatch(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            if (a == b) return a.Length >= 4;
            int min = Math.Min(a.Length, b.Length);
            if (min < 8) return false;
            return a.Contains(b) || b.Contains(a);
        }

        private static string RelToGame(string full)
        {
            try
            {
                string g = Path.GetFullPath(GameDir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                string f = Path.GetFullPath(full);
                if (f.StartsWith(g, StringComparison.OrdinalIgnoreCase)) f = f.Substring(g.Length);
                return f.Replace('\\', '/').ToLowerInvariant();
            }
            catch { return (full ?? "").Replace('\\', '/').ToLowerInvariant(); }
        }

        /// <summary>已加载的 BepInEx 插件对应哪个商城模组（优先安装文件路径，其次名称匹配）。</summary>
        public static StoreInstalledMod FindInstalledForPlugin(ModEntry m)
        {
            if (m == null) return null;
            string loc = RelToGame(m.location ?? "");
            string nn = NormName(m.name);
            lock (Gate)
            {
                LoadState();
                for (int i = 0; i < _state.installed.Count; i++)
                {
                    StoreInstalledMod ins = _state.installed[i];
                    if (ins == null) continue;
                    if (ins.files != null)
                        for (int k = 0; k < ins.files.Count; k++)
                            if (loc.Length > 0 && !string.IsNullOrEmpty(ins.files[k]) && string.Equals(RelToGame(ins.files[k]), loc, StringComparison.OrdinalIgnoreCase)) return ins;
                }
                if (nn.Length >= 4)
                {
                    for (int i = 0; i < _state.installed.Count; i++)
                    {
                        StoreInstalledMod ins = _state.installed[i];
                        if (ins == null) continue;
                        string ni = NormName(ins.name);
                        if (NamesMatch(nn, ni)) return ins;
                    }
                }
            }
            return null;
        }

        /// <summary>模组列表里的某个已加载插件是否有 Nexus 更新；返回最新 Nexus 模组信息。
        /// 1) 优先用安装记录（路径/名称匹配）对应的最新版本；2) 手动安装的模组按名称匹配已缓存的最新 Nexus 模组。</summary>
        public static NexusModInfo UpdateForLoadedMod(ModEntry m)
        {
            if (m == null) return null;
            lock (Gate)
            {
                LoadState();
                StoreInstalledMod ins = FindInstalledForPlugin(m);
                if (ins != null)
                {
                    NexusModInfo latest = null;
                    for (int i = 0; i < _state.latestMods.Count; i++)
                        if (_state.latestMods[i] != null && _state.latestMods[i].modId == ins.modId) { latest = _state.latestMods[i]; break; }
                    if (latest != null && latest.version.Length > 0 && CompareVersions(latest.version, ins.version) > 0) return latest;
                }
                string nn = NormName(m.name);
                if (nn.Length >= 5)
                {
                    for (int i = 0; i < _state.latestMods.Count; i++)
                    {
                        NexusModInfo latest = _state.latestMods[i];
                        if (latest == null || string.IsNullOrEmpty(latest.version)) continue;
                        string nv = NormName(latest.name);
                        if (NamesMatch(nn, nv))
                        {
                            if (CompareVersions(latest.version, m.version) > 0) return latest;
                        }
                    }
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ HTTP / API
        private static void InitTls()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            try { ServicePointManager.DefaultConnectionLimit = Math.Max(16, ServicePointManager.DefaultConnectionLimit); } catch { }
        }

        private class ApiException : Exception
        {
            public int status;
            public ApiException(int status, string msg) : base(msg) { this.status = status; }
        }

        private static string FriendlyHttpError(int status, string body)
        {
            if (status == 401) return B("Nexus API Key 缺失或无效（401）。在商城「API 设置」里填写（https://www.nexusmods.com/users/myaccount?tab=api）。", "Nexus API Key missing or invalid (401). Enter it in Store → API Settings (https://www.nexusmods.com/users/myaccount?tab=api).");
            if (status == 403) return B("Nexus 拒绝访问（403）。", "Nexus access denied (403).");
            if (status == 429) return B("Nexus API 请求过于频繁（429），稍后再试。", "Nexus API rate limited (429); try again later.");
            string detail = "";
            try
            {
                JObject o = JObject.Parse(body);
                if (o["message"] != null) detail = o["message"].ToString();
                else if (o["error"] != null) detail = o["error"].ToString();
            }
            catch { }
            if (detail.Length == 0) detail = (body ?? "").Trim();
            if (detail.Length > 180) detail = detail.Substring(0, 180);
            return B("Nexus API 请求失败（", "Nexus API request failed (") + status + ")" + (detail.Length > 0 ? (I18n.IsZh ? "：" : ": ") + detail : "");
        }

        private static string HttpGet(string pathOrUrl, bool api)
        {
            InitTls();
            string url = pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? pathOrUrl : (ApiBase + pathOrUrl);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "CSTCU/0.2.2";
            req.Accept = "application/json";
            req.Timeout = 25000;
            req.ReadWriteTimeout = 25000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            try { req.Headers["Application-Name"] = "CSTCU"; req.Headers["Application-Version"] = "0.2.2"; } catch { }
            if (api)
            {
                string key = ApiKey;
                if (key.Length > 0) req.Headers["apikey"] = key;
            }
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch (WebException we)
            {
                HttpWebResponse resp = we.Response as HttpWebResponse;
                if (resp != null)
                {
                    string body = "";
                    try { using (Stream s = resp.GetResponseStream()) using (StreamReader r = new StreamReader(s, Encoding.UTF8)) body = r.ReadToEnd(); } catch { }
                    throw new ApiException((int)resp.StatusCode, FriendlyHttpError((int)resp.StatusCode, body));
                }
                throw new ApiException(0, B("网络请求失败：", "Network request failed: ") + we.Message);
            }
        }

        private static long ToLong(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return 0;
            try { return t.Value<long>(); } catch { }
            try { return (long)t.Value<double>(); } catch { }
            return 0;
        }

        private static string ToStr(JToken t) { return t == null || t.Type == JTokenType.Null ? "" : t.ToString().Trim(); }

        private static NexusModInfo MapMod(JObject o)
        {
            NexusModInfo m = new NexusModInfo();
            m.modId = (int)ToLong(o["mod_id"]);
            m.name = ToStr(o["name"]);
            m.summary = ToStr(o["summary"]);
            m.version = ToStr(o["version"]);
            m.author = ToStr(o["author"]);
            m.category = ToStr(o["category_name"]);
            m.pictureUrl = ToStr(o["picture_url"]);
            m.thumbnailUrl = ToStr(o["thumbnail_url"]);
            m.updated = ToStr(o["updated_time"]);
            m.created = ToStr(o["created_time"]);
            m.downloads = ToLong(o["downloads"]);
            m.endorsements = ToLong(o["endorsement_count"]);
            if (m.endorsements == 0) m.endorsements = ToLong(o["endorsements"]);
            m.adult = ToStr(o["adult_content"]).Equals("true", StringComparison.OrdinalIgnoreCase);
            m.description = ToStr(o["description"]);
            m.nexusUrl = "https://www.nexusmods.com/" + GameDomain + "/mods/" + m.modId;
            return m;
        }

        public static string ModPageUrl(int modId)
        {
            return "https://www.nexusmods.com/" + GameDomain + "/mods/" + modId;
        }

        public static List<NexusModInfo> FetchList(string kind)
        {
            if (!CanUseApi) throw new ApiException(401, B("尚未设置 Nexus API Key。", "Nexus API Key is not set."));
            string ep = kind == "latest" ? "latest_added" : "trending";
            string json = HttpGet("/games/" + Uri.EscapeDataString(GameDomain) + "/mods/" + ep + ".json", true);
            JArray arr = JArray.Parse(json);
            List<NexusModInfo> list = new List<NexusModInfo>();
            for (int i = 0; i < arr.Count; i++)
            {
                JObject o = arr[i] as JObject;
                if (o == null) continue;
                NexusModInfo m = MapMod(o);
                if (m.modId > 0 && m.name.Length > 0) list.Add(m);
            }
            RememberLatestList(list);
            return list;
        }

        /// <summary>官方 Nexus v2 GraphQL 分页列表（v1 的 latest/trending 每页固定 10 条且不能翻页）。
        /// 自定义 API 基址（本地 mock）与 v1 回退：只返回一页，避免重复追加。</summary>
        public static StoreListPage FetchListPage(string kind, int offset, int count, string search = null)
        {
            if (!CanUseApi) throw new ApiException(401, B("尚未设置 Nexus API Key。", "Nexus API Key is not set."));
            if (IsCustomApiBase)
            {
                if (search != null) throw new ApiException(0, B("当前自定义接口不支持搜索 / Search requires Nexus v2", "Search requires Nexus v2"));
                StoreListPage demo = new StoreListPage();
                List<NexusModInfo> l = FetchList(kind);
                demo.mods.AddRange(l); demo.total = l.Count; demo.offset = offset + l.Count; demo.hasMore = false;
                return demo;
            }
            Exception last = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    lock (NetGate)
                    {
                    string sort = search != null ? "relevance" : (kind == "latest" ? "createdAt" : "downloads");
                    string filter = "gameDomainName: [{value: " + JsonConvert.SerializeObject(GameDomain) + "}]";
                    if (search != null) filter += ", name: [{value: " + JsonConvert.SerializeObject(search) + ", op: WILDCARD}], op: AND";
                    string q = "{ mods(filter: {" + filter + "}, sort: [{" + sort + ": {direction: DESC}}], count: " + count + ", offset: " + offset + ") { totalCount nodes { modId name summary version author downloads endorsements createdAt updatedAt adultContent thumbnailUrl pictureUrl category } } }";
                    string json = HttpPostJson("https://api.nexusmods.com/v2/graphql", JsonConvert.SerializeObject(new { query = q }), true);
                    JObject root = JObject.Parse(json);
                    JArray errs = root["errors"] as JArray;
                    if (errs != null && errs.Count > 0) throw new ApiException(0, B("Nexus 列表查询失败：", "Nexus list query failed: ") + ToStr(errs[0]["message"]));
                    JObject data = root["data"] as JObject;
                    JObject modsObj = data != null ? data["mods"] as JObject : null;
                    if (modsObj == null) throw new ApiException(0, B("Nexus 列表无数据。", "Nexus returned no list data."));
                    JArray nodes = modsObj["nodes"] as JArray;
                    StoreListPage page = new StoreListPage();
                    int raw = 0;
                    if (nodes != null)
                    {
                        raw = nodes.Count;
                        for (int i = 0; i < nodes.Count; i++)
                        {
                            JObject n = nodes[i] as JObject;
                            if (n == null) continue;
                            NexusModInfo m = MapGraphqlMod(n);
                            // viewUploaderHidden 会隐藏未公开模组；再兜底过滤空标题，避免列表出现只有作者/版本的空白行。
                            if (m.modId > 0 && m.name.Length > 0) page.mods.Add(m);
                        }
                    }
                    page.total = (int)ToLong(modsObj["totalCount"]);
                    page.offset = offset + raw;
                    page.hasMore = raw > 0 && page.offset < page.total;
                    RememberLatestList(page.mods);
                    return page;
                    }
                }
                catch (ApiException ae)
                {
                    last = ae;
                    if (ae.status == 401 || ae.status == 403) throw;
                }
                catch (Exception e) { last = e; }
                if (attempt < 2)
                {
                    try { Thread.Sleep(350 * (attempt + 1)); } catch { }
                }
            }
            Log.Warn("GraphQL 列表失败：" + (last != null ? last.Message : "unknown"));
            throw new ApiException(0, B("Nexus 列表加载失败，请点击重试。", "Could not load the Nexus list; please retry."));
        }

        private static NexusModInfo MapGraphqlMod(JObject n)
        {
            NexusModInfo m = new NexusModInfo();
            m.modId = (int)ToLong(n["modId"]);
            m.name = ToStr(n["name"]);
            m.summary = ToStr(n["summary"]);
            m.version = ToStr(n["version"]);
            m.author = ToStr(n["author"]);
            m.category = ToStr(n["category"]);
            m.updated = ToStr(n["updatedAt"]);
            m.created = ToStr(n["createdAt"]);
            m.downloads = ToLong(n["downloads"]);
            m.endorsements = ToLong(n["endorsements"]);
            try { m.adult = n["adultContent"] != null && n["adultContent"].Type == JTokenType.Boolean && (bool)n["adultContent"]; } catch { }
            m.thumbnailUrl = ToStr(n["thumbnailUrl"]);
            m.pictureUrl = ToStr(n["pictureUrl"]);
            m.nexusUrl = ModPageUrl(m.modId);
            return m;
        }

        private static string HttpPostJson(string url, string body, bool api)
        {
            InitTls();
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.UserAgent = "CSTCU/0.2.2";
            req.Accept = "application/json";
            req.ContentType = "application/json";
            req.Timeout = 25000;
            req.ReadWriteTimeout = 25000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            try { req.Headers["Application-Name"] = "CSTCU"; req.Headers["Application-Version"] = "0.2.2"; } catch { }
            if (api)
            {
                string key = ApiKey;
                if (key.Length > 0) req.Headers["apikey"] = key;
            }
            byte[] data = Encoding.UTF8.GetBytes(body ?? "{}");
            req.ContentLength = data.Length;
            try
            {
                using (Stream rs = req.GetRequestStream()) rs.Write(data, 0, data.Length);
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch (WebException we)
            {
                HttpWebResponse resp = we.Response as HttpWebResponse;
                if (resp != null)
                {
                    string errBody = "";
                    try { using (Stream s = resp.GetResponseStream()) using (StreamReader r = new StreamReader(s, Encoding.UTF8)) errBody = r.ReadToEnd(); } catch { }
                    throw new ApiException((int)resp.StatusCode, FriendlyHttpError((int)resp.StatusCode, errBody));
                }
                throw new ApiException(0, B("网络请求失败：", "Network request failed: ") + we.Message);
            }
        }

        public static NexusModInfo FetchDetail(int modId, out List<NexusFileInfo> files)
        {
            files = new List<NexusFileInfo>();
            if (!CanUseApi) throw new ApiException(401, B("尚未设置 Nexus API Key。", "Nexus API Key is not set."));
            string json = HttpGet("/games/" + Uri.EscapeDataString(GameDomain) + "/mods/" + modId + ".json", true);
            JObject o = JObject.Parse(json);
            NexusModInfo m = MapMod(o);
            if (m.modId <= 0) m.modId = modId;
            try
            {
                string fj = HttpGet("/games/" + Uri.EscapeDataString(GameDomain) + "/mods/" + modId + "/files.json", true);
                JObject fo = JObject.Parse(fj);
                JArray arr = fo["files"] as JArray;
                if (arr != null)
                {
                    for (int i = 0; i < arr.Count; i++)
                    {
                        JObject f = arr[i] as JObject;
                        if (f == null) continue;
                        NexusFileInfo fi = new NexusFileInfo();
                        fi.fileId = (int)ToLong(f["file_id"]);
                        fi.name = ToStr(f["name"]);
                        fi.version = ToStr(f["version"]);
                        fi.fileName = ToStr(f["file_name"]);
                        fi.category = ToStr(f["category_name"]);
                        fi.size = ToLong(f["size"]);
                        fi.uploaded = ToStr(f["uploaded_time"]);
                        if (fi.fileId > 0) files.Add(fi);
                    }
                }
            }
            catch (ApiException) { throw; }
            catch (Exception e) { Log.Warn("读取模组文件列表失败：" + e.Message); }
            // 主文件优先（MAIN），再按上传时间倒序
            files.Sort(delegate(NexusFileInfo a, NexusFileInfo b)
            {
                bool am = (a.category ?? "").IndexOf("MAIN", StringComparison.OrdinalIgnoreCase) >= 0;
                bool bm = (b.category ?? "").IndexOf("MAIN", StringComparison.OrdinalIgnoreCase) >= 0;
                if (am != bm) return am ? -1 : 1;
                return string.Compare(b.uploaded, a.uploaded, StringComparison.Ordinal);
            });
            RememberLatest(m);
            return m;
        }

        public static string GetDownloadLink(int modId, int fileId)
        {
            string json = HttpGet("/games/" + Uri.EscapeDataString(GameDomain) + "/mods/" + modId + "/files/" + fileId + "/download_link.json", true);
            JArray arr = JArray.Parse(json);
            for (int i = 0; i < arr.Count; i++)
            {
                JObject o = arr[i] as JObject;
                if (o == null) continue;
                string u = ToStr(o["URI"]);
                if (u.Length > 0) return u;
            }
            throw new ApiException(0, B("Nexus 未返回下载直链（可能需在网页确认下载，或账号权限不足）。", "Nexus did not return a direct download link (confirm on the website or check account permissions)."));
        }

        // ------------------------------------------------------------------ install helpers
        private static string SafeName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "mod";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length && sb.Length < 40; i++)
            {
                char c = s[i];
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            }
            return sb.Length == 0 ? "mod" : sb.ToString();
        }

        private static void CopyDir(string src, string dst, string baseDst, List<string> relFiles)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                string target = Path.Combine(dst, Path.GetFileName(f));
                File.Copy(f, target, true);
                if (relFiles != null) relFiles.Add(RelToGame(target));
            }
            foreach (string d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)), baseDst, relFiles);
        }

        private static string FindBepInExRoot(string dir)
        {
            if (Directory.Exists(Path.Combine(dir, "BepInEx"))) return dir;
            if (Directory.Exists(Path.Combine(dir, "plugins"))) return dir;
            string[] dirs = Directory.GetDirectories(dir);
            if (dirs.Length == 1)
            {
                string sub = dirs[0];
                if (Directory.Exists(Path.Combine(sub, "BepInEx")) || Directory.Exists(Path.Combine(sub, "plugins"))) return sub;
            }
            return null;
        }

        private static List<string> InstallExtractedArchive(NexusModInfo mod, string archivePath, out string layoutNote)
        {
            layoutNote = "";
            List<string> relFiles = new List<string>();
            string ext = (Path.GetExtension(archivePath) ?? "").ToLowerInvariant();
            if (ext != ".zip") throw new Exception(B("当前仅支持 .zip 自动安装；", "Automatic install supports .zip only; ") + ext + B(" 需用 7-Zip 手动解压到游戏目录，或本地安装（zip）。", " must be extracted manually with 7-Zip or installed locally as a zip."));
            string stage = Path.Combine(StagingDir, SafeName(mod.name) + "_" + DateTime.Now.Ticks);
            try
            {
                Directory.CreateDirectory(stage);
                ZipFile.ExtractToDirectory(archivePath, stage);
            }
            catch (Exception e) { throw new Exception(B("解压失败：", "Extraction failed: ") + e.Message); }
            try
            {
                string root = FindBepInExRoot(stage);
                string game = GameDir;
                string plugins = Path.Combine(game, "BepInEx", "plugins");
                if (root != null)
                {
                    string bep = Path.Combine(root, "BepInEx");
                    if (Directory.Exists(bep))
                    {
                        CopyDir(bep, Path.Combine(game, "BepInEx"), game, relFiles);
                        layoutNote = B("按 BepInEx 目录结构安装", "Installed using BepInEx layout");
                    }
                    else
                    {
                        CopyDir(Path.Combine(root, "plugins"), plugins, game, relFiles);
                        layoutNote = B("按 plugins 目录安装", "Installed using plugins layout");
                    }
                }
                else
                {
                    // 无标准结构：放进 BepInEx/plugins/<模组名>/，保留内部结构
                    string target = Path.Combine(plugins, SafeName(mod.name));
                    CopyDir(stage, target, game, relFiles);
                    layoutNote = B("安装到 BepInEx/plugins/", "Installed to BepInEx/plugins/") + SafeName(mod.name) + "/";
                }
                if (relFiles.Count == 0) throw new Exception(B("压缩包内没有可安装的文件。", "No installable files in the archive."));
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
            }
            return relFiles;
        }

        private static void RecordInstalled(NexusModInfo mod, NexusFileInfo file, string archivePath, out string note)
        {
            List<string> rel = InstallExtractedArchive(mod, archivePath, out note);
            lock (Gate)
            {
                LoadState();
                StoreInstalledMod ins = null;
                for (int i = 0; i < _state.installed.Count; i++)
                    if (_state.installed[i] != null && _state.installed[i].modId == mod.modId) { ins = _state.installed[i]; break; }
                if (ins == null) { ins = new StoreInstalledMod(); _state.installed.Add(ins); }
                ins.modId = mod.modId;
                ins.name = mod.name;
                ins.version = mod.version ?? "";
                ins.fileId = file != null ? file.fileId : 0;
                ins.fileName = file != null ? file.fileName : Path.GetFileName(archivePath);
                ins.installedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                ins.files = rel;
                RememberLatestLocked(mod, true);
                SaveStateLocked();
            }
            Log.Info("商城：已安装 " + mod.name + " v" + mod.version + "（" + note + "，" + rel.Count + " 个文件）；重启游戏后插件生效。");
        }

        // ------------------------------------------------------------------ 4-thread download manager
        private class Chunk
        {
            public int index;
            public long start, end;
            public bool claimed, done;
            public string partPath;
        }

        private class Job
        {
            public int id;
            public NexusModInfo mod;
            public NexusFileInfo file;
            public string url = "", error = "", stage = "";
            public long total, downloaded;
            public List<Chunk> chunks = new List<Chunk>();
            public int nextChunk, doneChunks;
            public bool ready, failed, done, finalizing, local;
            public string archivePath = "";
            public DateTime created;
            public float progress
            {
                get
                {
                    if (done) return 1f;
                    if (total > 0) return Mathf.Clamp01((float)downloaded / (float)total);
                    return 0f;
                }
            }
        }

        private static readonly List<Job> Jobs = new List<Job>();
        private static int _nextJobId = 1;
        private static Thread[] _workers;
        private const int WorkerCount = 4;
        private const long ChunkSize = 512 * 1024;

        private static void EnsureWorkers()
        {
            lock (Gate)
            {
                if (_workers != null) return;
                _workers = new Thread[WorkerCount];
                for (int i = 0; i < WorkerCount; i++)
                {
                    _workers[i] = new Thread(WorkerLoop);
                    _workers[i].IsBackground = true;
                    _workers[i].Name = "CSTCU-StoreDL-" + i;
                    _workers[i].Start();
                }
            }
        }

        private static void WorkerLoop()
        {
            while (true)
            {
                Job job = null;
                Chunk chunk = null;
                lock (Gate)
                {
                    int wait = 0;
                    while (true)
                    {
                        int active = 0;
                        for (int i = 0; i < Jobs.Count; i++)
                        {
                            Job j = Jobs[i];
                            if (j == null || j.failed || j.done || j.finalizing) continue;
                            active++;
                            if (!j.ready) continue;
                            while (j.nextChunk < j.chunks.Count)
                            {
                                Chunk c = j.chunks[j.nextChunk++];
                                if (c == null || c.claimed || c.done) continue;
                                c.claimed = true;
                                chunk = c; job = j;
                                break;
                            }
                            if (chunk != null) break;
                        }
                        if (chunk != null || active == 0)
                        {
                            if (chunk == null) Monitor.Wait(Gate, 800);
                            break;
                        }
                        // 有活跃任务但分块都已被领取：等其它线程完成后继续窃取剩余分块
                        Monitor.Wait(Gate, 150);
                    }
                }
                if (chunk == null) continue;
                DownloadChunk(job, chunk);
            }
        }

        private static void DownloadChunk(Job job, Chunk c)
        {
            string part = Path.Combine(DownloadsDir, "part_" + job.id + "_" + c.index + ".tmp");
            c.partPath = part;
            bool ok = false;
            try
            {
                InitTls();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(job.url);
                req.Method = "GET";
                req.UserAgent = "CSTCU/0.2.2";
                req.Timeout = 60000;
                req.ReadWriteTimeout = 60000;
                req.AllowAutoRedirect = true;
                bool ranged = c.end >= c.start;
                if (ranged) req.AddRange(c.start, c.end);
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (FileStream fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    if (ranged && resp.StatusCode != HttpStatusCode.PartialContent && c.start > 0)
                        throw new Exception(B("服务器未按 Range 返回分块（HTTP ", "Server did not return a chunk for Range (HTTP ") + (int)resp.StatusCode + ")");
                    byte[] buf = new byte[65536];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) { fs.Write(buf, 0, n); lock (Gate) { job.downloaded += n; } }
                }
                ok = true;
            }
            catch (Exception e)
            {
                lock (Gate) { job.failed = true; job.error = e.Message; job.stage = B("下载", "Download"); }
                Log.Warn("商城下载分块失败：" + job.mod.name + " " + e.Message);
            }
            bool finalize = false;
            lock (Gate)
            {
                c.done = true;
                if (ok && !job.failed)
                {
                    job.doneChunks++;
                    if (job.doneChunks >= job.chunks.Count && !job.finalizing)
                    {
                        job.finalizing = true;
                        finalize = true;
                    }
                }
                Monitor.PulseAll(Gate);
            }
            if (finalize) FinalizeJob(job);
        }

        private static void FinalizeJob(Job job)
        {
            try
            {
                lock (Gate) { job.stage = B("合并文件", "Merging"); }
                EnsureDirs();
                string safeFile = SafeName(string.IsNullOrEmpty(job.file.fileName) ? job.mod.name : job.file.fileName);
                if (!safeFile.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) safeFile += ".zip";
                string archive = Path.Combine(DownloadsDir, job.mod.modId + "_" + job.file.fileId + "_" + safeFile);
                using (FileStream outFs = new FileStream(archive, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    for (int i = 0; i < job.chunks.Count; i++)
                    {
                        string part = job.chunks[i].partPath;
                        if (string.IsNullOrEmpty(part) || !File.Exists(part)) throw new Exception(B("分块文件缺失：", "Missing chunk file: ") + i);
                        using (FileStream fs = new FileStream(part, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            byte[] buf = new byte[131072];
                            int n;
                            while ((n = fs.Read(buf, 0, buf.Length)) > 0) outFs.Write(buf, 0, n);
                        }
                    }
                }
                for (int i = 0; i < job.chunks.Count; i++)
                {
                    try { if (!string.IsNullOrEmpty(job.chunks[i].partPath)) File.Delete(job.chunks[i].partPath); } catch { }
                }
                lock (Gate) { job.stage = B("安装中", "Installing"); job.archivePath = archive; }
                string note;
                RecordInstalled(job.mod, job.file, archive, out note);
                lock (Gate) { job.done = true; job.stage = B("重启后生效", "Restart to apply"); }
                Log.Info("商城：下载并安装完成 " + job.mod.name + " v" + job.mod.version);
            }
            catch (Exception e)
            {
                lock (Gate) { job.failed = true; job.error = e.Message; job.stage = B("安装", "Install"); }
                Log.Warn("商城安装失败：" + job.mod.name + "：" + e.Message);
            }
        }

        private static string GuessPartFileName(Job job)
        {
            return "download_" + job.id;
        }

        public static bool EnqueueInstall(NexusModInfo mod, NexusFileInfo file)
        {
            if (mod == null || file == null) return false;
            EnsureDirs();
            EnsureWorkers();
            Job job = new Job();
            lock (Gate)
            {
                for (int i = 0; i < Jobs.Count; i++)
                {
                    Job j = Jobs[i];
                    if (j != null && !j.failed && !j.done && j.mod != null && j.file != null && j.mod.modId == mod.modId && j.file.fileId == file.fileId) return false;
                }
                job.id = _nextJobId++;
                job.mod = mod; job.file = file;
                job.stage = B("解析下载链接", "Resolving download link");
                job.created = DateTime.Now;
                Jobs.Add(job);
                if (Jobs.Count > 8) Jobs.RemoveAll(delegate(Job x) { return x == null || x.done || x.failed; });
                Monitor.PulseAll(Gate);
            }
            Thread t = new Thread(delegate()
            {
                try
                {
                    string url = GetDownloadLink(mod.modId, file.fileId);
                    long total = file.size;
                    if (total <= 0) total = ProbeContentLength(url);
                    List<Chunk> chunks = new List<Chunk>();
                    if (total > 0)
                    {
                        long chunk = ChunkSize;
                        int count = (int)((total + chunk - 1) / chunk);
                        if (count > 2048) { chunk = (total + 2047) / 2048; count = (int)((total + chunk - 1) / chunk); }
                        for (int i = 0; i < count; i++)
                        {
                            Chunk c = new Chunk();
                            c.index = i; c.start = (long)i * chunk; c.end = Math.Min(total - 1, c.start + chunk - 1);
                            chunks.Add(c);
                        }
                    }
                    else
                    {
                        Chunk c = new Chunk(); c.index = 0; c.start = 0; c.end = -1; chunks.Add(c);
                    }
                    lock (Gate)
                    {
                        if (job.failed) return;
                        job.url = url; job.total = total; job.chunks = chunks; job.ready = true; job.stage = B("下载中", "Downloading");
                        Monitor.PulseAll(Gate);
                    }
                    Log.Info("商城：开始下载 " + mod.name + " v" + mod.version + "（" + (total > 0 ? (total / 1024 / 1024 + " MB") : "未知大小") + "，分块 " + chunks.Count + "，4 线程共享领取）");
                }
                catch (Exception e)
                {
                    lock (Gate) { job.failed = true; job.error = e.Message; job.stage = B("获取下载链接", "Getting download link"); }
                    Log.Warn("商城获取下载链接失败：" + mod.name + "：" + e.Message);
                }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreResolve"; t.Start();
            return true;
        }

        private static long ProbeContentLength(string url)
        {
            try
            {
                InitTls();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "HEAD"; req.UserAgent = "CSTCU/0.2.2"; req.Timeout = 20000; req.AllowAutoRedirect = true;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) return resp.ContentLength > 0 ? resp.ContentLength : 0;
            }
            catch { return 0; }
        }

        /// <summary>免费账号/手动下载：从 BepInEx/config/CSTCU_store/downloads/ 里找 zip 并安装。</summary>
        public static bool EnqueueLocalInstall(NexusModInfo mod, NexusFileInfo file, out string message)
        {
            message = "";
            if (mod == null) { message = B("缺少模组信息。", "Mod info is missing."); return false; }
            EnsureDirs(); EnsureWorkers();
            string archive = null;
            try
            {
                string[] zips = Directory.GetFiles(DownloadsDir, "*.zip");
                string prefer = file != null ? SafeName(file.fileName) : "";
                for (int i = 0; i < zips.Length; i++)
                {
                    string fn = Path.GetFileName(zips[i]).ToLowerInvariant();
                    if (prefer.Length > 0 && fn.Contains(prefer.ToLowerInvariant())) { archive = zips[i]; break; }
                    if (fn.Contains(mod.modId.ToString())) { archive = zips[i]; break; }
                }
                if (archive == null && zips.Length == 1) archive = zips[0];
            }
            catch { }
            if (archive == null)
            {
                message = B("未在 " + DownloadsDir + " 找到对应 zip；把浏览器下载的 zip 放到这里，再点本地安装。", "No matching zip found in " + DownloadsDir + "; put the browser-downloaded zip there, then click Local install.");
                return false;
            }
            NexusFileInfo f = file ?? new NexusFileInfo();
            if (f.fileId <= 0) f.fileId = 0;
            if (string.IsNullOrEmpty(f.fileName)) f.fileName = Path.GetFileName(archive);
            Job job = new Job();
            lock (Gate)
            {
                job.id = _nextJobId++; job.mod = mod; job.file = f; job.stage = B("安装中", "Installing"); job.ready = true; job.local = true; job.archivePath = archive; job.created = DateTime.Now;
                Jobs.Add(job);
                Monitor.PulseAll(Gate);
            }
            string arc = archive;
            Thread t = new Thread(delegate()
            {
                try
                {
                    string note;
                    RecordInstalled(mod, f, arc, out note);
                    lock (Gate) { job.done = true; job.stage = B("重启后生效", "Restart to apply"); }
                }
                catch (Exception e)
                {
                    lock (Gate) { job.failed = true; job.error = e.Message; job.stage = B("安装", "Install"); }
                    Log.Warn("商城本地安装失败：" + e.Message);
                }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreLocalInstall"; t.Start();
            message = B("开始本地安装：", "Starting local install: ") + Path.GetFileName(archive);
            return true;
        }

        public static List<StoreJobView> JobViews()
        {
            List<StoreJobView> list = new List<StoreJobView>();
            lock (Gate)
            {
                for (int i = 0; i < Jobs.Count; i++)
                {
                    Job j = Jobs[i];
                    if (j == null) continue;
                    StoreJobView v = new StoreJobView();
                    v.id = j.id;
                    v.modName = j.mod != null ? j.mod.name : "";
                    v.fileName = j.file != null ? j.file.fileName : "";
                    v.stage = j.stage ?? "";
                    v.error = j.error ?? "";
                    v.done = j.done;
                    v.failed = j.failed;
                    if (j.done) v.progress = 1f;
                    else if (j.total > 0) v.progress = Mathf.Clamp01((float)j.downloaded / (float)j.total);
                    else v.progress = 0f;
                    list.Add(v);
                }
            }
            return list;
        }

        public static void ClearFinishedJobs()
        {
            lock (Gate) { Jobs.RemoveAll(delegate(Job j) { return j == null || j.done || j.failed; }); }
        }

        public static bool HasActiveJobs()
        {
            lock (Gate) { for (int i = 0; i < Jobs.Count; i++) if (Jobs[i] != null && !Jobs[i].done && !Jobs[i].failed) return true; }
            return false;
        }

        public static string JobsSignature()
        {
            StringBuilder sb = new StringBuilder();
            lock (Gate)
            {
                for (int i = 0; i < Jobs.Count; i++)
                {
                    Job j = Jobs[i]; if (j == null) continue;
                    sb.Append(j.id).Append(':').Append(j.done ? 'D' : (j.failed ? 'F' : 'R')).Append(':').Append((int)(j.progress * 100f)).Append(';');
                }
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ startup refresh
        private static bool _autoRefreshed;
        public static void AutoRefreshLatest()
        {
            if (_autoRefreshed) return;
            _autoRefreshed = true;
            if (!CanUseApi) return;
            Thread t = new Thread(delegate()
            {
                try
                {
                    StoreListPage hotPage = FetchListPage("trending", 0, 10);
                    StoreListPage latestPage = FetchListPage("latest", 0, 10);
                    Log.Info("商城：后台刷新 Nexus 列表完成（热门 " + hotPage.mods.Count + "，最新 " + latestPage.mods.Count + "）。");
                }
                catch (Exception e) { Log.Warn("商城后台刷新失败：" + e.Message); }
            });
            t.IsBackground = true; t.Name = "CSTCU-StoreAutoRefresh"; t.Start();
        }
    }
}
