#if SPT5
using SPTushonka.Common.Http;
using SAIN.Helpers;
#else
using SPT.Common.Http;
using SPT.Common.Utils;
#endif

namespace SAIN.Preset.Server;

public static class ServerDataClient
{
    public static string Get(string key)
    {
#if SPT5
        string body = SAINJson.Serialize(new KeyBody { Name = key });
#else
        string body = Json.Serialize(new KeyBody { Name = key });
#endif
        string json = RequestHandler.PutJson("/sain/data/get", body);
        return json == "null" ? null : json;
    }

    public static void Save(string key, string json)
    {
#if SPT5
        string body = SAINJson.Serialize(new SaveBody { Name = key, PresetJson = json });
#else
        string body = Json.Serialize(new SaveBody { Name = key, PresetJson = json });
#endif
        RequestHandler.PutJson("/sain/data/save", body);
    }

    public static string GetBotTypes()
    {
        return RequestHandler.GetJson("/sain/bottypes/list");
    }

    public static string GetBotTypeExclusions()
    {
        return RequestHandler.GetJson("/sain/bottypes/exclusions");
    }

    private sealed class KeyBody
    {
        public string Name;
    }

    private sealed class SaveBody
    {
        public string Name;
        public string PresetJson;
    }
}
