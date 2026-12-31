using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class TakeAnyIfTests : TestMethods
{
    [TestMethod]
    public async Task TakeAnyIf_ReturnsValueFromMatchingRow()
    {
        var query = """
                    datatable(value:string, include:bool)
                    [
                        'ignored', false,
                        'selected', true,
                        'also ignored', false
                    ]
                    | summarize selected = take_anyif(value, include)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0)[0].Should().Be("selected");
    }

    [TestMethod]
    public async Task TakeAnyIf_ReturnsTypedValueFromMatchingRow()
    {
        var query = """
                    datatable(value:long, include:bool)
                    [
                        10, false,
                        42, true
                    ]
                    | summarize selected = take_anyif(value, include)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0)[0].Should().Be(42L);
    }

    [TestMethod]
    public async Task TakeAnyIf_ReturnsNullWhenNoRowsMatch()
    {
        var query = """
                    datatable(value:long, include:bool)
                    [
                        10, false,
                        20, false
                    ]
                    | summarize selected = take_anyif(value, include)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0)[0].Should().BeNull();
    }
}
