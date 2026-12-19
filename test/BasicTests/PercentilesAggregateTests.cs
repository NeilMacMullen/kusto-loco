using System.Text.Json.Nodes;
using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class PercentilesAggregateTests : TestMethods
{
    [TestMethod]
    public async Task Percentiles_ReturnMultipleColumnsAlongsideOtherAggregates()
    {
        var query = """
                    datatable(groupName:string, value:long)
                    ['a', 1, 'a', 5, 'a', 9, 'b', 10, 'b', 20]
                    | summarize before = count(), percentiles(value, 0, 100), after = count() by groupName
                    | sort by groupName asc
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(2);
        result.ColumnNames().Should().Equal("groupName", "before", "percentile_value_0", "percentile_value_100", "after");
        result.GetRow(0).Should().Equal("a", 3L, 1L, 9L, 3L);
        result.GetRow(1).Should().Equal("b", 2L, 10L, 20L, 2L);
    }

    [TestMethod]
    public async Task PercentilesArray_AcceptsBothFormsAndPreservesOrder()
    {
        var query = """
                    datatable(value:real) [1.5, 5.5, 9.5]
                    | summarize a = percentiles_array(value, 100, 0), b = percentiles_array(value, dynamic([100, 0]))
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        ((JsonArray)result.Get(0, 0)!).ToJsonString().Should().Be("[9.5,1.5]");
        ((JsonArray)result.Get(1, 0)!).ToJsonString().Should().Be("[9.5,1.5]");
    }

    [TestMethod]
    public async Task WeightedPercentiles_UseWeightsAndIgnoreNullOrZeroWeight()
    {
        var query = """
                    datatable(value:long, weight:long)
                    [1, 1, 100, 1000, -50, 0, 999, long(null), long(null), 1]
                    | summarize p = percentilew(value, weight, 50),
                                percentilesw(value, weight, 0, 100),
                                a = percentilesw_array(value, weight, dynamic([0, 100]))
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        ((long)result.Get(0, 0)!).Should().BeGreaterThan(90L);
        result.Get(1, 0).Should().Be(1L);
        result.Get(2, 0).Should().Be(100L);
        ((JsonArray)result.Get(3, 0)!).ToJsonString().Should().Be("[1,100]");
    }

    [TestMethod]
    public async Task WeightedPercentiles_MicrosoftExample()
    {
        var query = """
                    datatable(weight:long, value:long) [8, 10, 6, 20, 3, 30, 1, 40]
                    | summarize percentilesw(value, weight, 50, 75, 99.9),
                                a = percentilesw_array(value, weight, 50, 75, 99.9)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.Get(0, 0).Should().Be(20L);
        result.Get(1, 0).Should().Be(20L);
        result.Get(2, 0).Should().Be(40L);
        ((JsonArray)result.Get(3, 0)!).ToJsonString().Should().Be("[20,20,40]");
    }

    [TestMethod]
    public async Task Percentiles_EmptyAndAllNullValues()
    {
        var query = """
                    datatable(value:long, weight:long) [long(null), 1]
                    | summarize percentiles(value, 0, 100), p = percentilew(value, weight, 50),
                                a = percentiles_array(value, dynamic([0, 100])),
                                b = percentilesw_array(value, weight, 0, 100)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.Get(0, 0).Should().BeNull();
        result.Get(1, 0).Should().BeNull();
        result.Get(2, 0).Should().BeNull();
        ((JsonArray)result.Get(3, 0)!).ToJsonString().Should().Be("[null,null]");
        ((JsonArray)result.Get(4, 0)!).ToJsonString().Should().Be("[null,null]");
    }

    [TestMethod]
    public async Task Percentiles_EmptyInputRetainsScalarPercentileArguments()
    {
        var query = """
                    datatable(value:real, weight:long) []
                    | summarize percentiles(value, 0, 100), p = percentilew(value, weight, 50),
                                a = percentilesw_array(value, weight, dynamic([0, 100]))
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.Get(0, 0).Should().BeNull();
        result.Get(1, 0).Should().BeNull();
        result.Get(2, 0).Should().BeNull();
        ((JsonArray)result.Get(3, 0)!).ToJsonString().Should().Be("[null,null]");
    }

    [TestMethod]
    public async Task Percentiles_IntegerInputAndMultipleTupleAggregates()
    {
        var query = """
                    datatable(value:int, weight:int) [int(1), int(2), int(5), int(1)]
                    | summarize percentiles(value, 0, 100), p = percentilew(value, weight, 50), percentilesw(value, weight, 0, 100)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(1, 5, 1L, 1, 5);
    }

    [TestMethod]
    public async Task Percentiles_AcceptDecimalValues()
    {
        var query = """
                    datatable(value:decimal, weight:long) [decimal(1.25), 1, decimal(2.75), 2]
                    | summarize percentiles(value, 0, 100), p = percentilew(value, weight, 50),
                                a = percentilesw_array(value, weight, 0, 100)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.Get(0, 0).Should().Be(1.25);
        result.Get(1, 0).Should().Be(2.75);
        result.Get(2, 0).Should().Be(2.75);
        ((JsonArray)result.Get(3, 0)!).ToJsonString().Should().Be("[1.25,2.75]");
    }

    [TestMethod]
    public async Task WeightedPercentiles_PreserveLargeIntegersAndWeights()
    {
        var query = """
                    datatable(value:long, weight:long)
                    [9007199254740993, 9223372036854775807, 9007199254740995, 9223372036854775807]
                    | summarize p = percentilew(value, weight, 50), percentilesw(value, weight, 0, 100)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(9007199254740993L, 9007199254740993L, 9007199254740995L);
    }

    [TestMethod]
    public async Task PercentilesArray_AcceptsNonLiteralConstantArray()
    {
        var query = """
                    let ranks = dynamic([100, 0]);
                    datatable(value:long) [1, 5]
                    | summarize a = percentiles_array(value, ranks)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        ((JsonArray)result.Get(0, 0)!).ToJsonString().Should().Be("[5,1]");
    }

    [TestMethod]
    public async Task Percentiles_InvalidPercentileReturnsError()
    {
        var result = await Result("datatable(value:long) [1] | summarize percentiles_array(value, dynamic([50, 101]))");
        result.Error.Should().Contain("Percentiles must be between 0 and 100");
    }

    [TestMethod]
    public async Task WeightedPercentiles_NegativeWeightReturnsError()
    {
        var result = await Result("datatable(value:long, weight:long) [1, -1] | summarize percentilew(value, weight, 50)");
        result.Error.Should().Contain("Percentile weights must not be negative");
    }
}
