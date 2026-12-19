using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class WeekOfYearTests : TestMethods
{
    [TestMethod]
    public async Task WeekOfYear_UsesIso8601WeekNumbersAndAliases()
    {
        var result = await Result("""
            print
                firstDayOf2021 = weekofyear(datetime(2021-01-01)),
                firstMondayOf2021 = week_of_year(datetime(2021-01-04)),
                lastDayOf2020 = weekofyear(datetime(2020-12-31))
            """);

        result.Error.Should().BeEmpty();
        result.GetRow(0).Should().Equal(53, 1, 53);
    }
}
