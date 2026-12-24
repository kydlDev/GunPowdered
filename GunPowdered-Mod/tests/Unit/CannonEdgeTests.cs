// CannonEdgeTests.cs - The cannon rules at their exact limits: refused inputs, the crank steps and the smallest scroll

using System;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.MobileCannon.Domain;

namespace GunPowdered.Tests.Unit;

/// <summary>The cannon rules at their exact limits: refused inputs, the crank steps and the smallest scroll.</summary>
[TestFixture]
public class CannonEdgeTests
{
    [Test]
    public void HitCheck_Text_NamesEveryFact()
    {
        string text = new HitCheck(true, false, true, false).ToString();
        Assert.That(text, Is.EqualTo("enemy True, shooter PvP False, player True, target PvP False"));
    }

    [TestCase(0f, 9.81f, 9.46f, "range", "the range must be above 0")]
    [TestCase(50f, 0f, 9.46f, "gravity", "the gravity must be above 0")]
    [TestCase(50f, 9.81f, 0f, "pitchDegrees", "the pitch must be between 0 and 90 degrees")]
    [TestCase(50f, 9.81f, 90f, "pitchDegrees", "the pitch must be between 0 and 90 degrees")]
    public void SpeedForRange_Refusal_SaysWhy(float range, float gravity, float pitch, string name, string why)
    {
        ArgumentOutOfRangeException refusal =
            Assert.Throws<ArgumentOutOfRangeException>(() => CannonRules.SpeedForRange(range, gravity, pitch));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(refusal.ParamName, Is.EqualTo(name));
            Assert.That(refusal.Message, Does.StartWith(why));
        }
    }

    [TestCase(10f, 2, 3f, 16f)]
    [TestCase(10f, -2, 3f, 4f)]
    [TestCase(10f, 2, -3f, 16f)]
    [TestCase(10f, 2, 0.5f, 11f)]
    [TestCase(18f, 2, 3f, 20f)]
    [TestCase(2f, -2, 3f, 0f)]
    public void Turn_EveryNotch_IsOneStep_InsideTheLimits(float pitch, int notches, float step, float expected)
    {
        Assert.That(MobileCannonAimRules.Turn(pitch, notches, step, 0f, 20f), Is.EqualTo(expected).Within(1e-4f));
    }

    [TestCase(0.001f, 0)]
    [TestCase(-0.001f, 0)]
    [TestCase(0.0011f, 1)]
    [TestCase(-0.0011f, -1)]
    public void Notches_SmallestScroll_IsNotATurn(float scroll, int expected)
    {
        Assert.That(MobileCannonAimRules.Notches(scroll), Is.EqualTo(expected));
    }
}
