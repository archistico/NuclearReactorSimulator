using System.Text.Json;

namespace R6PhaseB;

/// <summary>What the common protocol needs to know about one trial.</summary>
internal interface ITrial
{
    string Id { get; }

    /// <summary>Explicit test that records the candidate.</summary>
    string Method { get; }

    string OutputVariable { get; }

    string ContractVariable { get; }

    string[] Records { get; }

    string[] Inputs { get; }

    object Policy { get; }

    JsonElement Judge(Func<string, byte[]> read);

    string Summary(JsonElement analysis);

    string Fixtures();

    string Shakedown(string folder);
}
