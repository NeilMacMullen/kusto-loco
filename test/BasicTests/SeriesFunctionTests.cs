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

    [TestMethod]
    [DataRow("series_abs(dynamic([-2,0,3,null,\"x\"]))", "[2,0,3,null,null]")]
    [DataRow("series_sign(dynamic([-2,0,3]))", "[-1,0,1]")]
    [DataRow("series_ceiling(dynamic([-1.5,1.5,2]))", "[-1,2,2]")]
    [DataRow("series_floor(dynamic([-1.5,1.5,2]))", "[-2,1,2]")]
    [DataRow("series_exp(dynamic([0,null]))", "[1,null]")]
    [DataRow("series_log(dynamic([1,0,-1]))", "[0,\"-Infinity\",\"NaN\"]")]
    [DataRow("series_sin(dynamic([0]))", "[0]")]
    [DataRow("series_cos(dynamic([0]))", "[1]")]
    [DataRow("series_tan(dynamic([0]))", "[0]")]
    [DataRow("series_asin(dynamic([0,2]))", "[0,\"NaN\"]")]
    [DataRow("series_acos(dynamic([1,2]))", "[0,\"NaN\"]")]
    [DataRow("series_atan(dynamic([0]))", "[0]")]
    [DataRow("series_pow(dynamic([2,3,null]), 2)", "[4,9,null]")]
    [DataRow("series_pow(2, dynamic([2,3]))", "[4,8]")]
    [DataRow("series_equals(dynamic([1,2,null]), dynamic([1,3]))", "[true,false,null]")]
    [DataRow("series_not_equals(dynamic([1,2]), 2)", "[true,false]")]
    [DataRow("series_greater(dynamic([1,2]), 1)", "[false,true]")]
    [DataRow("series_greater_equals(dynamic([1,2]), 1)", "[true,true]")]
    [DataRow("series_less(1, dynamic([1,2]))", "[false,true]")]
    [DataRow("series_less_equals(dynamic([1,2]), 1)", "[true,false]")]
    [DataRow("series_equals(dynamic([9007199254740992,9007199254740993]), dynamic([9007199254740993,9007199254740993]))", "[false,true]")]
    [DataRow("series_abs(dynamic([\"x\",null]))", "[null,null]")]
    [DataRow("series_greater(dynamic([\"x\"]), 1)", "[null]")]
    [DataRow("series_pow(dynamic([\"x\"]), 2)", "[null]")]
    [DataRow("series_sign(dynamic([-1.5,0.0,1.5]))", "[-1,0,1]")]
    [DataRow("series_cos(dynamic([]))", "[]")]
    public async Task SeriesMathAndComparisons(string expression, string expected)
    {
        (await SquashedLastLineOfResult($"print result = {expression}")).Should().Be(expected);
    }

    [TestMethod]
    public async Task SeriesStatisticsAndCorrelation()
    {
        (await SquashedLastLineOfResult(
            "print s=series_stats_dynamic(dynamic([3,1,5,1])) | project pack_array(s.min, s.min_idx, s.max, s.max_idx, s.avg, s.variance, s.sum, s.len)"))
            .Should().Be("[1,1,5,2,2.5,3.6666666666666665,10,4]");
        (await SquashedLastLineOfResult(
            "print s=series_stats_dynamic(dynamic([null,2,4]), true) | project pack_array(s.min_idx, s.avg, s.variance)"))
            .Should().Be("[1,3,2]");
        (await LastLineOfResult("print series_stats_dynamic(dynamic([1,null,3]))")).Should().Be("<null>");
        (await LastLineOfResult("print series_stats_dynamic(dynamic([null,null]), true)")).Should().Be("<null>");
        (await LastLineOfResult("print series_abs(dynamic(null))")).Should().Be("<null>");
        (await LastLineOfResult("print round(series_pearson_correlation(dynamic([1,2,3]), dynamic([3,2,1])), 12)"))
            .Should().Be("-1");
        (await LastLineOfResult("print series_pearson_correlation(dynamic([1,2]), dynamic([1]))"))
            .Should().Be("<null>");
        (await LastLineOfResult("print series_pearson_correlation(dynamic([1,null]), dynamic([1,2]))"))
            .Should().Be("<null>");
    }

    [TestMethod]
    [DataRow("series_dot_product(dynamic([1,2,3]), dynamic([4,5,6]))", "32")]
    [DataRow("series_dot_product(dynamic([1,null,3,7]), dynamic([2,4,5]))", "17")]
    [DataRow("series_dot_product(dynamic([\"x\",null]), dynamic([1,2]))", "0")]
    [DataRow("series_dot_product(2, dynamic([1,2,3]))", "12")]
    [DataRow("series_dot_product(dynamic([1,2,3]), 2)", "12")]
    [DataRow("series_dot_product(dynamic([]), dynamic([1]))", "<null>")]
    [DataRow("series_dot_product(dynamic(null), dynamic([1]))", "<null>")]
    [DataRow("series_sum(dynamic([1,2,3,4]))", "10")]
    [DataRow("series_magnitude(dynamic([3,4]))", "5")]
    public async Task SeriesDotProduct(string expression, string expected)
    {
        (await LastLineOfResult($"print result = {expression}")).Should().Be(expected);
    }

    [TestMethod]
    public async Task SeriesMathAndCorrelation_WorkOverColumns()
    {
        (await SquashedLastLineOfResult(
            "datatable(a:dynamic, b:dynamic)[dynamic([1,2]), dynamic([2,4]), dynamic([-1,0]), dynamic([0,1])] " +
            "| extend x=series_abs(a), r=round(series_pearson_correlation(a,b), 12), d=series_dot_product(a,b) | project pack_array(x,r,d)"))
            .Should().Be("[[1,0],1,0]");
    }
}
