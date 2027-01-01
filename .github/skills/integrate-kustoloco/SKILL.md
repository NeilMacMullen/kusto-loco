---
name: integrate-kustoloco
description: Use when adding or changing an application that consumes Kusto-Loco to run KQL queries over host-provided data.
---

# Integrate Kusto-Loco into a host application

Use this workflow when wiring the engine into another application. Treat the host as the owner of data, lifecycle, and policy; use the engine's public APIs rather than depending on implementation details.

1. Read the root `README.md` for current scope and KQL limitations. For specific integration needs, consult `docs/hostProvidedData.md`, `libraries/KustoLoco.Geo/README.md`, and `libraries/KustoLoco.UserAgent/README.md`.
2. Reference the `KustoLoco.Core` project or package and choose optional packages only for capabilities the host needs. Check target-framework compatibility and the package version already used by the host; do not assume the engine implements all of Azure Data Explorer's KQL surface.
3. Create and configure a `KustoQueryContext`, then add host data with `CopyDataIntoTable` for ordinary mutable inputs or `WrapDataIntoTable` only when the `ImmutableArray<T>` data is truly immutable and uses supported types. Use the provided type-converter hooks when the host needs custom mappings.
4. Run queries with `await context.RunQuery(query)`. Inspect `result.Error` and handle query failures explicitly; do not treat an error result as an empty successful result. Map output using `ToRecords<T>()`, `ToDataTable()`, `ColumnDefinitions()`, or the other public `KustoQueryResult` helpers as appropriate.
5. Keep context lifecycle and concurrency in mind. Queries are thread-safe, but adding or removing tables is not; do not mutate a context while queries are running. `RunQuery` does not use `ConfigureAwait(false)`, so follow its API documentation when calling it from a UI thread.
6. Make host-side policy explicit when configuring providers or external data. The built-in `externaldata` resolver fetches public HTTPS resources with bounded requests; registering an `IExternalDataResolver` replaces it, so enforce the host's intended scheme, destination, credentials, and limits. See `docs/hostProvidedData.md`.
7. Test the integration in the host application with representative input types, nulls, query errors, and any provider or data-loading behavior it relies on.

Example:

```csharp
var context = new KustoQueryContext()
    .CopyDataIntoTable("products", productRows);

var result = await context.RunQuery(
    "products | summarize Count=count() by Category");

if (result.Error.Length != 0)
{
    // Surface the query error through the host application's normal error path.
}
else
{
    var counts = result.ToRecords<CategoryCount>();
}

public sealed record CategoryCount(string Category, long Count);
```
