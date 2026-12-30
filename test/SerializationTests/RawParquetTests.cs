using AwesomeAssertions;
using KustoLoco.Core.Console;
using KustoLoco.Core.Settings;
using KustoLoco.FileFormats;
using Parquet;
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
}
