using System.Globalization;
using P5Campaign;
using R3Protocol;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is not (["shakedown", _] or ["fixtures" or "contract" or "ready" or "execute" or "freeze" or "review"]))
{
    Console.Error.WriteLine("Usage: P5Campaign fixtures|contract|ready|execute|freeze|review | shakedown <folder with run-1 and run-2 of ExactV9_RecorderShakedown>   (execute starts the desktop plant and can be used once)");
    return 2;
}

try
{
    Console.WriteLine(args[0] switch { "shakedown" => Fixtures.Shakedown(args[1]), "fixtures" => Fixtures.Run(), _ => new Protocol(new Evidence(Directory.GetCurrentDirectory())).Run(args[0]) });
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
