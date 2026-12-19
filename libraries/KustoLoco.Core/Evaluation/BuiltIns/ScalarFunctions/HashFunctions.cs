using System;
using System.Security.Cryptography;
using System.Text;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.HashMd5")]
internal partial class HashMd5Function
{
    private static string Impl(string value) =>
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

[KustoImplementation(Keyword = "Functions.HashSha1")]
internal partial class HashSha1Function
{
    private static string Impl(string value) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

[KustoImplementation(Keyword = "Functions.HashSha256")]
internal partial class HashSha256Function
{
    private static string Impl(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
