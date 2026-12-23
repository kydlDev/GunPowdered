// SetExampleValueCommand.cs - EXAMPLE command: the player (hub slider) or a test hook asks for a new example value. ...

using GunPowdered.Core;
using KydlCore.Core;

namespace GunPowdered.Features.Example.Application;

/// <summary>EXAMPLE command: the player (hub slider) or a test hook asks for a new example value. Immutable
/// data.</summary>
internal sealed class SetExampleValueCommand : Command<float>
{
    internal SetExampleValueCommand(float requested)
    {
        if (RuleLog.Due("SetExampleValueCommand.SetExampleValueCommand", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SetExampleValueCommand.SetExampleValueCommand", RuleLog.StatusSeconds,
                $"SetExampleValueCommand.SetExampleValueCommand: requested={RuleLog.Shown(requested)}");
        }

        Requested = requested;
    }

    internal float Requested { get; }
}
