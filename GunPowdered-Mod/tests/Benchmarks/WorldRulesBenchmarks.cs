using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using GunPowdered.Features.Grenades.Domain;
using GunPowdered.Features.Guano.Domain;
using GunPowdered.Features.Sulfur.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks of the world-facing rules: the cave guano plan (once per cave entry, the heaviest pure
/// code), the sulfur drops, the grenade aim state machine (per frame while aiming). Comparison axis: builds; numbers in
/// ..\_quality\benchmarks.md. The random source is a seeded System.Random per case so the plan is the same every
/// iteration.
[MemoryDiagnoser]
public class WorldRulesBenchmarks
{
    private double[] _heights = null!;
    private Random _random = null!;

    [GlobalSetup]
    public void Setup()
    {
        _random = new Random(1234);
        _heights = new double[200];
        var r = new Random(99);
        for (int i = 0; i < _heights.Length; i++)
        {
            _heights[i] = i % 4 * 3.0 + r.NextDouble();
        }
    }

    private double Next()
    {
        return _random.NextDouble();
    }

    // Runs: key press
    [Benchmark]
    public int[] GuanoPlan()
    {
        return GuanoDepositRules.Plan(CaveKind.MountainCave, Next);
    }

    // Runs: key press
    [Benchmark]
    public int DepositCount()
    {
        return GuanoDepositRules.DepositCount(CaveKind.SwampBatArea, Next);
    }

    // Runs: key press
    [Benchmark]
    public int MaxDeposits()
    {
        return GuanoDepositRules.MaxDeposits(CaveKind.TrollCaveOrBurialChamber);
    }

    // Runs: key press
    [Benchmark]
    public int[] FloorOrder()
    {
        return GuanoSpreadRules.FloorOrder(_heights, Next);
    }

    // Runs: key press
    [Benchmark]
    public List<List<int>> Floors()
    {
        return GuanoSpreadRules.Floors(_heights);
    }

    // Runs: key press
    [Benchmark]
    public bool ShouldPlace()
    {
        return CaveEntryRules.ShouldPlace(true, CaveKind.MountainCave, false);
    }

    // Runs: loaded object
    [Benchmark]
    public int SulfurAmount()
    {
        return SulfurRules.Amount(SulfurSource.Blob, Next);
    }

    // Runs: loaded object
    [Benchmark]
    public double SulfurChance()
    {
        return SulfurRules.KillChance(SulfurSource.Blob, 0.5, 0.3);
    }

    // Runs: every frame
    [Benchmark]
    public string Aim()
    {
        return GrenadeAimRules.Next(AimPhase.Aiming, true, false).ToString();
    }
}
