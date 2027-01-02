using IndustrialControls.Avalonia.Diagrams;
using NuclearReactorSimulator.Application.ControlRoom;

namespace NuclearReactorSimulator.App.ControlDesk;

/// <summary>The whole plant as a live diagram, with a description and a destination screen for each component.</summary>
public sealed class PlantDiagram : DeskDiagram
{
    private const double Column = 214d;
    private const double LowerRow = 190d;
    private readonly DiagramNode _reactor, _drum, _valves, _turbine, _generator, _grid, _pump, _feedwater, _condenser;
    private readonly DiagramConnection _channels, _recirculation, _suction, _steam, _admission, _exhaust, _condensate, _feed, _shaft, _power;
    private readonly Dictionary<string, (ControlDeskScreen Screen, string Description)> _components;

    public PlantDiagram()
    {
        _reactor = AddNode("NOCCIOLO", "REATTORE", DiagramSymbol.Reactor, 0d, 0d);
        _drum = AddNode("SEPARATORE", "CORPO CIL.", DiagramSymbol.SteamDrum, Column, 0d);
        _valves = AddNode("VAPORE", "VALVOLE", DiagramSymbol.Valve, 2d * Column, 0d);
        _turbine = AddNode("ALBERO", "TURBINA", DiagramSymbol.Turbine, 3d * Column, 0d);
        _generator = AddNode("ALTERNATORE", "GENERATORE", DiagramSymbol.Generator, 4d * Column, 0d);
        _grid = AddNode("400 KV", "RETE", DiagramSymbol.ElectricalBus, 5d * Column, 0d);
        _pump = AddNode("CIRCOLAZIONE", "POMPA", DiagramSymbol.Pump, 130d, LowerRow);
        _feedwater = AddNode("RITORNO ACQUA", "P. ALIMENTO", DiagramSymbol.Pump, 2d * Column, LowerRow);
        _condenser = AddNode("SCARICO TURBINA", "CONDENSATORE", DiagramSymbol.Condenser, 3d * Column, LowerRow);

        _channels = AddLink(_reactor, DiagramAnchor.Right, _drum, DiagramAnchor.Left, DiagramMedium.Steam);
        _suction = AddLink(_drum, DiagramAnchor.Bottom, _pump, DiagramAnchor.Top, DiagramMedium.Water, 0.2d, 0.69d);
        _recirculation = AddLink(_pump, DiagramAnchor.Left, _reactor, DiagramAnchor.Bottom, DiagramMedium.Water);
        _steam = AddLink(_drum, DiagramAnchor.Right, _valves, DiagramAnchor.Left, DiagramMedium.Steam);
        _admission = AddLink(_valves, DiagramAnchor.Right, _turbine, DiagramAnchor.Left, DiagramMedium.Steam);
        _exhaust = AddLink(_turbine, DiagramAnchor.Bottom, _condenser, DiagramAnchor.Top, DiagramMedium.Steam);
        _condensate = AddLink(_condenser, DiagramAnchor.Left, _feedwater, DiagramAnchor.Right, DiagramMedium.Water);
        _feed = AddLink(_feedwater, DiagramAnchor.Left, _drum, DiagramAnchor.Bottom, DiagramMedium.Water, 0.5d, 0.8d);
        _shaft = AddLink(_turbine, DiagramAnchor.Right, _generator, DiagramAnchor.Left, DiagramMedium.Mechanical);
        _power = AddLink(_generator, DiagramAnchor.Right, _grid, DiagramAnchor.Left, DiagramMedium.Electrical);

        _components = new(StringComparer.Ordinal)
        {
            [_reactor.Id] = (ControlDeskScreen.Reactor, "Il nocciolo scalda l'acqua dei canali: una parte diventa vapore."),
            [_drum.Id] = (ControlDeskScreen.Primary, "Separa il vapore, che va in turbina, dall'acqua, che torna alla pompa."),
            [_pump.Id] = (ControlDeskScreen.Primary, "Spinge l'acqua nei canali del reattore. Se si ferma, interviene lo SCRAM."),
            [_valves.Id] = (ControlDeskScreen.Turbine, "Arresto, regolazione e ammissione: decidono quanto vapore entra in turbina."),
            [_turbine.Id] = (ControlDeskScreen.Turbine, "Il vapore si espande e fa girare l'albero."),
            [_condenser.Id] = (ControlDeskScreen.Condensate, "Raffredda il vapore di scarico e lo fa tornare acqua."),
            [_feedwater.Id] = (ControlDeskScreen.Condensate, "Riporta l'acqua dal condensatore al corpo cilindrico. È automatica."),
            [_generator.Id] = (ControlDeskScreen.Grid, "Trasforma la rotazione in elettricità."),
            [_grid.Id] = (ControlDeskScreen.Grid, "Riceve la potenza e tiene la frequenza a 50 Hz."),
        };
    }

