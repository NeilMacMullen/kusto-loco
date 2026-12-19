using System.Text.Json.Nodes;
using AwesomeAssertions;

namespace BasicTests;

[TestClass]
public class UnicodeCodepointsFunctionTests : TestMethods
{
    [TestMethod]
    public async Task UnicodeCodepoints_RoundTripSupplementaryCharacters()
    {
        var result = await Result("""
            print
                codepoints = unicode_codepoints_from_string("A😀"),
                text = unicode_codepoints_to_string(dynamic([65, 128512])),
                utf8 = to_utf8("A😀")
            """);

        result.Error.Should().BeEmpty();
        ((JsonNode)result.GetRow(0)[0]!).ToJsonString().Should().Be("[65,128512]");
        result.GetRow(0)[1].Should().Be("A😀");
        ((JsonNode)result.GetRow(0)[2]!).ToJsonString().Should().Be("[65,240,159,152,128]");
    }

    [TestMethod]
    public async Task UnicodeCodepointsToString_ReturnsNullForInvalidCodepoint()
    {
        var result = await Result("print text = unicode_codepoints_to_string(dynamic([1114112]))");

        result.Error.Should().BeEmpty();
        result.GetRow(0)[0].Should().BeNull();
    }

    [TestMethod]
    public async Task UnicodeFunctions_HandleColumnarValues()
    {
        var result = await Result("""
            datatable(value:string) ["A😀", "é"]
            | project codepoints = unicode_codepoints_from_string(value),
                      text = unicode_codepoints_to_string(unicode_codepoints_from_string(value)),
                      utf8 = to_utf8(value)
            """);

        result.Error.Should().BeEmpty();
        ((JsonNode)result.GetRow(0)[0]!).ToJsonString().Should().Be("[65,128512]");
        result.GetRow(0)[1].Should().Be("A😀");
        ((JsonNode)result.GetRow(0)[2]!).ToJsonString().Should().Be("[65,240,159,152,128]");
        ((JsonNode)result.GetRow(1)[0]!).ToJsonString().Should().Be("[233]");
        result.GetRow(1)[1].Should().Be("é");
        ((JsonNode)result.GetRow(1)[2]!).ToJsonString().Should().Be("[195,169]");
    }
}
