using System.Globalization;
using R3Protocol;
using R6PhaseB;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
ITrial? trial = args.Length > 0 ? args[0] switch { "commands" => new CommandsTrial(), "p4" => new ManoeuvreTrial(), _ => null } : null;
if (trial is null || args is not ([_, "shakedown", _] or [_, "fixtures" or "contract" or "ready" or "execute" or "freeze" or "review"]))
{
    Console.Error.WriteLine("Usage: R6PhaseB <commands|p4> <fixtures|contract|ready|execute|freeze|review> | <commands|p4> shakedown <folder with the records of ExactV9_RecorderShakedown>   (execute starts the candidate and can be used once)");
    return 2;
}

try
{
    Console.WriteLine(args[1] == "shakedown" ? trial.Shakedown(args[2]) : new Protocol(new Evidence(Directory.GetCurrentDirectory()), trial).Run(args[1]));
    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or IOException)
{
    Console.Error.WriteLine("FAIL " + exception.Message);
    return 1;
}
