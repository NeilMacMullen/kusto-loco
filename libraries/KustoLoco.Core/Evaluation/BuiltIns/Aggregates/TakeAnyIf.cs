//
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Diagnostics;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class TakeAnyIfFunctionImpl : IAggregateImpl
{
    public EvaluationResult Invoke(ITableChunk chunk, ColumnarResult[] arguments)
    {
        MyDebug.Assert(arguments.Length == 2);

        var valueColumn = arguments[0].Column;
        var predicateColumn = arguments[1].Column;
        for (var row = 0; row < predicateColumn.RowCount; row++)
        {
            if (predicateColumn.GetRawDataValue(row) is true)
                return new ScalarResult(valueColumn.Type, valueColumn.GetRawDataValue(row));
        }

        return new ScalarResult(valueColumn.Type, null);
    }
}

internal static class TakeAnyIfAggregate
{
    internal static void Register(Dictionary<FunctionSymbol, AggregateInfo> aggregates)
    {
        aggregates.Add(
            Aggregates.TakeAnyIf,
            new AggregateInfo(
                new AggregateOverloadInfo(new TakeAnyIfFunctionImpl(), ScalarTypes.Dynamic,
                    ScalarTypes.Unknown, ScalarTypes.Bool)));
    }
}
