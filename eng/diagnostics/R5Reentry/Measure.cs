using System.Text.Json;
using NuclearReactorSimulator.Domain.Physics.Fluids;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using NuclearReactorSimulator.Simulation.Physics.Fluids;
using R3Protocol;
using static R3Protocol.Evidence;

namespace R5Reentry;

/// <summary>One compared number. Phase and unresolved states are rows of their own, with a NaN value when nothing was resolved.</summary>
internal sealed record Row(string Part, string Group, string Quantity, string Point, double Reference, double Actual, double Error, bool Decisive, string Fault);

/// <summary>The comparisons of plan 78. Every method only reads the closure; nothing is adjusted.</summary>
internal sealed class Measure(WaterSteamThermodynamicClosureMode mode)
{
    private const double Kelvin = 273.15;
    private static readonly double[] Saturations = [100, 125, 150, 175, 200, 225, 250, 280, 300, 340];
    private static readonly (double Celsius, double Megapascals)[] Liquids = [(100, 0.5), (150, 1), (200, 2), (250, 7), (280, 10)];
    private static readonly (double Celsius, double Megapascals)[] Vapors = [(200, 0.2), (250, 0.5), (300, 1), (400, 5)];
    private readonly SimplifiedWaterSteamThermodynamicModel model = new(mode);

    /// <summary>The original VR2 matrix.</summary>
    public IEnumerable<Row> Original()
    {
        foreach (double celsius in Saturations)
        {
            var (f, g) = Reference.Saturated(celsius + Kelvin);
            WaterSteamSaturationProperties s = model.GetSaturationProperties(Temperature.FromDegreesCelsius(celsius));
            Row Compare(string quantity, double expected, double actual) => Number("A", "saturation", quantity, $"{celsius} C", expected, actual, Core(celsius));
            yield return Compare("saturation pressure", f.PressureMegapascals * 1e6, s.Pressure.Pascals);
            yield return Compare("liquid density", f.DensityKilogramsPerCubicMetre, s.SaturatedLiquidDensity.KilogramsPerCubicMetre);
            yield return Compare("vapor density", g.DensityKilogramsPerCubicMetre, s.SaturatedVaporDensity.KilogramsPerCubicMetre);
            yield return Compare("liquid energy", f.SpecificInternalEnergyJoulesPerKilogram, s.SaturatedLiquidInternalEnergy.JoulesPerKilogram);
            yield return Compare("vapor energy", g.SpecificInternalEnergyJoulesPerKilogram, s.SaturatedVaporInternalEnergy.JoulesPerKilogram);
            yield return Compare("energy difference", g.SpecificInternalEnergyJoulesPerKilogram - f.SpecificInternalEnergyJoulesPerKilogram, s.LatentInternalEnergy.JoulesPerKilogram);
        }

        yield return Number("A", "saturation", "saturation pressure", "360 C", Reference.Saturation(360 + Kelvin), model.GetSaturationProperties(Temperature.FromDegreesCelsius(360)).Pressure.Pascals, false);
        foreach (Row row in Liquids.SelectMany(p => State("A", "liquid", Reference.Liquid(p.Celsius + Kelvin, p.Megapascals * 1e6), true, true))
            .Concat(Vapors.SelectMany(p => State("A", "vapor", Reference.Vapor(p.Celsius + Kelvin, p.Megapascals * 1e6), true, true))))
        {
            yield return row;
        }
    }

    public IEnumerable<Row> Transport(string part, IEnumerable<double> temperatures)
    {
        foreach (double celsius in temperatures)
        {
            var (f, g) = Reference.Saturated(celsius + Kelvin);
            WaterSteamPhaseTransportProperties s = model.PhaseTransportPropertyProvider.GetSaturatedPhaseTransportProperties(Pressure.FromPascals(f.PressureMegapascals * 1e6));
            Row Compare(string quantity, double expected, double actual) => Number(part, "transport", quantity, $"{celsius:F2} C", expected, actual, Core(celsius));
            yield return Compare("liquid density", f.DensityKilogramsPerCubicMetre, s.SaturatedLiquidDensity.KilogramsPerCubicMetre);
            yield return Compare("vapor density", g.DensityKilogramsPerCubicMetre, s.SaturatedVaporDensity.KilogramsPerCubicMetre);
            yield return Compare("liquid energy", f.SpecificInternalEnergyJoulesPerKilogram, s.SaturatedLiquidInternalEnergy.JoulesPerKilogram);
            yield return Compare("vapor energy", g.SpecificInternalEnergyJoulesPerKilogram, s.SaturatedVaporInternalEnergy.JoulesPerKilogram);
        }
    }

    public IEnumerable<Row> OriginalTransport() => Transport("B", Saturations);

    /// <summary>States between the table nodes.</summary>
    public IEnumerable<Row> Grid()
    {
        double[] temperatures = [.. Enumerable.Range(0, 113).Select(i => Math.Round(20.37 + (2.83 * i), 2))];
        foreach (double celsius in temperatures)
        {
            double kelvins = celsius + Kelvin, saturation = Reference.Saturation(kelvins);
            List<(string Group, WaterState State)> states = [];
            for (int i = 0; i < 40; i++)
            {
                states.Add(("liquid", Reference.Liquid(kelvins, saturation + ((15e6 - saturation) * Math.Pow((i + 0.5) / 40, 3)))));
            }

            double edge = Math.Log(0.999999 / 1e-6);
            for (int i = 0; i < 30; i++)
            {
                states.Add(("mixture", Reference.Mixture(kelvins, 1 / (1 + Math.Exp(edge - (2 * edge * i / 29))))));
            }

            double top = Math.Min(10e6, saturation);
            for (int i = 0; i < 40 && saturation > 5e3; i++)
            {
                states.Add(("vapor", Reference.Vapor(kelvins, 5e3 * Math.Pow(top / 5e3, i / 39.5))));
            }

            foreach (Row row in states.SelectMany(s => State("C", s.Group, s.State, Core(celsius), Core(celsius))))
            {
                yield return row;
            }
        }

        foreach (Row row in Transport("C", temperatures))
        {
            yield return row;
        }
    }

