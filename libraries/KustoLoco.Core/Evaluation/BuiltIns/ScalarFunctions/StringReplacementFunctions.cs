using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

[KustoImplementation(Keyword = "Functions.Replace")]
internal partial class ReplaceFunction
{
    private static string Impl(string source, string regex, string rewrite)
        => Regex.Replace(source, regex, rewrite);
}

[KustoImplementation(Keyword = "Functions.ReplaceRegex")]
internal partial class ReplaceRegexFunction
{
    private static string Impl(string source, string regex, string rewrite)
        => Regex.Replace(source, regex, rewrite);
}

[KustoImplementation(Keyword = "Functions.Translate")]
internal partial class TranslateFunction
{
    private static string Impl(string source, string from, string to)
    {
        if (source is null) return null!;
        var chars = source.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var index = from.IndexOf(chars[i]);
            if (index >= 0 && index < to.Length)
                chars[i] = to[index];
        }
        return new string(chars);
    }
}

internal sealed class ReplaceStringsFunctionImpl : IScalarFunctionImpl
{
    public ScalarResult InvokeScalar(ScalarResult[] arguments)
    {
        var text = arguments[0].Value as string ?? string.Empty;
        if (arguments.Length == 3)
        {
            var lookups = arguments[1].Value as JsonArray;
            var rewrites = arguments[2].Value as JsonArray;
            if (lookups is not null && rewrites is not null)
            {
                for (var i = 0; i < Math.Min(lookups.Count, rewrites.Count); i++)
                {
                    var lookup = lookups[i]?.ToString();
                    var rewrite = rewrites[i]?.ToString();
                    if (lookup is not null && rewrite is not null)
                        text = text.Replace(lookup, rewrite);
                }
            }
            return new ScalarResult(ScalarTypes.String, text);
        }
        for (var i = 1; i + 1 < arguments.Length; i += 2)
        {
            var lookup = arguments[i].Value as string;
            var rewrite = arguments[i + 1].Value as string;
            if (lookup is not null && rewrite is not null)
                text = text.Replace(lookup, rewrite);
        }
        return new ScalarResult(ScalarTypes.String, text);
    }

    public ColumnarResult InvokeColumnar(ColumnarResult[] arguments)
    {
        var column = (GenericTypedBaseColumnOfstring)arguments[0].Column;
        var data = NullableSetBuilderOfstring.CreateFixed(column.RowCount);
        for (var row = 0; row < column.RowCount; row++)
        {
            var text = column[row] ?? string.Empty;
            for (var i = 1; i + 1 < arguments.Length; i += 2)
            {
                var lookupColumn = (GenericTypedBaseColumnOfstring)arguments[i].Column;
                var rewriteColumn = (GenericTypedBaseColumnOfstring)arguments[i + 1].Column;
                var lookup = lookupColumn[row];
                var rewrite = rewriteColumn[row];
                if (lookup is not null && rewrite is not null)
                    text = text.Replace(lookup, rewrite);
            }
            data[row] = text;
        }
        return new ColumnarResult(GenericColumnFactoryOfstring.CreateFromDataSet(data.ToNullableSet()));
    }

    internal static void Register(Dictionary<FunctionSymbol, ScalarFunctionInfo> functions)
    {
        var overloads = new[]
        {
            new ScalarOverloadInfo(
                new ReplaceStringsFunctionImpl(),
                ScalarTypes.String,
                ScalarTypes.String,
                ScalarTypes.Dynamic,
                ScalarTypes.Dynamic)
        }.Concat(
            Enumerable.Range(1, 32)
            .Select(pairCount =>
                new ScalarOverloadInfo(
                    new ReplaceStringsFunctionImpl(),
                    ScalarTypes.String,
                    Enumerable.Range(0, pairCount)
                        .SelectMany(_ => new[] { ScalarTypes.String, ScalarTypes.String })
                        .Prepend(ScalarTypes.String)
                        .ToArray()))
        ).ToArray();
        functions.Add(Functions.ReplaceStrings, new ScalarFunctionInfo(overloads));
    }
}
