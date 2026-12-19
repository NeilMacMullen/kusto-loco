//
// Licensed under the MIT License.

using KustoLoco.Core.DataSource;

namespace KustoLoco.Core.Evaluation.BuiltIns;

internal interface IAggregateImpl
{
    EvaluationResult Invoke(ITableChunk chunk, ColumnarResult[] arguments);
}

internal interface IAggregateImplWithRawArguments : IAggregateImpl
{
    EvaluationResult Invoke(ITableChunk chunk, EvaluationResult[] arguments, Kusto.Language.Symbols.TypeSymbol resultType);

    EvaluationResult IAggregateImpl.Invoke(ITableChunk chunk, ColumnarResult[] arguments) =>
        throw new System.InvalidOperationException("This aggregate requires its original arguments.");
}
