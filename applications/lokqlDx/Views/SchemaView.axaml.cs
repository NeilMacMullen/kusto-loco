using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using LokqlDx.ViewModels;
using TreeDataGridControl = TreeDataGrid.Controls.A.TreeDataGrid;

namespace LokqlDx.Views;

public partial class SchemaView : UserControl
{
    public SchemaView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void InputElement_OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is TextBlock tb)
            if (tb.DataContext is Schema schema)
            {
                if (sender is not TreeDataGridControl tree) return;
                if (tree.DataContext is SchemaViewModel schemaModel)
                    schemaModel.DoubleClickCommand.Execute(new SchemaClick(schema, tb.Text ?? string.Empty));
            }
    }
}
