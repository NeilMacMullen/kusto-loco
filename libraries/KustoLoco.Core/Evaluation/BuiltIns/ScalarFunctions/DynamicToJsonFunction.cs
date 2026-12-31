using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.DynamicToJson", InitialValue = "null")]
internal partial class DynamicToJsonFunction
{
    private static string? Impl(JsonNode? value) => value?.ToJsonString();
}
