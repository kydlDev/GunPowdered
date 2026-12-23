// ExampleValueExecutor.cs - EXAMPLE executor (Architecture V2): checks ownership FIRST, then runs the side effect ...

using System;
using GunPowdered.Core;
using KydlCore.Core;

namespace GunPowdered.Features.Example.Execution;

/// <summary>
///     EXAMPLE executor (Architecture V2): checks ownership FIRST, then runs the side effect through a delegate bound
///     ONCE in the constructor (no closure per call). Returns what was issued. Game-free; the delegate is a method of
///     the Infrastructure adapter.
/// </summary>
internal sealed class ExampleValueExecutor
{
    internal const string NotOwner = "not the owner", Applied = "applied";
    private readonly Action<float> _apply;
    private readonly IOwnership _owner;

    internal ExampleValueExecutor(IOwnership owner, Action<float> apply)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"ExampleValueExecutor.ExampleValueExecutor(owner={RuleLog.Shown(owner)}, " +
                    $"apply={RuleLog.Shown(apply)})");
        }

        if (owner == null)
        {
            RuleLog.Verbose($"ExampleValueExecutor: refuses owner {RuleLog.Shown(owner)}");
            throw new ArgumentNullException(nameof(owner));
        }

        if (apply == null)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose(
                    "ExampleValueExecutor.ExampleValueExecutor: throws new ArgumentNullException(\"apply\") because " +
                        "apply == null (line 21)");
            }

            RuleLog.Verbose($"ExampleValueExecutor: refuses apply {RuleLog.Shown(apply)}");
            throw new ArgumentNullException(nameof(apply));
        }

        _owner = owner;
        _apply = apply;
    }

    /// Expected outcome: Success with the applied value; Rejected (nothing applied) when this client is not the owner.
    internal OperationResponse<float> Apply(float value)
    {
        if (RuleLog.Due("ExampleValueExecutor.Apply", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ExampleValueExecutor.Apply", RuleLog.StatusSeconds,
                $"ExampleValueExecutor.Apply(value={RuleLog.Shown(value)})");
        }

        if (!_owner.IsOwner)
        {
            OperationResponse<float> applyResult2 = OperationResponse<float>.Rejected(NotOwner);
            if (RuleLog.Due("ExampleValueExecutor.Apply:1", RuleLog.StatusSeconds))
            {
                RuleLog.Every("ExampleValueExecutor.Apply:1", RuleLog.StatusSeconds,
                    $"ExampleValueExecutor.Apply: returns {RuleLog.Shown(applyResult2)} because !_owner.IsOwner");
            }

            return applyResult2;
        }

        _apply(value);
        var applyResult = OperationResponse<float>.Success(value, Applied);
        if (RuleLog.Due("ExampleValueExecutor.Apply:32", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ExampleValueExecutor.Apply:32", RuleLog.StatusSeconds,
                $"ExampleValueExecutor.Apply: returns {applyResult} (line 32)");
        }

        return applyResult;
    }
}
