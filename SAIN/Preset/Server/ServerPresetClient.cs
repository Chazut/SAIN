using System.Collections.Generic;
#if SPT5
using SPTushonka.Common.Http;
using SAIN.Helpers;
#else
using SPT.Common.Http;
using SPT.Common.Utils;
#endif

namespace SAIN.Preset.Server;

public static class ServerPresetClient
{
    public static string GetGeneratedDefaults()
    {
        return RequestHandler.GetJson("/sain/presets/defaults");
    }

    public static List<string> ListCustom()
    {
        string json = RequestHandler.GetJson("/sain/presets/custom/list");
#if SPT5
        return SAINJson.Deserialize<List<string>>(json) ?? new List<string>();
#else
        return Json.Deserialize<List<string>>(json) ?? new List<string>();
#endif
    }

    public static string GetCustom(string name)
    {
#if SPT5
        string body = SAINJson.Serialize(new PresetNameBody { Name = name });
#else
        string body = Json.Serialize(new PresetNameBody { Name = name });
#endif
        string json = RequestHandler.PutJson("/sain/presets/custom/get", body);
        return json == "null" ? null : json;
    }

    public static void SaveCustom(string name, string presetJson)
    {
#if SPT5
        string body = SAINJson.Serialize(new PresetSaveBody { Name = name, PresetJson = presetJson });
#else
        string body = Json.Serialize(new PresetSaveBody { Name = name, PresetJson = presetJson });
#endif
        RequestHandler.PutJson("/sain/presets/custom/save", body);
    }

    public static bool DeleteCustom(string name)
    {
#if SPT5
        string body = SAINJson.Serialize(new PresetNameBody { Name = name });
#else
        string body = Json.Serialize(new PresetNameBody { Name = name });
#endif
        string json = RequestHandler.PutJson("/sain/presets/custom/delete", body);
        return json != null && json.Contains("true");
    }

    private sealed class PresetNameBody
    {
        public string Name;
    }

    private sealed class PresetSaveBody
    {
        public string Name;
        public string PresetJson;
    }
}
