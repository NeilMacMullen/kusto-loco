using System.Text.Json.Nodes;
using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class ScalarFunctionAliasTests : TestMethods
{
    [TestMethod]
    public async Task ArrayAndDateAliases_UseTheirImplementedFunctions()
    {
        var result = await Result("""
            print
                arrayLength = arraylength(dynamic([1, 2, 3])),
                joined = array_strcat(dynamic(["a", "b"]), "-"),
                part = datepart("year", datetime(2024-06-15)),
                month = getmonth(datetime(2024-06-15))
            """);

        result.Error.Should().BeEmpty();
        result.GetRow(0).Should().Equal(3L, "a-b", 2024, 6);
    }

    [TestMethod]
    public async Task BooleanAndTimeAliases_UseTheirImplementedFunctions()
    {
        var result = await Result("""
            print
                flag = toboolean("1"),
                notEmpty = notempty("value"),
                notNull = notnull(int(null)),
                span = totime("01:00:00")
            """);

        result.Error.Should().BeEmpty();
        result.GetRow(0).Should().Equal(true, true, false, TimeSpan.FromHours(1));
    }

    [TestMethod]
    public async Task JsonAliases_ParseStringsAsDynamic()
    {
        var result = await Result("""
            print
                parsed = parsejson('{"value":1}'),
                parsedArray = todynamic("[1,2]")
            """);

        result.Error.Should().BeEmpty();
        ((JsonNode)result.GetRow(0)[0]!).ToJsonString().Should().Be("""{"value":1}""");
        ((JsonNode)result.GetRow(0)[1]!).ToJsonString().Should().Be("[1,2]");
    }
}
