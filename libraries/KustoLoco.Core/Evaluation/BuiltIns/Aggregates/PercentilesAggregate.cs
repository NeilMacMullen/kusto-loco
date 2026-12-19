//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal sealed class PercentilesAggregate : IAggregateImplWithRawArguments
{
    private readonly bool _weighted;
    private readonly bool _array;
    private readonly bool _single;

    private PercentilesAggregate(bool weighted, bool array, bool single = false)
    {
        _weighted = weighted;
        _array = array;
        _single = single;
    }

    public EvaluationResult Invoke(ITableChunk chunk, EvaluationResult[] arguments, TypeSymbol resultType)
    {
        var percentileIndex = _weighted ? 2 : 1;
        var percentiles = ReadPercentiles(arguments, percentileIndex);
        var samples = new List<(IComparable Value, long Weight)>();
        decimal totalWeight = 0;
        for (var row = 0; row < chunk.RowCount; row++)
        {
            var value = GetValue(arguments[0], row);
            var weight = _weighted ? GetValue(arguments[1], row) : 1L;
            if (value == null || weight == null)
                continue;

            var count = Convert.ToInt64(weight, CultureInfo.InvariantCulture);
            if (count < 0)
                throw new InvalidOperationException("Percentile weights must not be negative.");
            if (count > 0)
            {
                samples.Add(((IComparable)value, count));
                totalWeight += count;
            }
        }
        samples.Sort((left, right) => left.Value.CompareTo(right.Value));
        var cumulativeWeights = new decimal[samples.Count];
        decimal cumulativeWeight = 0;
        for (var i = 0; i < samples.Count; i++)
        {
            cumulativeWeight += samples[i].Weight;
            cumulativeWeights[i] = cumulativeWeight;
        }

        var valueType = resultType is TupleSymbol tuple ? tuple.Columns[0].Type
            : _array ? (arguments[0].Type == ScalarTypes.Decimal ? ScalarTypes.Real : arguments[0].Type)
            : resultType;
        object? Quantile(double percentile)
        {
            if (samples.Count == 0)
                return null;

            var rank = decimal.Ceiling(totalWeight * ((decimal)percentile / 100));
            var low = 0;
            var high = samples.Count - 1;
            while (low < high)
            {
                var middle = low + (high - low) / 2;
                if (cumulativeWeights[middle] >= rank)
                    high = middle;
                else
                    low = middle + 1;
            }

            var value = samples[low].Value;
            if (valueType == ScalarTypes.Int)
                return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            if (valueType == ScalarTypes.Long)
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            if (valueType == ScalarTypes.Decimal)
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            return Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }

        var values = percentiles.Select(Quantile).ToArray();
        if (_array)
        {
            var array = new JsonArray();
            foreach (var value in values)
                array.Add(value == null ? null : JsonValue.Create(value));
            return new ScalarResult(ScalarTypes.Dynamic, array);
        }

        return _single ? new ScalarResult(resultType, values[0]) : new RowResult(values);
    }

    private static object? GetValue(EvaluationResult argument, int row) => argument switch
    {
        ScalarResult scalar => scalar.Value,
        ColumnarResult column => column.Column.GetRawDataValue(row),
        _ => throw new InvalidOperationException("Expected a scalar or columnar aggregate argument.")
    };

    private static List<double> ReadPercentiles(EvaluationResult[] arguments, int start)
    {
        var result = new List<double>();
        for (var i = start; i < arguments.Length; i++)
        {
            if (arguments[i] is not ScalarResult scalar)
                throw new InvalidOperationException("Percentiles must be constant.");
            var value = scalar.Value;
            if (value is JsonArray array)
            {
                foreach (var item in array)
                {
                    if (item is not JsonValue json ||
                        !double.TryParse(json.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                        throw new InvalidOperationException("Percentiles must be numeric values.");
                    AddPercentile(result, number);
                }
            }
            else if (value is int or long or double or decimal)
            {
                AddPercentile(result, Convert.ToDouble(value, CultureInfo.InvariantCulture));
            }
            else
            {
                throw new InvalidOperationException("Percentiles must be numeric values.");
            }
        }

        return result;
    }

    private static void AddPercentile(List<double> result, double percentile)
    {
        if (!double.IsFinite(percentile) || percentile < 0 || percentile > 100)
            throw new InvalidOperationException("Percentiles must be between 0 and 100.");
        result.Add(percentile);
    }

    internal static void Register(Dictionary<FunctionSymbol, AggregateInfo> aggregates)
    {
        void Add(FunctionSymbol symbol, bool weighted, bool array, bool single = false)
        {
            var impl = new PercentilesAggregate(weighted, array, single);
            var types = new[] { ScalarTypes.Int, ScalarTypes.Long, ScalarTypes.Real, ScalarTypes.Decimal };
            var overloads = types.Select(type =>
            {
                var returnType = single
                    ? (type == ScalarTypes.Int ? ScalarTypes.Long : type == ScalarTypes.Decimal ? ScalarTypes.Real : type)
                    : ScalarTypes.Dynamic;
                return weighted
                    ? new AggregateOverloadInfo(impl, returnType, 2, true, type, ScalarTypes.Long)
                    : new AggregateOverloadInfo(impl, returnType, 1, true, type);
            }).ToArray();
            aggregates.Add(symbol, new AggregateInfo(overloads));
        }

        Add(Aggregates.Percentiles, false, false);
        Add(Aggregates.PercentilesArray, false, true);
        Add(Aggregates.PercentileW, true, false, true);
        Add(Aggregates.PercentilesW, true, false);
        Add(Aggregates.PercentilesWArray, true, true);
    }
}
