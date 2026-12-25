#if SPT5
namespace SPTushonka.Common.Http
#else
namespace SPT.Common.Utils
{
    internal static class Json
    {
        internal static T? Deserialize<T>(string text) =>
            System.Text.Json.JsonSerializer.Deserialize<T>(text, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
    }
}
namespace SPT.Common.Http
#endif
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
