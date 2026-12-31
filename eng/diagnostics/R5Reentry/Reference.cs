using NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference;

namespace R5Reentry;

/// <summary>One water state according to IF97. Quality is zero for liquid and one for dry steam.</summary>
internal readonly record struct WaterState(string Phase, double Kelvins, double Pascals, double Volume, double Energy, double Quality)
{
    /// <summary>Volume fraction taken by the steam.</summary>
    public double Void => Phase switch
    {
        "SubcooledLiquid" => 0,
        "SuperheatedVapor" => 1,
        _ => Quality * Reference.Saturated(Kelvins).Vapor.SpecificVolumeCubicMetresPerKilogram / Volume,
    };
}

/// <summary>IF97 forward states and their inverse from volume and energy, dry steam included.</summary>
internal static class Reference
{
    public static double Saturation(double kelvins) => IapwsIf97Reference.SaturationPressureMegapascals(kelvins) * 1e6;

    public static (IapwsReferenceState Liquid, IapwsReferenceState Vapor) Saturated(double kelvins)
    {
        double pressure = IapwsIf97Reference.SaturationPressureMegapascals(kelvins);
        return (IapwsIf97Reference.Region1(kelvins, pressure), IapwsIf97Reference.Region2(kelvins, pressure));
    }

    public static WaterState Liquid(double kelvins, double pascals) => Single("SubcooledLiquid", IapwsIf97Reference.Region1(kelvins, pascals / 1e6), 0);

    public static WaterState Vapor(double kelvins, double pascals) => Single("SuperheatedVapor", IapwsIf97Reference.Region2(kelvins, pascals / 1e6), 1);

    public static WaterState Mixture(double kelvins, double quality)
    {
        (IapwsReferenceState f, IapwsReferenceState g) = Saturated(kelvins);
        double Mix(double a, double b) => a + (quality * (b - a));
        return new("SaturatedMixture", kelvins, Saturation(kelvins), Mix(f.SpecificVolumeCubicMetresPerKilogram, g.SpecificVolumeCubicMetresPerKilogram),
            Mix(f.SpecificInternalEnergyJoulesPerKilogram, g.SpecificInternalEnergyJoulesPerKilogram), quality);
    }

    public static WaterState? Invert(double volume, double energy)
    {
        IapwsIf97Reference.SearchToBoundary = true;
        if (IapwsIf97Reference.TryResolveSaturatedMixtureFromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState mixture))
        {
            return new("SaturatedMixture", mixture.TemperatureKelvins, mixture.PressureMegapascals * 1e6, volume, energy, mixture.VaporQuality!.Value);
        }

        return IapwsIf97Reference.TryResolveRegion1FromSpecificVolumeAndInternalEnergy(volume, energy, out IapwsInverseReferenceState liquid)
            ? new("SubcooledLiquid", liquid.TemperatureKelvins, liquid.PressureMegapascals * 1e6, volume, energy, 0)
            : InvertVapor(volume, energy);
    }

    /// <summary>At constant volume the energy of dry steam rises with temperature, from saturation up to 800 C.</summary>
    private static WaterState? InvertVapor(double volume, double energy)
    {
        double Pressure(double kelvins)
        {
            double high = kelvins < 623.15 ? Saturation(kelvins) : 16.5e6;
            return Bisect(1, high, p => volume - Vapor(kelvins, p).Volume);
        }

        double wet = Bisect(273.16, 623.15, t => volume - Saturated(t).Vapor.SpecificVolumeCubicMetresPerKilogram);
        double kelvins = Bisect(wet, 1073.15, t => Vapor(t, Pressure(t)).Energy - energy);
        WaterState found = Vapor(kelvins, Pressure(kelvins));
        return Math.Abs(found.Energy - energy) <= 1e-3 && Math.Abs(found.Volume - volume) <= 1e-8 * volume ? found : null;
    }

    private static WaterState Single(string phase, IapwsReferenceState s, double quality) =>
        new(phase, s.TemperatureKelvins, s.PressureMegapascals * 1e6, s.SpecificVolumeCubicMetresPerKilogram, s.SpecificInternalEnergyJoulesPerKilogram, quality);

    private static double Bisect(double low, double high, Func<double, double> rising)
    {
        for (int i = 0; i < 100; i++)
        {
            double middle = 0.5 * (low + high);
            (low, high) = rising(middle) < 0 ? (middle, high) : (low, middle);
        }

        return high;
    }

    /// <summary>The official verification values of IAPWS R7-97(2012), Tables 5, 15, 35 and 36, as in VR2.</summary>
    public static double SelfCheck()
    {
        List<double> errors = [];
        void Check(IapwsReferenceState s, double volume, double energy) =>
            errors.AddRange([Relative(s.SpecificVolumeCubicMetresPerKilogram, volume), Relative(s.SpecificInternalEnergyJoulesPerKilogram, energy)]);
        Check(IapwsIf97Reference.Region1(300, 3), 0.100215168e-2, 0.112324818e6);
        Check(IapwsIf97Reference.Region1(300, 80), 0.971180894e-3, 0.106448356e6);
        Check(IapwsIf97Reference.Region1(500, 3), 0.120241800e-2, 0.971934985e6);
        Check(IapwsIf97Reference.Region2(300, 0.0035), 0.394913866e2, 0.241169160e7);
        Check(IapwsIf97Reference.Region2(700, 0.0035), 0.923015898e2, 0.301262819e7);
        Check(IapwsIf97Reference.Region2(700, 30), 0.542946619e-2, 0.246861076e7);
        foreach ((double kelvins, double megapascals) in new[] { (300, 0.353658941e-2), (500, 0.263889776e1), (600, 0.123443146e2) })
        {
            errors.Add(Relative(IapwsIf97Reference.SaturationPressureMegapascals(kelvins), megapascals));
        }

        foreach ((double megapascals, double kelvins) in new[] { (0.1, 0.372755919e3), (1, 0.453035632e3), (10, 0.584149488e3) })
        {
            errors.Add(Relative(IapwsIf97Reference.SaturationTemperatureKelvins(megapascals), kelvins));
        }

        return errors.Max();
    }

    public static double Relative(double actual, double expected) => Math.Abs(actual - expected) / Math.Max(Math.Abs(expected), 1e-300);
}
