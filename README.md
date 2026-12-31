


If you are using this project please give it a :star: to show your appreciation - thanks!

Feel free to drop over the [Kusto-Loco](https://discord.com/channels/1409404903260164138/1409404903851294816) discord server if you have questions or feedback.

# Kusto-Loco

Kusto-Loco is a set of libraries and applications based around the [Kusto Query Language (KQL)](https://learn.microsoft.com/en-us/azure/data-explorer/kusto/query/).  KQL is normally used against data held in [Azure Data Explorer](https://learn.microsoft.com/en-us/azure/data-explorer/) but Kusto-Loco allows you to query in-memory data held in your own applications.


For a super-quick introduction to KQL see [this wiki page](https://github.com/NeilMacMullen/kusto-loco/wiki/Basic-introduction-to-KQL) but to give you a flavour here's a simple query that calculates the average rating of all PCs in a product table and renders the results as a chart.

```kql
products 
| where Category=='PC' 
| join reviews on ProductId 
| summarize Rating=avg(Score) by ProductId,ProductName 
| order by Rating
| project ProductName, Rating
| render columnchart
```


Kusto-Loco makes it easy to load data from CSV, JSON or Parquet files or from sets of POCOs held in memory. Query results can be serialised back to files or objects or rendered to HTML charts using the [Vega-Lite](https://vega.github.io/vega-lite/examples/) charting library.

Parquet binary columns are loaded as dynamic JSON arrays of byte numbers, preserving nulls and empty arrays.
Unsupported columns (including repeated fields), or columns whose values cannot be read or converted, are omitted
with a warning while other columns continue loading. A failure in a later row group omits the entire affected column.
Invalid file headers or schemas and stream I/O failures can still prevent loading the file.

Loading data, running a query and rendering the results to a chart can be done in a few lines of code after referencing the appropriate [Nuget Packages](https://github.com/NeilMacMullen/kusto-loco/wiki/Applications-and-Nuget-Packages).

```csharp
var context = new KustoQueryContext()
                  .CopyDataIntoTable("products", productRows); // load data from a set of POCOs
var result = await context.RunQuery("products | summarize count() by Category | render piechart");

var datatable = result.ToDataTable(); // create a datatable to dump into a datagrid
webview.NavigateToString(KustoResultRenderer.RenderToHtml(result)); //render chart
```

If you just want to get started playing around with KQL on your own file-based data you can use the supplied [LokqlDX](https://github.com/NeilMacMullen/kusto-loco/wiki/LokqlDX) cross-platform application. 
On Windows, recently opened or saved workspaces appear in LokqlDX's taskbar jump list. Windows' recent-items setting must be enabled. If upgrading an existing installation, unpin and repin LokqlDX to update an older taskbar shortcut.

Its query editor offers context-aware KQL completions using the current table schemas, while retaining completion for dot commands, file paths and `$` settings. Following a dot command such as `.appinsights`, registered command schemas provide typed table and column suggestions even before the command runs, including type-appropriate operators after a column; loaded tables retain their actual schemas. Accepting an operator such as `project` automatically offers the next relevant suggestions. Kusto's suggestions may include functions or operators that the local engine does not yet implement.

<img width="1604" height="974" alt="image" src="https://github.com/user-attachments/assets/af0e7112-8355-4d6a-a333-aa35cc0ff86e" />




Kusto-Loco even comes with a Powershell module that allows you use KQL queries in a  Powershell pipeline.

The applications target .NET 11. Framework-dependent builds require the .NET 11 runtime; the PowerShell module requires a PowerShell host running on .NET 11 or later.

![image](https://github.com/NeilMacMullen/kusto-loco/assets/9131337/2522d3f0-9b57-4009-a270-8f6fc13d91a1)

## Quick Starts

- [For application developers who want to consume the libraries](https://github.com/NeilMacMullen/kusto-loco/wiki/Using-the-query-engine)
- [LokqlDX - a simple data explorer for local files](https://github.com/NeilMacMullen/kusto-loco/wiki/LokqlDX)
- [Lokql - a command line version of lokqldx, suitable for automation or quick tasks](https://github.com/NeilMacMullen/kusto-loco/wiki/Lokql-CLI-tool)
- [Powershell integration](https://github.com/NeilMacMullen/kusto-loco/wiki/Powershell-Integration)
- [ChatGpt Copilot](https://github.com/NeilMacMullen/kusto-loco/wiki/LokqlDX#chatgpt-copilot)



## Status

The project is still in active development and APIs may change.  However, the core engine is stable and and is actively used in a production environment.  Some KQL operators and functions are not yet implemented. 

The multi-targeted libraries support .NET 9, .NET 10 and .NET 11. Building the solution requires the .NET 11 SDK; the applications and samples currently target .NET 10, and the tests run on .NET 10 and .NET 11.

Run `dotnet run --project samples/MissingFunctions` to list missing scalar functions, aggregates, and query operators. The query-operator report identifies syntax without a translator implementation; operators with a translator can still have unsupported forms or options.

The `percentiles` and weighted percentile aggregates use exact nearest-rank selection. Their results can differ from the approximate `percentile` aggregate.

Time-series support includes a limited `make-series` operator, series arithmetic, comparisons, element-wise
mathematical functions, fill functions, `series_dot_product`, `series_magnitude`, `series_sum`,
`series_pearson_correlation` and `series_stats_dynamic`. `make-series` currently requires explicit range bounds and
materializes its input, so large datasets or ranges can consume substantial memory. More advanced `series_*`
functions, including decomposition, forecasting, filters, fitting and period detection, are not yet implemented.
Non-finite series values serialize as strings; JSON round trips and some generic array operations can therefore lose
their numeric identity.

Variance, standard deviation, and covariance aggregates treat datetime and timespan inputs as 100-nanosecond ticks. Kusto compatibility for these temporal inputs has not been verified.

The `hll`, `hll_if`, `hll_merge`, `tdigest`, `tdigest_merge`, `merge_tdigest`, and `passthrough` aggregates are not yet implemented.

## Credits and Contributors

KustoLoco is a fork of the [BabyKusto](https://github.com/davidnx/baby-kusto-csharp) engine created by [DavidNx](https://github.com/davidnx),[Vicky Li](https://github.com/VickyLi2021) and [David Nissimoff](https://github.com/davidni) who appear to have developed the core engine as part of a Microsoft Hackathon.  

Since then the engine has been heavily extended and optimised by [NeilMacMullen](https://github.com/NeilMacMullen) with additional help from an amazing bunch of contributors.


The project leans heavily on a number of open source libraries including:
- [Avalonia](https://github.com/AvaloniaUI/Avalonia) for UI
- [Avalonia.MarkdownViewer](https://github.com/LITTOMA/Avalonia.MarkdownViewer) for help viewer
- [AwesomeAssertions](https://github.com/AwesomeAssertions/AwesomeAssertions) for unit-testing (and before that, [FluentAssertions](https://github.com/fluentassertions/fluentassertions)
- [Benchmark.Net](https://github.com/dotnet/BenchmarkDotNet) for performance testing
- [Clowd.Clipboard](https://github.com/clowd/Clowd.Clipboard) clipboard support in Avalonia
- [CommandLineParser](https://github.com/commandlineparser/commandline) for command parsing within LokqlDX
- [CsvHelper](https://joshclose.github.io/CsvHelper/) for CSV serialisation
- [Dock](https://github.com/wieslawsoltes/Dock) to support MDI, tools and docking
- [ExcelDataReader](https://github.com/ExcelDataReader/ExcelDataReader) for Excel support
- [Fashenstein](https://github.com/DanHarltey/Fastenshtein) for fuzzy string matching
- [geohash-dotnet](https://github.com/postlagerkarte/geohash-dotnet) for geohash encoding
- [MapsUI](https://github.com/Mapsui/Mapsui) for map support
- [NotNullStrings](https://github.com/NeilMacMullen/NotNullStrings) for basic string extensions
- [Parquet.Net](https://github.com/aloneguid/parquet-dotnet) for Parquet serialisation
- [ScottPlot](https://github.com/ScottPlot/ScottPlot) for charting
- [Spectre.Console](https://github.com/spectreconsole/spectre.console) for nice table rendering
- [T-Digest.net](https://github.com/ASolomatin/T-Digest.NET) is used internally for some aggregation functions
- [VegaGenerator](https://github.com/NeilMacMullen/VegaGenerator) is used to simplify rendering of charts
- [Trackd/Sixel](https://github.com/trackd/Sixel/blob/main/src/Sixel/Protocols/Sixel.cs) for terminal rendering of charts

## Contributing

Contributors are always welcome, even if it's 'just' to improve the documentaion ! If you'd like to help with the project please see the [Contributing](https://github.com/NeilMacMullen/kusto-loco/wiki/Contributing) page.
