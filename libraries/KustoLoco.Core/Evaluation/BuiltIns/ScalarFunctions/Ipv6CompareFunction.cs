namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.Ipv6Compare")]
internal partial class Ipv6CompareFunction
{
    private static long? Impl(string ip1, string ip2) => Ipv6Support.MaskedCompare(ip1, ip2, null);
    private static long? PrefixImpl(string ip1, string ip2, long prefix) => Ipv6Support.MaskedCompare(ip1, ip2, prefix);
}
