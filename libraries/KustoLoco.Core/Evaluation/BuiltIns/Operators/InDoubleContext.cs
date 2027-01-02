using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

public class InDoubleContext
{
    public double LastA;
    public double?[] LastDoubleArray = [];
    public JsonNode LastNode = new JsonObject();
    public bool LastResult;
}
