using System.IO.Compression;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>
/// Every contract pins the source and test trees it was written for. Before a later change those trees are kept in one
/// archive; a separate folder built from it lets the old offline reviews run unchanged.
/// </summary>
internal static class BaselineCopy
{
    public const string Archive = "eng/baselines/src-tests-before-integration59.zip";
    private static readonly Dictionary<string, (string Archive, string Protocol)> Baselines = new()
    {
        ["58"] = (Archive, "r3-repaired-long-probe58"),
        ["r3"] = ("eng/baselines/src-tests-after-r3-review62.zip", "r3-confirmed-candidate-qualification61"),
        ["r4"] = ("eng/baselines/src-tests-after-r4-recheck64.zip", "r4-materiality-recheck64"),
        ["68"] = ("eng/baselines/src-tests-after-r4-recheck68.zip", "r4-materiality-recheck68"),
        ["94"] = ("eng/baselines/src-tests-after-p3r1-94.zip", "p3r1-drift-confirm94"),
        ["104"] = ("eng/baselines/src-tests-after-r3-104.zip", "r3-confirmed-candidate-qualification104"),
        ["106"] = ("eng/baselines/src-tests-after-r5-106.zip", "r5-vr2-reentry106"),
        ["111"] = ("eng/baselines/src-tests-after-r5-111.zip", "r5-vr2-reentry111"),
        ["113"] = ("eng/baselines/src-tests-after-p4-113.zip", "p4-load-manoeuvre113"),
        ["122"] = ("eng/baselines/src-tests-after-r5-122.zip", "r5-vr2-reentry122"),
        ["124"] = ("eng/baselines/src-tests-after-p5-124.zip", "m10-final-campaign124"),
    };
    private static readonly string[] Trees = ["src", "tests"];
    private static readonly string[] Shared = ["eng", "docs"];

    private static IEnumerable<string> Files(string root, string directory) =>
        Directory.EnumerateFiles(Path.Combine(root, directory), "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(path => !path.Split('/').Any(part => part is "bin" or "obj"))
            .Order(StringComparer.Ordinal);

    private static (string Archive, string Protocol) Find(string name) =>
        Baselines.TryGetValue(name, out var baseline) ? baseline : throw new InvalidDataException("Unknown baseline: " + name);

    /// <summary>Writes the present trees once, after checking that the last contract written for them still holds.</summary>
    public static string Save(Evidence evidence, string name)
    {
        (string archive, string protocol) = Find(name);
        evidence.Authenticate(protocol);
        string target = Path.Combine(evidence.Root, archive);
        Require(!File.Exists(target), "Existing baseline retained");
        using ZipArchive zip = ZipFile.Open(target, ZipArchiveMode.Create);
        int count = 0;
        foreach (string file in Trees.SelectMany(t => Files(evidence.Root, t)))
        {
            zip.CreateEntryFromFile(Path.Combine(evidence.Root, file), file, CompressionLevel.Optimal);
            count++;
        }

        return $"PASS-BASELINE-SAVED {count} files";
    }

    /// <summary>Builds a new folder with the old trees and the present evidence, and authenticates it.</summary>
    public static string Restore(Evidence evidence, string folder, string name)
    {
        (string archive, string protocol) = Find(name);
        string target = Path.GetFullPath(folder);
        Require(!Path.Exists(target), "Choose a folder that does not exist");
        string root = Path.GetFullPath(evidence.Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Require(!(target + Path.DirectorySeparatorChar).StartsWith(root, StringComparison.OrdinalIgnoreCase), "Choose a folder outside the repository");
        Directory.CreateDirectory(target);
        ZipFile.ExtractToDirectory(Path.Combine(evidence.Root, archive), target);
        foreach (string file in Shared.SelectMany(d => Files(evidence.Root, d)).Concat(Directory.EnumerateFiles(evidence.Root).Select(f => Path.GetFileName(f)!)))
        {
            string copy = Path.Combine(target, file);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(Path.Combine(evidence.Root, file), copy);
        }

        new Evidence(target).Authenticate(protocol);
        return "PASS-BASELINE-RESTORED " + target;
    }
}
