namespace BepInEx
{
    internal static class Paths
    {
        internal static string Root;
        internal static int Reads;
        internal static string BepInExRootPath { get { Reads++; return Root; } }
    }
}

namespace UnityEngine
{
    internal static class Time
    {
        internal static int Reads, Frame;
        internal static float Now, Delta;
        internal static int frameCount { get { Reads++; return Frame; } }
        internal static float realtimeSinceStartup { get { Reads++; return Now; } }
        internal static float unscaledDeltaTime { get { Reads++; return Delta; } }
    }
}

namespace SAIN
{
    internal static class Logger
    {
        internal static bool Debug, Quiet;
        internal static bool DebugEnabled => Debug && !Quiet;
        internal static readonly List<string> Reports = new(), Warnings = new();
        internal static void LogDebug(string message) => Reports.Add(message);
        internal static void LogWarning(string message) => Warnings.Add(message);
    }
}
