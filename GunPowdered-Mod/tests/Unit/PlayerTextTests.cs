// PlayerTextTests.cs - every sentence the rules can tell a player is in the text table, so it can be translated

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Ui;

namespace GunPowdered.Tests.Unit;

[TestFixture]
public class PlayerTextTests
{
    private static readonly TextMatch Table = new(UiText.En);

    private static IEnumerable<string> Sentences()
    {
        Type[] rules =
        {
            typeof(CannonStateRules), typeof(DynamiteRules), typeof(AsksvinTowRules), typeof(AsksvinReverseRules),
            typeof(MobileCannonFireRules)
        };
        IEnumerable<string> constants = rules
            .SelectMany(r => r.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue())
            .Where(s => s.Contains(" "));
        return constants.Concat(new[]
        {
            MusketRules.Full, MusketRules.NoCartridges, MusketRules.Empty, MusketRules.NotAimed,
            MusketRules.ReloadSwimming, MusketRules.ReloadInAir
        });
    }

    [TestCaseSource(nameof(Sentences))]
    public void EverySentenceOfTheRules_IsInTheTextTable(string sentence)
    {
        Assert.That(Table.Find(sentence), Is.Not.Null, "not in UiText.En: nobody could translate it");
    }

    [TestCase("Wears a cannon harness", "name_wearing_harness")]
    [TestCase("Upgrades 1/5: up to 20 Bat Guano + 20 Water + 8 Wood -> 10 Saltpeter, 25 min", "name_upgrades")]
    [TestCase("Leaching 5 Saltpeter (3 min left)", "name_time_left")]
    [TestCase("Cannot start yet: Needs 5 more Bat Guano, 5 more Water and 2 more Wood", "name_cannot_start")]
    [TestCase("Starting", "name_starting")]
    [TestCase("Needs 5 more Bat Guano, 5 more Water and 2 more Wood", "msg_needs_three")]
    [TestCase("Needs 5 more Water and 2 more Wood", "msg_needs_two")]
    [TestCase("Needs 2 more Wood", "msg_needs_one")]
    public void StationAndHarnessTexts_AreInTheTextTable(string sentence, string key)
    {
        Assert.That(Table.Find(sentence)?.Key, Is.EqualTo("gunpowdered_" + key));
    }

    [Test]
    public void SentencesWithValues_GiveTheValuesBack()
    {
        TextHit ring = Table.Find(AsksvinTowRules.NoAnimal(12f)), aim = Table.Find(MusketRules.AimFirst("Mouse3"));

        Assert.That(ring.Values, Is.EqualTo(new[] { "12" }));
        Assert.That(aim.Values, Is.EqualTo(new[] { "Mouse3" }));
        Assert.That(Table.Find("something the mod never says"), Is.Null);
    }

    [Test]
    public void EveryEntry_IsFoundByItsOwnEnglishText()
    {
        var lost = UiText.En.Where(row => !row.Value.Contains("{") && Table.Find(row.Value) == null)
            .Select(row => row.Key).ToList();

        Assert.That(lost, Is.Empty);
    }
}
