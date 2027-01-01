using System.Globalization;
using P4Manoeuvre;
using R3Protocol;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not (["shakedown", _] or [("fixtures" or "contract" or "ready" or "execute" or "freeze" or "review")]))
{
    Console.Error.WriteLine("Usage: P4Manoeuvre <fixtures|contract|ready|execute|freeze|review> | shakedown <folder with the records of ExactV9_RecorderShakedown>   (execute starts the candidate and can be used once)");
    return 2;
}

try
{
    if (args is ["shakedown", string folder])
    {
        Console.WriteLine(Fixtures.Shakedown(folder));
        return 0;
    }

    Console.WriteLine(new Protocol(new Evidence(Directory.GetCurrentDirectory())).Run(args[0]));
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
