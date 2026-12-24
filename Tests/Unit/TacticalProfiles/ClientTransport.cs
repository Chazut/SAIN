namespace SPTushonka.Common.Http
{
    internal static class RequestHandler
    {
        internal static string Reply = "";
        internal static string GetJson(string path) => path == "/sain/config" ? Reply : throw new Exception(path);
    }
}

namespace SAIN
{
    internal static class Logger
    {
        internal static void LogInfo(string text) { }
        internal static void LogError(string text) { }
    }
}
