using System.Text.Json;
using System.Text.Json.Serialization;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Api.Serialization;

/// <summary>Serializes TransactionId as a plain GUID string instead of the default `{"value":"..."}`.</summary>
public sealed class TransactionIdJsonConverter : JsonConverter<TransactionId>
{
    public override TransactionId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetGuid());

    public override void Write(Utf8JsonWriter writer, TransactionId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
