using AwesomeAssertions;
using KustoLoco.Rendering.ScottPlot;
using KustoLoco.Core;
using KustoLoco.Core.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScottPlot;

namespace RenderTests;

[TestClass]
public sealed class AxisTests
{
    [TestMethod]
    [DataRow("linechart")]
    [DataRow("scatterchart")]
    [DataRow("columnchart")]
    [DataRow("barchart")]
    [DataRow("ladderchart")]
    public async Task RenderUsesExplicitAxisTitles(string chartType)
    {
        var context = new KustoQueryContext();
        var result = await context.RunQuery($"""
                    range N from 1 to 3 step 1
                    | project X=N, Y=N*2
                    | render {chartType} with (title="Chart", xtitle="Horizontal", ytitle="Vertical")
                    """);
        result.Error.Should().BeEmpty();
        using var plot = new Plot();

        ScottPlotKustoResultRenderer.RenderToPlot(plot, result, new KustoSettingsProvider());

        plot.Axes.Bottom.Label.Text.Should().Be("Horizontal");
        plot.Axes.Left.Label.Text.Should().Be("Vertical");
    }

    [TestMethod]
    [DataRow("linechart", "", "X", "Y")]
    [DataRow("barchart", "", "Y", "X")]
    [DataRow("linechart", "with (xtitle=\"Custom\")", "Custom", "Y")]
    [DataRow("linechart", "with (ytitle=\"Custom\")", "X", "Custom")]
    [DataRow("linechart", "with (xtitle=\"\", ytitle=\"\")", "", "")]
    public async Task RenderPreservesDefaultOrEmptyAxisTitles(
        string chartType, string properties, string expectedXTitle, string expectedYTitle)
    {
        var context = new KustoQueryContext();
        var result = await context.RunQuery($"""
                    range N from 1 to 3 step 1
                    | project X=N, Y=N*2
                    | render {chartType} {properties}
                    """);
        result.Error.Should().BeEmpty();
        using var plot = new Plot();

        ScottPlotKustoResultRenderer.RenderToPlot(plot, result, new KustoSettingsProvider());

        plot.Axes.Bottom.Label.Text.Should().Be(expectedXTitle);
        plot.Axes.Left.Label.Text.Should().Be(expectedYTitle);
    }

    [TestMethod]
    public void NumericAxisReturnsExpectedValues()
    {
        var axis = new NumericAxisLookup<long>();

        axis.AxisValueFor(null).Should().Be(0);
        axis.AxisValueFor((long)123).Should().Be(123.0);
    }

    [TestMethod]
    public void StringAxisReturnsExpectedValues()
    {
        object?[] strings = "abc def ghi jkl mno pqr stu vwxyz".Split(' ').Cast<object>()
            .ToArray();
        var axis = new StringAxisLookup(strings);

        axis.AxisValueFor(null).Should().Be(0);
        axis.AxisValueFor("abc").Should().Be(1.0);
        axis.AxisValueFor("def").Should().Be(2.0);
    }

    [TestMethod]
    public void BoolAxisReturnsExpectedValues()
    {
        var axis = new BoolAxisLookup();

        axis.AxisValueFor(null).Should().Be(0);
        axis.AxisValueFor(false).Should().Be(1.0);
        axis.AxisValueFor(true).Should().Be(2.0);
    }

    [TestMethod]
    public void GuidAxisReturnsExpectedValues()
    {
        var guids = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        };
        var axis = new GuidAxisLookup(guids.Cast<object?>().ToArray());

        axis.AxisValueFor(null).Should().Be(0);
        axis.AxisValueFor(guids[0]).Should().Be(1);
        axis.AxisValueFor(guids[3]).Should().Be(4);
    }
}
