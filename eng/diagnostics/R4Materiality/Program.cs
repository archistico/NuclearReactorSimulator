using System.Globalization;
using R4Materiality;
using R3Protocol;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not [("fixtures" or "calibration" or "candidate"), ..] || args.Length != (args[0] == "fixtures" ? 1 : 2))
{
    Console.Error.WriteLine("Usage: R4Materiality fixtures | calibration <contract|execute|freeze|review> | candidate <contract|execute|freeze|review>");
    return 2;
}

try
{
    Evidence evidence = new(Directory.GetCurrentDirectory());
    Console.WriteLine(args[0] switch
    {
        "fixtures" => Fixtures.Run(),
        "calibration" => new Protocol(evidence, new Calibration(evidence)).Run(args[1]),
        _ => new Protocol(evidence, new CandidateRecheck()).Run(args[1]),
    });
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
