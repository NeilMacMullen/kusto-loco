namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.Ipv6IsInRange")]
internal partial class Ipv6IsInRangeFunction
{
    private static bool? Impl(string ip, string cidr) => Ipv6Support.InRange(ip, cidr);
}
