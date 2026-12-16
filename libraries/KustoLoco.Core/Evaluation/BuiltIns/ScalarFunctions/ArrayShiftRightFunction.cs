using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.ArrayShiftRight")]
internal partial class ArrayShiftRightFunction
{
    public JsonNode? WithoutDefaultImpl(JsonNode node, long shift) =>
        node is not JsonArray array
            ? null
            : JsonArrayHelper.Shift(array, shift, JsonArrayHelper.DefaultShiftValue(array), shiftLeft: false);

    public JsonNode? WithDefaultImpl(JsonNode node, long shift, object? defaultValue) =>
        node is not JsonArray array
            ? null
            : JsonArrayHelper.Shift(array, shift, defaultValue, shiftLeft: false);
}
