using Newtonsoft.Json;

namespace SAIN.Helpers;

// Use the Mono client's serializer for the same round-trip assertions as the IL2CPP client.
internal static class SAINJson
{
    public static string Serialize(object value) => JsonConvert.SerializeObject(value);
    public static T Deserialize<T>(string text) => JsonConvert.DeserializeObject<T>(text);
}
