using AwesomeAssertions;
using KustoLoco.Core;
using KustoLoco.Core.Settings;
using KustoLoco.Rendering.ScottPlot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScottPlot;
using ScottPlot.Plottables;

namespace RenderTests;

[TestClass]
public sealed class BarChartTests
{
    private static async Task<RenderInfo> Render(Plot plot, string query)
    {
        var result = await new KustoQueryContext().RunQuery(query);
        result.Error.Should().BeEmpty();
        return ScottPlotKustoResultRenderer.RenderToPlot(plot, result, new KustoSettingsProvider());
    }

    [TestMethod]
    [DataRow("columnchart", Orientation.Vertical)]
    [DataRow("barchart", Orientation.Horizontal)]
    public async Task UnstackedSeriesKeepTheirPositionsAcrossCategories(string chartType, Orientation orientation)
    {
        using var plot = new Plot();
        var info = await Render(plot, $"""
                    datatable(Category:string, Amount:long, Region:string)
                    ["A", 4, "North", "A", 6, "South", "B", -2, "South"]
                    | render {chartType} with (kind=unstacked)
                    """);

        var series = plot.GetPlottables<BarPlot>().ToArray();
        series.Select(s => s.LegendText).Should().Equal("North", "South");
        var north = series[0].Bars.Single();
        var south = series[1].Bars.ToArray();
        north.Orientation.Should().Be(orientation);
        north.Position.Should().BeLessThan(1);
        (north.Position + south[0].Position).Should().BeApproximately(2, 1e-10);
        north.Size.Should().BeLessThanOrEqualTo(0.5);
        (south[0].Position - north.Position).Should().BeGreaterThanOrEqualTo(north.Size - 1e-10);
        south[1].Position.Should().BeApproximately(south[0].Position + 1, 1e-10);
        south[0].ValueBase.Should().Be(0);
        south[0].Value.Should().Be(6);
        south[1].Value.Should().Be(-2);
        if (orientation == Orientation.Vertical)
        {
            info.MinY.Should().Be(-2);
            info.MaxY.Should().Be(6);
        }
    }

    [TestMethod]
    public async Task UnstackedNumericColumnsShareTheSuggestedWidth()
    {
        using var plot = new Plot();
        var info = await Render(plot, """
                    range X from -10 to 10 step 10
                    | project X, A=1, B=2, C=3
                    | render barchart with (kind=unstacked)
                    """);

        var bars = plot.GetPlottables<BarPlot>().Select(s => s.Bars.First()).ToArray();
        bars.Select(b => b.Position).Should().Equal(-13, -10, -7);
        bars.Select(b => b.Size).Should().Equal(3, 3, 3);
        info.MinY.Should().Be(-14.5);
        info.MaxY.Should().Be(14.5);
    }

    [TestMethod]
    public async Task UnstackedDateBarsLimitTheAxisToTheOuterBarEdges()
    {
        using var plot = new Plot();
        var info = await Render(plot, """
                    range Day from datetime(2025-01-01) to datetime(2025-01-04) step 1d
                    | project Day, Morning=3, Evening=5
                    | render barchart with (kind=unstacked)
                    """);

        info.MinY.Should().BeApproximately(new DateTime(2025, 1, 1).ToOADate() - 0.45, 1e-9);
        info.MaxY.Should().BeApproximately(new DateTime(2025, 1, 4).ToOADate() + 0.45, 1e-9);
    }

    [TestMethod]
    [DataRow("columnchart", "")]
    [DataRow("barchart", "with (kind=stacked)")]
    public async Task StackedSeriesShareAPositionAndAddValues(string chartType, string properties)
    {
        using var plot = new Plot();
        await Render(plot, $"""
                    range X from 1 to 2 step 1
                    | project X, A=4, B=6
                    | render {chartType} {properties}
                    """);

        var bars = plot.GetPlottables<BarPlot>().Select(s => s.Bars.First()).ToArray();
        bars.Select(b => b.Position).Should().Equal(1, 1);
        bars.Select(b => b.ValueBase).Should().Equal(0, 4);
        bars.Select(b => b.Value).Should().Equal(4, 10);
    }

    [TestMethod]
    public async Task InferredCategoryColorsDoNotSplitASingleSeries()
    {
        using var plot = new Plot();
        await Render(plot, """
                    datatable(Category:string, Amount:long) ["A", 4, "B", 6]
                    | render columnchart with (kind=unstacked)
                    """);

        var bars = plot.GetPlottables<BarPlot>().SelectMany(s => s.Bars).ToArray();
        bars.Select(b => b.Position).Should().Equal(1, 2);
        bars.Select(b => b.Size).Should().Equal(1, 1);
    }
}
