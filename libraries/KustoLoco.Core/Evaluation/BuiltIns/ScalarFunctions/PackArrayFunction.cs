using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class PackArrayFunctionImpl : IScalarFunctionImpl
{
    private const int MaxArguments = 64;

    public ScalarResult InvokeScalar(ScalarResult[] arguments)
    {
        var array = new JsonArray();
        foreach (var argument in arguments)
            array.Add(ToJsonNode(argument.Value));
        return new ScalarResult(ScalarTypes.Dynamic, array);
    }

    public ColumnarResult InvokeColumnar(ColumnarResult[] arguments)
    {
        var rowCount = arguments[0].Column.RowCount;
        var data = NullableSetBuilderOfJsonNode.CreateFixed(rowCount);
        for (var row = 0; row < rowCount; row++)
        {
            var array = new JsonArray();
            foreach (var argument in arguments)
                array.Add(ToJsonNode(argument.Column.GetRawDataValue(row)));
            data[row] = array;
        }

        return new ColumnarResult(GenericColumnFactoryOfJsonNode.CreateFromDataSet(data.ToNullableSet()));
    }

    internal static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions)
    {
        var overloads = Enumerable.Range(1, MaxArguments)
            .Select(argumentCount => new ScalarOverloadInfo(
                new PackArrayFunctionImpl(),
                ScalarTypes.Dynamic,
                Enumerable.Repeat<TypeSymbol>(ScalarTypes.Unknown, argumentCount).ToArray()))
            .ToArray();
        var symbol = GlobalState.Default.Functions.Single(function => function.Name == "pack_array");
        functions.Add(symbol, new ScalarFunctionInfo(overloads));
    }

    private static JsonNode? ToJsonNode(object? value) => value switch
    {
        null => null,
        JsonNode node => node.DeepClone(),
        string text => JsonValue.Create(text),
        int number => JsonValue.Create(number),
        long number => JsonValue.Create(number),
        double number => JsonValue.Create(number),
        decimal number => JsonValue.Create(number),
        bool boolean => JsonValue.Create(boolean),
        DateTime dateTime => JsonValue.Create(dateTime),
        TimeSpan timeSpan => JsonValue.Create(timeSpan.ToString()),
        Guid guid => JsonValue.Create(guid),
        _ => JsonValue.Create(value.ToString())
    };
}
