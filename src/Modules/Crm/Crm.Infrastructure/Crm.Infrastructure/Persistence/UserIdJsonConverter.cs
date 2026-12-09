using System.Text.Json;
using System.Text.Json.Serialization;
using BuildingBlocks.Domain.Identifiers.People;

namespace Crm.Infrastructure.Persistence;

/// <summary>
/// A <see cref="UserId"/> inside a jsonb document is the plain number, as it was saved before the id became a type
/// (ADR-0020): «Налаштування КП» rows hold <c>"userId": 17</c>. An object <c>{"value": 17}</c> is read too.
/// </summary>
internal sealed class UserIdJsonConverter : JsonConverter<UserId>
{
    public override UserId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number) return new UserId(reader.GetInt32());
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A user id must be a number.");

        int? value = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            if (string.Equals(name, nameof(UserId.Value), StringComparison.OrdinalIgnoreCase)) value = reader.GetInt32();
            else reader.Skip();
        }

        return value is { } id ? new UserId(id) : throw new JsonException("A user id has no value.");
    }

    public override void Write(Utf8JsonWriter writer, UserId value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Value);
}
