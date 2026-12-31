//
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Linq;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.Util;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class LegacyCollectionAggregate(IAggregateImpl inner) : IAggregateImpl
{
    public EvaluationResult Invoke(ITableChunk chunk, ColumnarResult[] arguments)
    {
        if (arguments.Length == 1)
        {
            var maxSize = new ColumnarResult(ColumnHelpers.CreateFromScalar(128L, ScalarTypes.Long, arguments[0].RowCount));
            arguments = [arguments[0], maxSize];
        }

        return inner.Invoke(chunk, arguments);
    }

    internal static void Register(Dictionary<FunctionSymbol, AggregateInfo> aggregates)
    {
        void Add(FunctionSymbol alias, FunctionSymbol original)
        {
            var overloads = aggregates[original].Overloads.Select(overload =>
                new AggregateOverloadInfo(new LegacyCollectionAggregate(overload.AggregateImpl),
                    overload.ReturnType, overload.ParameterTypes.ToArray())).ToArray();
            aggregates.Add(alias, new AggregateInfo(overloads));
        }

        Add(Aggregates.MakeDictionary, Aggregates.MakeBag);
        Add(Aggregates.MakeList_Deprecated, Aggregates.MakeList);
        Add(Aggregates.MakeSet_Deprecated, Aggregates.MakeSet);
    }
}
