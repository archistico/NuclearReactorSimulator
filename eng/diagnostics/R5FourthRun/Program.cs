using System.Globalization;
using R3Protocol;
using R5Reentry;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not [("fixtures" or "contract" or "execute" or "freeze" or "review")])
{
    Console.Error.WriteLine("Usage: R5FourthRun <fixtures|contract|execute|freeze|review>   (compares the closure with IF97; never starts the plant)");
    return 2;
}

try
{
    Console.WriteLine(new Reentry(new Evidence(Directory.GetCurrentDirectory())).Run(args[0]));
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
