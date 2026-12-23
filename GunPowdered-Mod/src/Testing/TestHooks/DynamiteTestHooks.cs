// DynamiteTestHooks.cs - TestLab hooks for the Dynamite (D-100). Setting it down and lighting it call the real ...

using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Dynamite.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the Dynamite (D-100). Setting it down and lighting it call the real code (DynamiteSetup.Place,
///     DynamiteCharge.Light) as the local player; only the distance is longer than a player would use, so the test
///     player stands outside the blast.
/// </summary>
internal static partial class DynamiteTestHooks
{
    private static Vector3? _placed;
    private static float _ground = float.NaN;
    private static int _blastsAtLight;
    private static readonly List<GameObject> Pieces = new();

    /// <summary>"stick S, radius R, damage D tier T, creatures C, crater W x H".</summary>
    [TestHook("GunPowdered.dynamiteInfo")]
    private static string Info()
    {
        if (RuleLog.Due("DynamiteTestHooks.Info", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteTestHooks.Info", RuleLog.StatusSeconds, "DynamiteTestHooks.Info()");
        }

        if (DynamiteSetup.Explosion == null)
        {
            return "no blast";
        }

        Aoe props = DynamiteSetup.Explosion.GetComponent<Aoe>();
        Transform child = DynamiteSetup.Explosion.transform.Find("gp_creature_blast");
        Aoe creatures = child != null ? child.GetComponent<Aoe>() : null;
        TerrainOp dig = DynamiteSetup.Crater != null ? DynamiteSetup.Crater.GetComponent<TerrainOp>() : null;
        return "stick " + (DynamiteSetup.Stick != null) + ", radius " + props.m_radius.ToString("0.#") + ", damage " +
               props.m_damage.m_blunt.ToString("0") + " tier " + props.m_toolTier
               + ", props " + props.m_hitProps + " chars " + props.m_hitCharacters
               + ", creatures " + (creatures != null
                   ? creatures.m_damage.m_blunt.ToString("0") + " chars " + creatures.m_hitCharacters + " props " +
                     creatures.m_hitProps
                   : "none")
               + ", crater " + (dig != null
                   ? (dig.m_settings.m_raiseRadius * 2f).ToString("0.0") + " x " +
                     (-dig.m_settings.m_raiseDelta).ToString("0.0")
                   : "none");
    }

    /// <summary>
    ///     Diagnostics for the dynamite in the hand (T-009j): where the equipped stick's model is, in the world, in the
    ///     hand joint's space and against the forearm. Logged too. Returns the same text.
    /// </summary>
    [TestHook("GunPowdered.dynamiteHandState")]
    private static string HandState()
    {
        Player p = Player.m_localPlayer;
        VisEquipment vis = p != null ? p.GetComponent<VisEquipment>() : null;
        if (vis == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("DynamiteTestHooks.HandState: returns \"no player\" because vis == null (line 41)");
            }

            return "no player";
        }

        var inst = AccessTools.Field(typeof(VisEquipment), "m_rightItemInstance")
            ?.GetValue(vis) as GameObject; // private in the game
        if (inst == null)
        {
            inst = AccessTools.Field(typeof(VisEquipment), "m_leftItemInstance")?.GetValue(vis) as GameObject;
        }

        if (inst == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "DynamiteTestHooks.HandState: returns \"nothing in the hand\" because inst == null (line 44)");
            }

            return "nothing in the hand";
        }

        Transform model = inst.transform.Find("gp_model");
        if (model == null)
        {
            model = inst.GetComponentInChildren<Renderer>() != null
                ? inst.GetComponentInChildren<Renderer>().transform
                : null;
        }

        Transform hand = inst.transform.parent;
        string s = "hand item " + inst.name + ", on " + (hand != null ? hand.name : "?") + " local " +
                   inst.transform.localPosition.ToString("0.000") + " rot " +
                   inst.transform.localEulerAngles.ToString("0")
                   + ", model " + (model != null ? model.name : "none");
        if (model != null)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (r.enabled)
                {
                    if (any)
                    {
                        b.Encapsulate(r.bounds);
                    }
                    else
                    {
                        b = r.bounds;
                        any = true;
                    }
                }
            }

            Vector3 fore = hand != null && hand.parent != null
                ? (hand.position - hand.parent.position).normalized
                : Vector3.zero;
            Vector3 axis = model.up;
            s += ", model local " + model.localPosition.ToString("0.000") + ", centre in hand space " +
                 (any && hand != null ? hand.InverseTransformPoint(b.center).ToString("0.000") : "?")
                 + ", length axis " + axis.ToString("0.00") + ", angle to forearm " +
                 (fore != Vector3.zero ? Vector3.Angle(axis, fore).ToString("0") : "?") + " deg, hand world " +
                 (hand != null ? hand.position.ToString("0.00") : "?");
        }

        ModLog.Info("DynamiteTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     A stick ends up <paramref name="metres" /> in front of where the player stands, set down the way a PLAYER
    ///     can (user 2026-11-24: "tests that test things that might not happen"): a player always sets it 1.2 m in
    ///     front (GunPowdered.Features.Dynamite.Domain.DynamiteRules.PlaceDistance, the attack button), so the player
    ///     first steps forward to 1.2 m short of the spot, presses attack (the game's StartAttack - DynamiteAttackPatch
    ///     - kneel and all), and, unless <paramref name="stay" />, steps back to where it stood. Returns what the
    ///     attack's placement returned ("placed at (...)" or why not).
    /// </summary>
    [TestHook("GunPowdered.dynamitePlaceAt")]
    private static string PlaceAt(double metres, bool stay = false)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.PlaceAt(metres={metres}, stay={stay})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            ModLog.Verbose("DynamiteTestHooks.PlaceAt: returns \"no player\" because Player.m_localPlayer == null");
            return "no player";
        }

        Vector3 start = p.transform.position, fwd = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized;
        float walk = Mathf.Max(0f, (float)metres - DynamiteRules.PlaceDistance);
        if (walk > 0.01f)
        {
            StepTo(p, start + fwd * walk);
        }

        DynamiteSetup.LastPlace = "";
        p.StartAttack(null, false); // the attack button: DynamiteAttackPatch -> DynamiteSetup.Place(player) at 1.2 m
        string r = DynamiteSetup.LastPlace.Length > 0
            ? DynamiteSetup.LastPlace
            : "the attack did not reach the placement (dynamite not in hand?)";
        DynamiteCharge c = Nearest(p.transform.position + fwd * DynamiteRules.PlaceDistance);
        _placed = c != null ? c.transform.position : null;
        if (!stay && walk > 0.01f)
        {
            StepTo(p, start);
        }

        ModLog.Verbose(
            $"DynamiteTestHooks.PlaceAt: walked {walk:0.0} m, {(stay ? "stays there" : "walked back")}, placement: " +
                $"{r} - returns it");
        return r;
    }

    // Moves the player over the (loaded, level) arena ground a few metres, as walking there would; keeps the facing.
    private static void StepTo(Player p, Vector3 to)
    {
        if (Heightmap.GetHeight(to, out float h))
        {
            to.y = h;
        }

        p.transform.position = to;
        Rigidbody body = p.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.position = to;
            body.linearVelocity = Vector3.zero;
        }

        Physics.SyncTransforms();
        ModLog.Verbose("DynamiteTestHooks.StepTo: player now at " + to.ToString("0.00"));
    }

    /// <summary>Uses the stick that was set down, as the local player (the real Interact). Returns "lit" or why
    /// not.</summary>
    [TestHook("GunPowdered.dynamiteLight")]
    private static string Light()
    {
        if (RuleLog.Due("DynamiteTestHooks.Light", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteTestHooks.Light", RuleLog.StatusSeconds, "DynamiteTestHooks.Light()");
        }

        DynamiteCharge c = _placed.HasValue ? Nearest(_placed.Value) : null;
        if (c == null)
        {
            if (RuleLog.Due("DynamiteTestHooks.Light:107", RuleLog.StatusSeconds))
            {
                ModLog.Every("DynamiteTestHooks.Light:107", RuleLog.StatusSeconds,
                    "DynamiteTestHooks.Light: returns \"no stick\" because c == null (line 107)");
            }

            return "no stick";
        }

        _blastsAtLight = DynamiteCharge.Blasts;
        string why = c.Light(Player.m_localPlayer);
        string lightResult = why ?? "lit";
        if (RuleLog.Due("DynamiteTestHooks.Light:110", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteTestHooks.Light:110", RuleLog.StatusSeconds,
                $"DynamiteTestHooks.Light: returns {lightResult} (line 110)");
        }

        return lightResult;
    }

    /// <summary>
    ///     D-158: the light red sparkle of the stick the test set down: "sparkle shown|hidden, playing P, colour RGBA"
    ///     or "no stick".
    /// </summary>
    [TestHook("GunPowdered.dynamiteSparkle")]
    private static string Sparkle()
    {
        ModLog.Verbose("DynamiteTestHooks.Sparkle()");
        DynamiteCharge c = _placed.HasValue ? Nearest(_placed.Value) : null;
        string s = c == null ? "no stick" : c.SparkleReport();
        ModLog.Info("DynamiteTestHooks.Sparkle: returns " + s);
        return s;
    }

    /// <summary>D-158: the emote the local player is in (the game's synced emote): "emote NAME" or "emote
    /// none".</summary>
    [TestHook("GunPowdered.playerEmote")]
    private static string Emote()
    {
        ModLog.Verbose("DynamiteTestHooks.Emote()");
        Player p = Player.m_localPlayer;
        ZNetView nv = p != null ? p.GetComponent<ZNetView>() : null;
        string e = nv != null && nv.IsValid() ? nv.GetZDO().GetString(ZDOVars.s_emote) : "";
        string s = "emote " + (string.IsNullOrEmpty(e) ? "none" : e);
        ModLog.Info("DynamiteTestHooks.Emote: returns " + s);
        return s;
    }

    /// <summary>Sticks of dynamite within 20 m of where the test set one down.</summary>
    [TestHook("GunPowdered.dynamiteSticks")]
    private static int Sticks()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.Sticks()");
        }

        int n = 0;
        foreach (DynamiteCharge c in Object.FindObjectsByType<DynamiteCharge>(FindObjectsSortMode.None))
        {
            if (!_placed.HasValue || Vector3.Distance(c.transform.position, _placed.Value) < 20f)
            {
                n++;
            }
        }

        int sticks = n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.Sticks: returns {sticks} (line 145)");
        }

        return sticks;
    }

    /// <summary>Blasts since the test lit the stick.</summary>
    [TestHook("GunPowdered.dynamiteBlastsSinceLight")]
    private static int BlastsSinceLight()
    {
        return DynamiteCharge.Blasts - _blastsAtLight;
    }

    /// <summary>Remembers the ground height where the stick stands. Returns "marked H".</summary>
    [TestHook("GunPowdered.dynamiteGroundMark")]
    private static string GroundMark()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.GroundMark()");
        }

        if (!_placed.HasValue)
        {
            return "no stick";
        }

        _ground = Ground(_placed.Value);
        string groundMark = float.IsNaN(_ground) ? "ground not loaded" : "marked " + _ground.ToString("0.00");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.GroundMark: returns {groundMark} (line 160)");
        }

        return groundMark;
    }

    /// <summary>
    ///     True when the ground where the stick stood is at least <paramref name="metres" /> lower than marked (the
    ///     hole).
    /// </summary>
    [TestHook("GunPowdered.dynamiteHoleAtLeast")]
    private static bool HoleAtLeast(double metres)
    {
        if (!_placed.HasValue || float.IsNaN(_ground))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "DynamiteTestHooks.HoleAtLeast: returns false because !_placed.HasValue || float.IsNaN(_ground) " +
                        "(line 167)");
            }

            return false;
        }

        float now = Ground(_placed.Value);
        ModLog.Info("DynamiteTestHooks: ground " + _ground.ToString("0.00") + " -> " + now.ToString("0.00") +
                    " at the stick");
        return !float.IsNaN(now) && _ground - now >= metres;
    }

    /// <summary>
    ///     Undoes the hole with KydlCore's lab terrain restore (D-175: the one restore of the lab, zone-keyed, the same
    ///     that runs at every test start): every changed zone near the stick gets the template's terrain back. Returns
    ///     "reset N zone(s) put back to the template".
    /// </summary>
    [TestHook("GunPowdered.dynamiteTerrainReset")]
    private static string TerrainReset()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.TerrainReset()");
        }

        if (!_placed.HasValue)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "DynamiteTestHooks.TerrainReset: returns \"no stick\" because !_placed.HasValue (line 179)");
            }

            return "no stick";
        }

        int restored = TestTerrainRestore.Run(ModContexts.For(typeof(DynamiteTestHooks)), _placed.Value);
        string terrainReset = "reset " + restored + " zone(s) put back to the template";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.TerrainReset: returns {terrainReset} (line 181)");
        }

        return terrainReset;
    }

    /// <summary>"back" when the ground at the stick is again within 5 cm of the marked height, else how far it
    /// differs.</summary>
    [TestHook("GunPowdered.dynamiteGroundBack")]
    private static string GroundBack()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.GroundBack()");
        }

        if (!_placed.HasValue || float.IsNaN(_ground))
        {
            return "nothing marked";
        }

        float now = Ground(_placed.Value);
        string groundBack = Mathf.Abs(now - _ground) <= 0.05f
            ? "back"
            : "differs by " + (now - _ground).ToString("0.00") + " m";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.GroundBack: returns {groundBack} (line 195)");
        }

        return groundBack;
    }
}
