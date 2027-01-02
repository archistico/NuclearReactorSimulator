using IndustrialControls.Avalonia.Diagrams;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>Steam path from the header to the turbine, through the three valves.</summary>
public sealed class SteamPathDiagram : DeskDiagram
{
    private const double Column = 262d;
    private readonly DiagramNode _header, _stop, _control, _admission, _turbine;
    private readonly DiagramConnection[] _steam;

    public SteamPathDiagram()
    {
        _header = AddNode("DAL CORPO CIL.", "COLLETTORE", DiagramSymbol.Junction, 0d, 0d, 20d);
        _stop = AddNode("PROTEZIONE", "ARRESTO", DiagramSymbol.Valve, 130d, 0d);
        _control = AddNode("DOSA IL VAPORE", "REGOLAZIONE", DiagramSymbol.Valve, 130d + Column, 0d);
        _admission = AddNode("INGRESSO", "AMMISSIONE", DiagramSymbol.Valve, 130d + (2d * Column), 0d);
        _turbine = AddNode("ALBERO", "TURBINA", DiagramSymbol.Turbine, 130d + (3d * Column), 0d);
        DiagramNode[] path = [_header, _stop, _control, _admission, _turbine];
        _steam = [.. path.Zip(path.Skip(1), (from, to) => AddLink(from, DiagramAnchor.Right, to, DiagramAnchor.Left, DiagramMedium.Steam))];
    }

    public void Update(TurbineDesk desk)
    {
        using var update = Document.BeginUpdate();
        _header.State = desk.SteamFlow.IsAvailable ? DiagramState.Active : DiagramState.Unavailable;
        ShowValve(_stop, desk.StopValve);
        ShowValve(_control, desk.ControlValve);
        ShowValve(_admission, desk.AdmissionValve);
        Show(_turbine, desk.ShaftPower, "MW", desk.ShaftPower.Value > 0d, desk.IsTripped);
        foreach (var link in _steam)
        {
            Flow(link, desk.SteamFlow);
        }
    }

    private static void ShowValve(DiagramNode node, DeskReading position) =>
        Show(node, position, "%", position.Value > 0d, serviceText: position.Value switch { <= 0d => "CHIUSA", >= 100d => "APERTA", _ => "PARZIALE" });
}
