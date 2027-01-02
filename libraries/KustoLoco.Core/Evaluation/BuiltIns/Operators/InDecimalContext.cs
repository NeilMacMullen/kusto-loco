using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

public class InDecimalContext
{
    public decimal LastA;
    public decimal?[] LastDecimalArray = [];
    public JsonNode LastNode = new JsonObject();
    public bool LastResult;
}
