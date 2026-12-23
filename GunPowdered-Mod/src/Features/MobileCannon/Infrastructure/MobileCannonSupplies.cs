// MobileCannonSupplies.cs - what loading the Mobile Cannon takes from the player

using System;
using System.Collections;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Powder and balls of the Mobile Cannon. Expected outcome: one load takes the set amount of gunpowder and one
///     ball.
/// </summary>
internal static class MobileCannonSupplies
{
    internal static bool Tell(Player p, string why)
    {
        if (RuleLog.Take("MobileCannonSupplies.Tell", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonSupplies.Tell", RuleLog.StatusSeconds,
                $"MobileCannonSupplies.Tell(p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)})");
        }

        p.Message(MessageHud.MessageType.Center, PlayerText.Shown(why));
        if (RuleLog.Take("MobileCannonSupplies.Tell:212", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonSupplies.Tell:212", RuleLog.StatusSeconds,
                $"MobileCannonSupplies.Tell: returns false (line 212) - p={RuleLog.Shown(p)}, " +
                    $"why={RuleLog.Shown(why)}");
        }

        return false;
    }

    internal static int Powder()
    {
        int powderResult = Mathf.Max(1, ModSettings.MobileCannonPowderPerShot.Value);
        if (RuleLog.Take("MobileCannonSupplies.Powder:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonSupplies.Powder:6", RuleLog.StatusSeconds,
                $"MobileCannonSupplies.Powder: returns {RuleLog.Shown(powderResult)}");
        }

        return powderResult;
    }

    internal static string WhyNotLoad(Player p, bool loaded)
    {
        Inventory inv = p.GetInventory();
        string why = MobileCannonFireRules.WhyNotLoad(loaded, CannonInventory.Count(inv, GunPowderedPrefabs.Gunpowder),
            Powder(),
            CannonAmmoRules.CountTaken(CannonAmmoRules.MobileCannonMinTier, CannonInventory.BallsCarried(inv)));
        ModLog.Verbose($"MobileCannonSupplies.WhyNotLoad: loaded {loaded}, returns {why ?? "null"}");
        return why;
    }

    /// <summary>Takes one load out of the inventory. Expected outcome: the prefab name of the ball taken.</summary>
    internal static string Take(Player p)
    {
        Inventory inv = p.GetInventory();
        CannonInventory.Take(inv, GunPowderedPrefabs.Gunpowder, Powder());
        string ball = CannonAmmoRules.Choose(CannonAmmoRules.MobileCannonMinTier, CannonInventory.BallsCarried(inv));
        CannonInventory.Take(inv, ball, 1);
        ModLog.Verbose($"MobileCannonSupplies.Take: {Powder()} gunpowder, returns {ball}");
        return ball;
    }

    internal static void Drop(string ball, Vector3 at)
    {
        CannonInventory.Drop(ball, 1, at);
        CannonInventory.Drop(GunPowderedPrefabs.Gunpowder, Powder(), at);
        ModLog.Verbose($"MobileCannonSupplies.Drop: {ball} and {Powder()} gunpowder at {RuleLog.Shown(at)}");
    }

    internal static void TellLoaded(Player p)
    {
        p.Message(MessageHud.MessageType.TopLeft, Loc.T("gunpowdered_msg_cannon_loaded"));
        ModLog.Verbose($"MobileCannonSupplies.TellLoaded: {p.GetPlayerName()}");
    }

    internal static float LoadSeconds(Player p)
    {
        float seconds = SkillRules.CannonLoadSeconds(ModSettings.MobileCannonLoadSeconds.Value,
            GunSkills.Level(p, GunSkills.Cannons));
        ModLog.Verbose($"MobileCannonSupplies.LoadSeconds: returns {seconds:0.0}");
        return seconds;
    }
}
