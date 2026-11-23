using System.Data;
using System.Text.Json;
using Dapper;
using Npgsql;
using NpgsqlTypes;

namespace Notes.Api;

// Lets Dapper read and write jsonb columns as JsonElement, so the API returns
// the stored JSON as-is instead of as an escaped string.
public sealed class JsonElementHandler : SqlMapper.TypeHandler<JsonElement>
{
    public override JsonElement Parse(object value) =>
        JsonDocument.Parse((string)value).RootElement.Clone();

    public override void SetValue(IDbDataParameter parameter, JsonElement value)
    {
        parameter.Value = value.GetRawText();
        ((NpgsqlParameter)parameter).NpgsqlDbType = NpgsqlDbType.Jsonb;
    }
}
