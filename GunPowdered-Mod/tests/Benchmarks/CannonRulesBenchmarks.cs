using BenchmarkDotNet.Attributes;
using GunPowdered.Features.Cannon.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks (skill microbenchmarking, use case 1; PROJECT_RULES 30) of the cannon rules the game asks
/// per shot: ball choice from the carried stacks, launch speed, impact outcome, who a ball hits, the state checks
/// behind every cannon hover text. Comparison axis: builds; numbers in ..\_quality\benchmarks.md. Inputs sit in fields
/// so the JIT cannot fold them.
[MemoryDiagnoser]
public class CannonRulesBenchmarks
{
    private int[] _carried = null!;
    private HitCheck _check;
    private float _range, _gravity, _pitch, _target, _hit, _wanted;
    private CannonStatus _status;

    [GlobalSetup]
    public void Setup()
    {
        _carried = new[] { 12, 30 };
        _range = 25f;
        _gravity = 9.81f;
        _pitch = 20f;
        _target = 25f;
        _hit = 18f;
        _wanted = 47f;
        _check = new HitCheck(true, false, false, false);
        _status = new CannonStatus(true, false, false);
    }

    // Runs: key press
    [Benchmark]
    public string ChooseBall()
    {
        return CannonAmmoRules.Choose(CannonAmmoRules.MobileCannonMinTier, _carried);
    }

    // Runs: key press
    [Benchmark]
    public int CountBalls()
    {
        return CannonAmmoRules.CountTaken(CannonAmmoRules.HandCannonMinTier, _carried);
    }

    // Runs: key press
    [Benchmark]
    public int TierOfBall()
    {
        return CannonAmmoRules.TierOf("GP_FlametalCannonBall");
    }

    // Runs: every frame
    [Benchmark]
    public float LaunchSpeed()
    {
        return CannonRules.SpeedForRange(_range, _gravity, _pitch);
    }

    // Runs: key press
    [Benchmark]
    public float PassThrough()
    {
        return CannonRules.PassThroughLanding(_target, _hit);
    }

    // Runs: key press
    [Benchmark]
    public int Impact()
    {
        return (int)CannonRules.OnImpact(ImpactKind.Passable, 2);
    }

    // Runs: every frame
    [Benchmark]
    public bool HitsCreature()
    {
        return CannonRules.HitsCreature(_check);
    }

    // Runs: key press
    [Benchmark]
    public float Momentum()
    {
        return CannonRules.MomentumAfter(2, 0.7f);
    }

    // Runs: every frame
    [Benchmark]
    public float Clamp()
    {
        return CannonRules.ClampAim(_wanted, -10f, 45f);
    }

    // Runs: key press
    [Benchmark]
    public string WhyNotLoad()
    {
        return CannonStateRules.WhyNotLoad(_status, 3, 5, 1);
    }

    // Runs: key press
    [Benchmark]
    public string WhyNotLight()
    {
        return CannonStateRules.WhyNotLight(_status, true);
    }
}
