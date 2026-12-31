using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using NuclearReactorSimulator.Application.ControlRoom;
using NuclearReactorSimulator.Application.Scenarios;
using NuclearReactorSimulator.Application.Scenarios.Training;
using NuclearReactorSimulator.Domain.Physics.Quantities;
using static R3Protocol.Evidence;

namespace Vr4DecayHeat;

/// <summary>Everything about decay heat that is reachable from one constructed plant.</summary>
internal sealed record Finding(string Plant, long LogicalStep, int Objects, int ModelObjects, string[] Powers, double LargestDecayWatts, double LargestFissionWatts);

internal static class Plant
{
    private const BindingFlags Everything = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static Finding[] All()
    {
        IControlRoomRuntimeEngine candidate = (IControlRoomRuntimeEngine)typeof(DesktopSustainedGenerationInitialConditionFactory)
            .GetMethod("CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine", Everything)!.Invoke(null, [TimeSpan.FromMilliseconds(10)])!;
        Finding v9 = Walk("Exact-V9", new DesktopSustainedGenerationPostMoistureEquilibriumCandidateInitialConditionFactory().CreateRuntimeEngine());
        IEnumerable<Finding> others = typeof(IVersionedInitialConditionFactory).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false } && t.IsAssignableTo(typeof(IVersionedInitialConditionFactory)))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => Walk(t.Name, ((IVersionedInitialConditionFactory)(Activator.CreateInstance(t, true) ?? throw new InvalidDataException(t.Name))).CreateRuntimeEngine()));
        return [v9, Walk("Candidate C4", candidate), .. others];
    }

    public static Finding Walk(string name, object root)
    {
        HashSet<object> seen = new(ReferenceEqualityComparer.Instance);
        Stack<object> open = new([root]);
        SortedSet<string> powers = new(StringComparer.Ordinal);
        int models = 0;
        double decay = 0, fission = 0;
        while (open.TryPop(out object? item))
        {
            Type type = item.GetType();
            if (item is string or Type or Delegate or MemberInfo || type.IsPrimitive || type.IsEnum || type.IsPointer || (!type.IsValueType && !seen.Add(item)))
            {
                continue;
            }

            if (type.IsArray)
            {
                Type element = type.GetElementType()!;
                if (!element.IsValueType || Holds(element))
                {
                    foreach (object? entry in (IEnumerable)item)
                    {
                        if (entry is not null)
                        {
                            open.Push(entry);
                        }
                    }
                }

                continue;
            }

            models += type.Namespace?.EndsWith(".DecayHeat", StringComparison.Ordinal) == true ? 1 : 0;
            for (Type? level = type; level is not null; level = level.BaseType)
            {
                foreach (FieldInfo field in level.GetFields(Members))
                {
                    object? value = field.GetValue(item);
                    if (value is Power power && field.Name.Contains("DecayHeat", StringComparison.OrdinalIgnoreCase))
                    {
                        powers.Add(type.Name + "." + field.Name.Trim('<', '_').Split('>')[0]);
                        decay = Math.Max(decay, Math.Abs(power.Watts));
                    }
                    else if (value is Power other && field.Name.Contains("TotalFission", StringComparison.OrdinalIgnoreCase))
                    {
                        fission = Math.Max(fission, other.Watts);
                    }
                    else if (value is not null && (!field.FieldType.IsValueType || Holds(field.FieldType)))
                    {
                        open.Push(value);
                    }
                }
            }
        }

        return new(name, root is IControlRoomRuntimeEngine engine ? engine.LogicalStep : 0, seen.Count, models, [.. powers], decay, fission);
    }

    /// <summary>True when a value of this type can lead to other objects or to a decay-heat power.</summary>
    private static bool Holds(Type type) =>
        !type.IsPrimitive && !type.IsEnum && !type.IsPointer && type != typeof(Power)
        && (IsReferenceOrContainsReferences(type) || type.GetFields(Members).Any(f => f.FieldType == typeof(Power)));

    private static bool IsReferenceOrContainsReferences(Type type) =>
        (bool)typeof(RuntimeHelpers).GetMethod(nameof(RuntimeHelpers.IsReferenceOrContainsReferences))!.MakeGenericMethod(type).Invoke(null, null)!;
}
