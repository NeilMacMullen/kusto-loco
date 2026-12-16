using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class RangeOperatorTests : TestMethods
{


    [TestMethod]
    public async Task ExtendRangeWithLong()
    {
        var query = """
                    range i from 1 to 10 step 1
                    | extend j=1 
                    | project j
                    """;
        var result = await LastLineOfResult(query);
        result.Should().Be("1");
    }


    [TestMethod]
    public async Task ExtendRangeWithDatetime()
    {
        var query = """
                    range d from datetime(2026-11-13) to datetime(2026-12-08) step 1d
                    | extend j=1 
                    | project j
                    """;
        var result = await LastLineOfResult(query);
        result.Should().Be("1");
    }

    [TestMethod]
    [DataRow("extend")]
    [DataRow("serialize")]
    public async Task PreserveDatetimeRangeWhenAddingColumn(string operation)
    {
        var query = $"""
                     range d from datetime(2026-11-13) to datetime(2026-11-15) step 1d
                     | {operation} j=1
                     | project d, j
                     """;
        var result = await Result(query);

        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(3);
        result.ColumnNames().Should().Equal("d", "j");
        result.GetRow(0).Should().Equal(new DateTime(2026, 11, 13), 1L);
        result.GetRow(2).Should().Equal(new DateTime(2026, 11, 15), 1L);
    }

    [TestMethod]
    [DataRow("extend", "int(1)", "int(3)", "int(1)", 1, 3)]
    [DataRow("serialize", "int(1)", "int(3)", "int(1)", 1, 3)]
    [DataRow("extend", "1", "3", "1", 1L, 3L)]
    [DataRow("serialize", "1", "3", "1", 1L, 3L)]
    [DataRow("extend", "0.5", "1.5", "0.5", 0.5, 1.5)]
    [DataRow("serialize", "0.5", "1.5", "0.5", 0.5, 1.5)]
    public async Task PreserveNumericRangeWhenAddingColumn(
        string operation, string from, string to, string step, object first, object last)
    {
        var query = $"""
                     range value from {from} to {to} step {step}
                     | {operation} j=1
                     | project value, j
                     """;
        var result = await Result(query);

        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(3);
        result.ColumnNames().Should().Equal("value", "j");
        result.GetRow(0).Should().Equal(first, 1L);
        result.GetRow(2).Should().Equal(last, 1L);
    }

    [TestMethod]
    [DataRow("extend")]
    [DataRow("serialize")]
    public async Task PreserveTimespanRangeWhenAddingColumn(string operation)
    {
        var query = $"""
                     range value from 1h to 3h step 1h
                     | {operation} j=1
                     | project value, j
                     """;
        var result = await Result(query);

        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(3);
        result.ColumnNames().Should().Equal("value", "j");
        result.GetRow(0).Should().Equal(TimeSpan.FromHours(1), 1L);
        result.GetRow(2).Should().Equal(TimeSpan.FromHours(3), 1L);
    }

    [TestMethod]
    public async Task ProjectRangeWithDatetime()
    {
        var query = """
                    range d from datetime(2026-11-13) to datetime(2026-12-08) step 1d
                    | project d
                    """;
        var result = await LastLineOfResult(query);
        result.Should().Contain("2026-12-08");
    }

}
