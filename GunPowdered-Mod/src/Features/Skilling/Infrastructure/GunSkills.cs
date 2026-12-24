// GunSkills.cs - D-157 (user 2026-11-23): the three GunPowdered skills in the game's Skills window - ...

using System;
using GunPowdered.Core;
using GunPowdered.Integrations.Items;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Skilling.Infrastructure;

/// <summary>
///     D-157 (user 2026-11-23): the three GunPowdered skills in the game's Skills window - Explosives, Muskets, Cannons
///     - registered once at start with KydlCore's KySkills (the identifiers never change: they are what the players'
///     saved skill levels are kept under). The values per level: SkillRules. A skill's level is known only on its
///     player's own client (the game does not sync skills), so everything that depends on it is worked out there and
///     the result is synced (a fuse end, a stroke length).
/// </summary>
internal static class GunSkills
{
    internal const string ExplosivesId = "com.kydldev.GunPowdered.Explosives",
        MusketsId = "com.kydldev.GunPowdered.Muskets",
        CannonsId = "com.kydldev.GunPowdered.Cannons";

    private static bool _registered;

    internal static Skills.SkillType Explosives { get; private set; }
    internal static Skills.SkillType Muskets { get; private set; }
    internal static Skills.SkillType Cannons { get; private set; }

    /// <summary>
    ///     Registers the three skills (Plugin.Awake, after the bundle loaded: the icons are the items' icons). Expected
    ///     outcome: true when registered.
    /// </summary>
    internal static bool Register()
    {
        if (_registered)
        {
            ModLog.Verbose($"GunSkills.Register: already registered - returns true - tick {Environment.TickCount}");
            return true;
        }

        Explosives = Add(ExplosivesId, "Explosives",
            "Dynamite and grenades: a higher level burns the fuse faster (dynamite 5 s at level 0 to 3 s at level " +
            "100, a landed grenade 3 s to 1 s). Lighting or throwing one trains it.",
            GunPowderedPrefabs.Dynamite);
        Muskets = Add(MusketsId, "Muskets",
            "The Iron Musket: a higher level reloads faster (1.8 s per cartridge at level 0 to 1.2 s at level 100). " +
            "Each hit on a creature and each cartridge loaded trains it.",
            GunPowderedPrefabs.Musket);
        Cannons = Add(CannonsId, "Cannons",
            "The Cannon and the Mobile Cannon: a higher level loads faster (4 s at level 0 to 2.5 s at level 100) " +
            "and hits harder (blunt damage up to x1.5). Each shot trains it.",
            GunPowderedPrefabs.CannonBall);
        _registered = true;
        ModLog.Info("GunSkills: Explosives " + (int)Explosives + ", Muskets " + (int)Muskets + ", Cannons " +
                    (int)Cannons + " registered");
        return true;
    }

    private static Skills.SkillType Add(string id, string name, string description, string iconItem)
    {
        Sprite icon = BundleVisuals.Icon(iconItem);
        if (icon == null)
        {
            ModLog.Warn("GunSkills: no icon for the " + name + " skill (item " + iconItem + " has none in the bundle)");
        }

        Skills.SkillType type = KySkills.Add(id, name, description, icon, 1f);
        ModLog.Verbose("GunSkills.Add: " + name + " -> " + (int)type);
        return type;
    }

    /// <summary>
    ///     The player's level (0 .. 100) in a GunPowdered skill; 0 without a player. Only right on the player's own
    ///     client.
    /// </summary>
    internal static float Level(Character who, Skills.SkillType skill)
    {
        float level = who != null && _registered ? who.GetSkillLevel(skill) : 0f;
        if (RuleLog.Take("GunSkills.Level", RuleLog.StatusSeconds))
        {
            ModLog.Every("GunSkills.Level", RuleLog.StatusSeconds,
                "GunSkills.Level: " + (who != null ? who.name : "nobody") + " skill " + (int)skill + " = " +
                level.ToString("0.0"));
        }

        return level;
    }

    /// <summary>
    ///     Raises a GunPowdered skill for a player (the game's own RaiseSkill: its gain, its level-up message).
    ///     Expected outcome: true when raised.
    /// </summary>
    internal static bool Raise(Character who, Skills.SkillType skill, float amount)
    {
        if (who == null || !_registered || amount <= 0f)
        {
            ModLog.Verbose($"GunSkills.Raise: nothing raised (no player, not registered or no amount) - returns " +
                           $"false - who={RuleLog.Shown(who)}, skill={RuleLog.Shown(skill)}, " +
                           $"amount={RuleLog.Shown(amount)}");
            return false;
        }

        who.RaiseSkill(skill, amount);
        ModLog.Verbose("GunSkills.Raise: " + who.name + " skill " + (int)skill + " +" + amount);
        return true;
    }
}
