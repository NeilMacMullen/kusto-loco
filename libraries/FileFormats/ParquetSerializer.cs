using System.Text.Json.Nodes;
using KustoLoco.Core;
using KustoLoco.Core.Console;
using KustoLoco.Core.DataSource;
using KustoLoco.Core.DataSource.Columns;
using KustoLoco.Core.Settings;
using KustoLoco.Core.Util;
using Parquet;
using Parquet.Schema;

namespace KustoLoco.FileFormats;

/// <summary>
///     Basic support for saving and loading parquet files.
/// </summary>
/// <remarks>
///     Could be extended to support chunks, indices and other parquet features.
/// </remarks>
public class ParquetSerializer : ITableSerializer
{
    private const string KustoTypeMetadataKey = "kusto-loco:type";
    private const string TimeSpanMicrosecondsMetadataValue = "timespan-microseconds";

    private readonly IKustoConsole _console;
    public ParquetSerializer(KustoSettingsProvider settings, IKustoConsole console)
    {
        _console = console;
    }

    public static ParquetSerializer Default => new(new KustoSettingsProvider(), new NullConsole());

    public async Task<TableSaveResult> SaveTable(string path, KustoQueryResult result)
    {
        await using Stream fileStream = File.Create(path);
        return await SaveTable(fileStream, result);
    }

    public async Task SaveTestTable(Stream fileStream, int count)
    {
        var field = new DataField("test", typeof(int), false);
        await using var writer = await ParquetWriter.CreateAsync(new ParquetSchema(field), fileStream);
        using var groupWriter = writer.CreateRowGroup();
        var values = Enumerable.Range(0, count).ToArray();
        await groupWriter.WriteAsync<int>(field, values.AsMemory());
    }

    public const int Max_RowGroupSize = 10_000_000;

    private static DataField Create(ColumnResult columnDefinition)
        => columnDefinition.UnderlyingType == typeof(TimeSpan)
            ? new DataField(columnDefinition.Name, typeof(long), true)
            : new DataField(columnDefinition.Name, columnDefinition.UnderlyingType, true);

    public async Task<TableSaveResult> SaveTable(Stream fileStream, KustoQueryResult result)
    {
        var columnDefinitions = result.ColumnDefinitions().ToArray();
        var dataFields = columnDefinitions.Select(Create).ToArray();
        if (dataFields.Length == 0)
        {
            _console.Warn("No columns in result - empty file/stream written");
            return TableSaveResult.Success();
        }

        await using var writer = await ParquetWriter.CreateAsync(
            new ParquetSchema(dataFields.Cast<Field>().ToArray()), fileStream);

        var offset = 0;
        while (offset < result.RowCount)
        {
            var length = Math.Min(Max_RowGroupSize, result.RowCount - offset);
            using var groupWriter = writer.CreateRowGroup();

            foreach (var columnDefinition in columnDefinitions)
            {
                _console.ShowProgress($"Writing column {columnDefinition.Name} {offset} {length}...");
                var data = CreateArrayFromRawObjects(columnDefinition, result, offset, length);
                var values = data.GetDataAsArray();
                if (columnDefinition.UnderlyingType == typeof(TimeSpan))
                    values = ToMicroseconds(values);

                var metadata = columnDefinition.UnderlyingType == typeof(TimeSpan)
                    ? new Dictionary<string, string>
                    {
                        [KustoTypeMetadataKey] = TimeSpanMicrosecondsMetadataValue
                    }
                    : null;

                await WriteColumnAsync(groupWriter, dataFields[columnDefinition.Index],
                    columnDefinition.UnderlyingType == typeof(TimeSpan)
                        ? typeof(long)
                        : columnDefinition.UnderlyingType,
                    values, metadata);
            }

            offset += length;
        }

        _console.CompleteProgress("");
        return TableSaveResult.Success();
    }

