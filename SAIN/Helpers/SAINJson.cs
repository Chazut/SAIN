#if SPT5
#nullable enable
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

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
            // Same as the server: on [DataContract] types only [DataMember] members are written. Without it a preset
            // saved from the F6 editor carried every runtime field (Defaults, SettingsList, ...), about 3x the size.
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { DataContractOnly } },
            PropertyNameCaseInsensitive = true,
            WriteIndented = indented,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals | JsonNumberHandling.AllowReadingFromString,
            Converters = { new JsonStringEnumConverter() },
        };
    }

    private static void DataContractOnly(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object || typeInfo.Type.GetCustomAttribute<DataContractAttribute>() == null)
        {
            return;
        }
        foreach (JsonPropertyInfo property in typeInfo.Properties.ToList())
        {
            if ((property.AttributeProvider as MemberInfo)?.GetCustomAttribute<DataMemberAttribute>() == null)
            {
                typeInfo.Properties.Remove(property);
            }
        }
    }

    public static string Serialize<T>(T value, bool indented = false)
    {
        return JsonSerializer.Serialize(value, indented ? Indented : Options);
    }

    public static T? Deserialize<T>(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return default;
        }
        return JsonSerializer.Deserialize<T>(json, Options);
    }
}
#endif
