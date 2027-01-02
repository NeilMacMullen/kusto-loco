using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

public static class InOperatorCore
{
    public enum AllAny
    {
        All,
        Any
    }

    public enum EqualsContains
    {
        Equals,
        Contains
    }

    public static bool CheckString(StringComparison comparison, InContext context, string a, JsonNode jsonArray,
        EqualsContains equals,
        AllAny allAny)
    {
        if (context.LastA == a &&
            context.LastNode == jsonArray)
            return context.LastResult;

        if (jsonArray is JsonArray array)
        {
            context.LastA = a;
            //check the context so that we can avoid repeated work
            if (context.LastNode != jsonArray)
            {
                var stringArray = array.Select(n => n?.ToString())
                    .ToArray();

                context.LastNode = jsonArray;
                context.LastStringArray = stringArray;
            }

            context.LastResult =
                allAny == AllAny.Any
                    ? equals == EqualsContains.Equals
                        ? context.LastStringArray.Any(x => x != null && a.Equals(x, comparison))
                        : context.LastStringArray.Any(x => x != null && a.Contains(x, comparison))
                    : equals == EqualsContains.Equals
                        ? context.LastStringArray.All(x => x != null && a.Equals(x, comparison))
                        : context.LastStringArray.All(x => x != null && a.Contains(x, comparison))
                ;
            return context.LastResult;
        }

        return false;
    }

    public static bool CheckLong(InLongContext context, long a, JsonNode jsonArray)
    {
        if (context.LastA == a &&
            context.LastNode == jsonArray)
            return context.LastResult;

        if (jsonArray is JsonArray array)
        {
            context.LastA = a;
            //check the context so that we can avoid repeated work
            if (context.LastNode != jsonArray)
            {
                var longs = array.Select(n => n is null ? (long?)null : n.GetValue<long>())
                    .ToArray();

                context.LastNode = jsonArray;
                context.LastLongArray = longs;
            }

            context.LastResult = context.LastLongArray.Any(x => x.HasValue && a == x.Value);
            return context.LastResult;
        }

        return false;
    }

    public static bool CheckDouble(InDoubleContext context, double a, JsonNode jsonArray)
    {
        if (context.LastA.Equals(a) &&
            context.LastNode == jsonArray)
            return context.LastResult;

        if (jsonArray is JsonArray array)
        {
            context.LastA = a;
            if (context.LastNode != jsonArray)
            {
                var doubles = array.Select(n => n is null ? (double?)null : n.GetValue<double>())
                    .ToArray();

                context.LastNode = jsonArray;
                context.LastDoubleArray = doubles;
            }

            context.LastResult = context.LastDoubleArray.Any(x => x.HasValue && a == x.Value);
            return context.LastResult;
        }

        return false;
    }

    public static bool CheckDecimal(InDecimalContext context, decimal a, JsonNode jsonArray)
    {
        if (context.LastA == a &&
            context.LastNode == jsonArray)
            return context.LastResult;

        if (jsonArray is JsonArray array)
        {
            context.LastA = a;
            if (context.LastNode != jsonArray)
            {
                var decimals = array.Select(n => n is null ? (decimal?)null : n.GetValue<decimal>())
                    .ToArray();

                context.LastNode = jsonArray;
                context.LastDecimalArray = decimals;
            }

            context.LastResult = context.LastDecimalArray.Any(x => x.HasValue && a == x.Value);
            return context.LastResult;
        }

        return false;
    }
}
