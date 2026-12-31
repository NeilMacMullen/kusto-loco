using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class StatisticalAggregateTests : TestMethods
{
    [TestMethod]
    public async Task Statistics_CalculateSamplePopulationAndConditionalValues()
    {
        var query = """
                    datatable(x:long, y:real, include:bool)
                    [1, 2.0, true, 2, 4.0, false, 3, 6.0, true, long(null), 100.0, true, 50, real(null), bool(null)]
                    | summarize covariance(x,y), covarianceif(x,y,include), covariancep(x,y), covariancepif(x,y,include),
                                variance(x), varianceif(x,include), variancep(x), variancepif(x,include),
                                stdev(x), stdevif(x,include), stdevp(x)
                    """;
        var result = await Result(query);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(1);
        var expected = new[] { 2.0, 4.0, 4.0 / 3, 2.0, 1730.0 / 3, 2.0, 432.5, 1.0, Math.Sqrt(1730.0 / 3), Math.Sqrt(2), Math.Sqrt(432.5) };
        for (var i = 0; i < expected.Length; i++)
            ((double)result.Get(i, 0)!).Should().BeApproximately(expected[i], 1e-10);
    }

    [TestMethod]
    public async Task Statistics_HandleEmptyInputAndConstants()
    {
        var empty = await Result("datatable(x:long) [] | summarize variance(x), varianceif(x, true), stdev(x), stdevif(x, true), variancep(x), covariance(x,x)");
        empty.Error.Should().BeEmpty();
        empty.GetRow(0).Should().Equal(new object?[] { 0.0, 0.0, 0.0, 0.0, null, null });

        var constant = await Result("datatable(x:long) [1,2,3] | summarize variance(5), covariance(5,x), stdevp(5)");
        constant.Error.Should().BeEmpty();
        constant.GetRow(0).Should().Equal(0.0, 0.0, 0.0);
    }

    [TestMethod]
    public async Task Statistics_HandleGroupsSingletonsAndNullPredicates()
    {
        var result = await Result("""
            datatable(groupName:string, x:long, y:real, include:bool)
            ['a', 1, 2.0, true, 'a', 3, 6.0, bool(null), 'b', 5, 10.0, true]
            | summarize variance(x), variancep(x), covariance(x,y), covariancepif(x,y,include), stdevif(x,include) by groupName
            | sort by groupName asc
            """);
        result.Error.Should().BeEmpty();
        result.RowCount.Should().Be(2);
        result.GetRow(0).Should().Equal("a", 2.0, 1.0, 4.0, 0.0, null);
        result.GetRow(1).Should().Equal("b", null, 0.0, null, 0.0, null);
    }

    [TestMethod]
    public async Task Statistics_SupportTimespansAndDatetimes()
    {
        var result = await Result("""
            datatable(t:timespan, d:datetime) [1s, datetime(0001-01-01), 3s, datetime(0001-01-01 00:00:02)]
            | summarize variancep(t), variancep(d), covariancep(t,d)
            """);
        result.Error.Should().BeEmpty();
        result.GetRow(0).Should().Equal(1e14, 1e14, 1e14);

        var precise = await Result("""
            datatable(n:long, d:datetime) [9007199254740992, datetime(2020-01-01 00:00:00.0000000),
                                           9007199254740994, datetime(2020-01-01 00:00:00.0000002)]
            | summarize variancep(n), variancep(d), covariancep(n,d)
            """);
        precise.Error.Should().BeEmpty();
        precise.GetRow(0).Should().Equal(1.0, 1.0, 1.0);
    }
}
