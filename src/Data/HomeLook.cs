using System;
using UnityEngine;

namespace UCCS2
{
    /// <summary>主界面外观（背景 + 展示角色）与各页面磨砂背景的素材映射。</summary>
    public static class HomeLook
    {
        public const string BgCave = "cave";
        public const string BgLoading = "loading";

        public static readonly string[] BackgroundIds = BuildIds();

        private static string[] BuildIds()
        {
            System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
            l.Add(BgCave);
            l.Add(BgLoading);
            for (int i = 2; i <= 11; i++) l.Add("wg" + i);
            return l.ToArray();
        }

        public static bool IsHoliday
        {
            get
            {
                try { return SeasonalManager.GetSeasonalEvent() == SeasonalManager.SeasonalEventType.Holidays; }
                catch { return false; }
            }
        }

        public static string CurrentBackground
        {
            get
            {
                string id = Store.App.background;
                if (string.IsNullOrEmpty(id) || Array.IndexOf(BackgroundIds, id) < 0) id = BgCave;
                return id;
            }
        }

        public static bool IsCave { get { return CurrentBackground == BgCave; } }

        /// <summary>主界面实际使用的背景贴图 key。</summary>
        public static string HomeBackdropKey()
        {
            string id = CurrentBackground;
            if (id == BgCave) return "cavefar";
            if (id == BgLoading) return "loadbg";
            return "bg" + id;
        }

        /// <summary>设置/开始/联机等非主界面页面的磨砂背景 key（与当前主界面背景同步）。</summary>
        public static string FrostKey()
        {
            string id = CurrentBackground;
            if (id == BgCave) return IsHoliday ? "frostcaveholiday" : "frostcave";
            if (id == BgLoading) return "frostload";
            return "frost" + id;
        }

        /// <summary>三个原版坐姿角色的贴图前缀（Experiment / Milky / Dune）。</summary>
        public static string CharacterPrefix()
        {
            int c = Mathf.Clamp(Store.App.homeCharacter, 0, 2);
            return c == 0 ? "seat" : (c == 1 ? "seatm" : "seatd");
        }

        public static string BackgroundLabel(string id)
        {
            if (id == BgCave) return I18n.T("home.bg.cave");
            if (id == BgLoading) return I18n.T("home.bg.loading");
            string key = "home.bg." + id;
            string s = I18n.T(key);
            if (s != key) return s;
            return id;
        }

        public static string CharacterLabel(int i)
        {
            return Store.CharKeys[Mathf.Clamp(i, 0, 2)];
        }

        public static string ThumbKey(string backgroundId)
        {
            if (backgroundId == BgCave) return "cavefar";
            if (backgroundId == BgLoading) return "loadbg";
            return "bg" + backgroundId;
        }
    }
}
