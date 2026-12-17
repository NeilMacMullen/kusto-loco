using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class Ipv6FunctionTests : TestMethods
{
    [TestMethod]
    public async Task Ipv6IsInRange_In() =>
        (await LastLineOfResult("print ipv6_is_in_range('2001:db8::42', '2001:db8::/64')")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6IsInRange_Out() =>
        (await LastLineOfResult("print ipv6_is_in_range('2001:db9::42', '2001:db8::/64')")).Should().Be("False");

    [TestMethod]
    public async Task Ipv6IsInRange_BadIp_Null() =>
        (await LastLineOfResult("print ipv6_is_in_range('not-an-ip', '2001:db8::/64')")).Should().Be("<null>");

    [TestMethod]
    public async Task Ipv6IsInRange_Ipv4MappedAddress() =>
        (await LastLineOfResult("print ipv6_is_in_range('192.0.2.42', '192.0.2.0/24')")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6Compare_Equal() =>
        (await LastLineOfResult("print ipv6_compare('2001:db8::1', '2001:db8::1')")).Should().Be("0");

    [TestMethod]
    public async Task Ipv6Compare_Less() =>
        (await LastLineOfResult("print ipv6_compare('2001:db8::1', '2001:db8::2')")).Should().Be("-1");

    [TestMethod]
    public async Task Ipv6Compare_PrefixMasksDifference() =>
        (await LastLineOfResult("print ipv6_compare('2001:db8::1', '2001:db8::2', 64)")).Should().Be("0");

    [TestMethod]
    public async Task Ipv6IsMatch_SamePrefix() =>
        (await LastLineOfResult("print ipv6_is_match('2001:db8::1', '2001:db8::2', 64)")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6IsMatch_DifferentPrefix() =>
        (await LastLineOfResult("print ipv6_is_match('2001:db8::1', '2001:db9::1', 64)")).Should().Be("False");

    [TestMethod]
    public async Task Ipv6IsMatch_Ipv4MappedAddresses() =>
        (await LastLineOfResult("print ipv6_is_match('192.0.2.1', '::ffff:192.0.2.1')")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6IsInAnyRange_MatchCidr() =>
        (await LastLineOfResult("print ipv6_is_in_any_range('2001:db8::42', dynamic([\"2001:db9::/64\",\"2001:db8::/64\"]))")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6IsInAnyRange_MatchBareAddress() =>
        (await LastLineOfResult("print ipv6_is_in_any_range('2001:db8::42', dynamic([\"2001:db8::42\",\"2001:db9::/64\"]))")).Should().Be("True");

    [TestMethod]
    public async Task Ipv6IsInAnyRange_NoMatch() =>
        (await LastLineOfResult("print ipv6_is_in_any_range('2001:dba::42', dynamic([\"2001:db9::/64\",\"2001:db8::/64\"]))")).Should().Be("False");
}
