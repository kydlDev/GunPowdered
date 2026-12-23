using BenchmarkDotNet.Attributes;
using GunPowdered.Features.MobileCannon.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks of the Mobile Cannon and Asksvin tow rules that run per frame or per interaction (pull
/// speed and stamina, aim turn, crank angle, tow slip / upright / push, hitch checks, handle reach, reverse lead).
/// Comparison axis: builds; numbers in ..\_quality\benchmarks.md.
[MemoryDiagnoser]
public class MobileCannonRulesBenchmarks
{
    private float _speed, _dt, _pitch, _scroll, _angle, _side, _ahead;

    [GlobalSetup]
    public void Setup()
    {
        _speed = 4.2f;
        _dt = 0.016f;
        _pitch = 12f;
        _scroll = 0.5f;
        _angle = 7f;
        _side = 0.4f;
        _ahead = 2.5f;
    }

    // Runs: every frame
    [Benchmark]
    public float PullCap()
    {
        return MobileCannonPullRules.CapSpeed(_speed, 5f);
    }

    // Runs: every frame
    [Benchmark]
    public float PullStamina()
    {
        return MobileCannonPullRules.StaminaCost(_speed, _dt, 8f);
    }

    // Runs: key press
    [Benchmark]
    public float AimTurn()
    {
        return MobileCannonAimRules.Turn(_pitch, MobileCannonAimRules.Notches(_scroll), 2f, -5f, 45f);
    }

    // Runs: every frame
    [Benchmark]
    public float Crank()
    {
        return MobileCannonAimRules.CrankAngle(_pitch);
    }

    // Runs: every frame
    [Benchmark]
    public float Screw()
    {
        return MobileCannonAimRules.ScrewDrop(_pitch);
    }

    // Runs: key press
    [Benchmark]
    public float Range()
    {
        return MobileCannonFireRules.Range(40f, _pitch, 9.81f);
    }

    // Runs: key press
    [Benchmark]
    public string WhyNotLoad()
    {
        return MobileCannonFireRules.WhyNotLoad(false, 3, 5, 1);
    }

    // Runs: every frame
    [Benchmark]
    public bool OnHandle()
    {
        return CartUseRules.OnHandle(0.8f);
    }

    // Runs: every frame
    [Benchmark]
    public float Upright()
    {
        return AsksvinTowRules.UprightAccel(_angle, 0.1f);
    }

    // Runs: every frame
    [Benchmark]
    public float Slip()
    {
        return AsksvinTowRules.SlipScale(6f, 10f);
    }

    // Runs: every frame
    [Benchmark]
    public float SidePush()
    {
        return AsksvinTowRules.SidePush(_side, _ahead);
    }

    // Runs: every frame
    [Benchmark]
    public float Excess()
    {
        return AsksvinTowRules.Excess(_angle, 5f);
    }

    // Runs: every frame
    [Benchmark]
    public float HookDrop()
    {
        return AsksvinTowRules.HookDrop(10f, 10.4f, 10.2f, 0.1f);
    }

    // Runs: key press
    [Benchmark]
    public string WhyNotHitch()
    {
        return AsksvinTowRules.WhyNotHitch(false, false, true, 3f);
    }

    // Runs: every frame
    [Benchmark]
    public string Lead()
    {
        return AsksvinReverseRules.Lead(_ahead, 1f, 2f);
    }

    // Runs: every frame
    [Benchmark]
    public float TurnStep()
    {
        return AsksvinReverseRules.TurnStep(1f, _dt);
    }
}
