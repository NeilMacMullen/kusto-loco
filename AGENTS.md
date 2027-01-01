# Repository guidance

Kusto-Loco is a C#/.NET implementation of Kusto Query Language (KQL) for in-memory data. Read the root `README.md` for current project scope and known limitations before changing engine behavior.

## Build and test

- The solution requires the .NET 11 SDK. Libraries target .NET 9, 10, and 11; applications and samples currently target .NET 10 or 11.
- Restore and build with `dotnet restore` and `dotnet build`.
- Run the full test suite with `dotnet test`.
- For a focused change, run the relevant test project, for example `dotnet test test/CoreTests/CoreTests.csproj`.
- CI builds and tests the solution on Windows, macOS, and Linux. Keep changes portable across these platforms.

## Changes

- Follow the patterns in neighboring code and tests; keep changes focused.
- Add or update tests for behavior changes, including relevant edge cases.
- Do not imply full Kusto compatibility for behavior that has not been verified. The engine has documented unsupported KQL features and forms.
- Avoid unrelated formatting or cleanup changes.

## Agent skills

Task-specific guidance is available in `.github/skills/`. Read a skill's `SKILL.md` when its description matches the task:

- `implement-kql-feature` covers changes to engine behavior.
- `integrate-kustoloco` covers consuming the engine from a host application.
