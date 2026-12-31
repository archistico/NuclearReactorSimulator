using System.Text.Json;
using static R3Protocol.Evidence;

namespace R3Protocol;

/// <summary>Offline resolver paths of the twelve raw nodes, and the joint mass/energy boundary around a center.</summary>
internal sealed class BranchMap
{
    public const string DomainCut = "diagnostic-domain";
    private const double Margin = 0.9;
    private const double Rotation = 0.01;
    private readonly ResolverProbe resolver = new();
    private readonly (string Id, double Mass, double Energy, double Volume)[] nodes;

    public BranchMap(JsonElement historical, JsonElement volumes) =>
        nodes = historical.Items("Raw").Select(n => (n.Text("Id"), n.Number("Mass"), n.Number("Energy"), volumes.Number(n.Text("Id")))).ToArray();

    public BranchNode[] Resolve(double[] coordinates) =>
        nodes.Select((_, i) => Resolve(i, coordinates[2 * i], coordinates[(2 * i) + 1])).ToArray();

    /// <summary>Solves, cuts every node boundary crossed between center and step, and repeats until none is crossed.</summary>
    public (BoxedStep Step, List<BranchCut> Cuts) Solve(BranchModel model, BoxedDirection[] directions, double[] center, double domainRadius)
    {
        // Directions sharing a coordinate can add up beyond the domain of the measurement console.
        List<BranchCut> cuts = Enumerable.Range(0, nodes.Length).SelectMany(i => new (double M, double E)[] { (1, 0), (-1, 0), (0, 1), (0, -1) }
            .Select(n => new BranchCut(nodes[i].Id, i, n.M, n.E, domainRadius, DomainCut))).ToList();
        for (int round = 0; round < 25; round++)
        {
            BoxedStep step = model.Solve(directions, cuts);
            BranchCut[] found = Crossings(center, step.coordinates);
            if (found.Length == 0)
            {
                return (step, cuts);
            }

            cuts.AddRange(found);
        }

        throw new InvalidDataException("Branch cuts did not converge");
    }

    public BranchCut[] Crossings(double[] center, double[] change)
    {
        List<BranchCut> cuts = [];
        for (int i = 0; i < nodes.Length; i++)
        {
            double mass = change[2 * i];
            double energy = change[(2 * i) + 1];
            if (FirstCrossing(i, center, mass, energy, 1) is not { } on)
            {
                continue;
            }

            // Two nearby rays give the local boundary line; its normal points away from the center.
            (double M, double E) Ray(double angle)
            {
                double m = (mass * Math.Cos(angle)) - (energy * Math.Sin(angle));
                double e = (mass * Math.Sin(angle)) + (energy * Math.Cos(angle));
                double t = FirstCrossing(i, center, m, e, 3 * on.Fraction)?.Fraction
                    ?? throw new InvalidDataException("No local boundary line for " + nodes[i].Id);
                return (t * m, t * e);
            }

            (double M, double E) a = Ray(-Rotation);
            (double M, double E) b = Ray(Rotation);
            double normalM = b.E - a.E;
            double normalE = a.M - b.M;
            double length = Math.Sqrt((normalM * normalM) + (normalE * normalE));
            double distance = ((normalM * a.M) + (normalE * a.E)) / length;
            double orientation = Math.Sign(distance);
            Require(orientation != 0, "Center on a branch boundary");
            cuts.Add(new BranchCut(nodes[i].Id, i, orientation * normalM / length, orientation * normalE / length, Margin * Math.Abs(distance), on.Path));
        }

        return [.. cuts];
    }

    /// <summary>First fraction in (0, limit] whose path differs from the center path.</summary>
    private (double Fraction, string Path)? FirstCrossing(int index, double[] center, double mass, double energy, double limit)
    {
        const int Samples = 256;
        BranchNode At(double t) => Resolve(index, center[2 * index] + (t * mass), center[(2 * index) + 1] + (t * energy));
        string origin = At(0).resolver_path;
        for (int k = 1; k <= Samples; k++)
        {
            double high = limit * k / Samples;
            string path = At(high).resolver_path;
            if (path == origin)
            {
                continue;
            }

            double low = limit * (k - 1) / Samples;
            for (int i = 0; i < 40; i++)
            {
                double middle = 0.5 * (low + high);
                (low, high) = At(middle).resolver_path == origin ? (middle, high) : (low, middle);
            }

            return (high, path);
        }

        return null;
    }

    private BranchNode Resolve(int index, double massFraction, double energyFraction)
    {
        (string id, double mass, double energy, double volume) = nodes[index];
        mass *= 1 + massFraction;
        energy *= 1 + energyFraction;
        try
        {
            (double pressure, string path) = resolver.Resolve(volume / mass, energy / mass);
            return new BranchNode(id, path, pressure);
        }
        catch (InvalidDataException)
        {
            return new BranchNode(id, "Unresolved", null);
        }
    }
}

internal sealed record BranchNode(string id, string resolver_path, double? pressure_pa);
