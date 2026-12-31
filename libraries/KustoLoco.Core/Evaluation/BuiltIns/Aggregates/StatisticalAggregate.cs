//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class StatisticalAggregate(bool covariance, bool population, bool standardDeviation, bool conditional)
    : IAggregateImplWithRawArguments
{
    public EvaluationResult Invoke(ITableChunk chunk, EvaluationResult[] arguments, TypeSymbol resultType)
    {
        long count = 0;
        double meanX = 0, meanY = 0, product = 0;
        object? originX = null, originY = null;
        for (var row = 0; row < chunk.RowCount; row++)
        {
            if (conditional && GetValue(arguments[covariance ? 2 : 1], row) is not true)
                continue;

            var rawX = GetValue(arguments[0], row);
            var rawY = covariance ? GetValue(arguments[1], row) : rawX;
            if (rawX == null || rawY == null)
                continue;

            originX ??= rawX;
            originY ??= rawY;
            var x = ToDouble(rawX, originX);
            var y = ToDouble(rawY, originY);
            count++;
            var deltaX = x - meanX;
            meanX += deltaX / count;
            meanY += (y - meanY) / count;
            product += deltaX * (y - meanY);
        }

        double? result;
        if (count == 0)
            result = !covariance && !population ? 0.0 : null;
        else if (!population && count == 1)
            result = null;
        else
        {
            result = product / (population ? count : count - 1);
            if (standardDeviation)
                result = Math.Sqrt(Math.Max(0, result.Value));
        }

        return new ScalarResult(ScalarTypes.Real, result);
    }

    private static double ToDouble(object value, object origin) => value switch
    {
        TimeSpan span => (double)((decimal)span.Ticks - ((TimeSpan)origin).Ticks),
        DateTime date => date.Ticks - ((DateTime)origin).Ticks,
        long number => (double)((decimal)number - (long)origin),
        _ => Convert.ToDouble(value, CultureInfo.InvariantCulture)
    };

    private static object? GetValue(EvaluationResult argument, int row) => argument switch
    {
        ScalarResult scalar => scalar.Value,
        ColumnarResult column => column.Column.GetRawDataValue(row),
        _ => throw new InvalidOperationException("Expected a scalar or columnar aggregate argument.")
    };

    internal static void Register(Dictionary<FunctionSymbol, AggregateInfo> aggregates)
    {
        var numericTypes = new[] { ScalarTypes.Int, ScalarTypes.Long, ScalarTypes.Real, ScalarTypes.Decimal, ScalarTypes.TimeSpan, ScalarTypes.DateTime };
        void Add(FunctionSymbol symbol, bool covariance = false, bool population = false, bool standardDeviation = false, bool conditional = false)
        {
            var impl = new StatisticalAggregate(covariance, population, standardDeviation, conditional);
            var signatures = covariance
                ? from x in numericTypes from y in numericTypes select new TypeSymbol[] { x, y }
                : numericTypes.Select(x => new TypeSymbol[] { x });
            var overloads = signatures.Select(types => new AggregateOverloadInfo(impl, ScalarTypes.Real,
                conditional ? types.Append(ScalarTypes.Bool).ToArray() : types)).ToArray();
            aggregates.Add(symbol, new AggregateInfo(overloads));
        }

        Add(Aggregates.Covariance, covariance: true);
        Add(Aggregates.CovarianceIf, covariance: true, conditional: true);
        Add(Aggregates.Covariancep, covariance: true, population: true);
        Add(Aggregates.CovariancepIf, covariance: true, population: true, conditional: true);
        Add(Aggregates.Stdev, standardDeviation: true);
        Add(Aggregates.StdevIf, standardDeviation: true, conditional: true);
        Add(Aggregates.Stdevp, population: true, standardDeviation: true);
        Add(Aggregates.Variance);
        Add(Aggregates.VarianceIf, conditional: true);
        Add(Aggregates.Variancep, population: true);
        Add(Aggregates.VariancepIf, population: true, conditional: true);
    }
}
