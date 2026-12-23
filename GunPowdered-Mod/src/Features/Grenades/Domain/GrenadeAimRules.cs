// GrenadeAimRules.cs - The Spiked Grenade's throw controls (D-050): hold the left button to aim, let go to ...

using GunPowdered.Core;

namespace GunPowdered.Features.Grenades.Domain;

/// <summary>
///     The Spiked Grenade's throw controls (D-050): hold the left button to aim, let go to throw, the right button
///     while aiming cancels, the right button with the grenade only in hand stays the normal block. Pure: one call per
///     controls update, the game adapter applies the answer.
/// </summary>
internal static class GrenadeAimRules
{
    /// <summary>
    ///     One controls step. attackHeld = the left button is down; blockPressed = the right button went down this
    ///     step. Expected outcome: Idle + button down starts aiming (no throw); Aiming + button up throws once; Aiming
    ///     + right press cancels (the left button is then ignored until it is let go); everything else leaves the
    ///     controls alone.
    /// </summary>
    internal static AimStep Next(AimPhase phase, bool attackHeld, bool blockPressed)
    {
        if (RuleLog.Due("GrenadeAimRules.Next", RuleLog.StatusSeconds))
        {
            RuleLog.Every("GrenadeAimRules.Next", RuleLog.StatusSeconds,
                $"GrenadeAimRules.Next(phase={RuleLog.Shown(phase)}, attackHeld={RuleLog.Shown(attackHeld)}, " +
                    $"blockPressed={RuleLog.Shown(blockPressed)})");
        }

        switch (phase)
        {
            case AimPhase.Aiming:
                if (blockPressed)
                {
                    var next = new AimStep(AimPhase.Cancelled, true, false, true, AimEvent.Cancelled);
                    if (RuleLog.Due("GrenadeAimRules.Next:21", RuleLog.StatusSeconds))
                    {
                        RuleLog.Every("GrenadeAimRules.Next:21", RuleLog.StatusSeconds,
                            $"GrenadeAimRules.Next: returns {next} because blockPressed (line 21)");
                    }

                    return next;
                }

                if (attackHeld)
                {
                    var nextResult = new AimStep(AimPhase.Aiming, true, false, true, AimEvent.None);
                    if (RuleLog.Due("GrenadeAimRules.Next:22", RuleLog.StatusSeconds))
                    {
                        RuleLog.Every("GrenadeAimRules.Next:22", RuleLog.StatusSeconds,
                            $"GrenadeAimRules.Next: returns {nextResult} because attackHeld (line 22)");
                    }

                    return nextResult;
                }

            var nextValue = new AimStep(AimPhase.Idle, true, true, true, AimEvent.Thrown);
            if (RuleLog.Due("GrenadeAimRules.Next:23", RuleLog.StatusSeconds))
            {
                RuleLog.Every("GrenadeAimRules.Next:23", RuleLog.StatusSeconds,
                    $"GrenadeAimRules.Next: returns {nextValue} (line 23)");
            }

            return nextValue;

            case AimPhase.Cancelled:
            {
                AimStep next2 = attackHeld
                    ? new AimStep(AimPhase.Cancelled, true, false, false, AimEvent.None)
                    : new AimStep(AimPhase.Idle, false, false, false, AimEvent.None);
                if (RuleLog.Due("GrenadeAimRules.Next:25", RuleLog.StatusSeconds))
                {
                    RuleLog.Every("GrenadeAimRules.Next:25", RuleLog.StatusSeconds,
                        $"GrenadeAimRules.Next: returns {next2} (line 25)");
                }

                return next2;
            }
            default:
            {
                AimStep next3 = attackHeld
                    ? new AimStep(AimPhase.Aiming, true, false, true, AimEvent.Started)
                    : new AimStep(AimPhase.Idle, false, false, false, AimEvent.None);
                if (RuleLog.Due("GrenadeAimRules.Next:27", RuleLog.StatusSeconds))
                {
                    RuleLog.Every("GrenadeAimRules.Next:27", RuleLog.StatusSeconds,
                        $"GrenadeAimRules.Next: returns {next3} (line 27)");
                }

                return next3;
            }
        }
    }
}
