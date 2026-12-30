using Intellisense;
using Kusto.Language;
using Kusto.Language.Symbols;
using KustoLoco.Core;
using Lokql.Engine;

namespace lokqlDxComponents.Services;

public class SchemaIntellisenseProvider
{
    private SchemaLine[] _schemaLines = [];

    private IEnumerable<SchemaLine> AllSchemaLines() => _schemaLines;


    private string[] TablesForCommand(string command) =>
        AllSchemaLines().Where(s => s.Command == command)
            .Select(s => s.Table)
            .Distinct()
            .ToArray();

    private string[] AllCommands() =>
        //it's important to order by length so that the longest commands
        //are matched first since the "dynamic" command have an empty string
        //as the command
        AllSchemaLines().Select(s => s.Command).Distinct()
            .OrderByDescending(s => s.Length)
            .ToArray();

    public IntellisenseEntry[] GetTables(string blockText)
    {
        foreach (var command in AllCommands())
            if (blockText.Contains(command))
                return TablesForCommand(command)
                    .Select(t => new IntellisenseEntry(t, $"{command} table","",IntellisenseHint.Table))
                    .ToArray();

        //no command found so return empty
        return [];
    }

    public IntellisenseEntry[] GetColumns(string blockText)
    {
        foreach (var command in AllCommands())
            if (blockText.Contains(command))
            {
                var tables = TablesForCommand(command);
                //TODO this is a bit fuzzy since short table names could be substrings
                //of longer ones or even keywords.  We should probably use a regex
                var matchingTables = tables.Where(blockText.Contains).ToArray();
                var columns = AllSchemaLines().Where(s => s.Command == command)
                    .Where(s => matchingTables.Contains(s.Table))
                    .Select(c => new IntellisenseEntry(c.Column, $"{c.Command} column for {c.Table}","", IntellisenseHint.Column))
                    .ToArray();
                return columns;
            }

        //no command found so return empty
        return [];
    }

    public void SetSchema(SchemaLine[] schema) => _schemaLines = schema;

    public KustoCode WithCommandSchemas(KustoCode code, string precedingText)
    {
        var commands = precedingText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.TrimStart().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault())
            .Where(command => command is not null && command.StartsWith('.'))
            .ToHashSet(StringComparer.Ordinal);
        var database = code.Globals.Database;
        // Loaded tables have authoritative schemas; registrations describe tables not loaded yet.
        var existingTables = database.Tables.Select(table => table.Name).ToHashSet(StringComparer.Ordinal);
        var tables = _schemaLines.Where(line => commands.Contains(line.Command))
            .GroupBy(line => KustoNameEscaping.RemoveFraming(line.Table))
            .Where(group => !existingTables.Contains(group.Key))
            .Select(group => new TableSymbol(group.Key, group
                .DistinctBy(line => KustoNameEscaping.RemoveFraming(line.Column))
                .Select(line => new ColumnSymbol(KustoNameEscaping.RemoveFraming(line.Column),
                    ScalarTypes.GetSymbol(line.Type) ?? ScalarTypes.Unknown))))
            .ToArray();
        if (tables.Length == 0)
            return code;

        return code.WithGlobals(code.Globals.WithDatabase(
            database.WithMembers(database.Members.Concat(tables))));
    }
}
