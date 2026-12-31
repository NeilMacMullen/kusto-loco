namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.Ipv6IsMatch")]
internal partial class Ipv6IsMatchFunction
{
    private static bool? Impl(string ip1, string ip2) => Ipv6Support.MaskedEqual(ip1, ip2, null);
    private static bool? PrefixImpl(string ip1, string ip2, long prefix) => Ipv6Support.MaskedEqual(ip1, ip2, prefix);
}
