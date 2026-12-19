//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class BinaryAllAggregate : IAggregateImpl
{
    private readonly Func<long, long, long> _operation;

    private BinaryAllAggregate(Func<long, long, long> operation) => _operation = operation;

    public EvaluationResult Invoke(ITableChunk chunk, ColumnarResult[] arguments)
    {
        MyDebug.Assert(arguments.Length == 1);
        var column = (GenericTypedBaseColumnOflong)arguments[0].Column;
        long? result = null;
        for (var i = 0; i < chunk.RowCount; i++)
        {
            var value = column[column.RowCount == 1 ? 0 : i];
            if (value.HasValue)
                result = result.HasValue ? _operation(result.Value, value.Value) : value.Value;
        }

        return new ScalarResult(ScalarTypes.Long, result);
    }

    internal static void Register(Dictionary<FunctionSymbol, AggregateInfo> aggregates)
    {
        aggregates.Add(Aggregates.BinaryAllAnd, new AggregateInfo(
            new AggregateOverloadInfo(new BinaryAllAggregate((left, right) => left & right), ScalarTypes.Long, ScalarTypes.Long)));
        aggregates.Add(Aggregates.BinaryAllOr, new AggregateInfo(
            new AggregateOverloadInfo(new BinaryAllAggregate((left, right) => left | right), ScalarTypes.Long, ScalarTypes.Long)));
        aggregates.Add(Aggregates.BinaryAllXor, new AggregateInfo(
            new AggregateOverloadInfo(new BinaryAllAggregate((left, right) => left ^ right), ScalarTypes.Long, ScalarTypes.Long)));
    }
}
