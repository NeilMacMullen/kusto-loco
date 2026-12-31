using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class LegacyStringFunctionAliasTests : TestMethods
{
    [TestMethod]
    public async Task ExtractAllAlias_ReturnsEveryMatch()
    {
        var result = await SquashedLastLineOfResult("print extractall(@'\\d+', 'a1b22')");

        result.Should().Be("""["1","22"]""");
    }

    [TestMethod]
    public async Task ParseUrlAliases_MatchUnderscoredNames()
    {
        var result = await SquashedLastLineOfResult("""
            print
                url = parseurl('https://contoso.com/a/b'),
                query = parseurlquery('k=v')
            """);

        result.Should().Contain(
            """{"Scheme":"https","Host":"contoso.com","Port":"","Path":"/a/b","Username":"","Password":"","QueryParameters":{},"Fragment":""}""");
        result.Should().Contain("""{"QueryParameters":{"k":"v"}}""");
    }
}
