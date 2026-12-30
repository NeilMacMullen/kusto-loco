using System;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "base64_encode_tostring")]
internal partial class Base64Encode
{
    private static string? Impl(string plainText)
    {
        if (plainText is null)
            return null;

        try
        {
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plainText));
        }
        catch (Exception)
        {
            return "";
        }
    }
}

[KustoImplementation(Keyword = "base64_encodestring")]
internal partial class Base64EncodeString
{
    private static string? Impl(string plainText)
    {
        if (plainText is null)
            return null;

        try
        {
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plainText));
        }
        catch (Exception)
        {
            return "";
        }
    }
}

[KustoImplementation(Keyword = "base64_encode_fromarray")]
internal partial class Base64EncodeFromArray
{
    private static string? Impl(JsonNode array)
    {
        if (array is not JsonArray items)
            return null;

        var bytes = new byte[items.Count];
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not JsonValue jsonValue)
                return null;

            long value;
            if (jsonValue.TryGetValue<long>(out var longValue))
                value = longValue;
            else if (jsonValue.TryGetValue<int>(out var intValue))
                value = intValue;
            else if (jsonValue.TryGetValue<double>(out var doubleValue) &&
                     doubleValue is >= byte.MinValue and <= byte.MaxValue &&
                     doubleValue == Math.Truncate(doubleValue))
                value = (long)doubleValue;
            else
                return null;

            if (value is < byte.MinValue or > byte.MaxValue)
                return null;
            bytes[i] = (byte)value;
        }

        return Convert.ToBase64String(bytes);
    }
}

[KustoImplementation(Keyword = "base64_encode_fromguid")]
internal partial class Base64EncodeFromGuid
{
    private static string Impl(Guid guid)
        => Convert.ToBase64String(guid.ToByteArray());
}
