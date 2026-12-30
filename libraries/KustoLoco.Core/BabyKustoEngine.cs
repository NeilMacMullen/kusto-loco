//
// Licensed under the MIT License.

using Kusto.Language;
using Kusto.Language.Symbols;
using Kusto.Language.Syntax;
using KustoLoco.Core.Console;
using KustoLoco.Core.Diagnostics;
using KustoLoco.Core.Evaluation;
using KustoLoco.Core.Evaluation.BuiltIns;
using KustoLoco.Core.InternalRepresentation;
using KustoLoco.Core.Settings;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;


namespace KustoLoco.Core;

public readonly record struct FunctionInfo(string Name, bool Implemented);
public readonly record struct AggregateInfo(string Name, bool Implemented);
public readonly record struct QueryOperatorInfo(string Name, bool Implemented);

public class BabyKustoEngine
{
    

    private Dictionary<FunctionSymbol, ScalarFunctionInfo> _additionalfuncs = new();
    private readonly IKustoConsole _console;
    private readonly KustoSettingsProvider _settings;
    private ProviderRegistry _providers = new();

    public BabyKustoEngine(IKustoConsole console,KustoSettingsProvider settings)
    {
        _settings = settings;
        _console = console;
        _settings.Register(CoreSettings.DumpIr,CoreSettings.DumpParseTree);
    }

    public static BabyKustoEngine CreateForTest()
    {
        var settings = GetSettingsWithFullDebug();
        return new BabyKustoEngine(new SystemConsole(), settings);
    }

    public static KustoSettingsProvider GetSettingsWithFullDebug()
    {
        var settings = new KustoSettingsProvider();
        settings.Set(CoreSettings.DumpIr.Name, "true");
        settings.Set(CoreSettings.DumpParseTree.Name, "true");
        settings.Set("kusto.stacktrace", "true");
        return settings;
    }

    public void AddAdditionalFunctions(Dictionary<FunctionSymbol, ScalarFunctionInfo> funcs)
    {
        _additionalfuncs = funcs;
    }

    // Register a host-supplied provider (for example an IGeoIpProvider) that context-aware scalar functions read at
    // evaluation time. Absent providers leave their functions returning null (inert), so queries still run.
    public BabyKustoEngine AddProvider<T>(T provider) where T : class
    {
        _providers.Set(provider);
        return this;
    }

    // Use a caller-owned provider registry (e.g. one held by KustoQueryContext across query runs).
    internal void UseProviders(ProviderRegistry providers) => _providers = providers;

    public IReadOnlyCollection<AggregateInfo> GetImplementedAggregateList()
    {
        var aggregates = BuiltInAggregates.Aggregates.Select(a => new AggregateInfo(a.Key.Name, true))
            .ToArray();
        var notImplemented =
            GlobalState.Default.Aggregates.ExceptBy<FunctionSymbol, string>(BuiltInAggregates.Aggregates.Keys.Select(k => k.Name), k => k.Name)
                .Select(f => new AggregateInfo(f.Name, false))
                .ToArray();
        return aggregates.Concat(notImplemented).ToArray();
    }


    public IReadOnlyCollection<FunctionInfo> GetImplementedFunctionList()
    {
        var funcs = BuiltInScalarFunctions.Functions.Concat(CustomFunctions.functions)
            .Select(f => new FunctionInfo(f.Key.Name, true))
            .ToArray();
        var notImplemented =
            GlobalState.Default.Functions.ExceptBy<FunctionSymbol,string>(BuiltInScalarFunctions.Functions.Keys.Select(k=>k.Name),k=>k.Name)
                .Select(f => new FunctionInfo(f.Name, false))
                .ToArray();
        return funcs.Concat(notImplemented)
            .OrderBy(f => f.Name).ToArray();
    }

    /// <summary>
    /// Reports whether each named Kusto query-operator syntax has a translator override.
    /// An override does not imply support for every form or option of that operator.
    /// </summary>
    public IReadOnlyCollection<QueryOperatorInfo> GetImplementedQueryOperatorList()
    {
        var translatedTypes = typeof(IRTranslator)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetBaseDefinition().DeclaringType != typeof(IRTranslator))
            .Select(m => m.GetParameters())
            .Where(p => p.Length == 1 && typeof(QueryOperator).IsAssignableFrom(p[0].ParameterType))
            .Select(p => p[0].ParameterType)
            .ToHashSet();

