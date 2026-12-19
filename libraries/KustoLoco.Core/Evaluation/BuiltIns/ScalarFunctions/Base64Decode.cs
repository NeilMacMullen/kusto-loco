using System;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "base64_decode_tostring")]
internal partial class Base64Decode
{
    private static string? Impl(string base64)
    {
        if (base64 is null)
            return null;

        try
        {
            return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }
        catch (Exception)
        {
            return "";
        }
    }
}

[KustoImplementation(Keyword = "base64_decodestring")]
internal partial class Base64DecodeString
{
    private static string? Impl(string base64)
    {
        if (base64 is null)
            return null;

        try
        {
            return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }
        catch (Exception)
        {
            return "";
        }
    }
}

[KustoImplementation(Keyword = "base64_decode_toarray")]
internal partial class Base64DecodeToArray
{
    private static JsonNode? Impl(string base64)
    {
        if (base64 is null)
            return null;

        try
        {
            var bytes = Convert.FromBase64String(base64);
            var nodes = new JsonNode?[bytes.Length];
            for (var i = 0; i < bytes.Length; i++)
                nodes[i] = JsonValue.Create((long)bytes[i]);
            return new JsonArray(nodes);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

[KustoImplementation(Keyword = "base64_decode_toguid")]
internal partial class Base64DecodeToGuid
{
    private static Guid? Impl(string base64)
    {
        if (base64 is null)
            return null;

        try
        {
            var bytes = Convert.FromBase64String(base64);
            return bytes.Length == 16 ? new Guid(bytes) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
