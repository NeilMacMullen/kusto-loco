using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class SeriesFunctionTests : TestMethods
{
    [TestMethod]
    [DataRow("series_fill_forward(dynamic([null,1,null,3,null]))", "[null,1,1,3,3]")]
    [DataRow("series_fill_backward(dynamic([null,1,null,3,null]))", "[1,1,3,3,null]")]
    [DataRow("series_fill_forward(dynamic([-1,1,-1,3,-1]), -1)", "[-1,1,1,3,3]")]
    [DataRow("series_fill_const(dynamic([-1,2,-1]), 8, -1)", "[8,2,8]")]
    [DataRow("series_fill_linear(dynamic([null,1,null,null,5,null]))", "[1,1,2,3,5,5]")]
    [DataRow("series_fill_linear(dynamic([null,1,null,5,null]), double(null), false)", "[null,1,3,5,null]")]
    [DataRow("series_fill_linear(dynamic([null,null]), double(null), false)", "[0,0]")]
    [DataRow("series_fill_linear(dynamic([-1,-1]), -1, true, 9)", "[9,9]")]
    [DataRow("series_fill_linear(dynamic([0,null,null,2]))", "[0,0,1,2]")]
    [DataRow("series_fill_linear(dynamic([-2,null,null,0]))", "[-2,-1,0,0]")]
    [DataRow("series_fill_linear(dynamic([1,null,-1,4]), -1)", "[1,null,3,4]")]
    [DataRow("series_fill_forward(dynamic([1,null,-1,4]), -1)", "[1,null,null,4]")]
    [DataRow("series_add(dynamic([1,2,null]), dynamic([3,4,5]))", "[4,6,null]")]
    [DataRow("series_add(dynamic([1,2]), dynamic([3]))", "[4,null]")]
    [DataRow("series_add(dynamic([1,\"x\",null]), dynamic([2,3,4]))", "[3,null,null]")]
    [DataRow("series_add(dynamic([1,2,null]), 2)", "[3,4,null]")]
    [DataRow("series_multiply(2, dynamic([1,2,null]))", "[2,4,null]")]
    [DataRow("series_subtract(dynamic([1,2]), dynamic([2,4]))", "[-1,-2]")]
    [DataRow("series_divide(dynamic([0,-1,1]), dynamic([0,0,0]))", "[\"NaN\",\"-Infinity\",\"Infinity\"]")]
    [DataRow("series_add(series_divide(dynamic([1,-1,0]), 0), 1)", "[\"Infinity\",\"-Infinity\",\"NaN\"]")]
    [DataRow("series_fill_linear(series_divide(dynamic([1,0,4,0,3]), dynamic([1,0,1,0,1])))", "[1,2.5,4,3.5,3]")]
    [DataRow("series_fill_forward(series_divide(dynamic([1,0,4]), dynamic([1,0,1])))", "[1,\"NaN\",4]")]
    [DataRow("series_add(dynamic([null,null]), 1)", "[null,null]")]
    [DataRow("series_add(dynamic([]), 1)", "[]")]
    public async Task SeriesFunctions_MatchAdxExamples(string expression, string expected)
    {
        (await SquashedLastLineOfResult($"print result = {expression}")).Should().Be(expected);
    }

    [TestMethod]
    public async Task SeriesFillLinear_MixedNumericTypes()
    {
        var result = await SquashedLastLineOfResult(
            "print series_fill_linear(dynamic([0,null,null,2.0]))");
        result.Should().Be("[0,0.6666666666666666,1.3333333333333333,2.0]");
        result = await SquashedLastLineOfResult(
            "print series_fill_linear(dynamic([0,null,null,2,4.0]))");
        result.Should().Be("[0,0.6666666666666666,1.3333333333333333,2,4.0]");
    }

    [TestMethod]
    public async Task SeriesFunctions_NullAndInvalidInputs()
    {
        (await LastLineOfResult("print series_add(dynamic(null), dynamic([1,2]))")).Should().Be("<null>");
        (await LastLineOfResult("print series_add(dynamic([1,2]), long(null))")).Should().Be("<null>");
        (await LastLineOfResult("print series_fill_linear(dynamic([1,null,\"x\",null,5]))"))
            .Should().Be("<null>");
        (await LastLineOfResult("print series_add(dynamic([\"x\",\"y\"]), 1)")).Should().Be("<null>");
    }

    [TestMethod]
    public async Task SeriesFunctions_WorkOverColumnsAndMakeSeries()
    {
        var result = await SquashedLastLineOfResult(
            "datatable(g:string, x:long, v:long)['a',0,2,'a',2,6,'b',0,4,'b',2,8] " +
            "| make-series s=sum(v) default=long(null) on x from 0 to 3 step 1 by g " +
            "| extend filled=series_fill_linear(s) | extend doubled=series_multiply(filled, 2) " +
            "| order by g asc | project doubled");
        result.Should().Be("[8,12,16]");
    }

    [TestMethod]
    public async Task SeriesDivide_NonFiniteResultsSerialize()
    {
        var result = await Result("print result = series_divide(dynamic([1,0]), 0)");
        result.ToJsonString().Should().Contain("\"Infinity\"").And.Contain("\"NaN\"");
    }
}
