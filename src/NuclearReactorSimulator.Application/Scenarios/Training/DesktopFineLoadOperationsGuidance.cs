using NuclearReactorSimulator.Application.Scenarios.Operations;

namespace NuclearReactorSimulator.Application.Scenarios.Training;

/// <summary>
/// Procedure guidance of the exact-v10 desktop plant. It is the historical plan with the differences that follow from
/// its load command: the increased load is the top of the declared field, the text describes the 0.1 MWe target, and no rod
/// command is suggested while the reactor follows the load.
/// </summary>
public static class DesktopFineLoadOperationsGuidance
{
    public static PowerManoeuvringGuidancePlan Plan { get; } = new(
        PowerManoeuvringNormalShutdownProgram.Guidance.Checks.Select(static check => check.CheckId == "load-increased"
            ? new PowerManoeuvringCheckDefinition(
                check.CheckId,
                check.Title,
                "Gross electrical output has reached 6 MWe, the top of the declared field.",
                PowerManoeuvringCheckCondition.DeclaredFieldTopLoadEstablished)
            : check),
        PowerManoeuvringNormalShutdownProgram.Guidance.Steps.Select(static step => step.StepId switch
        {
            "raise-load" => WithInstruction(step, "Use GENERATOR LOAD RAISE: each press moves the target by 0.1 MWe, up to 6 MWe. Reactor and turbine follow together at 0.2 MWe per minute; the actual output arrives later than the request."),
            "reduce-load" => WithInstruction(step, "Use GENERATOR LOAD LOWER: each press moves the target by 0.1 MWe and the reactor follows the load. Avoid routine use of trip/SCRAM for a normal shutdown."),
            // The reactor follows the load here: suggesting a rod command would take it out of step.
            "observe-feedback" => new PowerManoeuvringStepDefinition(step.StepId, step.Sequence, step.Title, step.Instruction, step.RequiredCheckIds),
            _ => step,
        }));

    private static PowerManoeuvringStepDefinition WithInstruction(PowerManoeuvringStepDefinition step, string instruction)
        => new(step.StepId, step.Sequence, step.Title, instruction, step.RequiredCheckIds, step.SuggestedOperatorAction);
}
