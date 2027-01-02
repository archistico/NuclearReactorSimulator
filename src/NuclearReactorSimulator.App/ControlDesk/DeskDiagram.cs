using IndustrialControls.Avalonia.Diagrams;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>A live diagram: fixed drawing, changing values. Flow dots move only while the plant publishes a flow.</summary>
public abstract class DeskDiagram
{
    protected const double NodeWidth = 170d;
    private const double SmallestVisibleFlow = 0.05d;

    public DiagramDocument Document { get; } = new();

    /// <param name="tag">Second line of the box; the diagram control also uses it as the identifier.</param>
    protected DiagramNode AddNode(string tag, string label, DiagramSymbol symbol, double x, double y, double width = NodeWidth)
    {
        var node = new DiagramNode(tag) { Label = label, Symbol = symbol, X = x, Y = y, Width = width };
        Document.Nodes.Add(node);
        return node;
    }

    protected DiagramConnection AddLink(
        DiagramNode source, DiagramAnchor sourceSide, DiagramNode target, DiagramAnchor targetSide, DiagramMedium medium, double sourceOffset = 0.5d, double targetOffset = 0.5d)
    {
        var link = new DiagramConnection($"{source.Label} - {target.Label}")
        {
            SourceId = source.Id,
            TargetId = target.Id,
            SourceAnchor = sourceSide,
            TargetAnchor = targetSide,
            SourceOffset = sourceOffset,
            TargetOffset = targetOffset,
            Medium = medium,
            Thickness = medium == DiagramMedium.Mechanical ? 6d : 4d,
        };
        Document.Connections.Add(link);
        return link;
    }

    protected static void Show(DiagramNode node, DeskReading reading, string unit, bool inService, bool tripped = false, string? serviceText = null)
    {
        node.ValueText = reading.IsAvailable ? $"{reading.Text} {unit}" : DeskReading.MissingText;
        node.State = tripped ? DiagramState.Trip : !reading.IsAvailable ? DiagramState.Unavailable : inService ? DiagramState.Active : DiagramState.Normal;
        node.DetailText = tripped ? "SCATTO" : !reading.IsAvailable ? "NON DISPONIBILE" : serviceText ?? (inService ? "IN SERVIZIO" : "FERMO");
    }

    protected static void Flow(DiagramConnection link, DeskReading reading)
    {
        link.State = reading.IsAvailable ? DiagramState.Normal : DiagramState.Unavailable;
        link.FlowDirection = Math.Abs(reading.Value) < SmallestVisibleFlow ? DiagramFlowDirection.None
            : reading.Value > 0d ? DiagramFlowDirection.Forward : DiagramFlowDirection.Reverse;
    }
}
