using System.Globalization;
using P3DriftOwner;
using R3Protocol;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Judgement judgement = new(new Evidence(Directory.GetCurrentDirectory()));
try
{
    switch (args)
    {
        case ["fixtures" or "contract" or "offline" or "execute" or "freeze" or "review"]:
            Console.WriteLine(judgement.Run(args[0]));
            return 0;
        case ["run", string name]:
            Console.WriteLine(judgement.Record(name));
            return 0;
        default:
            Console.Error.WriteLine("Usage: P3DriftOwner <fixtures|contract|offline|execute|freeze|review>   (execute reads the frozen data first and starts the plant only if they agree)");
            return 2;
    }
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