    public async Task<TableLoadResult> LoadTable(Stream fileStream, string tableName)
    {
        if (fileStream.Length == 0)
            return TableLoadResult.Success(InMemoryTableSource.Empty);

        _console.WriteLine("Reading stream...");
        await using var fileReader = await ParquetReader.CreateAsync(fileStream);
        if (fileReader.RowGroupCount == 0)
            return TableLoadResult.Success(InMemoryTableSource.Empty);

        var fields = fileReader.Schema.GetDataFields();
        var columnBuilders = new BaseColumnBuilder?[fields.Length];
        var totalRows = 0;

        for (var rowGroupIndex = 0; rowGroupIndex < fileReader.RowGroupCount; rowGroupIndex++)
        {
            using var rowGroup = fileReader.OpenRowGroupReader(rowGroupIndex);
            var rowCount = checked((int)rowGroup.RowCount);

            for (var columnIndex = 0; columnIndex < fields.Length; columnIndex++)
            {
                var field = fields[columnIndex];
                if (rowGroupIndex > 0 && columnBuilders[columnIndex] is null)
                    continue;

                try
                {
                    if (field.MaxRepetitionLevel > 0)
                        throw new NotSupportedException("Repeated Parquet fields are not supported.");

                    var customMetadata = rowGroup.GetCustomMetadata(field);
                    var isTaggedTimeSpan = customMetadata.TryGetValue(KustoTypeMetadataKey, out var typeName)
                        && typeName == TimeSpanMicrosecondsMetadataValue;

                    var builder = columnBuilders[columnIndex];
                    if (builder is null)
                    {
                        var columnType = ClrTypeFor(field);
                        if (isTaggedTimeSpan || field is TimeDataField)
                            columnType = typeof(TimeSpan);
                        else if (columnType == typeof(ReadOnlyMemory<byte>))
                            columnType = typeof(JsonNode);
                        builder = ColumnHelpers.CreateBuilder(columnType, field.Name);
                        columnBuilders[columnIndex] = builder;
                    }

                    var values = await ReadColumnAsync(rowGroup, field, rowCount);
                    foreach (var value in values)
                        builder.Add(ConvertValue(value, field, isTaggedTimeSpan));
                }
                catch (Exception ex) when (ex is NotSupportedException or NotImplementedException
                    or InvalidDataException or InvalidCastException or FormatException or OverflowException
                    or ArgumentException)
                {
                    columnBuilders[columnIndex] = null;
                    _console.Warn($"Skipping Parquet column '{field.Path}' ({field.ClrType}): {ex.Message}");
                }
            }

            totalRows += rowCount;
        }

        var tableBuilder = TableBuilder.CreateEmpty(tableName, totalRows);
        foreach (var builder in columnBuilders)
            if (builder is not null)
                tableBuilder = tableBuilder.WithColumn(builder.Name, builder.ToColumn());

        _console.CompleteProgress("");
        return TableLoadResult.Success(tableBuilder.ToTableSource());
    }

    public async Task<TableLoadResult> LoadTable(string path, string tableName)
    {
        await using var fileStream = File.OpenRead(path);
        return await LoadTable(fileStream, tableName);
    }

