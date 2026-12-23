using BenchmarkDotNet.Attributes;
using GunPowdered.Core;
using GunPowdered.Features.Gunpowder.Domain;
using GunPowdered.Features.Saltpeter.Domain;

namespace GunPowdered.Benchmarks;

/// Coverage-suite benchmarks of the shared batch-station rules (Leaching Station and Powder Mill: extension step, batch
/// size, fill, take, start, pile, timing), the Gunpowder batch maths and the placement / noise / burn helpers the
/// stations and charges use. Comparison axis: builds; numbers in ..\_quality\benchmarks.md.
[MemoryDiagnoser]
public class StationRulesBenchmarks
{
    private string[] _inRange = null!, _inputs = null!;
    private BatchStationSpec _spec = null!;
    private BatchAmounts _unit, _have, _full, _perUse, _player;

    [GlobalSetup]
    public void Setup()
    {
        _spec = new BatchStationSpec(3, "Saltpeter", "Charcoal", "Sulfur");
        _unit = new BatchAmounts(3, 1, 1);
        _have = new BatchAmounts(6, 2, 2);
        _full = new BatchAmounts(9, 3, 3);
        _perUse = new BatchAmounts(3, 1, 1);
        _player = new BatchAmounts(20, 20, 20);
        _inRange = new[] { "Saltpeter", "Charcoal", "Saltpeter", "Sulfur" };
        _inputs = new[] { "Saltpeter", "Charcoal", "Sulfur" };
    }

    [Benchmark]
    public int Step()
    {
        return BatchStationRules.Step(_spec, _inRange);
    }

    [Benchmark]
    public int UnitsPerBatch()
    {
        return BatchStationRules.UnitsPerBatch(_spec, 2);
    }

    [Benchmark]
    public int FullBatch()
    {
        return BatchStationRules.FullBatch(_spec, _unit, 2).First;
    }

    [Benchmark]
    public int FillPerUse()
    {
        return BatchStationRules.FillPerUse(_spec, _unit, 2).First;
    }

    [Benchmark]
    public int Take()
    {
        return BatchStationRules.Take(_have, _full, _perUse, _player).First;
    }

    [Benchmark]
    public int Units()
    {
        return BatchStationRules.Units(_spec, _have, _unit, 2);
    }

    [Benchmark]
    public bool StartsNow()
    {
        return BatchStationRules.StartsNow(_spec, true, _have, _unit, 2);
    }

    [Benchmark]
    public int Pile()
    {
        return BatchStationRules.Pile(4, 5);
    }

    [Benchmark]
    public int SlotOf()
    {
        return BatchStationRules.SlotOf("Sulfur", _inputs);
    }

    [Benchmark]
    public bool HasRoom()
    {
        return BatchStationRules.HasRoom(_have, _full, 1);
    }

    [Benchmark]
    public int AddOne()
    {
        return BatchStationRules.AddOne(_have, 1).First;
    }

    [Benchmark]
    public string Missing()
    {
        return BatchStationRules.Missing(_spec, new BatchAmounts(1, 0, 0), _unit);
    }

    [Benchmark]
    public double Minutes()
    {
        return BatchStationRules.Minutes(_spec, 2, 10d, 2.5d);
    }

    [Benchmark]
    public bool IsDone()
    {
        return BatchStationRules.IsDone(100d, 700d, 10d);
    }

    [Benchmark]
    public int LeachingStep()
    {
        return LeachingUpgradeRules.Step(_inRange);
    }

    [Benchmark]
    public int MillStep()
    {
        return MillUpgradeRules.Step(_inRange);
    }

    [Benchmark]
    public int GunpowderBatches()
    {
        return GunpowderRules.Batches(20, 20, 20, 3, 1, 1);
    }

    [Benchmark]
    public bool InRange()
    {
        return StationPlacementRules.InRange(1f, 0.5f, 2f, 4f);
    }

    [Benchmark]
    public bool IsOnStation()
    {
        return StationPlacementRules.IsOnStation(1f, 2f, 1f, new StationBox(-2f, 2f, -2f, 2f, 3f));
    }

    [Benchmark]
    public bool NoiseReacts()
    {
        return NoiseRules.Reacts(12f, 30f, true, false, false, false);
    }

    [Benchmark]
    public float BurnTotal()
    {
        return BurnRules.Total(7f);
    }
}
