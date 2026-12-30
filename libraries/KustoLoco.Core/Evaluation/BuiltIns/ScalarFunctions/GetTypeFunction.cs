using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.GetType")]
internal partial class GetTypeFunction
{
    private static string Impl(JsonNode value)
    {
        if (value is null) return "unknown";
        if (value is JsonValue j)
        {
            try
            {
                var element = j.GetValue<JsonElement>();
                return element.ValueKind switch
                {
                    JsonValueKind.True or JsonValueKind.False => "bool",
                    JsonValueKind.String => "string",
                    JsonValueKind.Number => element.TryGetInt64(out _) ? "long" : "real",
                    JsonValueKind.Array => "dynamic",
                    JsonValueKind.Object => "dynamic",
                    JsonValueKind.Null => "unknown",
                    _ => "unknown"
                };
            }
            catch (InvalidOperationException)
            {
                var inner = j.GetValue<object>();
                return inner switch
                {
                    bool => "bool",
                    int or long => "long",
                    float or double or decimal => "real",
                    string => "string",
                    DateTime => "datetime",
                    TimeSpan => "timespan",
                    Guid => "guid",
                    _ => "dynamic"
                };
            }
        }
        return value is JsonArray or JsonObject ? "dynamic" : "unknown";
    }
}