        return typeof(QueryOperator).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(QueryOperator).IsAssignableFrom(t)
                        && t.Name.EndsWith("Operator", StringComparison.Ordinal)
                        && t != typeof(BadQueryOperator))
            .Select(t => new QueryOperatorInfo(GetQueryOperatorName(t), translatedTypes.Contains(t)))
            .OrderBy(o => o.Name, StringComparer.Ordinal)
            .ToArray();
    }

    private static string GetQueryOperatorName(Type type)
    {
        if (type == typeof(FilterOperator)) return "where";
        if (type == typeof(MvApplyOperator)) return "mv-apply";
        if (type == typeof(MvExpandOperator)) return "mv-expand";
        if (type == typeof(ReduceByOperator)) return "reduce by";

        var keywordName = type.Name[..^"Operator".Length] + "Keyword";
        if (Enum.TryParse<SyntaxKind>(keywordName, out var keyword))
        {
            var text = SyntaxFacts.GetText(keyword);
            if (!string.IsNullOrEmpty(text)) return text;
        }

        return type.Name;
    }

    private Dictionary<FunctionSymbol, ScalarFunctionInfo> GetAllFunctions()
    {
        //combine all available functions
       return BuiltInScalarFunctions.Functions.Concat(CustomFunctions.functions)
            .Concat(_additionalfuncs)
            .ToDictionary(kv => kv.Key, kv => kv.Value);
    }
    public KustoCode Parse(IReadOnlyCollection<ITableSource> tables, string query)
    {
      
        //some functions are implicitly implemented so use the existing default
        //set as a baseline
        var allSupported = GlobalState.Default.Functions.Concat(GetAllFunctions().Keys)
            .Distinct().ToArray();

        var state = GlobalState.Default
            .WithFunctions(allSupported);

        var db = new DatabaseSymbol("tables", tables.Select(table => table.Type).Cast<Symbol>().ToArray());

        var globals = state.WithDatabase(db);

        return KustoCode.ParseAndAnalyze(query, globals);
    }

    public EvaluationResult Evaluate(
        IReadOnlyCollection<ITableSource> tables,
        string query)
    {
        var dumpKustoTree = _settings.GetBool(CoreSettings.DumpParseTree);
        var dumpIRTree = _settings.GetBool(CoreSettings.DumpIr);

        var code = Parse(tables, query);

        var visualizer = new IrNodeVisualizer(_console);
        visualizer.DumpKustoTree(code, dumpKustoTree);

        var diagnostics = code.GetDiagnostics();
        if (diagnostics.Count > 0)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Query error(s):");
            foreach (var diag in diagnostics)
            {
                sb.AppendLine("---");
                sb.AppendLine($"{diag.Message}");
                sb.AppendLine();
                sb.AppendLine(HighlightQuery(diag));
                sb.AppendLine();
            }
            
            throw new InvalidOperationException(
               sb.ToString());
        }
        string HighlightQuery(Diagnostic diag)
        {
            if (diag.End > query.Length)
                return query;
            if (diag.Length==0)
                return query.Substring(0, diag.Start) +
                       "<<<" + query.Substring(diag.End);
            return query.Substring(0, diag.Start) +
                   ">>>" + query.Substring(diag.Start, diag.Length) +
                   "<<<" + query.Substring(diag.End);
        }


        var irVisitor = new IRTranslator(GetAllFunctions());

        var ir = code.Syntax.Accept(irVisitor);

        visualizer.DumpIRTree(ir, dumpIRTree);

        var scope = new LocalScope();
        foreach (var table in tables) scope.AddSymbol(table.Type, TabularResult.CreateUnvisualized(table));

        var result = BabyKustoEvaluator.Evaluate(ir, scope, _providers);
        return result;
    }

    private static class CoreSettings
    {
        private const string prefix = "core";

        public static readonly KustoSettingDefinition DumpIr = new(
            Setting("dumpir"), "dumps the internal representation",
            "false",
            nameof(Boolean));

        public static readonly KustoSettingDefinition DumpParseTree = new(Setting("dumpkl"),
            "dumps the internal kusto parse tree", "false", nameof(Boolean));

        private static string Setting(string setting)
        {
            return $"{prefix}.{setting}";
        }
    }

  
}
