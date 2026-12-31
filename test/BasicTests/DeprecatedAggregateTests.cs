using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class DeprecatedAggregateTests : TestMethods
{
    [TestMethod]
    public async Task DeprecatedAliases_UseCorrespondingAggregates()
    {
        var query = """
                    datatable(value:long, include:bool) [1, false, 2, true, 3, false]
                    | summarize n = cnt(), chosen = anyif(value, include), argmax(value, include), argmin(value, include)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(3L, 2L, 3L, false, 1L, false);
    }

    [TestMethod]
    public async Task DeprecatedArgMinMax_ResolveWildcardAndExpressionColumns()
    {
        var result = await Result("""
            datatable(value:long, label:string) [1, 'one', 2, 'two']
            | summarize argmax(value + 1, *), argmin(value + 1, label)
            """);
        result.Error.Should().BeEmpty();
        result.GetRow(0).Should().Equal(3L, 2L, "two", 2L, "one");
    }

    [TestMethod]
    public async Task LegacyCollections_DefaultTo128AndHonorExplicitLimit()
    {
        var query = """
                    range x from 1 to 140 step 1
                    | extend bag = bag_pack(tostring(x), x)
                    | summarize list = makelist(x), valuesSet = makeset(x), dict = make_dictionary(bag),
                                shortList = makelist(x, 2), shortSet = makeset(x, 2), shortDict = make_dictionary(bag, 2)
                    | project array_length(list), array_length(valuesSet), array_length(bag_keys(dict)),
                              array_length(shortList), array_length(shortSet), array_length(bag_keys(shortDict))
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(128L, 128L, 128L, 2L, 2L, 2L);
    }
}
