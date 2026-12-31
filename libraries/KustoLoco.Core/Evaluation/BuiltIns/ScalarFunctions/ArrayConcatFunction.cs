using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class ArrayConcatFunction : IScalarFunctionImpl
{
    public ScalarResult InvokeScalar(ScalarResult[] arguments)
    {
        var result = Concat(arguments.Select(argument => argument.Value));
        return new ScalarResult(ScalarTypes.Dynamic, result);
    }

    public ColumnarResult InvokeColumnar(ColumnarResult[] arguments)
    {
        var rowCount = arguments[0].Column.RowCount;
        var data = NullableSetBuilderOfJsonNode.CreateFixed(rowCount);

        for (var row = 0; row < rowCount; row++)
        {
            data[row] = Concat(arguments.Select(argument => argument.Column.GetRawDataValue(row)));
        }

        return new ColumnarResult(GenericColumnFactoryOfJsonNode.CreateFromDataSet(data.ToNullableSet()));
    }

    internal static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions)
    {
        var overload = new ScalarOverloadInfo(
            new ArrayConcatFunction(),
            true,
            ScalarTypes.Dynamic,
            ScalarTypes.Dynamic);
        functions.Add(Functions.ArrayConcat, new ScalarFunctionInfo(overload));
    }

    private static JsonArray? Concat(IEnumerable<object?> values)
    {
        var result = new JsonArray();
        foreach (var value in values)
        {
            if (value is not JsonArray array)
                return null;

            foreach (var item in array)
            {
                if (item is JsonArray nestedArray)
                {
                    foreach (var nestedItem in JsonArrayHelper.ClonedItems(nestedArray))
                        result.Add(nestedItem);
                }
                else
                {
                    result.Add(item?.DeepClone());
                }
            }
        }

        return result;
    }
}
