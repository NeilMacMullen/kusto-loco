using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class BinaryAllAggregateTests : TestMethods
{
    [TestMethod]
    public async Task BinaryAggregates_GroupValuesAndIgnoreNulls()
    {
        var query = """
                    datatable(groupName:string, value:long)
                    [
                        'a', long(null),
                        'a', 14,
                        'a', 11,
                        'a', 13,
                        'b', -1,
                        'b', 4294967296,
                        'c', long(null)
                    ]
                    | summarize andValue = binary_all_and(value), orValue = binary_all_or(value), xorValue = binary_all_xor(value) by groupName
                    | sort by groupName asc
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(3);
        result.GetRow(0).Should().Equal("a", 8L, 15L, 8L);
        result.GetRow(1).Should().Equal("b", 4294967296L, -1L, -4294967297L);
        result.GetRow(2).Should().Equal(new object?[] { "c", null, null, null });
    }

    [TestMethod]
    public async Task BinaryAggregates_PromoteIntExpressions()
    {
        var query = """
                    datatable(value:int) [int(6), int(3)]
                    | summarize binary_all_and(value), binary_all_or(value), binary_all_xor(value)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(2L, 7L, 5L);
    }

    [TestMethod]
    public async Task BinaryAggregates_ConstantExpressionUsesEveryRow()
    {
        var query = """
                    datatable(value:long) [1, 2, 3, 4]
                    | summarize binary_all_and(7), binary_all_or(7), binary_all_xor(7)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(7L, 7L, 0L);
    }

    [TestMethod]
    public async Task BinaryAggregates_ConstantExpressionUsesGroupSize()
    {
        var query = """
                    datatable(groupName:string) ['a', 'b', 'a', 'b', 'a']
                    | summarize xorValue = binary_all_xor(7) by groupName
                    | sort by groupName asc
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(2);
        result.GetRow(0).Should().Equal("a", 7L);
        result.GetRow(1).Should().Equal("b", 0L);
    }

    [TestMethod]
    public async Task BinaryAggregates_EmptyInputReturnsNulls()
    {
        var query = """
                    datatable(value:long) []
                    | summarize binary_all_and(value), binary_all_or(value), binary_all_xor(value),
                                binary_all_and(7), binary_all_or(7), binary_all_xor(7)
                    """;

        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        result.GetRow(0).Should().Equal(new object?[] { null, null, null, null, null, null });
    }
}
