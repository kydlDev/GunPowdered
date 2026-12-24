// MusketEdgeTests.cs - The musket rules at their exact limits: stroke times, negative times and the first action

using GunPowdered.Features.Musket.Domain;

namespace GunPowdered.Tests.Unit;

/// <summary>The musket rules at their exact limits: stroke times, negative times and the first action.</summary>
[TestFixture]
public class MusketEdgeTests
{
    private const float QuarterStroke = 0.70710678f;

    [TestCase(0.15f, 0.6f)]
    [TestCase(0.3f, 1.2f)]
    [TestCase(0.3f, 0.05f)]
    [TestCase(0.3f, 0.013f)]
    public void Stroke_AQuarterIn_TooShortAStrokeCountsAsTheNormalOne(float seconds, float strokeSeconds)
    {
        Assert.That(MusketPoseRules.Stroke(seconds, strokeSeconds), Is.EqualTo(QuarterStroke).Within(1e-3f));
    }

    [TestCase(1.2f, 0.6f, 2)]
    [TestCase(1.2f, 1.2f, 1)]
    [TestCase(1.2f, 0.05f, 1)]
    [TestCase(1.2f, 0.013f, 1)]
    public void CartridgesDue_TooShortAStrokeCountsAsTheNormalOne(float now, float strokeSeconds, int expected)
    {
        Assert.That(MusketRules.CartridgesDue(0f, now, strokeSeconds), Is.EqualTo(expected));
    }

    [TestCase(-1f, 0f)]
    [TestCase(0.5f, 0.5f)]
    [TestCase(2f, 1f)]
    public void Clamp01_StaysInside(float value, float expected)
    {
        Assert.That(MusketPoseRules.Clamp01(value), Is.EqualTo(expected));
    }

    [Test]
    public void NegativeTime_MovesNothing()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MusketPoseRules.NextCarry(0.5f, true, -1f), Is.EqualTo(0.5f));
            Assert.That(MusketPoseRules.NextCarry(0.5f, false, -1f), Is.EqualTo(0.5f));
            Assert.That(MusketPoseRules.FollowFactor(0.1f, -1f), Is.EqualTo(1f));
        }
    }

    [Test]
    public void ActionNumberZero_IsARealAction()
    {
        bool start = MusketPoseRules.IsNewAction(0, 2, out int seen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(start, Is.True);
            Assert.That(seen, Is.Zero);
        }
    }

    [TestCase(-1f, 10f)]
    [TestCase(1f, -10f)]
    public void Recoil_NegativeInput_NeverPushes(float metres, float mass)
    {
        Assert.That(MusketRules.RecoilPushForce(metres, mass, 0f), Is.Zero);
    }

    [Test]
    public void ShotInterval_IsOver_ExactlyAtItsEnd()
    {
        Assert.That(MusketRules.ShotIntervalOver(MusketRules.ShotIntervalSeconds, 0f), Is.True);
    }
}
