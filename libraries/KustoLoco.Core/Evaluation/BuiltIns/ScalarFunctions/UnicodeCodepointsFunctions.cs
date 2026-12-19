using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.UnicodeCodepointsFromString", InitialValue = "null")]
internal partial class UnicodeCodepointsFromStringFunction
{
    private static JsonNode? Impl(string? value)
    {
        if (value is null)
            return null;

        var result = new JsonArray();
        foreach (var rune in value.EnumerateRunes())
            result.Add(rune.Value);
        return result;
    }
}

[KustoImplementation(Keyword = "Functions.UnicodeCodepointsToString", InitialValue = "null")]
internal partial class UnicodeCodepointsToStringFunction
{
    private static string? Impl(JsonNode? value)
    {
        if (value is not JsonArray codepoints)
            return null;

        var result = new StringBuilder();
        foreach (var codepoint in codepoints)
        {
            if (codepoint is null ||
                !int.TryParse(codepoint.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out var valueAsInt) ||
                !Rune.TryCreate(valueAsInt, out var rune))
                return null;

            result.Append(rune.ToString());
        }

        return result.ToString();
    }
}
