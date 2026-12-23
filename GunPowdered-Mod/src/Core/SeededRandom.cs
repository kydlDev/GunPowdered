// SeededRandom.cs - A small seeded number generator (SplitMix64) for world placement. Placement must be ...

using System;

namespace GunPowdered.Core;

/// <summary>
///     A small seeded number generator (SplitMix64) for world placement. Placement must be the same on every client
///     that fills the same cave or location, so it is seeded from the location; a cryptographically strong generator
///     cannot be seeded and is not needed here (nothing secret depends on it). Replaces System.Random in the placers
///     (Sonar S2245, D-043). Pure: no Unity / Valheim types.
/// </summary>
internal sealed class SeededRandom
{
    private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
    private const int FirstShift = 30;
    private const ulong FirstMix = 0xBF58476D1CE4E5B9UL;
    private const int SecondShift = 27;
    private const ulong SecondMix = 0x94D049BB133111EBUL;

    private const double
        TwoPow53 = 9007199254740992d; // 2^53: the 53 high bits of a draw become the fraction of NextDouble

    private ulong _state;

    /// <summary>Starts the sequence for a seed. The same seed always gives the same sequence.</summary>
    internal SeededRandom(int seed)
    {
        if (RuleLog.Take("SeededRandom.SeededRandom", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SeededRandom.SeededRandom", RuleLog.StatusSeconds,
                $"SeededRandom.SeededRandom(seed={RuleLog.Shown(seed)})");
        }

        _state = unchecked((ulong)seed * GoldenGamma);
    }

    /// <summary>The next raw 64-bit draw (SplitMix64 step).</summary>
    private ulong NextRaw()
    {
        if (RuleLog.Take("SeededRandom.NextRaw", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SeededRandom.NextRaw", RuleLog.StatusSeconds,
                $"SeededRandom.NextRaw - tick {System.Environment.TickCount}");
        }

        unchecked
        {
            _state += GoldenGamma;
            ulong z = _state;
            // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
            z = (z ^ (z >> FirstShift)) * FirstMix;
            // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
            z = (z ^ (z >> SecondShift)) * SecondMix;
            // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
            {
                ulong nextRaw = z ^ (z >> 31);
                if (RuleLog.Take("SeededRandom.NextRaw:35", RuleLog.StatusSeconds))
                {
                    RuleLog.Every("SeededRandom.NextRaw:35", RuleLog.StatusSeconds,
                        $"SeededRandom.NextRaw: returns {nextRaw} (line 35)");
                }

                return nextRaw;
            }
        }
    }

    /// <summary>Expected outcome: a number in [0, 1).</summary>
    // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
    internal double NextDouble()
    {
        double nextDoubleResult = (NextRaw() >> 11) / TwoPow53;
        if (RuleLog.Take("SeededRandom.NextDouble:1", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SeededRandom.NextDouble:1", RuleLog.StatusSeconds,
                $"SeededRandom.NextDouble: returns {RuleLog.Shown(nextDoubleResult)}");
        }

        return nextDoubleResult;
    }

    /// <summary>
    ///     A whole number in [0, maxExclusive). Like System.Random.Next: 0 for maxExclusive 0, an
    ///     ArgumentOutOfRangeException below 0. Integer maths (a 31-bit draw times maxExclusive, divided by 2^31), so
    ///     no rounding can reach maxExclusive. Expected outcome: result is inside [0, maxExclusive) (0 when
    ///     maxExclusive is 0).
    /// </summary>
    internal int Next(int maxExclusive)
    {
        if (RuleLog.Take("SeededRandom.Next", RuleLog.StatusSeconds))
        {
            RuleLog.Every("SeededRandom.Next", RuleLog.StatusSeconds,
                $"SeededRandom.Next(maxExclusive={RuleLog.Shown(maxExclusive)})");
        }

        if (maxExclusive < 0)
        {
            RuleLog.Verbose($"SeededRandom: refuses maxExclusive {RuleLog.Shown(maxExclusive)}");
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "must not be negative");
        }

        // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
        ulong draw31 = NextRaw() >> 33;
        // Stryker disable once Bitwise : on a ulong >> and >>> are the same (logical) shift
        {
            int nextResult = (int)((draw31 * (ulong)maxExclusive) >> 31);
            if (RuleLog.Take("SeededRandom.Next:55", RuleLog.StatusSeconds))
            {
                RuleLog.Every("SeededRandom.Next:55", RuleLog.StatusSeconds,
                    $"SeededRandom.Next: returns {nextResult} (line 55)");
            }

            return nextResult;
        }
    }
}
