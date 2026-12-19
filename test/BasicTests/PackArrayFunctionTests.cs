using System.Text.Json.Nodes;
using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class PackArrayFunctionTests : TestMethods
{
    [TestMethod]
    public async Task PackArray_PacksScalarAndDynamicValues()
    {
        var result = await Result("""
            print packed = pack_array(1, "two", int(null), dynamic({"value":3}))
            """);

        result.Error.Should().BeEmpty();
        ((JsonNode)result.GetRow(0)[0]!).ToJsonString().Should().Be("""[1,"two",null,{"value":3}]""");
    }

    [TestMethod]
    public async Task PackArray_PacksValuesForEachRow()
    {
        var result = await Result("""
            datatable(value:long, label:string) [1, "a", 2, "b"]
            | project packed = pack_array(value, label)
            """);

        result.Error.Should().BeEmpty();
        ((JsonNode)result.GetRow(0)[0]!).ToJsonString().Should().Be("""[1,"a"]""");
        ((JsonNode)result.GetRow(1)[0]!).ToJsonString().Should().Be("""[2,"b"]""");
    }

}
