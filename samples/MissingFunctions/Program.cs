using KustoLoco.Core;
using KustoLoco.Core.Console;
using KustoLoco.Core.Settings;




var engine = new BabyKustoEngine(new NullConsole(), new KustoSettingsProvider());
var missing = engine.GetImplementedFunctionList()
    .Where(f => !f.Implemented)
    .Select(f => f.Name)
    .Distinct()
    .OrderBy(n => n)
    .ToArray();

Console.WriteLine($"{missing.Length} scalar functions not implemented:");
foreach (var name in missing)
    Console.WriteLine(name);

var missingAggregates = engine.GetImplementedAggregateList()
    .Where(f => !f.Implemented)
    .Select(f => f.Name)
    .Distinct()
    .OrderBy(n => n)
    .ToArray();
Console.WriteLine();
Console.WriteLine($"{missingAggregates.Length} aggregate functions not implemented:");
foreach (var name in missingAggregates)
    Console.WriteLine(name);

var missingOperators = engine.GetImplementedQueryOperatorList()
    .Where(o => !o.Implemented)
    .Select(o => o.Name)
    .OrderBy(n => n, StringComparer.Ordinal)
    .ToArray();
Console.WriteLine();
Console.WriteLine($"{missingOperators.Length} query operators without a translator implementation:");
foreach (var name in missingOperators)
    Console.WriteLine(name);

Console.WriteLine();
Console.WriteLine("Operators with a translator may still be partially supported (for example, evaluate and make-series).");