    public static string FirstComponentId => "ALBERO";

    public (ControlDeskScreen Screen, string Title, string Description)? Describe(string? componentId) =>
        componentId is not null && _components.TryGetValue(componentId, out var component) && Document.FindNode(componentId) is { } node
            ? (component.Screen, $"{node.Label}: {node.ValueText}, {node.DetailText.ToLowerInvariant()}", component.Description)
            : null;

    public void Update(ControlRoomSnapshot snapshot)
    {
        var primary = PrimaryDesk.From(snapshot, snapshot.PrimaryCircuit.Pumps.FirstOrDefault()?.PumpId ?? string.Empty);
        var turbine = TurbineDesk.From(snapshot, 0);
        var condensate = CondensateDesk.From(snapshot);
        var grid = GridDesk.From(snapshot, 0);
        var power = DeskReading.From(snapshot.ReactorCore.ReactorThermalPower, 0d, 50d);

        using var update = Document.BeginUpdate();
        Show(_reactor, power, "MW", power.Value > 0d && !snapshot.ReactorScramActive, snapshot.ReactorScramActive);
        Show(_drum, primary.DrumPressure, "MPa", true, serviceText: $"LIVELLO {primary.DrumLevel.Text} %");
        _drum.FillFraction = primary.DrumLevel.IsAvailable ? Math.Clamp(primary.DrumLevel.Value / 100d, 0d, 1d) : null;
        Show(_pump, primary.PumpFlow, "kg/s", primary.Pump.State == IndustrialControls.Avalonia.Controls.EquipmentState.Running);
        Show(_valves, turbine.ControlValve, "%", turbine.ControlValve.Value > 0d, serviceText: turbine.ControlValve.Value > 0d ? "APERTE" : "CHIUSE");
        Show(_turbine, turbine.Speed, "giri/min", turbine.ShaftPower.Value > 0d, snapshot.TurbineTripActive);
        Show(_condenser, condensate.Pressure, "kPa", condensate.CondensationFlow.Value > 0d);
        Show(_feedwater, condensate.FeedwaterPumpFlow, "kg/s", condensate.FeedwaterPump.State == IndustrialControls.Avalonia.Controls.EquipmentState.Running);
        Show(_generator, grid.Output, "MWe", grid.IsBreakerClosed, snapshot.GeneratorTripActive, grid.IsBreakerClosed ? "IN PARALLELO" : "STACCATO");
        Show(_grid, grid.GridFrequency, "Hz", true);

        Flow(_channels, primary.ChannelFlow);
        Flow(_suction, primary.PumpFlow);
        Flow(_recirculation, primary.PumpFlow);
        Flow(_steam, primary.DrumSteamFlow);
        Flow(_admission, turbine.SteamFlow);
        Flow(_exhaust, turbine.ExhaustFlow);
        Flow(_condensate, condensate.CondensatePumpFlow);
        Flow(_feed, condensate.FeedwaterPumpFlow);
        Flow(_shaft, turbine.ShaftPower);
        Flow(_power, grid.Output);
    }
}
