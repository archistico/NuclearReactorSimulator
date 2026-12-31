using System.Globalization;
using P3DriftConfirm;
using R3Protocol;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Judgement judgement = new(new Evidence(Directory.GetCurrentDirectory()));
try
{
    switch (args)
    {
        case ["fixtures" or "contract" or "execute" or "freeze" or "review"]:
            Console.WriteLine(judgement.Run(args[0]));
            return 0;
        case ["run", string name]:
            Console.WriteLine(judgement.Record(name));
            return 0;
        default:
            Console.Error.WriteLine("Usage: P3DriftConfirm <fixtures|contract|execute|freeze|review>");
            return 2;
    }
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
