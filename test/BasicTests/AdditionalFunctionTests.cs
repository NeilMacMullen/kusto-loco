using System.Globalization;
using AwesomeAssertions;
using NotNullStrings;

namespace BasicTests;

[TestClass]
public class AdditionalFunctionTests : TestMethods
{
    [TestMethod]
    public async Task SqrtFunction_Scalar()
    {
        var query = "print result = sqrt(16)";
        var result = await LastLineOfResult(query);
        result.Should().Be("4");
    }

    [TestMethod]
    public async Task PowFunction_Scalar()
    {
        var query = "print result = pow(2, 8)";
        var result = await LastLineOfResult(query);
        result.Should().Be("256");
    }

    [TestMethod]
    public async Task ExpFunction_Scalar()
    {
        var query = "print result = exp(1)";
        var result = await LastLineOfResult(query);
        double.Parse(result,CultureInfo.InvariantCulture).Should().BeApproximately(2.718, 0.01);
    }

    [TestMethod]
    public async Task Log10Function_Scalar()
    {
        var query = "print result = log10(1000)";
        var result = await LastLineOfResult(query);
        result.Should().Be("3");
    }

    [TestMethod]
    public async Task ToBoolFunction_Scalar()
    {
        var query = "print result = tobool('true')";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task IsNanFunction_Scalar()
    {
        var query = "print result = isnan(0.0/0.0)";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task IsInfFunction_Scalar()
    {
        var query = "print result = isinf(1.0/0.0)";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }
    

    [TestMethod]
    public async Task ToLowerFunction_Scalar()
    {
        var query = "print result = tolower('HELLO')";
        var result = await LastLineOfResult(query);
        result.Should().Be("hello");
    }

    [TestMethod]
    public async Task ToUpperFunction_Scalar()
    {
        var query = "print result = toupper('hello')";
        var result = await LastLineOfResult(query);
        result.Should().Be("HELLO");
    }

    [TestMethod]
    public async Task StrLenFunction_Scalar()
    {
        var query = "print result = strlen('hello')";
        var result = await LastLineOfResult(query);
        result.Should().Be("5");
    }


    [TestMethod]
    public async Task Bin_ZeroInterval_ShouldReturnError()
    {
        var query = "print c=bin(10, 0)";
        var result = await LastLineOfResult(query);
        result.Should().Be("<null>");
    }

    [TestMethod]
    public async Task ReplaceStringFunction_Scalar()
    {
        var query = "print result = replace_string('hello world', 'world', 'Kusto')";
        var result = await LastLineOfResult(query);
        result.Should().Be("hello Kusto");
    }

    [TestMethod]
    public async Task ReplaceRegexFunction_Scalar()
    {
        var query = "print result = replace_regex('hello 123 world', '[0-9]+', 'X')";
        var result = await LastLineOfResult(query);
        result.Should().Be("hello X world");
    }

    [TestMethod]
    public async Task ReplaceStringsFunction_Scalar()
    {
        var query = "print result = replace_strings('hello world', dynamic([\"hello\",\"world\"]), dynamic([\"goodbye\",\"Kusto\"]))";
        var result = await LastLineOfResult(query);
        result.Should().Be("goodbye Kusto");
    }

    [TestMethod]
    public async Task TranslateFunction_Scalar()
    {
        var query = "print result = translate('hello', 'el', 'ip')";
        var result = await LastLineOfResult(query);
        result.Should().Be("hippo");
    }

    [TestMethod]
    public async Task GetTypeFunction_Scalar()
    {
        var query = "print result = gettype(dynamic({\"a\":1}))";
        var result = await LastLineOfResult(query);
        result.Should().Be("dynamic");
    }

    [TestMethod]
    public async Task HashFunctions_Scalar()
    {
        var md5 = await LastLineOfResult("print result = hash_md5('abc')");
        md5.Should().Be("900150983cd24fb0d6963f7d28e17f72");
        var sha1 = await LastLineOfResult("print result = hash_sha1('abc')");
        sha1.Should().Be("a9993e364706816aba3e25717850c26c9cd0d89d");
    }

    [TestMethod]
    public async Task SampleOperator()
    {
        var query = "datatable(x:int) [1,2,3,4,5] | sample 2";
        var result = await ResultAsString(query);
        result.Should().Contain("1");
    }

    [TestMethod]
    public async Task SplitFunction_Scalar()
    {
        var query = "print result = split('a,b,c', ',')";
        var result = await LastLineOfResult(query);
        result
            .Tokenize("\r\n ")
            .JoinString("")
            .Should().Be("""["a","b","c"]""");
    }

    [TestMethod]
    public async Task StrcatFunction_Scalar()
    {
        var query = "print result = strcat('a', 'b', 'c')";
        var result = await LastLineOfResult(query);
        result.Should().Be("abc");
    }

    [TestMethod]
    public async Task StrcatDelimFunction_Scalar()
    {
        var query = "print result = strcat_delim(',', 'a', 'b', 'c')";
        var result = await LastLineOfResult(query);
        result.Should().Be("a,b,c");
    }

    [TestMethod]
    public async Task ReverseFunction_Scalar()
    {
        var query = "print result = reverse('abc')";
        var result = await LastLineOfResult(query);
        result.Should().Be("cba");
    }

    [TestMethod]
    public async Task IsEmptyFunction_Scalar()
    {
        var query = "print result = isempty('')";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task IsNotEmptyFunction_Scalar()
    {
        var query = "print result = isnotempty('abc')";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task IndexOfFunction_Scalar()
    {
        var query = "print result = indexof('hello world', 'world')";
        var result = await LastLineOfResult(query);
        result.Should().Be("6");
    }

    [TestMethod]
    public async Task AbsFunction_Scalar()
    {
        var query = "print result = abs(-42)";
        var result = await LastLineOfResult(query);
        result.Should().Be("42");
    }

    [TestMethod]
    public async Task RoundFunction_Scalar()
    {
        var query = "print result = round(3.14159, 2)";
        var result = await LastLineOfResult(query);
        result.Should().Be("3.14");
    }

    [TestMethod]
    public async Task LogFunction_Scalar()
    {
        var query = "print result = log(100)";
        var result = await LastLineOfResult(query);
        double.Parse(result, CultureInfo.InvariantCulture).Should().BeApproximately(4.605, 0.01);
    }

    [TestMethod]
    public async Task NowFunction_Scalar()
    {
        var query = "print result = now()";
        var result = await LastLineOfResult(query);
        result.Should().Contain("20"); // year prefix
    }

    [TestMethod]
    public async Task StartOfDayFunction_Scalar()
    {
        var query = "print result = startofday(datetime(2023-01-01 15:30:00))";
        var result = await LastLineOfResult(query);
        result.Should().Contain("2023-01-01 00:00:00");
    }

    [TestMethod]
    public async Task ToIntFunction_Scalar()
    {
        var query = "print result = toint('42')";
        var result = await LastLineOfResult(query);
        result.Should().Be("42");
    }

    [TestMethod]
    public async Task ToLongFunction_Scalar()
    {
        var query = "print result = tolong('42')";
        var result = await LastLineOfResult(query);
        result.Should().Be("42");
    }

    [TestMethod]
    public async Task ToRealFunction_Scalar()
    {
        var query = "print result = toreal('3.14')";
        var result = await LastLineOfResult(query);
        result.Should().Be("3.14");
    }

    [TestMethod]
    public async Task ToDecimalFunction_Scalar()
    {
        var query = "print result = todecimal('3.14')";
        var result = await LastLineOfResult(query);
        result.Should().Be("3.14");
    }

    [TestMethod]
    public async Task ToStringFunction_Scalar()
    {
        var query = "print result = tostring(42)";
        var result = await LastLineOfResult(query);
        result.Should().Be("42");
    }

    [TestMethod]
    public async Task ToDateTimeFunction_Scalar()
    {
        var query = "print result = todatetime('2023-01-01')";
        var result = await LastLineOfResult(query);
        result.Should().Contain("2023-01-01");
    }

    [TestMethod]
    public async Task ToTimespanFunction_Scalar()
    {
        var query = "print result = totimespan('01:00:00')";
        var result = await LastLineOfResult(query);
        result.Should().Contain("01:00:00");
    }

    [TestMethod]
    public async Task TimespanFromUnitFunctions_ConvertToKustoTimespan()
    {
        var result = await LastLineOfResult(
            "print a=timespan_from_ticks(123) == timespan(00:00:00.0000123), " +
            "b=timespan_from_microseconds(1) == timespan(00:00:00.000001), " +
            "c=timespan_from_seconds(1.5) == 1.5s, " +
            "d=timespan_from_milliseconds(1.5) == timespan(00:00:00.0015)");

        result.Should().Be("True,True,True,True");
    }

    [TestMethod]
    public async Task TimespanFromMicroseconds_PreservesNegativeValues()
    {
        var result = await LastLineOfResult(
            "print timespan_from_microseconds(-1000000) == -1s");

        result.Should().Be("True");
    }

    [TestMethod]
    public async Task ToGuidFunction_Scalar()
    {
        var query = "print result = toguid('d3c1a1e2-5b6a-4c2a-8e2b-1a2b3c4d5e6f')";
        var result = await LastLineOfResult(query);
        result.Should().Contain("d3c1a1e2-5b6a-4c2a-8e2b-1a2b3c4d5e6f");
    }

   
    [TestMethod]
    public async Task IsNullFunction_Scalar()
    {
        var query = "print result = isnull(int(null))";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task IsNotNullFunction_Scalar()
    {
        var query = "print result = isnotnull(42)";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task CoalesceFunction_Scalar()
    {
        var query = "print result = coalesce(int(null), 42)";
        var result = await LastLineOfResult(query);
        result.Should().Be("42");
    }

    [TestMethod]
    public async Task IffFunction_Scalar()
    {
        var query = "print result = iff(true, 'yes', 'no')";
        var result = await LastLineOfResult(query);
        result.Should().Be("yes");
    }

    [TestMethod]
    public async Task NotFunction_Scalar()
    {
        var query = "print result = not(false)";
        var result = await LastLineOfResult(query);
        result.Should().Be("True");
    }

    [TestMethod]
    public async Task GeoDistance2PointsFunction_Scalar()
    {
        var query = "print result = geo_distance_2points(0,0,1,1)";
        var result = await LastLineOfResult(query);
        double.Parse(result, CultureInfo.InvariantCulture).Should().BeInRange(157000, 158000);
    }

    [TestMethod]
    public async Task StrRepFunction_Scalar()
    {
        var query = "print result = strrep('ab', 3)";
        var result = await LastLineOfResult(query);
        result.Should().Be("ababab");
    }
    
  
}
