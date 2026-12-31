using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;
using KustoLoco.Core;
using KustoLoco.Core.Console;
using KustoLoco.Core.Evaluation;
using KustoLoco.Core.Settings;
using Lokql.Engine;
using LokqlDx;
using LokqlDx.ViewModels;
using LokqlDx.Views;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Selection;
using TreeDataGridControl = TreeDataGrid.Controls.A.TreeDataGrid;

[assembly: AvaloniaTestApplication(typeof(lokqlDxTests.TreeDataGridTestApp))]

namespace lokqlDxTests;

public class TreeDataGridTestApp : Application
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TreeDataGridTestApp>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
        {
            Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml")
        });
    }
}

public class TreeDataGridTests
{
    [AvaloniaFact]
    public async Task ResultsGridBindsDynamicColumnsAndCellSelection()
    {
        var model = new RenderingSurfaceViewModel("test", new KustoSettingsProvider(),
            new DisplayPreferencesViewModel(), new NullConsole());
        var view = new RenderingSurfaceView { DataContext = model };
        var grid = view.FindControl<TreeDataGridControl>("DataGrid")!;
        var table = TableBuilder.CreateEmpty("test", 2)
            .WithColumn("Name", new[] { "one", "two" })
            .WithColumn("Value", new[] { 1, 2 })
            .ToTableSource();

        await model.RenderToDisplay(new KustoQueryResult("", table, VisualizationState.Empty, TimeSpan.Zero, ""));

        var source = Assert.IsType<FlatTreeDataGridSource<RenderingSurfaceViewModel.Row>>(model.TreeSource);
        Assert.Same(source, grid.Source);
        Assert.Equal(2, source.Columns.Count);
        Assert.Equal("two", source.Items.ElementAt(1)[0]);
        Assert.False(Assert.IsType<TreeDataGridCellSelectionModel<RenderingSurfaceViewModel.Row>>(source.Selection).SingleSelect);

        await model.RenderToDisplay(KustoQueryResult.FromError("", "query failed"));
        source = Assert.IsType<FlatTreeDataGridSource<RenderingSurfaceViewModel.Row>>(grid.Source);
        Assert.Single(source.Columns);
        Assert.Equal("query failed", Assert.Single(source.Items)[0]);
    }

    [AvaloniaFact]
    public void SchemaGridBindsAndExpandsUpdatedSchema()
    {
        var model = new SchemaViewModel();
        var view = new SchemaView { DataContext = model };
        var window = new Window { Content = view };
        window.Show();
        Messaging.Send(new SchemaUpdateMessage([new SchemaLine("", "Events", "Name", "string")]));

        var grid = Assert.Single(view.GetLogicalDescendants().OfType<TreeDataGridControl>());
        Assert.Same(model.SchemaSource, grid.Source);
        Assert.Equal(3, model.SchemaSource.Columns.Count);
        Assert.Equal(2, model.SchemaSource.Rows.Count);

        model.ShowCommands = true;
        Assert.Same(model.SchemaSource, grid.Source);
        Assert.Equal(4, model.SchemaSource.Columns.Count);
        Assert.Equal(2, model.SchemaSource.Rows.Count);
        window.Close();
    }
}
