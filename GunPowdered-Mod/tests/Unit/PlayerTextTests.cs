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
using NUnit.Framework;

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
        List<string> lost = UiText.En.Where(row => !row.Value.Contains("{") && Table.Find(row.Value) == null)
            .Select(row => row.Key).ToList();

        Assert.That(lost, Is.Empty);
    }
}
