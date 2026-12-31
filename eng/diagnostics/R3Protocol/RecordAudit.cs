using System.Text.Json;
using static R3Protocol.Evidence;
using static R3Protocol.Numerics;

namespace R3Protocol;

/// <summary>
/// Independent ledgers and guards applied to one measured record. Port of verify_physics, verify_extra,
/// audit_mechanical, audit_power, reasons and the stage-flow capacity reconstruction.
/// </summary>
internal sealed class RecordAudit
{
    public static readonly string[] Checkpoints = ["seed-step1", "post-seed", "1"];
    public static readonly string[] Capacities = ["stop", "control", "admission", "expansion", "inventory"];
    public static readonly string[] EnvelopeKeys = ["ElectricalMwe", "PumpKgS", "DrumLevel", "Governor"];
    public const int Expansion = 3;

    private const double Step = 0.01;
    private const double EnergyTolerance = 0.01;
    private const double MassTolerance = 1e-6;
    private const double TorqueTolerance = 1e-6;
    private const double PressureTolerance = 1e-6;
    private const double FlowTolerance = 1e-9;
    private const double EnergyWeight = 1e6;

    private static readonly (string Key, string Source, string Target)[] Valves =
    [
        ("Stop", "header", "stop-out"),
        ("Control", "stop-out", "control-out"),
        ("Admission", "control-out", "turbine-inlet"),
    ];

    private readonly string[] nodeOrder;
    private readonly double[] checkpointScales;
    private readonly (string Node, string Kind)[] checkpointNames;

    public RecordAudit(JsonElement plan)
    {
        nodeOrder = plan.GetProperty("search").Items("variable_order").Select(v => v.GetString()!).ToArray();
        JsonElement[] rows = plan.Items("residual_scales");
        Require(rows.Select(r => r.Text("node")).SequenceEqual(nodeOrder), "Scale order drift");
        checkpointScales = [.. rows.SelectMany(r => new[] { Scale(r, "mass_scale_kg_s"), Scale(r, "energy_scale_w") }), Scale(plan, "rotor_torque_scale_nm")];
        checkpointNames = [.. nodeOrder.SelectMany(n => new[] { (n, "mass"), (n, "energy") }), ("rotor", "torque")];
        Require(checkpointScales.Length == 25, "Residual layout drift");
    }

    public static bool HasResiduals(JsonElement record) => !record.IsNull("Residuals");

    /// <summary>Audits every record, requires identical repetitions and returns one record per point.</summary>
    public Dictionary<string, JsonElement> AuditPairs(JsonElement[] records, JsonElement[] requests, out double energyError)
    {
        Require(records.Length == requests.Length && records.Length % 2 == 0, "Batch response count drift");
        Dictionary<string, JsonElement> points = [];
        energyError = 0;
        for (int i = 0; i < records.Length; i++)
        {
            foreach (JsonProperty sent in requests[i].EnumerateObject())
            {
                Require(JsonExtensions.Difference(records[i].GetProperty(sent.Name), sent.Value) is null, "Request/response drift: " + sent.Name);
            }

            energyError = VerifyAll(records[i]).Select(Math.Abs).Append(energyError).Max();
            if (i % 2 == 1)
            {
                string? drift = JsonExtensions.Difference(records[i], records[i - 1], ignoredRootProperty: "Id");
                Require(drift is null, "Repeatability drift: " + drift);
                points.Add(records[i - 1].Text("Id").Split("/repeat/")[0], records[i - 1]);
            }
        }

        return points;
    }

    /// <summary>Electrical output, pump flow, drum level and governor at each checkpoint (12 values).</summary>
    public static double[] EnvelopeVector(JsonElement record) =>
        record.Items("Observations").SelectMany(o => EnvelopeKeys.Select(k => o.Number(k))).ToArray();

    /// <summary>Runs every ledger and returns the full-cycle energy errors in watts.</summary>
    public List<double> VerifyAll(JsonElement record)
    {
        if (!HasResiduals(record))
        {
            string reason = record.Text("Reason");
            string[] accepted = ["C4-UNRESOLVED/", "THERMODYNAMIC-DOMAIN/", "QUANTITY-DOMAIN/", "NUMERICAL-REJECTION/"];
            Require(accepted.Any(prefix => reason.StartsWith(prefix, StringComparison.Ordinal)), "Unexpected physical rejection");
            return [];
        }

        VerifyResiduals(record);
        VerifyLocalLedgers(record);
        VerifyMechanics(record);
        return VerifyCyclePower(record);
    }

