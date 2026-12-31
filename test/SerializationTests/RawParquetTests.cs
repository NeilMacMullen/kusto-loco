using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kusto.Language.Symbols;
using KustoLoco.Core.Console;
using KustoLoco.Core.Settings;
using KustoLoco.FileFormats;
using Parquet;
using Parquet.File.Values.Primitives;
using Parquet.Schema;

namespace SerializationTests;

[TestClass]
public class RawParquetTests
{
    private async Task<byte[]> WriteTimeValues(long[] values)
    {
        var stream = new MemoryStream();
        var field = new TimeDataField("Duration", TimeUnitPrecision.Micros);
        await using (var writer = await ParquetWriter.CreateAsync(new ParquetSchema(field), stream))
        {
            using var groupWriter = writer.CreateRowGroup();
            await groupWriter.WriteAsync<long>(field, values.AsMemory());
        }
        return stream.ToArray();
    }

    private async Task<long[]> ReadTimeValues(byte[] bytes)
    {
        var fileStream = new MemoryStream(bytes);
        await using var fileReader = await ParquetReader.CreateAsync(fileStream);
        using var rowGroup = fileReader.OpenRowGroupReader(0);
        var field = fileReader.Schema.GetDataFields()[0];
        var values = new long[checked((int)rowGroup.RowCount)];
        await rowGroup.ReadAsync<long>(field, values.AsMemory());
        return values;
    }

    [TestMethod]
    public async Task ReadWriteTimeDataFieldAsMicrosecondIntegers()
    {
        var values = new[] { 1_987_200_000_000L, -10_000_000L };
        var bytes = await WriteTimeValues(values);
        (await ReadTimeValues(bytes)).Should().Equal(values);
    }

    [TestMethod]
    public async Task LoadLegacyTimeFieldAsTimespan()
    {
        var microseconds = new[] { 1_987_200_000_000L, -10_000_000L };
        var bytes = await WriteTimeValues(microseconds);
        var loadResult = await new ParquetSerializer(new KustoSettingsProvider(), new NullConsole())
            .LoadTable(new MemoryStream(bytes), "legacy");

        var values = loadResult.Table.GetColumnData(0).ToArray();
        values.Should().HaveCount(microseconds.Length);
        for (var i = 0; i < microseconds.Length; i++)
            values[i].Should().Be(TimeSpan.FromTicks(microseconds[i] * 10));
    }

    [TestMethod]
    public async Task LoadExternalBinaryColumnsAsDynamicArrays()
    {
        // Written by PyArrow, including unannotated fixed-length binary and annotated decimal/UUID columns.
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "BinaryColumns.parquet");
        var console = new RecordingConsole();
        var result = await new ParquetSerializer(new KustoSettingsProvider(), console).LoadTable(path, "external");
        var table = result.Table;

