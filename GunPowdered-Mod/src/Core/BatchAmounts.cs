// BatchAmounts.cs - Three input amounts of a batch station (what it holds, what one base batch needs, what ...

namespace GunPowdered.Core;

/// <summary>
///     Three input amounts of a batch station (what it holds, what one base batch needs, what a player has).
/// </summary>
internal readonly record struct BatchAmounts
{
    internal BatchAmounts(int first, int second, int third)
    {
        First = first;
        Second = second;
        Third = third;
        if (RuleLog.Take("BatchAmounts", RuleLog.StatusSeconds))
        {
            RuleLog.Every("BatchAmounts", RuleLog.StatusSeconds, $"BatchAmounts({first}/{second}/{third})");
        }
    }

    internal int First { get; }
    internal int Second { get; }
    internal int Third { get; }
}
