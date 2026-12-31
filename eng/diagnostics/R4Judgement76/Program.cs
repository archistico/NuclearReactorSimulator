using System.Globalization;
using R3Protocol;
using R4Judgement76;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not [("fixtures" or "contract" or "execute" or "freeze" or "review")])
{
    Console.Error.WriteLine("Usage: R4Judgement76 <fixtures|contract|execute|freeze|review>   (reads frozen data; never starts the plant)");
    return 2;
}

try
{
    Console.WriteLine(new Judgement(new Evidence(Directory.GetCurrentDirectory())).Run(args[0]));
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
