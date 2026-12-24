// RuleLogTests.cs - / D-147 / PROJECT_RULES 38: the per-frame log guard RuleLog.Due

using System;
using System.Collections.Generic;

namespace GunPowdered.Tests.Unit;

/// D-147 / PROJECT_RULES 38: the per-frame log guard RuleLog.Due.
[NonParallelizable]
public class RuleLogTests
{
    private readonly List<string> _written = new();
    private bool _debug;
    private Func<bool> _oldDebugOn;
    private Action<string> _oldSink;

    [SetUp]
    public void Connect()
    {
        _written.Clear();
        _debug = true;
        _oldSink = RuleLog.Sink;
        _oldDebugOn = RuleLog.DebugOn;
        RuleLog.Sink = _written.Add;
        RuleLog.DebugOn = () => _debug;
    }

    [TearDown]
    public void Disconnect()
    {
        RuleLog.Sink = _oldSink;
        RuleLog.DebugOn = _oldDebugOn;
    }

    [Test]
    public void Due_FirstCallTrue_ThenFalseInsideTheWindow()
    {
        string key = "RuleLogTests.window." + Guid.NewGuid();
        Assert.That(RuleLog.Take(key, 60d), Is.True, "the first call is due");
        Assert.That(RuleLog.Take(key, 60d), Is.False, "inside the window it is not");
    }

    [Test]
    public void Due_ZeroSeconds_AlwaysDue()
    {
        string key = "RuleLogTests.zero." + Guid.NewGuid();
        Assert.That(RuleLog.Take(key, 0d), Is.True);
        Assert.That(RuleLog.Take(key, 0d), Is.True);
    }

    [Test]
    public void Due_DebugOff_NeverDue()
    {
        _debug = false;
        Assert.That(RuleLog.Take("RuleLogTests.off." + Guid.NewGuid(), 0d), Is.False);
    }

    [Test]
    public void Due_DoesNotUseUpTheEverySlotOfTheSameKey()
    {
        string key = "RuleLogTests.every." + Guid.NewGuid();
        Assert.That(RuleLog.Take(key, 60d), Is.True);
        Assert.That(RuleLog.Every(key, 60d, "the line"), Is.True, "the guarded Every still writes");
        Assert.That(_written, Is.EqualTo(new[] { "the line" }));
    }

    [Test]
    public void Due_Unconnected_NeverDue()
    {
        RuleLog.Sink = null;
        Assert.That(RuleLog.Take("RuleLogTests.none." + Guid.NewGuid(), 0d), Is.False);
    }
}
