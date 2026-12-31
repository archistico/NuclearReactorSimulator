using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace R3Protocol;

/// <summary>Access to contracts, receipts and payloads. Every digest is checked before use; evidence is never overwritten.</summary>
internal sealed class Evidence
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };
    private readonly string root;

    public Evidence(string root)
    {
        this.root = Path.GetFullPath(root);
        Require(File.Exists(Path.Combine(this.root, "NuclearReactorSimulator.sln")), "Not a repository root: " + this.root);
    }

    public string Root => root;

    public static byte[] Json(object value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Indented) + "\n");

    public static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    public static string Digest(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    public static JsonElement Parse(byte[] data)
    {
        ReadOnlySpan<byte> bom = [0xEF, 0xBB, 0xBF];
        ReadOnlyMemory<byte> json = data.AsSpan().StartsWith(bom) ? data.AsMemory(3) : data;
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    public static JsonElement[] ParseLines(byte[] data) =>
        Encoding.UTF8.GetString(data)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => Parse(Encoding.UTF8.GetBytes(line)))
            .ToArray();

    public byte[] Read(string relativePath)
    {
        string path = Path.GetFullPath(Path.Combine(root, relativePath));
        Require(path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Path escape: " + relativePath);
        return File.ReadAllBytes(path);
    }

    public JsonElement Load(string relativePath) => Parse(Read(relativePath));

    public bool Exists(string relativePath) => Path.Exists(Path.Combine(root, relativePath));

    public void WriteNew(string relativePath, byte[] data)
    {
        Require(!Exists(relativePath), "Existing file retained: " + relativePath);
        Write(relativePath, data);
    }

    public void Write(string relativePath, byte[] data)
    {
        string path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, data);
    }

    /// <summary>Checks the contract, its receipt, every pinned input and the production/test trees.</summary>
    public JsonElement Authenticate(string protocol, bool returned = true)
    {
        byte[] bytes = Read($"eng/{protocol}-contract.json");
        JsonElement contract = Parse(bytes);
        Require(contract.Text("schema") == protocol + "-v1", "Contract schema drift");
        Require(
            !returned || Load($"eng/{protocol}-returned.json").Text("contract_sha256") == Digest(bytes),
            "Contract receipt drift");
        foreach (string directory in (string[])["src", "tests"])
        {
            (int count, string digest) = Tree(directory);
            JsonElement expected = contract.GetProperty("unchanged_baseline").GetProperty(directory);
            Require(
                count == expected.GetProperty("file_count").GetInt32() && digest == expected.Text("tree_sha256"),
                "Runtime/test tree drift: " + directory);
        }

        foreach (JsonElement entry in contract.Items("implementation_files").Concat(contract.Items("frozen_inputs")))
        {
            Require(Digest(Read(entry.Text("path"))) == entry.Text("sha256"), "Input drift: " + entry.Text("path"));
        }

        return contract;
    }

    /// <summary>Returns the logical (decompressed) payloads of a frozen package.</summary>
    public Dictionary<string, byte[]> Frozen(string protocol)
    {
        string folder = "eng/frozen-evidence/" + protocol;
        byte[] manifest = Read(folder + "/manifest.json");
        Require(Load($"eng/{protocol}-returned.json").Text("manifest_sha256") == Digest(manifest), "Frozen manifest identity drift");
        Dictionary<string, byte[]> payloads = [];
        foreach (JsonElement entry in Parse(manifest).Items("files"))
        {
            string storedName = entry.Text("stored");
            Require(Path.GetFileName(storedName) == storedName, "Frozen path escape");
            byte[] stored = Read(folder + "/" + storedName);
            Require(Digest(stored) == entry.Text("stored_sha256"), "Frozen stored digest drift: " + storedName);
            byte[] data = storedName.EndsWith(".gz", StringComparison.Ordinal) ? Decompress(stored) : stored;
            Require(
                Digest(data) == entry.Text("sha256") && data.Length == entry.GetProperty("bytes").GetInt32(),
                "Frozen logical digest drift: " + storedName);
            Require(payloads.TryAdd(entry.Text("file"), data), "Duplicate frozen payload");
        }

        return payloads;
    }

    private (int Count, string Digest) Tree(string directory)
    {
        string[] files = Directory.EnumerateFiles(Path.Combine(root, directory), "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(path => !path.Split('/').Any(part => part is "bin" or "obj"))
            .Order(StringComparer.Ordinal)
            .ToArray();
        string rows = string.Concat(files.Select(path => $"{path}|{Digest(Read(path))}\n"));
        return (files.Length, Digest(Encoding.UTF8.GetBytes(rows)));
    }

    private static byte[] Decompress(byte[] stored)
    {
        using GZipStream source = new(new MemoryStream(stored), CompressionMode.Decompress);
        using MemoryStream target = new();
        source.CopyTo(target);
        return target.ToArray();
    }
}
