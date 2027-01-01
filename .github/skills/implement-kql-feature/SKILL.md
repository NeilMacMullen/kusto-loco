---
name: implement-kql-feature
description: Use when adding or changing Kusto Query Language (KQL) operators, scalar functions, aggregates, or other query-engine behavior in Kusto-Loco.
---

# Implement a KQL engine feature

Use this workflow for changes to KQL behavior.

1. Read the root `README.md` and the relevant project and tests. Check whether the feature or its limitations are already documented.
2. Find the closest existing implementation and follow its registration, typing, evaluation, and error-handling patterns. Keep the change limited to the requested behavior.
3. Add focused tests in the relevant project under `test/`. Cover the normal case and meaningful edge cases such as nulls, input types, and invalid arguments where applicable.
4. Run the focused test project, for example `dotnet test test/CoreTests/CoreTests.csproj`. Run `dotnet test` when the change may affect other projects.
5. Update documentation if the change alters a documented limitation or compatibility claim. Only claim Kusto compatibility when it has been verified.

The solution requires the .NET 11 SDK. See `AGENTS.md` for repository-wide build and test commands.
