using BenchmarkDotNet.Attributes;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Skilling.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks of the dynamite / grenade crater and fuse rules (each blast, each placed stick's timer)
/// and of the skill curves (read whenever a musket reloads, a fuse is lit or a cannon loads). Comparison axis: builds;
/// numbers in ..\_quality\benchmarks.md.
[MemoryDiagnoser]
public class DynamiteSkillRulesBenchmarks
{
    private float _level;
    private double _litAt, _now;

    [GlobalSetup]
    public void Setup()
    {
        _litAt = 100d;
        _now = 103.5d;
        _level = 42f;
    }

    // Runs: key press
    [Benchmark]
    public float CraterTop()
    {
        return CraterRules.Top(12f, 10.5f, 3f);
    }

    // Runs: key press
    [Benchmark]
    public bool GameMissesPieces()
    {
        return BlastRockRules.GameMissesPieces(128);
    }

    // Runs: key press
    [Benchmark]
    public bool SwallowsPunch()
    {
        return DynamiteRules.SwallowsPunch(0.3f, true);
    }

    // Runs: key press
    [Benchmark]
    public float ClearDistance()
    {
        return DynamiteRules.ClearDistance(3f, 1.4f);
    }

    // Runs: key press
    [Benchmark]
    public bool SurfaceOk()
    {
        return DynamiteRules.SurfaceOk(10f, 10.2f);
    }

    // Runs: every frame
    [Benchmark]
    public bool ShowsTimer()
    {
        return DynamiteRules.ShowsTimer(4f, 6f);
    }

    // Runs: every frame
    [Benchmark]
    public string TimerText()
    {
        return DynamiteRules.TimerText("Dynamite", 2.5f);
    }

    // Runs: game start
    [Benchmark]
    public float CreatureDamage()
    {
        return DynamiteRules.CreatureDamage(400f);
    }

    // Runs: every frame
    [Benchmark]
    public float FuseLeft()
    {
        return DynamiteRules.FuseLeft(_litAt, _now);
    }

    // Runs: every frame
    [Benchmark]
    public bool Blows()
    {
        return DynamiteRules.Blows(_litAt, _now);
    }

    // Runs: key press
    [Benchmark]
    public float SkillShare()
    {
        return SkillRules.Share(_level);
    }

    // Runs: key press
    [Benchmark]
    public float MusketReload()
    {
        return SkillRules.MusketReloadSeconds(_level);
    }

    // Runs: key press
    [Benchmark]
    public float DynamiteFuse()
    {
        return SkillRules.DynamiteFuseSeconds(_level);
    }

    // Runs: key press
    [Benchmark]
    public float GrenadeFuse()
    {
        return SkillRules.GrenadeFuseSeconds(_level);
    }

    // Runs: key press
    [Benchmark]
    public float CannonLoad()
    {
        return SkillRules.CannonLoadSeconds(3f, _level);
    }

    // Runs: key press
    [Benchmark]
    public float CannonBlunt()
    {
        return SkillRules.CannonBluntFactor(_level);
    }
}
