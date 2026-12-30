//
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

internal static class SeriesFunctions
{
    public static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions)
    {
        Register(functions, Functions.SeriesAdd, args => Arithmetic(args, (a, b) => a + b, (a, b) => a + b), 2);
        Register(functions, Functions.SeriesSubtract, args => Arithmetic(args, (a, b) => a - b, (a, b) => a - b), 2);
        Register(functions, Functions.SeriesMultiply, args => Arithmetic(args, (a, b) => a * b, (a, b) => a * b), 2);
        Register(functions, Functions.SeriesDivide, args => Arithmetic(args, (a, b) => a / b, null), 2);
        Register(functions, Functions.SeriesFillForward, args => FillDirectional(args, false), 1, 2);
        Register(functions, Functions.SeriesFillBackwards, args => FillDirectional(args, true), 1, 2);
        Register(functions, Functions.SeriesFillConst, FillConst, 2, 3);
        Register(functions, Functions.SeriesFillLinear, FillLinear, 1, 2, 3, 4);
    }

    private static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions, FunctionSymbol symbol,
        Func<object?[], JsonNode?> operation, params int[] arities)
    {
        var impl = new SeriesFunctionImpl(operation);
        functions.Add(symbol, new ScalarFunctionInfo(arities.Select(n =>
            new ScalarOverloadInfo(impl, ScalarTypes.Dynamic,
                Enumerable.Repeat(ScalarTypes.Unknown, n).ToArray())).ToArray()));
    }

    private sealed class SeriesFunctionImpl(Func<object?[], JsonNode?> operation) : IScalarFunctionImpl
    {
        public ScalarResult InvokeScalar(ScalarResult[] arguments) =>
            new(ScalarTypes.Dynamic, operation(arguments.Select(a => a.Value).ToArray()));

        public ColumnarResult InvokeColumnar(ColumnarResult[] arguments)
        {
            var rowCount = arguments[0].RowCount;
            var data = NullableSetBuilderOfJsonNode.CreateFixed(rowCount);
            for (var row = 0; row < rowCount; row++)
                data[row] = operation(arguments.Select(a => a.Column.GetRawDataValue(row)).ToArray());
            return new ColumnarResult(ColumnFactory.CreateFromDataSet(data.ToNullableSet()));
        }
    }

    private static JsonNode? Arithmetic(object?[] args, Func<double, double, double> realOp,
        Func<long, long, long>? integerOp)
    {
        if (args[0] == null || args[1] == null) return null;
        var left = args[0] as JsonArray;
        var right = args[1] as JsonArray;
        if (left == null && right == null) return null;
        if (left != null && !HasNumericType(left) || right != null && !HasNumericType(right)) return null;
        var count = Math.Max(left?.Count ?? 0, right?.Count ?? 0);
        var result = new JsonArray();
        for (var i = 0; i < count; i++)
        {
            var a = left != null ? i < left.Count ? left[i] : null : AsNode(args[0]);
            var b = right != null ? i < right.Count ? right[i] : null : AsNode(args[1]);
            if (!TryNumber(a, out var av, out var ai) || !TryNumber(b, out var bv, out var bi))
            {
                result.Add((JsonNode?)null);
                continue;
            }

            if (integerOp != null && ai.HasValue && bi.HasValue)
                result.Add(JsonValue.Create(integerOp(ai.Value, bi.Value)));
            else
                result.Add(NumberNode(realOp(av, bv)));
        }
        return result;
    }

    private static JsonNode? FillDirectional(object?[] args, bool backwards)
    {
        if (args[0] is not JsonArray array) return null;
        var placeholder = args.Length > 1 ? AsNode(args[1]) : null;
        var result = CloneArray(array);
        JsonNode? previous = null;
        var hasPrevious = false;
        for (var j = 0; j < array.Count; j++)
        {
            var i = backwards ? array.Count - 1 - j : j;
            if (IsMissing(array[i], placeholder))
            {
                if (hasPrevious) result[i] = Clone(previous);
            }
            else
            {
                previous = array[i];
                hasPrevious = true;
            }
        }
        return result;
    }

    private static JsonNode? FillConst(object?[] args)
    {
        if (args[0] is not JsonArray array) return null;
        var value = AsNode(args[1]);
        var placeholder = args.Length > 2 ? AsNode(args[2]) : null;
        var result = new JsonArray();
        foreach (var item in array)
            result.Add(Clone(IsMissing(item, placeholder) ? value : item));
        return result;
    }

    private static JsonNode? FillLinear(object?[] args)
    {
        if (args[0] is not JsonArray array) return null;
        var placeholder = args.Length > 1 ? AsNode(args[1]) : null;
        var fillEdges = args.Length <= 2 || args[2] is true;
        var constant = args.Length > 3 ? AsNode(args[3]) : JsonValue.Create(0);
        var result = CloneArray(array);
        var integerSeries = true;
        foreach (var item in array)
        {
            if (IsNonFinite(item)) { integerSeries = false; continue; }
            if (item == null || IsMissing(item, placeholder)) continue;
            if (!TryNumber(item, out _, out var integer)) return null;
            integerSeries &= integer.HasValue;
        }
        var first = -1;
        var previous = -1;
        for (var i = 0; i < array.Count; i++)
        {
            if (array[i] == null || IsLinearMissing(array[i], placeholder)) continue;
            if (first < 0) first = i;
            if (previous >= 0 && i > previous + 1 &&
                TryNumber(array[previous], out var left, out _) &&
                TryNumber(array[i], out var right, out _))
            {
                for (var j = previous + 1; j < i; j++)
                {
                    if (!IsLinearMissing(array[j], placeholder)) continue;
                    var value = left + (right - left) * (j - previous) / (i - previous);
                    result[j] = integerSeries
                        ? JsonValue.Create((long)value)
                        : NumberNode(value);
                }
            }
            previous = i;
        }

        if (first < 0)
        {
            for (var i = 0; i < array.Count; i++) result[i] = Clone(constant);
        }
        else if (fillEdges)
        {
            for (var i = 0; i < first; i++)
                if (IsLinearMissing(array[i], placeholder)) result[i] = Clone(array[first]);
            for (var i = previous + 1; i < array.Count; i++)
                if (IsLinearMissing(array[i], placeholder)) result[i] = Clone(array[previous]);
        }
        return result;
    }

    private static bool IsMissing(JsonNode? value, JsonNode? placeholder)
    {
        if (value == null || placeholder == null) return value == null && placeholder == null;
        if (TryNumber(value, out var a, out _) && TryNumber(placeholder, out var b, out _)) return a == b;
        return JsonNode.DeepEquals(value, placeholder);
    }

    private static bool IsLinearMissing(JsonNode? value, JsonNode? placeholder) =>
        IsMissing(value, placeholder) || IsNonFinite(value);

    private static bool IsNonFinite(JsonNode? node) =>
        node is JsonValue json && json.TryGetValue<NonFiniteNumber>(out _);

    private static bool HasNumericType(JsonArray array) =>
        array.All(item => item == null) || array.Any(item => TryNumber(item, out _, out _));

    private static JsonArray CloneArray(JsonArray array) => new(array.Select(Clone).ToArray());

    private static JsonNode? Clone(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<NonFiniteNumber>(out var number)
            ? JsonValue.Create(number)
            : node?.DeepClone();

    private static JsonNode? AsNode(object? value) => value switch
    {
        null => null,
        JsonNode node => node,
        long n => JsonValue.Create(n),
        int n => JsonValue.Create(n),
        double n => NumberNode(n),
        decimal n => JsonValue.Create(n),
        bool b => JsonValue.Create(b),
        string s => JsonValue.Create(s),
        _ => null
    };

    private static JsonNode NumberNode(double value) => double.IsFinite(value)
        ? JsonValue.Create(value)!
        : JsonValue.Create(new NonFiniteNumber(value))!;

    private static bool TryNumber(JsonNode? node, out double value, out long? integer)
    {
        value = 0;
        integer = null;
        if (node is not JsonValue json) return false;
        if (json.TryGetValue<NonFiniteNumber>(out var nonFinite)) { value = nonFinite.Value; return true; }
        if (json.GetValueKind() != JsonValueKind.Number) return false;
        if (json.TryGetValue<long>(out var l)) { value = l; integer = l; return true; }
        if (json.TryGetValue<int>(out var i)) { value = i; integer = i; return true; }
        if (json.TryGetValue<double>(out var d)) { value = d; return true; }
        if (json.TryGetValue<decimal>(out var m)) { value = (double)m; return true; }
        return false;
    }

    [JsonConverter(typeof(NonFiniteNumberConverter))]
    private readonly record struct NonFiniteNumber(double Value);

    private sealed class NonFiniteNumberConverter : JsonConverter<NonFiniteNumber>
    {
        public override NonFiniteNumber Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, NonFiniteNumber value, JsonSerializerOptions options) =>
            writer.WriteStringValue(double.IsNaN(value.Value) ? "NaN" : value.Value > 0 ? "Infinity" : "-Infinity");
    }
}
