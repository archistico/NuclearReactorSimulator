using System.Globalization;
using R3Protocol;
using R4Materiality;
using R4Recheck;
using R4FineLoad;
using R4CommonRamp;
using FourthRun = R4FourthRun.FourthRun;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
NuclearReactorSimulator.Simulation.Tests.Physics.Fluids.Reference.IapwsIf97Reference.SearchToBoundary = true;
if (args is not [("fixtures" or "contract" or "ready" or "execute" or "freeze" or "review")])
{
    Console.Error.WriteLine("Usage: R4CommonRamp <fixtures|contract|ready|execute|freeze|review>   (execute starts the candidate and can be used once)");
    return 2;
}

try
{
    Evidence evidence = new(Directory.GetCurrentDirectory());
    if (args[0] == "fixtures")
    {
        Console.WriteLine(CorrectedRecheck.Fixtures());
        Console.WriteLine(Fixtures.Run());
        Console.WriteLine(FourthRun.Fixtures());
        Console.WriteLine(FourthRun.Rehearse(evidence));
        Console.WriteLine(FineLoadRun.Rehearse(evidence));
        Console.WriteLine(CommonRampRun.Rehearse(evidence));
        return 0;
    }

    if (args[0] is "ready" or "execute")
    {
        Console.WriteLine(CommonRampRun.Ready(evidence));
    }

    if (args[0] != "ready")
    {
        Console.WriteLine(new Protocol(evidence, new CommonRampRun()).Run(args[0]));
    }

    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