        table.ColumnNames.Should().Equal("Binary", "Fixed", "Id", "Text", "Amount", "Identifier");
        table.RowCount.Should().Be(4);
        table.Type.Columns[0].Type.Should().Be(ScalarTypes.Dynamic);
        table.Type.Columns[1].Type.Should().Be(ScalarTypes.Dynamic);
        table.GetColumnData(0).Select(value => (value as JsonArray)?.ToJsonString())
            .Should().Equal("[0,1,255]", null, "[]", "[128]");
        table.GetColumnData(1).Select(value => (value as JsonArray)?.ToJsonString())
            .Should().Equal("[0,1,255]", null, "[1,2,3]", "[255,128,0]");
        table.GetColumnData(2).Should().Equal(1, 2, 3, 4);
        table.GetColumnData(3).Should().Equal(new object?[] { "hello", "", "", "world" });
        table.GetColumnData(4).Should().Equal(12.34m, null, 0m, -5.67m);
        table.GetColumnData(5).Should().Equal(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"),
            null, Guid.Empty, Guid.Parse("00000000-0000-0000-0000-000000000001"));
        console.Warnings.Should().ContainSingle().Which.Should().Contain("Repeated");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task LoadBinaryColumnPreservesNullAndEmptyValues(bool nullable)
    {
        using var stream = new MemoryStream();
        var field = new DataField("Binary", typeof(byte[]), nullable);
        byte[]?[] values = nullable ? [new byte[] { 0, 255 }, null, []] : [new byte[] { 0, 255 }, []];
        await using (var writer = await ParquetWriter.CreateAsync(new ParquetSchema(field), stream))
        {
            using var group = writer.CreateRowGroup();
            await group.WriteAsync(field, values);
        }

        var console = new RecordingConsole();
        var result = await new ParquetSerializer(new KustoSettingsProvider(), console)
            .LoadTable(new MemoryStream(stream.ToArray()), "binary");

        result.Table.GetColumnData(0).Select(value => (value as JsonArray)?.ToJsonString())
            .Should().Equal(nullable ? ["[0,255]", null, "[]"] : ["[0,255]", "[]"]);
        console.Warnings.Should().BeEmpty();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SkipUnsupportedColumnAndWarnOnceAcrossRowGroups(bool includeSupportedColumn)
    {
        using var stream = new MemoryStream();
        var unsupported = new DataField("Interval", typeof(Interval), false);
        var supported = new DataField("Id", typeof(int), false);
        var schema = includeSupportedColumn
            ? new ParquetSchema(unsupported, supported)
            : new ParquetSchema(unsupported);
        await using (var writer = await ParquetWriter.CreateAsync(schema, stream))
        {
            for (var i = 0; i < 3; i++)
            {
                using var group = writer.CreateRowGroup();
                await group.WriteAsync<Interval>(unsupported, new[] { new Interval(1, 2, 3) }.AsMemory());
                if (includeSupportedColumn)
                    await group.WriteAsync<int>(supported, new[] { i }.AsMemory());
            }
        }

        var console = new RecordingConsole();
        var result = await new ParquetSerializer(new KustoSettingsProvider(), console)
            .LoadTable(new MemoryStream(stream.ToArray()), "unsupported");

        if (includeSupportedColumn)
        {
            result.Table.ColumnNames.Should().Equal("Id");
            result.Table.GetColumnData(0).Should().Equal(0, 1, 2);
            result.Table.RowCount.Should().Be(3);
        }
        else
        {
            result.Table.ColumnNames.Should().BeEmpty();
        }

        console.Warnings.Should().ContainSingle().Which.Should().Contain("Interval");
    }

    [TestMethod]
    public async Task DiscardEntireColumnWhenLaterRowGroupCannotBeConverted()
    {
        using var stream = new MemoryStream();
        var before = new DataField("Before", typeof(int), false);
        var duration = new DataField("Duration", typeof(long), false);
        var after = new DataField("After", typeof(int), false);
        await using (var writer = await ParquetWriter.CreateAsync(new ParquetSchema(before, duration, after), stream))
        {
            for (var i = 0; i < 3; i++)
            {
                using var group = writer.CreateRowGroup();
                await group.WriteAsync<int>(before, new[] { i * 2, i * 2 + 1 }.AsMemory());
                await group.WriteAsync<long>(duration, new[] { 1L, i == 1 ? long.MaxValue : 2L }.AsMemory(),
                    customMetadata: new Dictionary<string, string>
                    {
                        ["kusto-loco:type"] = "timespan-microseconds"
                    });
                await group.WriteAsync<int>(after, new[] { i * 2 + 10, i * 2 + 11 }.AsMemory());
            }
        }

        var console = new RecordingConsole();
        var result = await new ParquetSerializer(new KustoSettingsProvider(), console)
            .LoadTable(new MemoryStream(stream.ToArray()), "conversion");

        result.Table.ColumnNames.Should().Equal("Before", "After");
        result.Table.RowCount.Should().Be(6);
        result.Table.GetColumnData(0).Should().Equal(0, 1, 2, 3, 4, 5);
        result.Table.GetColumnData(1).Should().Equal(10, 11, 12, 13, 14, 15);
        console.Warnings.Should().ContainSingle().Which.Should().Contain("Duration");
    }

    private sealed class RecordingConsole : IKustoConsole
    {
        public List<string> Warnings { get; } = [];
        public int WindowWidth => 80;
        public ConsoleColor ForegroundColor { get; set; }
        public void Write(string s) { }
        public string ReadLine() => string.Empty;
        public void RestoreColors() { }
        public void Warn(string s) => Warnings.Add(s);
    }
}
