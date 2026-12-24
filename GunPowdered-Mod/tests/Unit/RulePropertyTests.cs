// RulePropertyTests.cs - Property tests (FsCheck) of the batch stations, the musket, the fuses, the skill and the aim

using System;
using System.Linq;
using FsCheck;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Domain;

namespace GunPowdered.Tests.Unit;

/// <summary>
///     Property tests (FsCheck): a station never takes more than the player has or than fits, a musket never holds more
///     than its magazine, a fuse only burns down, skill never leaves its two end values, and a reachable spot is hit.
/// </summary>
[TestFixture]
public class RulePropertyTests
{
    private const float Close = 0.001f;
    private const double HitTolerance = 0.05d;
    private static readonly BatchStationSpec Spec = new(2, "Saltpeter", "Charcoal", "Sulfur");

    private static Gen<BatchAmounts> Amounts(int least, int most)
    {
        return from a in Gen.Choose(least, most)
               from b in Gen.Choose(least, most)
               from c in Gen.Choose(least, most)
               select new BatchAmounts(a, b, c);
    }

    private static Gen<float> Tenths(int least, int most)
    {
        return Gen.Choose(least * 10, most * 10).Select(i => i / 10f);
    }

    private static int[] List(BatchAmounts a)
    {
        return new[] { a.First, a.Second, a.Third };
    }

    private static bool Between(int value, int least, int most)
    {
        return value >= least && value <= most;
    }

    [Test]
    public void Take_NeverMoreThanThePlayerHas_OrThanFits()
    {
        Gen<(BatchAmounts Have, BatchAmounts Unit, BatchAmounts Player, int Step)> fill =
            from have in Amounts(0, 60)
            from unit in Amounts(1, 20)
            from player in Amounts(0, 80)
            from step in Gen.Choose(0, 2)
            select (have, unit, player, step);
        Props.Check(Prop.ForAll(fill.ToArbitrary(), f =>
        {
            BatchAmounts full = BatchStationRules.FullBatch(Spec, f.Unit, f.Step);
            BatchAmounts perUse = BatchStationRules.FillPerUse(Spec, f.Unit, f.Step);
            int[] take = List(BatchStationRules.Take(f.Have, full, perUse, f.Player));
            int[] have = List(f.Have), most = List(full), use = List(perUse), player = List(f.Player);
            bool given = Enumerable.Range(0, 3).All(i => Between(take[i], 0, Math.Min(player[i], use[i])));
            bool fits = Enumerable.Range(0, 3).All(i => take[i] == 0 || have[i] + take[i] <= most[i]);
            return given && fits;
        }));
    }

    [Test]
    public void Units_NeverUseMoreThanTheStationHolds()
    {
        Props.Check(Prop.ForAll(Amounts(0, 200).ToArbitrary(), Amounts(1, 20).ToArbitrary(),
            Gen.Choose(0, 2).ToArbitrary(), (have, unit, step) =>
            {
                int units = BatchStationRules.Units(Spec, have, unit, step);
                int[] used = List(BatchStationRules.Used(unit, units)), held = List(have);
                return units >= 0 && Enumerable.Range(0, 3).All(i => used[i] <= held[i]);
            }));
    }

    [Test]
    public void Missing_IsEmpty_ExactlyWhenOneBatchCanStart()
    {
        Props.Check(Prop.ForAll(Amounts(0, 30).ToArbitrary(), Amounts(1, 20).ToArbitrary(), (have, unit) =>
            BatchStationRules.Missing(Spec, have, unit).Length == 0 ==
            BatchStationRules.StartsNow(Spec, true, have, unit, 0)));
    }

