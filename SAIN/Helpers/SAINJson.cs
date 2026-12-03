using System.Text.Json;
using System.Text.Json.Serialization;

namespace SAIN.Helpers;

/// <summary>
/// SPT 5.0: the client has no usable Newtonsoft (only the game's IL2CPP copy) and SPTushonka.Common has no Json helper,
/// so all client JSON goes through System.Text.Json with settings that match what the 4.1 Newtonsoft code did:
/// public fields included, enums as names (numbers still read), case-insensitive names, NaN/Infinity allowed.
/// Matches the server's SAINJsonUtil (IncludeFields + JsonStringEnumConverter).
/// </summary>
public static class SAINJson
{
    public static readonly JsonSerializerOptions Options = Create(false);

    public static readonly JsonSerializerOptions Indented = Create(true);

    private static JsonSerializerOptions Create(bool indented)
    {
        return new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = true,
            WriteIndented = indented,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals | JsonNumberHandling.AllowReadingFromString,
            Converters = { new JsonStringEnumConverter() },
        };
    }

    public static string Serialize<T>(T value, bool indented = false)
    {
        return JsonSerializer.Serialize(value, indented ? Indented : Options);
    }

    public static T Deserialize<T>(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return default;
        }
        return JsonSerializer.Deserialize<T>(json, Options);
    }
}
