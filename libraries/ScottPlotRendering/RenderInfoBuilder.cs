namespace KustoLoco.Rendering.ScottPlot;

public class RenderInfoBuilder
{
    private RenderInfo _ri = new RenderInfo();
    public RenderInfo Build()
    {
        return _ri;
    }

    internal void StartYAt(double value) => _ri.MinY = _ri.MaxY = value;

    public void HandleY(double[] orderedY)
    {
        foreach (var d in orderedY)
        {
            _ri.MaxY = Math.Max(_ri.MaxY, d);
            _ri.MinY = Math.Min(_ri.MinY, d);

        }
    }
}
