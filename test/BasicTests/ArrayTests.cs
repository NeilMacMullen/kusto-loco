using AwesomeAssertions;
using NotNullStrings;

namespace BasicTests;

[TestClass]
public class ArrayTests : TestMethods
{
    [TestMethod]
    public async Task ArrayLengthFunction_Scalar()
    {
        var query = "print result = array_length(dynamic([1,2,3]))";
        var result = await LastLineOfResult(query);
        result.Should().Be("3");
    }

    [TestMethod]
    public async Task ArrayReverseFunction_Scalar()
    {
        var query = "print result = array_reverse(dynamic([1,2,3]))";
        var result = await LastLineOfResult(query);
        result
            .Tokenize("\r\n ")
            .JoinString("")
            .Should().Be("[3,2,1]");
    }

    [TestMethod]
    public async Task StrcatArrayFunction_Scalar()
    {
        var query = "print str = strcat_array(dynamic([1, 2, 3]), '->')";
        var result = await LastLineOfResult(query);
        result.Should().Be("1->2->3");
    }

    [TestMethod]
    public async Task ArrayConcatFunction_Scalar()
    {
        var query = "print result = strcat_array(array_concat(dynamic([1,2]), dynamic([3,4])), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("1,2,3,4");
    }

    [TestMethod]
    public async Task ArrayConcatFunction_Columnar()
    {
        var query = "datatable(a:dynamic, b:dynamic, c:dynamic)[dynamic([1,2]), dynamic([3]), dynamic([4,5])] | project result = strcat_array(array_concat(a, b, c), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("1,2,3,4,5");
    }

    [TestMethod]
    public async Task ArrayIffFunction_Scalar()
    {
        var query = "print result = strcat_array(array_iff(dynamic([true,false,true]), dynamic([1,2,3]), dynamic([4,5,6])), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("1,5,3");
    }

    [TestMethod]
    public async Task ArrayIndexOfFunction_Scalar()
    {
        var query = "print result = array_index_of(dynamic([1,2,3,2]), 2)";
        var result = await LastLineOfResult(query);
        result.Should().Be("1");
    }

    [TestMethod]
    public async Task ArraySliceFunction_Scalar()
    {
        var query = "print result = array_slice(dynamic([1,2,3,4]), 1, 2)";
        var result = await SquashedLastLineOfResult(query);
        result.Should().Be("[2,3]");
    }

    [TestMethod]
    public async Task ArraySplitFunction_Scalar()
    {
        var query = "print result = array_split(dynamic([1,2,3,4,5]), dynamic([1,3]))";
        var result = await SquashedLastLineOfResult(query);
        result.Should().Be("[[1],[2,3],[4,5]]");
    }

    [TestMethod]
    public async Task ArraySumFunction_Scalar()
    {
        var query = "print result = array_sum(dynamic([1,2,3,4]))";
        var result = await LastLineOfResult(query);
        result.Should().Be("10");
    }

    [TestMethod]
    public async Task ArraySortAscFunction_Scalar()
    {
        var query = "print result = strcat_array(array_sort_asc(dynamic([3,1,2])), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("1,2,3");
    }

    [TestMethod]
    public async Task ArraySortDescFunction_Scalar()
    {
        var query = "print result = strcat_array(array_sort_desc(dynamic([3,1,2])), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("3,2,1");
    }

    [TestMethod]
    public async Task ArrayRotateLeftFunction_Scalar()
    {
        var query = "print result = strcat_array(array_rotate_left(dynamic([1,2,3,4,5]), 2), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("3,4,5,1,2");
    }

    [TestMethod]
    public async Task ArrayRotateRightFunction_Scalar()
    {
        var query = "print result = strcat_array(array_rotate_right(dynamic([1,2,3,4,5]), 2), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("4,5,1,2,3");
    }

    [TestMethod]
    public async Task ArrayShiftLeftFunction_Scalar()
    {
        var query = "print result = strcat_array(array_shift_left(dynamic([1,2,3,4]), 2, 0), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("3,4,0,0");
    }

    [TestMethod]
    public async Task ArrayShiftRightFunction_Scalar()
    {
        var query = "print result = strcat_array(array_shift_right(dynamic([1,2,3,4]), 2, 0), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("0,0,1,2");
    }

    [TestMethod]
    public async Task ArrayShiftLeftFunction_NegativeShift()
    {
        var query = "print result = strcat_array(array_shift_left(dynamic([1,2,3,4]), -1, 0), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("0,1,2,3");
    }

    [TestMethod]
    public async Task ArrayShiftRightFunction_NegativeShift()
    {
        var query = "print result = strcat_array(array_shift_right(dynamic([1,2,3,4]), -1, 0), ',')";
        var result = await LastLineOfResult(query);
        result.Should().Be("2,3,4,0");
    }

    [TestMethod]
    public async Task ArrayShiftFunction_DefaultValueOmitted()
    {
        var query = "print result = array_shift_left(dynamic([1,2,3]), 1)";
        var result = await SquashedLastLineOfResult(query);
        result.Should().Be("[2,3,null]");
    }

    [TestMethod]
    public async Task ArrayShiftFunction_DefaultValueOmittedForStrings()
    {
        var query = "print result = array_shift_left(dynamic([\"a\",\"b\",\"c\"]), 1)";
        var result = await SquashedLastLineOfResult(query);
        result.Should().Be("[\"b\",\"c\",\"\"]");
    }
}
