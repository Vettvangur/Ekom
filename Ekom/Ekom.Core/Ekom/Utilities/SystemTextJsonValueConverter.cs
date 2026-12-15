using Newtonsoft.Json;
using System.Text.Json.Nodes;
using JsonElement = System.Text.Json.JsonElement;

namespace Ekom.Utilities;

// Umbraco data type settings can contain JSON values at any depth. Write their JSON
// directly so Newtonsoft never walks JsonNode.Parent or exposes JsonElement.ValueKind.
internal sealed class SystemTextJsonValueConverter : JsonConverter
{
    public override bool CanRead => false;

    public override bool CanConvert(Type objectType) =>
        typeof(JsonNode).IsAssignableFrom(objectType) || objectType == typeof(JsonElement);

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer) =>
        writer.WriteRawValue(System.Text.Json.JsonSerializer.Serialize(value));

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer) =>
        throw new NotSupportedException();
}
