using System.Globalization;
using System.Text;
using CsvHelper;
using KustoLoco.Core;
using KustoLoco.Core.Console;
using KustoLoco.Core.Settings;
using KustoLoco.Core.Util;

namespace KustoLoco.FileFormats;

public class CsvSerializer : ITableSerializer
{
    private readonly char _defaultSeparator;
    private readonly IKustoConsole _console;
    private readonly KustoSettingsProvider _settings;

    private CsvSerializer(char defaultSeparator, KustoSettingsProvider settings, IKustoConsole console)
    {
        _defaultSeparator = defaultSeparator;
        _settings = settings;
        _console = console;
        settings.Register(CsvSerializerSettings.SkipTypeInference,
            CsvSerializerSettings.TrimCells,
            CsvSerializerSettings.SkipHeaderOnSave,
            CsvSerializerSettings.InferColumnNames,
            CsvSerializerSettings.Separator);
    }

    public async Task<TableSaveResult> SaveTable(string path, KustoQueryResult result)
    {
        await using var stream = File.Create(path);
        return await SaveTable(stream, result);
    }


    public Task<TableLoadResult> LoadTable(Stream stream, string tableName)
    {
        var keys = Array.Empty<string>();
        var builders = Array.Empty<GenericColumnBuilderOfstring>();
        var inferColumnNames = _settings.GetBool(CsvSerializerSettings.InferColumnNames);
        using var reader = new StreamReader(stream);
        var separator = _settings.Get(CsvSerializerSettings.Separator);
        var options = new CsvReaderOptions
        {
            HasHeader = !inferColumnNames,
            Separator = separator.Length > 0 ? separator[0] : null,
            MalformedData = CsvMalformedDataHandling.Throw,
            MissingField = CsvMissingFieldHandling.Throw
        };


        var isTrimRequired = _settings.GetBool(CsvSerializerSettings.TrimCells);

        using var csv = CsvReader.Create(reader, options);

        if (!inferColumnNames)
        {
            keys = csv.Headers.Select(TrimIfRequired).ToArray();
            builders = keys
                .Select(_ => new GenericColumnBuilderOfstring())
                .ToArray();
        }

        var rowCount = 0;
        while (csv.Read())
        {
            //handle the case where we don't have a header row
            if (!builders.Any())
            {
                keys = Enumerable.Range(0, csv.FieldCount).Select(c => $"Column{c}").ToArray();
                builders = keys
                    .Select(_ => new GenericColumnBuilderOfstring())
                    .ToArray();
            }


            for (var i = 0; i < builders.Length; i++) builders[i].Add(TrimIfRequired(csv.GetString(i)));

            rowCount++;
            if (rowCount % 100_000 == 0)
                _console.ShowProgress($"loaded {rowCount} records");
        }

        var tableBuilder = TableBuilder.CreateEmpty(tableName, rowCount);
        for (var i = 0; i < keys.Length; i++) tableBuilder.WithColumn(keys[i], builders[i].ToColumn());

        var tableSource = tableBuilder.ToTableSource();
        _console.CompleteProgress($"loaded {rowCount} records");

        if (!_settings.GetBool(CsvSerializerSettings.SkipTypeInference))
            tableSource = TableBuilder.AutoInferColumnTypes(tableSource, _console);
        return Task.FromResult(TableLoadResult.Success(tableSource));

        string TrimIfRequired(string s)
        {
            return isTrimRequired ? s.Trim() : s;
        }
    }


    public async Task<TableLoadResult> LoadTable(string filename, string tableName)
    {
        try
        {
            await using var fileReader = File.OpenRead(filename);
            return await LoadTable(fileReader, tableName);
        }
        catch (Exception e)
        {
            var message = e.Message;
            //add helpful hint fo common error
            if (message.Contains("because it is being used by another process"))
                message += " Is the file open in Excel or another program?";
            return TableLoadResult.Failure(message);
        }
    }


    public Task<TableSaveResult> SaveTable(Stream stream, KustoQueryResult result)
    {
        if (result.ColumnCount == 0)
        {
            _console.Warn("No columns in result - empty file/stream written");
            return Task.FromResult(TableSaveResult.Success());
        }

        using var writer = new StreamWriter(stream);
        var separator = _settings.Get(CsvSerializerSettings.Separator);
        var options = new CsvWriterOptions { Separator = separator.Length > 0 ? separator[0] : _defaultSeparator };
        using var csv = CsvWriter.Create(writer, options);
        if (!_settings.GetBool(CsvSerializerSettings.SkipHeaderOnSave))
        {
            foreach (var heading in result.ColumnNames())
                csv.WriteField(heading);
            csv.EndRecord();
        }

        var rowCount = 0;
        foreach (var r in result.EnumerateRows())
        {
            rowCount++;
            if (rowCount % 100_000 == 0)
                _console.ShowProgress($"wrote {rowCount} records");
            foreach (var cell in r)
            {
                var toPrint = cell is DateTime dt
                    ? dt.ToString("o", CultureInfo.InvariantCulture)
                    : Convert.ToString(cell, CultureInfo.InvariantCulture);
                csv.WriteField(toPrint);
            }

            csv.EndRecord();
        }

        _console.CompleteProgress($"wrote {rowCount} records");
        return Task.FromResult(TableSaveResult.Success());
    }


    public static CsvSerializer Default(KustoSettingsProvider settings, IKustoConsole console)
    {
        return new CsvSerializer(',', settings, console);
    }

    public static CsvSerializer Tsv(KustoSettingsProvider settings, IKustoConsole console)
    {
        return new CsvSerializer('\t', settings, console);
    }


    public IMaterializedTableSource LoadFromString(string csv, string tableName)
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv.Trim()));
        var result = LoadTable(stream, tableName).Result;
        return result.Table;
    }


    public static class CsvSerializerSettings
    {
        private const string Prefix = "csv";

        public static readonly KustoSettingDefinition SkipTypeInference = new(
            Setting("SkipTypeInference"), "prevents conversion of string columns to types",
            "off",
            nameof(Boolean));


        public static readonly KustoSettingDefinition TrimCells = new(Setting("TrimCells"),
            "Removes leading and trailing whitespace from string values", "true", nameof(Boolean));

        public static readonly KustoSettingDefinition SkipHeaderOnSave = new(Setting("SkipHeaderOnSave"),
            "Don't write header row when saving CSV files", "false", nameof(Boolean));


        public static readonly KustoSettingDefinition InferColumnNames = new(Setting("InferColumnNames"),
            "Infer column names", "false", nameof(Boolean));

        public static readonly KustoSettingDefinition Separator = new(Setting("Separator"),
            "First character separates columns. If left empty, loading autodetects the separator", string.Empty, nameof(String));

        private static string Setting(string setting)
        {
            return $"{Prefix}.{setting}";
        }
    }
}
