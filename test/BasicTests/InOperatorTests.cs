using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class InOperatorTests : TestMethods
{
    [TestMethod]
    public async Task IntInLongList()
    {
        (await LastLineOfResult("print int(1) in (1, 3, 4)")).Should().Be("True");
        (await LastLineOfResult("print int(2) in (1, 3, 4)")).Should().Be("False");
        (await LastLineOfResult("print int(1) !in (1, 3, 4)")).Should().Be("False");
        (await LastLineOfResult("print int(2) !in (1, 3, 4)")).Should().Be("True");
    }

    [TestMethod]
    public async Task IntColumnInLongList()
    {
        var query = """
                    datatable(A:int) [1, 2, 3, 4]
                    | where A in (1, 3, 5)
                    | count
                    """;
        (await LastLineOfResult(query)).Should().Be("2");

        var notInQuery = """
                         datatable(A:int) [1, 2, 3, 4]
                         | where A !in (1, 3, 5)
                         | count
                         """;
        (await LastLineOfResult(notInQuery)).Should().Be("2");
    }

    [TestMethod]
    public async Task LongInMixedIntAndLongList()
    {
        (await LastLineOfResult("print long(1) in (int(1), int(3), 4)")).Should().Be("True");
        (await LastLineOfResult("print long(2) in (int(1), int(3), 4)")).Should().Be("False");
    }

    [TestMethod]
    public async Task RealAndDecimalInNumericLists()
    {
        (await LastLineOfResult("print real(1.5) in (1.5, 2.5)")).Should().Be("True");
        (await LastLineOfResult("print 1 in (1.0, 2.5)")).Should().Be("True");
        (await LastLineOfResult("print 1.5 in (1, 1.5, 2)")).Should().Be("True");
        (await LastLineOfResult("print 2.5 in (1, 1.5, 2)")).Should().Be("False");
        (await LastLineOfResult("print decimal(1) in (1, 3, 4)")).Should().Be("True");
        (await LastLineOfResult("print decimal(2) !in (1, 3, 4)")).Should().Be("True");
    }

    [TestMethod]
    public async Task NegativeNumericLiteralsInList()
    {
        (await LastLineOfResult("print -1 in (-1, 3, 4)")).Should().Be("True");
        (await LastLineOfResult("print int(-1) in (-1, 3, 4)")).Should().Be("True");
        (await LastLineOfResult("print -2 in (-1, 3, 4)")).Should().Be("False");
    }

    [TestMethod]
    public async Task NullLiteralInNumericListDoesNotThrow()
    {
        (await LastLineOfResult("print 1 in (long(null), 1)")).Should().Be("True");
        (await LastLineOfResult("print 2 in (long(null), 1)")).Should().Be("False");
    }

    [TestMethod]
    public async Task StringInNumericListReportsTypeMismatch()
    {
        var result = await Result("""print "a" in (1, 3, 4)""");
        result.Error.Should().NotBeNullOrEmpty();
        result.Error.Should().NotContain("Object reference not set");
        result.Error.Should().Contain("cannot compare");
    }

    [TestMethod]
    public async Task StringInMixedListReportsTypeMismatch()
    {
        var result = await Result("""print "a" in ("a", 1)""");
        result.Error.Should().NotBeNullOrEmpty();
        result.Error.Should().Contain("cannot compare");
    }

    [TestMethod]
    public async Task NumericInStringListReportsTypeMismatch()
    {
        var result = await Result("""print 1 in ("a", "b")""");
        result.Error.Should().NotBeNullOrEmpty();
        result.Error.Should().NotContain("Object reference not set");
        result.Error.Should().Contain("cannot compare");

        var mixed = await Result("""print 1 in (1, "a")""");
        mixed.Error.Should().NotBeNullOrEmpty();
        mixed.Error.Should().Contain("cannot compare");
    }

    [TestMethod]
    public async Task StringOperatorsWithNumericListReportTypeMismatch()
    {
        var notIn = await Result("""print "a" !in (1, 3, 4)""");
        notIn.Error.Should().Contain("cannot compare");

        var inCs = await Result("""print "a" in~ (1, 3, 4)""");
        inCs.Error.Should().Contain("cannot compare");

        var hasAny = await Result("""print "a" has_any (1, 3, 4)""");
        hasAny.Error.Should().Contain("cannot compare");
    }
}