    /// <summary>The 75 residuals in weighted physical units followed by the six thermal rates in MW.</summary>
    public double[] WeightedVector(JsonElement record)
    {
        IEnumerable<double> residuals = record.Numbers("Residuals").Select((v, i) =>
            v * checkpointScales[i % 25] / (checkpointNames[i % 25].Kind == "energy" ? EnergyWeight : 1.0));
        IEnumerable<double> thermal = record.Items("Observations").SelectMany(o =>
        {
            JsonElement extra = o.GetProperty("Extra");
            return extra.Items("ThermalBefore").Zip(extra.Items("ThermalAfter"), (before, after) =>
                (after.Number("EnergyJ") - before.Number("EnergyJ")) / Step / EnergyWeight);
        });
        return [.. residuals, .. thermal];
    }

    public object[] PhysicalResiduals(JsonElement record) =>
        record.Numbers("Residuals").Select((v, i) => (object)new
        {
            checkpoint = Checkpoints[i / 25],
            node = checkpointNames[i % 25].Node,
            kind = checkpointNames[i % 25].Kind,
            scaled = v,
            physical = v * checkpointScales[i % 25],
        }).ToArray();

    public static JsonElement Guards(JsonElement record, JsonElement baseline)
    {
        if (!HasResiduals(record))
        {
            return new { available = false, rejection = record.Text("Reason") }.ToElement();
        }

        string[] before = Phases(baseline);
        string[] after = Phases(record);
        JsonElement[] baseNodes = baseline.Items("Raw");
        object[] changes = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).Select(i => (object)new
        {
            checkpoint = i < 12 ? "raw" : Checkpoints[(i - 12) / 12],
            node = baseNodes[i % 12].Text("Id"),
            before = before[i],
            after = after[i],
        }).ToArray();
        bool healthy = record.Text("Reason") == "VALID";
        bool inEnvelope = record.Items("Observations").All(o => o.Flag("InEnvelope"));
        bool hydraulic = HydraulicRegime(record).SequenceEqual(HydraulicRegime(baseline));
        bool mechanical = MechanicalRegime(record).SequenceEqual(MechanicalRegime(baseline));
        return new
        {
            available = healthy && inEnvelope && changes.Length == 0 && hydraulic && mechanical,
            healthy,
            in_envelope = inEnvelope,
            phase_changes = changes,
            same_hydraulic_and_cooling_regime = hydraulic,
            same_mechanical_regime = mechanical,
        }.ToElement();
    }

    /// <summary>Rebuilds the five stage-flow capacities at each checkpoint (15 values) from the committed nodes.</summary>
    public static double[] ReconstructCapacities(JsonElement record)
    {
        Dictionary<string, JsonElement> previous = record.Items("Raw").ById();
        List<double> result = [];
        foreach ((string checkpoint, JsonElement o) in Checkpoints.Zip(record.Items("Observations")))
        {
            Require(o.Text("Checkpoint") == checkpoint, "Checkpoint order drift");
            JsonElement f = o.GetProperty("StageFlow");
            Require(f.Text("InletNodeId") == "turbine-inlet" && f.Text("ExhaustNodeId") == "exhaust", "Stage endpoint drift");
            Require(
                !f.Flag("TripBlocked") && !f.Flag("TurbineAdmissionOpeningInhibited") && f.Items("StopValvesForcedClosed").Length == 0,
                "Protection override outside scope");
            JsonElement inlet = previous["turbine-inlet"];
            Close(f.Number("InletPressurePa"), inlet.Number("Pressure"), PressureTolerance, "Stage inlet pressure is not the committed node");
            Close(f.Number("ExhaustPressurePa"), previous["exhaust"].Number("Pressure"), PressureTolerance, "Stage exhaust pressure is not the committed node");

            double[] capacities = new double[5];
            for (int i = 0; i < Valves.Length; i++)
            {
                (string key, string source, string target) = Valves[i];
                JsonElement valve = f.GetProperty(key);
                double coefficient = valve.Number("FlowCoefficient");
                Require(
                    !valve.Flag("IsFailSafeActive") && valve.Number("EffectivePosition") == valve.Number("CommittedPosition"),
                    "Valve position is not the committed effective position");
                Require(coefficient == valve.Number("EffectivePosition"), "Valve characteristic is not linear");
                double difference = previous[source].Number("Pressure") - previous[target].Number("Pressure");
                Close(valve.Number("PressureDifferencePa"), difference, PressureTolerance, "Valve pressure difference is not the committed nodes");
                double hydraulic = coefficient == 0
                    ? 0
                    : Math.CopySign(Math.Sqrt(Math.Abs(difference) / (valve.Number("ResistancePaS2Kg2") / (coefficient * coefficient))), difference);
                Close(hydraulic, valve.Number("MassFlowKgS"), FlowTolerance, "Valve law does not reproduce the snapshot flow");
                capacities[i] = Math.Max(0, valve.Number("MassFlowKgS"));
            }

            double driving = f.Number("InletPressurePa") - f.Number("ExhaustPressurePa");
            capacities[Expansion] = driving > 0 ? Math.Sqrt(driving / f.Number("ExpansionResistancePaS2Kg2")) : 0;
            capacities[4] = 0.5 * inlet.Number("Mass") / Step;
            double commanded = f.Number("CommandedMassFlowKgS");
            Close(capacities.Min(), commanded, FlowTolerance, "Capacity minimum does not reproduce the commanded stage flow");
            if (!f.IsNull("InletQuality"))
            {
                Close(commanded * f.Number("InletQuality"), f.Number("EffectiveMassFlowKgS"), FlowTolerance, "Admitted vapor flow mismatch");
            }

            result.AddRange(capacities);
            previous = o.Items("Nodes").ById();
        }

        return [.. result];
    }

    private void VerifyResiduals(JsonElement record)
    {
        JsonElement[] observations = record.Items("Observations");
        Require(observations.Select(o => o.Text("Checkpoint")).SequenceEqual(Checkpoints), "Checkpoint drift");
        JsonElement[] previous = record.Items("Raw");
        List<double> residuals = [];
        List<string> phases = [.. previous.Select(n => n.Text("Phase"))];
        foreach (JsonElement o in observations)
        {
            JsonElement[] nodes = o.Items("Nodes");
            Require(previous.Length == 12 && nodes.Length == 12, "Incomplete node record");
            List<double> values = [];
            for (int j = 0; j < nodes.Length; j++)
            {
                Require(nodes[j].Text("Id") == nodeOrder[j] && previous[j].Text("Id") == nodeOrder[j], "Physical node order drift");
                values.Add((nodes[j].Number("Mass") - previous[j].Number("Mass")) / Step / checkpointScales[2 * j]);
                values.Add((nodes[j].Number("Energy") - previous[j].Number("Energy")) / Step / checkpointScales[(2 * j) + 1]);
            }

            values.Add(o.Number("RotorTorque") / checkpointScales[24]);
            Require(values.All(double.IsFinite) && values.SequenceEqual(o.Numbers("ScaledResiduals")), "Physical residual mismatch");
            Require(
                !o.Flag("Healthy") || (Math.Abs(o.Number("MassClosure")) <= MassTolerance && Math.Abs(o.Number("EnergyClosure")) <= EnergyTolerance),
                "Contradictory health");
            residuals.AddRange(values);
            phases.AddRange(nodes.Select(n => n.Text("Phase")));
            previous = nodes;
        }

        Require(residuals.Count == 75 && residuals.SequenceEqual(record.Numbers("Residuals")), "Flattened residual mismatch");
        Require(phases.SequenceEqual(Phases(record)), "Physical phase mismatch");
        Require(
            record.Text("Reason") == (observations.All(o => o.Flag("Healthy")) ? "VALID" : "HEALTH-SENTINEL"),
            "Health classification drift");
    }

    private static void VerifyLocalLedgers(JsonElement record)
    {
        Dictionary<string, JsonElement> previous = record.Items("Raw").ById();
        foreach (JsonElement o in record.Items("Observations"))
        {
            JsonElement e = o.GetProperty("Extra");
            Dictionary<string, JsonElement> now = o.Items("Nodes").ById();
            JsonElement[] before = e.Items("ThermalBefore");
            JsonElement[] after = e.Items("ThermalAfter");
            JsonElement[] ports = e.Items("HeatTransfers");
            string[] bodies = ["fuel", "structure"];
            Require(
                before.Select(b => b.Text("Id")).SequenceEqual(bodies) && after.Select(b => b.Text("Id")).SequenceEqual(bodies),
                "Thermal owner drift");
            Require(
                e.Items("ChannelHeat").Length == 1 && ports.Select(p => p.Text("FromDomainId")).ToHashSet().SetEquals(bodies)
                && ports.All(p => p.Text("ToDomainId") == "outlet"),
                "Heat paths need expanded audit");
            JsonElement channel = e.Items("ChannelHeat")[0];
            foreach ((JsonElement b, JsonElement a) in before.Zip(after))
            {
                JsonElement port = ports.First(p => p.Text("FromDomainId") == b.Text("Id"));
                Close(port.Number("FromK"), b.Number("TemperatureK"), 0, "Heat-transfer source state drift");
                Close(port.Number("ToK"), previous["outlet"].Number("Temperature"), 0, "Heat-transfer fluid state drift");
                double heat = port.Number("ConductanceWK") * (port.Number("FromK") - port.Number("ToK"));
                double source = channel.Number(b.Text("Id") == "fuel" ? "FuelW" : "StructureW");
                Close((a.Number("EnergyJ") - b.Number("EnergyJ")) / Step, source - heat, EnergyTolerance, "Thermal-body ledger mismatch");
            }

            JsonElement s = e.GetProperty("Stage");
            JsonElement c = e.GetProperty("Condenser");
            Require(s.Text("ExhaustNodeId") == "exhaust" && c.Text("SteamSpaceNodeId") == "exhaust", "Exhaust owner drift");
            Close(
                Rate(now["exhaust"], previous["exhaust"], "Mass"),
                s.Number("VaporMassKgS") + e.Number("BypassMassKgS") - c.Number("MassKgS"),
                MassTolerance,
                "Exhaust mass ledger mismatch");
            Close(
                Rate(now["exhaust"], previous["exhaust"], "Energy"),
                s.Number("ExhaustEnergyW") + e.Number("BypassEnergyW") - c.Number("SteamEnergyW"),
                EnergyTolerance,
                "Exhaust energy ledger mismatch");
            Close(
                c.Number("HeatRejectionW"),
                c.Number("MassKgS") * (c.Number("SteamAdvectedJKg") - c.Number("CondensateAdvectedJKg")),
                EnergyTolerance,
                "Condensation heat ledger");
            previous = now;
        }
    }

    private static void VerifyMechanics(JsonElement record)
    {
        foreach (JsonElement o in record.Items("Observations"))
        {
            JsonElement m = o.GetProperty("Extra").GetProperty("Mechanical");
            double net = m.Number("NetTorqueNm");
            double turbine = m.Number("TurbineTorqueNm");
            double load = m.Number("ExternalLoadTorqueNm");
            Close(net, turbine - load - m.Number("LossTorqueNm"), TorqueTolerance, "Rotor torque ledger");
            Close(o.Number("RotorTorque"), net, TorqueTolerance, "Original torque residual ownership");
            Close(load, m.Number("GeneratorTorqueNm"), TorqueTolerance, "Generator load ownership");
            Close(net, m.Number("InertiaKgM2") * (m.Number("FinalOmega") - m.Number("InitialOmega")) / Step, TorqueTolerance, "Angular momentum ledger");
            double expected = o.GetProperty("Extra").GetProperty("Stage").Number("VaporMassKgS") * m.Number("StageIdealWorkJKg")
                * m.Number("StageEfficiency") / Math.Max(m.Number("RatedOmega"), m.Number("InitialOmega"));
            Close(turbine, expected, TorqueTolerance, "Stage work-to-torque law");
        }
    }

    private static List<double> VerifyCyclePower(JsonElement record)
    {
        List<double> errors = [];
        Dictionary<string, JsonElement> previous = record.Items("Raw").ById();
        foreach (JsonElement o in record.Items("Observations"))
        {
            JsonElement[] nodes = o.Items("Nodes");
            JsonElement p = o.GetProperty("CyclePower");
            JsonElement extra = o.GetProperty("Extra");
            double P(string name) => p.Number(name);
            void Check(double actual, double expected, string label) => errors.Add(Close(actual, expected, EnergyTolerance, label));

            double fluid = ExactSum(nodes.Select(n => Rate(n, previous[n.Text("Id")], "Energy")));
            double thermal = ExactSum(extra.Items("ThermalAfter").Zip(extra.Items("ThermalBefore"), (a, b) => (a.Number("EnergyJ") - b.Number("EnergyJ")) / Step));
            double rotor = (P("FinalRotorJ") - P("InitialRotorJ")) / Step;
            double external = ExactSum(
            [
                P("NuclearW"), P("PrimaryBoundaryW"), P("GenericHeatW"), P("PumpHydraulicW"), P("FeedwaterConditioningW"),
                -P("CondenserW"), -P("ElectricalW"), -P("GeneratorLossW"), -P("PassiveLossW"),
            ]);
            double mass = ExactSum(nodes.Select(n => Rate(n, previous[n.Text("Id")], "Mass")));
            Close(mass, P("ExternalMassKgS"), MassTolerance, "Full-cycle mass ownership");
            Check(external, P("NetExternalW"), "External power ownership");
            Check(external + P("ElectricalW") + P("GeneratorLossW") + P("PassiveLossW") - P("TurbineShaftW"), P("ThermofluidExpectedW"), "Thermofluid power ownership");
            Check(P("GeneratorMechanicalW"), P("ElectricalW") + P("GeneratorLossW"), "Electrical conversion ownership");
            Check(P("TurbineShaftW") - P("GeneratorMechanicalW") - P("PassiveLossW"), rotor, "Rotor kinetic-energy ownership");
            Check(fluid + thermal + rotor, P("StoredEnergyChangeJ") / Step, "Conserved storage ownership");
            Check(fluid + thermal + rotor, external, "Full-cycle first law");
            Check((P("FinalThermofluidJ") - P("InitialThermofluidJ")) / Step, fluid + thermal, "Thermofluid storage ownership");
            previous = nodes.ById();
        }

        return errors;
    }

    // The plan stores its scales as exact decimal text.
    private static double Scale(JsonElement row, string name) =>
        row.GetProperty(name) is { ValueKind: JsonValueKind.String } text
            ? double.Parse(text.GetString()!, System.Globalization.CultureInfo.InvariantCulture)
            : row.Number(name);

    private static double Rate(JsonElement now, JsonElement before, string name) => (now.Number(name) - before.Number(name)) / Step;

    private static string[] Phases(JsonElement record) => record.Items("Phases").Select(p => p.GetString()!).ToArray();

    private static string[] HydraulicRegime(JsonElement record) => record.Items("Observations").Select(o =>
    {
        JsonElement extra = o.GetProperty("Extra");
        JsonElement h = extra.GetProperty("HydraulicNumerics");
        JsonElement branch = h.GetProperty("FourNodeBranchContinuity");
        JsonElement condenser = extra.GetProperty("Condenser");
        return string.Join('|',
            h.GetProperty("Mode").GetRawText(), h.Flag("UsedSemiImplicitCorrection"), branch.Flag("TriggerObserved"),
            branch.Flag("CorrectedCandidateCommitted"), condenser.GetProperty("ActiveCondensationLimits").GetRawText(),
            condenser.GetProperty("CoolingActiveLimits").GetRawText());
    }).ToArray();

    private static string[] MechanicalRegime(JsonElement record) => record.Items("Observations").Select(o =>
    {
        JsonElement m = o.GetProperty("Extra").GetProperty("Mechanical");
        JsonElement governor = m.GetProperty("Governor");
        return string.Join('|',
            m.Flag("TripBlocked"), m.Flag("ThermodynamicWorkLimited"), m.Flag("TorqueReferenceAboveRated"),
            m.Flag("ExternalLoadTorqueLimitedAtZeroSpeed"), m.Flag("PassiveMechanicalLossTorqueLimitedAtZeroSpeed"),
            governor.Flag("IsSaturated"), governor.Flag("AntiWindupActive"));
    }).ToArray();
}
