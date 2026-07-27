using System.Text.Json;
using System.Text.Json.Serialization;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Api.Serialization;

/// <summary>Serializes AccountId as a plain GUID string instead of the default `{"value":"..."}`.</summary>
public sealed class AccountIdJsonConverter : JsonConverter<AccountId>
{
    public override AccountId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetGuid());

    public override void Write(Utf8JsonWriter writer, AccountId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
