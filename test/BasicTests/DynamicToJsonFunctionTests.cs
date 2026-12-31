using System.Text.Json.Nodes;
using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class DynamicToJsonFunctionTests : TestMethods
{
    [TestMethod]
    public async Task DynamicToJson_SerializesDynamicValuesAsJson()
    {
        var result = await Result("""
            print json = dynamic_to_json(dynamic({"name":"Kusto","count":2}))
            """);

        result.Error.Should().BeEmpty();
        var json = JsonNode.Parse((string)result.GetRow(0)[0]!);
        json!["name"]!.GetValue<string>().Should().Be("Kusto");
        json["count"]!.GetValue<int>().Should().Be(2);
    }

    [TestMethod]
    public async Task DynamicToJson_SerializesDynamicColumnValues()
    {
        var result = await Result("""
            datatable(value:dynamic) [dynamic({"name":"first"}), dynamic([1,2])]
            | project json = dynamic_to_json(value)
            """);

        result.Error.Should().BeEmpty();
        JsonNode.Parse((string)result.GetRow(0)[0]!)!["name"]!.GetValue<string>().Should().Be("first");
        JsonNode.Parse((string)result.GetRow(1)[0]!).Should().BeOfType<JsonArray>();
    }
}
