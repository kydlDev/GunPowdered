using BenchmarkDotNet.Attributes;
using GunPowdered.Features.Musket.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks of the musket rules: the magazine / reload / fire decisions and the per-frame pose maths
/// (carry blend, reload stroke, the muscle evaluation of the 58 arm and finger muscles that runs every frame while a
/// musket is in hand). Comparison axis: builds; numbers in ..\_quality\benchmarks.md.
[MemoryDiagnoser]
public class MusketRulesBenchmarks
{
    private float[] _into = null!;
    private float _seconds, _carry, _dt;

    [GlobalSetup]
    public void Setup()
    {
        _into = new float[MusketPoses.Count];
        _seconds = 0.7f;
        _carry = 0.5f;
        _dt = 0.016f;
    }

    // Runs: key press
    [Benchmark]
    public int CartridgesToLoad()
    {
        return MusketRules.CartridgesToLoad(2, 9);
    }

    // Runs: key press
    [Benchmark]
    public bool AutoReloads()
    {
        return MusketRules.AutoReloads(0, 5);
    }

    // Runs: key press
    [Benchmark]
    public string WhyNotFire()
    {
        return MusketRules.WhyNotFire(0);
    }

    // Runs: key press
    [Benchmark]
    public int AfterReload()
    {
        return MusketRules.AfterReload(2, 9);
    }

    // Runs: key press
    [Benchmark]
    public float Recoil()
    {
        return MusketRules.RecoilPushForce(2f, 70f, 0.9f);
    }

    // Runs: every frame
    [Benchmark]
    public int CartridgesDue()
    {
        return MusketRules.CartridgesDue(1f, 3.4f);
    }

    // Runs: every frame
    [Benchmark]
    public int ParseLoaded()
    {
        return MusketRules.ParseLoaded("3");
    }

    // Runs: every frame
    [Benchmark]
    public string LoadText()
    {
        return MusketRules.LoadText(3);
    }

    // Runs: every frame
    [Benchmark]
    public bool EvaluateReload()
    {
        return MusketPoseRules.Evaluate(MusketAction.Reload, _seconds, _carry, _into);
    }

    // Runs: every frame
    [Benchmark]
    public bool EvaluateHold()
    {
        return MusketPoseRules.Evaluate(MusketAction.Hold, _seconds, _carry, _into);
    }

    // Runs: every frame
    [Benchmark]
    public float Stroke()
    {
        return MusketPoseRules.Stroke(_seconds);
    }

    // Runs: every frame
    [Benchmark]
    public float NextCarry()
    {
        return MusketPoseRules.NextCarry(_carry, true, _dt);
    }

    // Runs: every frame
    [Benchmark]
    public bool NextRaised()
    {
        return MusketPoseRules.NextRaised(true, false, false);
    }

    // Runs: every frame
    [Benchmark]
    public bool FacesAim()
    {
        return MusketPoseRules.FacesAim(true, true);
    }

    // Runs: every frame
    [Benchmark]
    public float FollowFactor()
    {
        return MusketPoseRules.FollowFactor(_dt, 0.15f);
    }
}