    [Test]
    public void IsDone_ExactlyWhenNoSecondsAreLeft()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 100000).ToArbitrary(), Gen.Choose(0, 10000).ToArbitrary(),
            Gen.Choose(1, 120).ToArbitrary(), (start, passed, minutes) =>
                BatchStationRules.IsDone(start, start + passed, minutes) ==
                BatchStationRules.SecondsLeft(start, start + passed, minutes) <= 0d));
    }

    [Test]
    public void Reload_NeverOverfills_AndNeverUsesCartridgesThePlayerLacks()
    {
        Props.Check(Prop.ForAll(Gen.Choose(-3, 12).ToArbitrary(), Gen.Choose(-3, 40).ToArbitrary(),
            (loaded, carried) =>
            {
                int used = MusketRules.CartridgesToLoad(loaded, carried);
                int after = MusketRules.AfterReload(loaded, carried);
                bool mayReload = MusketRules.WhyNotReload(loaded, carried) == null;
                bool inside = Between(used, 0, Math.Max(0, carried)) && Between(after, 0, MusketRules.Capacity);
                return inside && mayReload == used > 0;
            }));
    }

    [Test]
    public void ParseLoaded_AnyStoredText_StaysInTheMagazine()
    {
        Props.Check(Prop.ForAll(Props.TextFrom("0123456789-+ .x", 8).ToArbitrary(), stored =>
        {
            int loaded = MusketRules.ParseLoaded(stored);
            return loaded >= 0 && loaded <= MusketRules.Capacity;
        }));
    }

    [Test]
    public void Fuse_OnlyBurnsDown_AndBlowsWhenNothingIsLeft()
    {
        Props.Check(Prop.ForAll(Gen.Choose(0, 100000).ToArbitrary(), Gen.Choose(0, 80).ToArbitrary(),
            Gen.Choose(0, 80).ToArbitrary(), (lit, passed, more) =>
            {
                double now = lit + passed / 8d, later = now + more / 8d;
                float left = DynamiteRules.FuseLeft(lit, now);
                return left >= 0f && left <= DynamiteRules.FuseSeconds && DynamiteRules.FuseLeft(lit, later) <= left &&
                       DynamiteRules.Blows(lit, now) == left <= 0f;
            }));
    }

    [Test]
    public void Skill_AnyLevel_StaysBetweenItsEnds_AndNeverGetsWorse()
    {
        Props.Check(Prop.ForAll(Tenths(-50, 200).ToArbitrary(), Tenths(0, 100).ToArbitrary(), (level, more) =>
        {
            float reload = SkillRules.MusketReloadSeconds(level);
            return reload <= SkillRules.MusketReloadAtZero + Close &&
                   reload >= SkillRules.MusketReloadAtHundred - Close &&
                   SkillRules.MusketReloadSeconds(level + more) <= reload + Close &&
                   SkillRules.CannonBluntFactor(level + more) >= SkillRules.CannonBluntFactor(level) - Close;
        }));
    }

    [Test]
    public void ChooseBall_IsCarriedAndStrongEnough_OrThereIsNone()
    {
        Props.Check(Prop.ForAll(Gen.Choose(1, 2).ToArbitrary(), Gen.Choose(0, 3).ToArbitrary(),
            Gen.Choose(0, 3).ToArbitrary(), (minTier, iron, flametal) =>
            {
                int[] carried = { iron, flametal };
                string ball = CannonAmmoRules.Choose(minTier, carried);
                return ball == null
                    ? CannonAmmoRules.CountTaken(minTier, carried) == 0
                    : CannonAmmoRules.Takes(minTier, ball) && carried[CannonAmmoRules.TierOf(ball) - 1] > 0;
            }));
    }

    [Test]
    public void Launch_AReachableSpot_IsHit()
    {
        Gen<(float X, float Y, float Z, float Speed)> throws = from x in Tenths(1, 30)
                                                               from y in Tenths(-10, 10)
                                                               from z in Tenths(-30, 30)
                                                               from v in Tenths(5, 40)
                                                               select (x, y, z, v);
        const float gravity = 9.81f;
        Props.Check(Prop.ForAll(throws.ToArbitrary(), t =>
        {
            var target = new ArcVector(t.X, t.Y, t.Z);
            LaunchSolution launch = LaunchSolver.Solve(default, target, t.Speed, gravity);
            double flat = Math.Sqrt(t.X * t.X + t.Z * t.Z);
            double sideways = Math.Sqrt(launch.Direction.X * launch.Direction.X +
                                        launch.Direction.Z * launch.Direction.Z);
            double seconds = flat / (t.Speed * sideways);
            double height = t.Speed * launch.Direction.Y * seconds - gravity * seconds * seconds / 2d;
            return Math.Abs(launch.Direction.Length - 1f) < Close &&
                   (!launch.Reachable || Math.Abs(height - t.Y) < HitTolerance);
        }));
    }
}
