using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class ToUtf8FunctionImpl : IScalarFunctionImpl
{
    public ScalarResult InvokeScalar(ScalarResult[] arguments)
        => new(ScalarTypes.Dynamic, Convert((string?)arguments[0].Value));

    public ColumnarResult InvokeColumnar(ColumnarResult[] arguments)
    {
        var column = (GenericTypedBaseColumnOfstring)arguments[0].Column;
        var data = NullableSetBuilderOfJsonNode.CreateFixed(column.RowCount);
        for (var row = 0; row < column.RowCount; row++)
            data[row] = Convert(column[row]);

        return new ColumnarResult(GenericColumnFactoryOfJsonNode.CreateFromDataSet(data.ToNullableSet()));
    }

    internal static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions)
    {
        var symbol = GlobalState.Default.Functions.Single(function => function.Name == "to_utf8");
        functions.Add(symbol, new ScalarFunctionInfo(
            new ScalarOverloadInfo(new ToUtf8FunctionImpl(), ScalarTypes.Dynamic, ScalarTypes.String)));
    }

    private static JsonNode? Convert(string? value)
    {
        if (value is null) return null;
        var result = new JsonArray();
        foreach (var utf8Byte in Encoding.UTF8.GetBytes(value))
            result.Add(utf8Byte);
        return result;
    }
}
