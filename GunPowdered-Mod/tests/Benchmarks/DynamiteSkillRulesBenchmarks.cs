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

    [Benchmark]
    public float CraterTop()
    {
        return CraterRules.Top(12f, 10.5f, 3f);
    }

    [Benchmark]
    public bool GameMissesPieces()
    {
        return BlastRockRules.GameMissesPieces(128);
    }

    [Benchmark]
    public bool SwallowsPunch()
    {
        return DynamiteRules.SwallowsPunch(0.3f, true);
    }

    [Benchmark]
    public float ClearDistance()
    {
        return DynamiteRules.ClearDistance(3f, 1.4f);
    }

    [Benchmark]
    public bool SurfaceOk()
    {
        return DynamiteRules.SurfaceOk(10f, 10.2f);
    }

    [Benchmark]
    public bool ShowsTimer()
    {
        return DynamiteRules.ShowsTimer(4f, 6f);
    }

    [Benchmark]
    public string TimerText()
    {
        return DynamiteRules.TimerText("Dynamite", 2.5f);
    }

    [Benchmark]
    public float CreatureDamage()
    {
        return DynamiteRules.CreatureDamage(400f);
    }

    [Benchmark]
    public float FuseLeft()
    {
        return DynamiteRules.FuseLeft(_litAt, _now);
    }

    [Benchmark]
    public bool Blows()
    {
        return DynamiteRules.Blows(_litAt, _now);
    }

    [Benchmark]
    public float SkillShare()
    {
        return SkillRules.Share(_level);
    }

    [Benchmark]
    public float MusketReload()
    {
        return SkillRules.MusketReloadSeconds(_level);
    }

    [Benchmark]
    public float DynamiteFuse()
    {
        return SkillRules.DynamiteFuseSeconds(_level);
    }

    [Benchmark]
    public float GrenadeFuse()
    {
        return SkillRules.GrenadeFuseSeconds(_level);
    }

    [Benchmark]
    public float CannonLoad()
    {
        return SkillRules.CannonLoadSeconds(3f, _level);
    }

    [Benchmark]
    public float CannonBlunt()
    {
        return SkillRules.CannonBluntFactor(_level);
    }
}
