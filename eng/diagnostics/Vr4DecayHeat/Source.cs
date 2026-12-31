using System.Text;
using System.Text.RegularExpressions;
using R3Protocol;

namespace Vr4DecayHeat;

/// <summary>What the source text says: who uses the decay-heat types and which decay power is handed to the primary circuit.</summary>
internal sealed record Wiring(int Files, string[] Users, string[] Definitions, string[] Assigned)
{
    private const string Types = @"\bDecayHeat(Definition|Solver|State|GroupDefinition|GroupState|Snapshot|StepResult|DestinationDefinition)\b";

    public static Wiring Read(Evidence evidence) => Of(Directory.EnumerateFiles(Path.Combine(evidence.Root, "src"), "*.cs", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(evidence.Root, path).Replace('\\', '/'))
        .Where(path => !path.Split('/').Any(part => part is "bin" or "obj")).Order(StringComparer.Ordinal)
        .Select(path => (path, Encoding.UTF8.GetString(evidence.Read(path)))));

    public static Wiring Of(IEnumerable<(string Path, string Text)> files)
    {
        (string Path, string Text)[] all = [.. files.Select(f => (f.Path, Regex.Replace(f.Text, @"//[^\n]*", "")))];
        return new(
            all.Length,
            [.. all.Where(f => !f.Path.Contains("/Reactor/DecayHeat/", StringComparison.Ordinal) && Regex.IsMatch(f.Text, Types)).Select(f => f.Path)],
            [.. all.Where(f => Regex.IsMatch(f.Text, @"new\s+DecayHeat(Definition|Solver)\s*\(")).Select(f => f.Path)],
            [.. all.SelectMany(f => Regex.Matches(f.Text, @"new\s+IntegratedPrimaryCircuitInputs\s*\(([^;]*);").Select(m => Path.GetFileName(f.Path) + ": " + Fourth(m.Groups[1].Value)))]);
    }

    private static string Fourth(string arguments)
    {
        List<string> parts = [""];
        int depth = 0;
        foreach (char c in arguments)
        {
            depth += c is '(' or '[' or '{' ? 1 : c is ')' or ']' or '}' ? -1 : 0;
            if (depth < 0)
            {
                break;
            }

            if (c == ',' && depth == 0)
            {
                parts.Add("");
            }
            else
            {
                parts[^1] += c;
            }
        }

        return parts.Count == 5 ? parts[3].Trim() : "UNREADABLE";
    }

    /// <summary>Zero, or a copy of the value already present, cannot introduce decay heat.</summary>
    public bool Inactive => Users.Length == 0 && Definitions.Length == 0 && Assigned.All(a => a.EndsWith(": Power.Zero", StringComparison.Ordinal) || a.EndsWith(": primary.TotalDecayHeatPower", StringComparison.Ordinal));

    public bool Complete => Files > 0 && Assigned.Any(a => a.EndsWith(": Power.Zero", StringComparison.Ordinal)) && !Assigned.Any(a => a.EndsWith("UNREADABLE", StringComparison.Ordinal));
}