    private static async Task WriteColumnAsync(ParquetRowGroupWriter rowGroupWriter, DataField field,
        Type type, Array values, Dictionary<string, string>? customMetadata)
    {
        if (type == typeof(string))
        {
            await rowGroupWriter.WriteAsync(field, (IReadOnlyCollection<string?>)values);
            return;
        }

        if (type == typeof(int)) await WriteColumnAsync<int>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(long)) await WriteColumnAsync<long>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(double)) await WriteColumnAsync<double>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(bool)) await WriteColumnAsync<bool>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(decimal)) await WriteColumnAsync<decimal>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(DateTime)) await WriteColumnAsync<DateTime>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(Guid)) await WriteColumnAsync<Guid>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(byte)) await WriteColumnAsync<byte>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(sbyte)) await WriteColumnAsync<sbyte>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(short)) await WriteColumnAsync<short>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(ushort)) await WriteColumnAsync<ushort>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(uint)) await WriteColumnAsync<uint>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(ulong)) await WriteColumnAsync<ulong>(rowGroupWriter, field, values, customMetadata);
        else if (type == typeof(float)) await WriteColumnAsync<float>(rowGroupWriter, field, values, customMetadata);
        else
            throw new NotSupportedException($"Parquet column type {type} is not supported.");
    }

    private static Task WriteColumnAsync<T>(ParquetRowGroupWriter rowGroupWriter, DataField field,
        Array values, Dictionary<string, string>? customMetadata) where T : struct
    {
        if (values is not T?[] typedValues)
            throw new InvalidOperationException($"Unexpected buffer type for Parquet column '{field.Name}'.");

        return rowGroupWriter.WriteAsync<T>(field, typedValues.AsMemory(), customMetadata: customMetadata);
    }

    private static async Task<Array> ReadColumnAsync(ParquetRowGroupReader rowGroup, DataField field, int rowCount)
    {
        var type = ClrTypeFor(field);
        if (type == typeof(string))
        {
            var values = new string?[rowCount];
            await rowGroup.ReadAsync(field, values.AsMemory());
            return values;
        }

        if (type == typeof(int)) return await ReadColumnAsync<int>(rowGroup, field, rowCount);
        if (type == typeof(long)) return await ReadColumnAsync<long>(rowGroup, field, rowCount);
        if (type == typeof(double)) return await ReadColumnAsync<double>(rowGroup, field, rowCount);
        if (type == typeof(bool)) return await ReadColumnAsync<bool>(rowGroup, field, rowCount);
        if (type == typeof(decimal)) return await ReadColumnAsync<decimal>(rowGroup, field, rowCount);
        if (type == typeof(DateTime)) return await ReadColumnAsync<DateTime>(rowGroup, field, rowCount);
        if (type == typeof(Guid)) return await ReadColumnAsync<Guid>(rowGroup, field, rowCount);
        if (type == typeof(byte)) return await ReadColumnAsync<byte>(rowGroup, field, rowCount);
        if (type == typeof(sbyte)) return await ReadColumnAsync<sbyte>(rowGroup, field, rowCount);
        if (type == typeof(short)) return await ReadColumnAsync<short>(rowGroup, field, rowCount);
        if (type == typeof(ushort)) return await ReadColumnAsync<ushort>(rowGroup, field, rowCount);
        if (type == typeof(uint)) return await ReadColumnAsync<uint>(rowGroup, field, rowCount);
        if (type == typeof(ulong)) return await ReadColumnAsync<ulong>(rowGroup, field, rowCount);
        if (type == typeof(float)) return await ReadColumnAsync<float>(rowGroup, field, rowCount);
        if (type == typeof(ReadOnlyMemory<byte>))
            return await ReadColumnAsync<ReadOnlyMemory<byte>>(rowGroup, field, rowCount);

        throw new NotSupportedException($"Parquet column type {type} is not supported.");
    }

    private static async Task<Array> ReadColumnAsync<T>(ParquetRowGroupReader rowGroup, DataField field, int rowCount)
        where T : struct
    {
        var values = new T?[rowCount];
        await rowGroup.ReadAsync<T>(field, values.AsMemory());
        return values;
    }

    private static Type ClrTypeFor(DataField field)
        => field.ClrType == typeof(ReadOnlyMemory<char>) ? typeof(string) : field.ClrType;

    private static object? ConvertValue(object? value, DataField field, bool isTaggedTimeSpan)
    {
        if (value is null)
            return null;

        if (value is ReadOnlyMemory<byte> bytes)
        {
            var array = new JsonArray();
            foreach (var item in bytes.Span)
                array.Add(item);
            return array;
        }

        if (isTaggedTimeSpan)
            return TimeSpan.FromTicks(checked(Convert.ToInt64(value) * 10));

        if (field is TimeDataField timeField)
        {
            var rawValue = Convert.ToInt64(value);
            var ticks = timeField.Precision switch
            {
                TimeUnitPrecision.Millis => checked(rawValue * TimeSpan.TicksPerMillisecond),
                TimeUnitPrecision.Micros => checked(rawValue * 10),
                TimeUnitPrecision.Nanos => rawValue / 100,
                _ => throw new NotSupportedException($"Unsupported Parquet time precision {timeField.Precision}.")
            };
            return TimeSpan.FromTicks(ticks);
        }

        return value is ReadOnlyMemory<char> text ? text.ToString() : value;
    }

    private static Array ToMicroseconds(Array values)
    {
        if (values is not TimeSpan?[] timeSpans)
            throw new InvalidOperationException("Unexpected buffer type for a timespan column.");

        return timeSpans.Select(value => value.HasValue ? value.Value.Ticks / 10 : (long?)null).ToArray();
    }

    private static INullableSet CreateArrayFromRawObjects(ColumnResult column, KustoQueryResult result,
        int start, int length)
    {
        var builder = NullableSetBuilderLocator.GetFixedNullableSetBuilderForType(column.UnderlyingType, length);
        foreach (var cellData in result.EnumerateColumnData(column).Skip(start).Take(length))
            builder.Add(cellData);
        return builder.ToINullableSet();
    }
}