    /// <summary>The states recorded in trial 74, and the level and void that the plant derives from them.</summary>
    public IEnumerable<Row> Visited(JsonElement[] minutes, string run)
    {
        WaterSteamVoidFractionSolver voids = new(model);
        foreach (JsonElement minute in minutes)
        {
            foreach (JsonElement node in minute.Items("Nodes"))
            {
                double volume = node.Number("VolumeM3") / node.Number("MassKg");
                string id = node.Text("Id"), point = $"{run} {minute.GetProperty("Elapsed").GetInt32()} s {id}";
                FluidThermodynamicState? actual = Resolve(volume, node.Number("SpecificEnergy"));
                Require(actual is not null && actual.Pressure.Pascals == node.Number("PressurePa"), "The closure does not give back the recorded state: " + point);
                WaterState? exact = Reference.Invert(volume, node.Number("SpecificEnergy"));
                if (exact is not { } water)
                {
                    yield return new("D", id, "state", point, double.NaN, double.NaN, double.NaN, true, "IF97-UNRESOLVED");
                    continue;
                }

                foreach (Row row in Compare("D", id, point, water, actual!, true, true))
                {
                    yield return row;
                }

                if (actual!.Phase != FluidPhase.SaturatedMixture)
                {
                    continue;
                }

                yield return Fraction("void " + id, point, water.Void, voids.Resolve(actual).Fraction);
                if (id == "drum")
                {
                    // The formula of SteamDrumSeparationSolver.ResolveSaturatedMixture.
                    double liquid = node.Number("MassKg") * (1 - actual.VaporQuality!.Value.Fraction) / model.GetSaturationProperties(actual.Temperature).SaturatedLiquidDensity.KilogramsPerCubicMetre;
                    yield return Fraction("level drum", point, 1 - water.Void, Math.Clamp(liquid / node.Number("VolumeM3"), 0, 1));
                }
            }
        }
    }

    private IEnumerable<Row> State(string part, string group, WaterState water, bool decisiveIfUnresolved, bool grid)
    {
        double celsius = water.Kelvins - Kelvin;
        string point = $"{celsius:F2} C {water.Pascals / 1e6:G6} MPa" + (water.Phase == "SaturatedMixture" ? $" x={water.Quality:G4}" : "");
        FluidThermodynamicState? actual = Resolve(water.Volume, water.Energy);
        return actual is null
            ? [new(part, group, "state", point, water.Pascals, double.NaN, double.NaN, decisiveIfUnresolved, "UNRESOLVED")]
            : Compare(part, group, point, water, actual, grid && Core(celsius), false);
    }

    private static IEnumerable<Row> Compare(string part, string group, string point, WaterState water, FluidThermodynamicState actual, bool decisive, bool visited)
    {
        yield return Number(part, group, "pressure", point, water.Pascals, actual.Pressure.Pascals, decisive);
        yield return Number(part, group, "temperature", point, water.Kelvins, actual.Temperature.Kelvins, decisive);
        if (actual.Phase.ToString() != water.Phase && !NearSaturation(water))
        {
            // In the visited states the plan blocks on pressure and resolution only; a different phase is reported.
            yield return new(part, group, "phase", point, double.NaN, double.NaN, double.NaN, decisive && !visited, $"PHASE {water.Phase} -> {actual.Phase}");
        }
    }

    private static bool NearSaturation(WaterState water) =>
        water.Phase == "SaturatedMixture" ? water.Quality is < 1e-4 or > 0.9999
        : water.Pascals < 16.5e6 && Math.Abs(water.Kelvins - NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference.IapwsIf97Reference.SaturationTemperatureKelvins(Math.Max(water.Pascals / 1e6, 0.000611213))) < 0.05;

    private FluidThermodynamicState? Resolve(double volume, double energy)
    {
        try
        {
            return model.Resolve(new FluidNodeDefinition("r5", Volume.FromCubicMetres(volume)), new FluidNodeInventory(Mass.FromKilograms(1), Energy.FromJoules(energy)),
                new FluidThermodynamicState(Pressure.FromKilopascals(101.325), Temperature.FromDegreesCelsius(20)));
        }
        catch (WaterSteamStateOutOfRangeException)
        {
            return null;
        }
    }

    private static bool Core(double celsius) => celsius is >= 200 and <= 300;

    private static Row Number(string part, string group, string quantity, string point, double expected, double actual, bool decisive) =>
        new(part, group, quantity, point, expected, actual, Reference.Relative(actual, expected), decisive, double.IsFinite(actual) ? "" : "NONFINITE");

    private static Row Fraction(string group, string point, double expected, double actual) =>
        new("E", group, "fraction", point, expected, actual, Math.Abs(actual - expected) / Math.Max(expected, 0.01), true, double.IsFinite(actual) ? "" : "NONFINITE");
}
