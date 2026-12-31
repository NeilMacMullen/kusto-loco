using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.Ipv6IsInAnyRange")]
internal partial class Ipv6IsInAnyRangeFunction
{
    private static bool? Impl(string ip, JsonNode ranges) => Ipv6Support.InAnyRange(ip, ranges);
}
