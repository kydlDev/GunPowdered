// ExampleRules.cs - EXAMPLE domain rule (template; replace with the mod's real rules). Pure: facts in, ...

using System;
using GunPowdered.Core;
using KydlCore.Core;

namespace GunPowdered.Features.Example.Domain;

/// <summary>
///     EXAMPLE domain rule (template; replace with the mod's real rules). Pure: facts in, decision out - no Unity /
///     Valheim / KydlCore types, no ModLog (the guard test ArchitectureRulesTests checks it), so every branch is
///     unit-tested (tests/Unit/ExampleRulesTests.cs).
/// </summary>
internal static class ExampleRules
{
    internal const float Min = 0f, Max = 10f, Default = 5f;
    internal const string NotANumber = "not a number", Clamped = "clamped into range", InRange = "in range";

    /// Expected outcome: Success with the value inside [Min, Max] (reason says whether it was clamped); Rejected for
    /// NaN / infinity.
    internal static OperationResponse<float> Decide(float requested)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ExampleRules.Decide(requested={RuleLog.Shown(requested)})");
        }

        if (float.IsNaN(requested) || float.IsInfinity(requested))
        {
            OperationResponse<float> decideResult = OperationResponse<float>.Rejected(NotANumber);
            if (RuleLog.Due("ExampleRules.Decide:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("ExampleRules.Decide:1", RuleLog.StatusSeconds,
                    $"ExampleRules.Decide: returns {RuleLog.Shown(decideResult)} because float.IsNaN(requested) || " +
                        $"float.IsInfinity(requested)");
            }

            return decideResult;
        }

        bool clamped =
            requested < Min || requested > Max; // Sonar S1244: decided by the comparison, not by float equality
        float value = Math.Max(Min, Math.Min(Max, requested));
        var decide = OperationResponse<float>.Success(value, clamped ? Clamped : InRange);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ExampleRules.Decide: returns {decide} (line 22)");
        }

        return decide;
    }
}
