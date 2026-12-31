using System.Globalization;
using R3Protocol;
using R4Materiality;
using R4Recheck;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not [("fixtures" or "contract" or "execute" or "freeze" or "review")])
{
    Console.Error.WriteLine("Usage: R4Recheck <fixtures|contract|execute|freeze|review>");
    return 2;
}

try
{
    Console.WriteLine(CorrectedRecheck.Fixtures());
    if (args[0] == "fixtures")
    {
        Console.WriteLine(Fixtures.Run());
    }
    else
    {
        Console.WriteLine(new Protocol(new Evidence(Directory.GetCurrentDirectory()), new CorrectedRecheck()).Run(args[0]));
    }

    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
