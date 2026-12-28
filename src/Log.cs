using System;
using BepInEx.Logging;

namespace UCCS2
{
    public static class Log
    {
        private static ManualLogSource _src;
        public static void Init(ManualLogSource s) { _src = s; }
        public static void Info(string m) { if (_src != null) _src.LogInfo(m); }
        public static void Warn(string m) { if (_src != null) _src.LogWarning(m); }
        public static void Error(string m, Exception e = null)
        {
            if (_src != null) _src.LogError(m + (e != null ? "\n" + e : ""));
        }
    }
}