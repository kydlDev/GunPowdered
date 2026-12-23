// ExampleCommands.cs - The hub's callbacks turned into commands (spec "UI interaction flow": KydlCore UI -> ...

using GunPowdered.Core;
using GunPowdered.Features.Example.Application;
using KydlCore.Common;
using KydlCore.Core;

namespace GunPowdered.Presentation.Hub.Commands;

/// <summary>
///     The hub's callbacks turned into commands (spec "UI interaction flow": KydlCore UI -> mod callback -> dispatcher
///     -> handler).
/// </summary>
internal static class ExampleCommands
{
    /// Expected outcome: the handler's response (logged; Failed is a warning).
    internal static OperationResponse<float> SetValue(CommandDispatcher commands, float requested)
    {
        OperationResponse<float> r = commands.Dispatch(new SetExampleValueCommand(requested));
        if (r.Status == ResponseStatus.Failed)
        {
            ModLog.Warn("ExampleCommands: SetValue " + requested + " - " + r);
        }
        else
        {
            ModLog.Verbose("ExampleCommands: SetValue " + requested + " - " + r);
        }

        OperationResponse<float> setValue = r;
        if (RuleLog.Due("ExampleCommands.SetValue:17", RuleLog.StatusSeconds))
        {
            ModLog.Every("ExampleCommands.SetValue:17", RuleLog.StatusSeconds,
                $"ExampleCommands.SetValue: returns {setValue} (line 17)");
        }

        return setValue;
    }
}
