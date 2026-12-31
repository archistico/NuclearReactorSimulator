using System.Globalization;
using R3Protocol;
using R4Materiality;
using R4Recheck;
using R4ThirdRun;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not [("fixtures" or "contract" or "ready" or "execute" or "freeze" or "review")])
{
    Console.Error.WriteLine("Usage: R4ThirdRun <fixtures|contract|ready|execute|freeze|review>   (execute starts the candidate and can be used once)");
    return 2;
}

try
{
    Evidence evidence = new(Directory.GetCurrentDirectory());
    if (args[0] == "fixtures")
    {
        Console.WriteLine(CorrectedRecheck.Fixtures());
        Console.WriteLine(Fixtures.Run());
        Console.WriteLine(ThirdRun.Rehearse(evidence));
        return 0;
    }

    if (args[0] is "ready" or "execute")
    {
        Console.WriteLine(ThirdRun.Ready(evidence));
    }

    if (args[0] != "ready")
    {
        Console.WriteLine(new Protocol(evidence, new ThirdRun()).Run(args[0]));
    }

    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
