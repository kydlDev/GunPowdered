// AshlandsTestHooks.Part2.cs - more members of AshlandsTestHooks (class split: no class over 500 lines)

using System.Collections.Generic;
using System.Linq;
using System;
using GunPowdered.Core;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class AshlandsTestHooks
{
    private const float SameHealth = 0.5f;
    private const float CoverSeconds = 100f;
    private const float FireHeight = 0.4f;
    private const float NearMetres = 40f;

    /// <summary>
    ///     Places a plain wooden wall 2.5 m beside the cannon spot (the comparison piece). Returns "wall placed at (x,
    ///     y, z)" or why not.
    /// </summary>
    [TestHook("GunPowdered.testWallPlace")]
    private static string TestWallPlace()
    {
        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(WallPrefab) : null;
        if (p == null || prefab == null)
        {
            ModLog.Verbose(
                "AshlandsTestHooks.TestWallPlace: returns \"no player or no wall prefab\" because p == null || " +
                    "prefab == null (line 208)");
            return "no player or no wall prefab";
        }

        Vector3 at = _spot == Vector3.zero
            ? p.transform.position + p.transform.forward * 4f + p.transform.rotation * Vector3.left * 2.5f
            : _spot + Vector3.left * 2.5f;
        at.y = Ground(at);
        _wall = Object.Instantiate(prefab, at, p.transform.rotation);
        Piece piece = _wall.GetComponent<Piece>();
        ZNetView pnv = _wall.GetComponent<ZNetView>();
        if (piece != null && pnv != null &&
            pnv.IsValid()) // the creator the game's build gives (as CannonTestHooks does)
        {
            pnv.GetZDO().Set(ZDOVars.s_creator, p.GetPlayerID());
            AccessTools.Field(typeof(Piece), "m_creator").SetValue(piece, p.GetPlayerID());
        }

        string s = "wall placed at " + at.ToString("F1");
        ModLog.Info("AshlandsTestHooks: " + s);
        return s;
    }

    /// <summary>Notes the health of the cannon and the wall now. Returns "marked cannon C, wall W".</summary>
    [TestHook("GunPowdered.healthMark")]
    private static string HealthMark()
    {
        _cannonBefore = Health(MobileCannonTestHooks.Cannon);
        _wallBefore = Health(_wall);
        string s = $"marked cannon {_cannonBefore:0}, wall {_wallBefore:0}";
        ModLog.Info("AshlandsTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     "cannon same|lost X, wall same|lost Y" since healthMark (current health from the piece's ZDO, the game's own
    ///     record).
    /// </summary>
    [TestHook("GunPowdered.healthCompare")]
    private static string HealthCompare()
    {
        float c = Health(MobileCannonTestHooks.Cannon), w = Health(_wall);
        string s = "cannon " + Lost(_cannonBefore, c) + ", wall " + Lost(_wallBefore, w);
        ModLog.Info("AshlandsTestHooks: " + s +
                    $" (cannon {_cannonBefore:0} -> {c:0}, wall {_wallBefore:0} -> {w:0}; wall {WearState(_wall)}; " +
                        $"cannon {WearState(MobileCannonTestHooks.Cannon)})");
        return s;
    }

    /// <summary>
    ///     The game's own Ashlands bookkeeping of a piece (private WearNTear fields): biome, in Ashlands, ash roof and
    ///     what counts as its roof.
    /// </summary>
    private static string WearState(GameObject piece)
    {
        WearNTear w = piece != null ? piece.GetComponent<WearNTear>() : null;
        if (w == null)
        {
            if (RuleLog.Due("AshlandsTestHooks.WearState:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("AshlandsTestHooks.WearState:none", RuleLog.StatusSeconds,
                    "AshlandsTestHooks.WearState: returns \"gone\" because there is no WearNTear");
            }

            return "gone";
        }

        var t = Traverse.Create(w);
        GameObject roof = t.Field("m_ashroof").GetValue<GameObject>();
        Transform holder = roof != null ? roof.transform.parent : null;
        string holderName = holder != null ? holder.name : "-";
        string roofText = roof != null ? $"{roof.name} under {holderName}" : "none";
        string s =
            $"biome {t.Field("m_biome").GetValue<Heightmap.Biome>()}, in Ashlands " +
            $"{t.Field("m_inAshlands").GetValue<bool>()}, ash roof {t.Field("m_haveAshRoof").GetValue<bool>()} " +
            $"({roofText}), lava {t.Field("m_lavaValue").GetValue<float>():0.00}";
        if (RuleLog.Due("AshlandsTestHooks.WearState", RuleLog.StatusSeconds))
        {
            ModLog.Every("AshlandsTestHooks.WearState", RuleLog.StatusSeconds,
                $"AshlandsTestHooks.WearState: returns {s}");
        }

        return s;
    }

    // a piece that burned down is gone (null, NaN health): it lost all it had (a19ash3: the wall on lava, 270 ->
    // destroyed within a second)
    private static string Lost(float before, float now)
    {
        string lostChoice;
        if (float.IsNaN(before))
        {
            lostChoice = "unknown";
        }
        else if (float.IsNaN(now))
        {
            lostChoice = "lost " + before.ToString("0") + " (destroyed)";
        }
        else if (before - now < SameHealth)
        {
            lostChoice = "same";
        }
        else
        {
            lostChoice = "lost " + (before - now).ToString("0");
        }

        return lostChoice;
    }

    private static float Health(GameObject piece)
    {
        if (piece == null)
        {
            if (RuleLog.Due("AshlandsTestHooks.Health:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("AshlandsTestHooks.Health:none", RuleLog.StatusSeconds,
                    "AshlandsTestHooks.Health: returns NaN because piece == null (line 261)");
            }

            return float.NaN;
        }

        WearNTear w = piece.GetComponent<WearNTear>();
        ZNetView v = piece.GetComponent<ZNetView>();
        float h;
        if (w == null)
        {
            h = float.NaN;
        }
        else if (v != null && v.IsValid())
        {
            h = v.GetZDO().GetFloat(ZDOVars.s_health, w.m_health);
        }
        else
        {
            h = w.m_health;
        }

        if (RuleLog.Due("AshlandsTestHooks.Health", RuleLog.StatusSeconds))
        {
            ModLog.Every("AshlandsTestHooks.Health", RuleLog.StatusSeconds,
                $"AshlandsTestHooks.Health: returns {h} for {piece.name}");
        }

        return h;
    }

    /// <summary>
    ///     Runs the game's own roof check (WearNTear.UpdateCover, public) on the cannon and the wall now. The game runs
    ///     it with a frame's delta about once a second and acts after 4 s summed (WearNTearUpdater), so a new piece's
    ///     "ash roof" stays at its start value (true) for minutes (a19ash8: wall and cannon "ash roof True (none)"
    ///     after 50 s). Returns "roof checked: wall roof R, cannon roof C".
    /// </summary>
    [TestHook("GunPowdered.coverCheckNow")]
    private static string CoverCheckNow()
    {
        WearNTear wall = _wall != null ? _wall.GetComponent<WearNTear>() : null;
        WearNTear cannon = MobileCannonTestHooks.Cannon != null
            ? MobileCannonTestHooks.Cannon.GetComponent<WearNTear>()
            : null;
        if (wall == null || cannon == null)
        {
            ModLog.Verbose("AshlandsTestHooks.CoverCheckNow: returns why not because wall == null || cannon == null");
            return $"wall {wall != null}, cannon {cannon != null}";
        }

        wall.UpdateCover(CoverSeconds);
        cannon.UpdateCover(CoverSeconds);
        string s =
            $"roof checked: wall roof {Traverse.Create(wall).Field("m_haveAshRoof").GetValue<bool>()}, cannon roof " +
                $"{Traverse.Create(cannon).Field("m_haveAshRoof").GetValue<bool>()}";
        ModLog.Info("AshlandsTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     Sets the game's Ashlands ash damage (% of the max health every 5 s without a roof). Returns "ash damage OLD
    ///     -> NEW".
    /// </summary>
    [TestHook("GunPowdered.ashDamage")]
    private static string AshDamage(double value)
    {
        if (Game.instance == null)
        {
            ModLog.Verbose("AshlandsTestHooks.AshDamage: returns \"no game\" because Game.instance == null (line 289)");
            return "no game";
        }

        float old = Game.instance.m_ashDamage;
        if (float.IsNaN(_ashBefore))
        {
            _ashBefore = old;
        }

        Game.instance.m_ashDamage = (float)value;
        string s = $"ash damage {old:0.##} -> {value:0.##}";
        ModLog.Info("AshlandsTestHooks: " + s);
        return s;
    }

    /// <summary>
    ///     Lights the game's own spreading fire (the prefab the Ashlands cinders start, found by its Fire component) at
    ///     the foot of the cannon and of the wall. Returns "fire PREFAB at cannon and wall" or why not.
    /// </summary>
    [TestHook("GunPowdered.fireAtBoth")]
    private static string FireAtBoth()
    {
        GameObject fire = null;
        if (ZNetScene.instance != null)
        {
            foreach (GameObject g in ZNetScene.instance.m_prefabs)
            {
                if (g != null && g.GetComponent<Fire>() != null)
                {
                    fire = g;
                    ModLog.Verbose("AshlandsTestHooks.FireAtBoth: stops the search (break) because " + g.name +
                                   " has the game's Fire");
                    break;
                }
            }
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        if (fire == null || cannon == null || _wall == null)
        {
            ModLog.Verbose(
                $"AshlandsTestHooks.FireAtBoth: returns why not because fire == null || cannon == null || _wall == " +
                    $"null (fire {fire != null}, cannon {cannon != null}, wall {_wall != null}) (line 310)");
            return $"fire {fire != null}, cannon {cannon != null}, wall {_wall != null}";
        }

        Object.Instantiate(fire, cannon.transform.position + Vector3.up * FireHeight, Quaternion.identity);
        Object.Instantiate(fire, _wall.transform.position + Vector3.up * FireHeight, Quaternion.identity);
        string s = "fire " + fire.name + " at cannon and wall";
        ModLog.Info("AshlandsTestHooks: " + s);
        return s;
    }

    /// <summary>Removes the comparison wall. Returns "wall removed" or "no wall".</summary>
    [TestHook("GunPowdered.testWallRemove")]
    private static string TestWallRemove()
    {
        // a test that failed half way left its spot, its goal or the raised ash damage behind (a19ash2: the next test's
        // wall went to the old Ashlands spot)
        if (Game.instance != null && !float.IsNaN(_ashBefore))
        {
            Game.instance.m_ashDamage = _ashBefore;
            _ashBefore = float.NaN;
        }

        _spot = Vector3.zero;
        _goal = Vector3.zero;
        bool there = _wall != null;
        int fires = 0;
        if (there)
        {
            RemoveObject(_wall);
            _wall = null;
            fires = PutFiresOut();
        }

        ModLog.Info($"AshlandsTestHooks.TestWallRemove: a wall was there {there}, {fires} fire(s) put out");
        return there ? "wall removed" : "no wall";
    }

    private static int PutFiresOut()
    {
        Player p = Player.m_localPlayer;
        List<Fire> near = Object.FindObjectsByType<Fire>(FindObjectsSortMode.None).Where(f =>
            p == null || Vector3.Distance(f.transform.position, p.transform.position) <= NearMetres).ToList();
        near.ForEach(f => RemoveObject(f.gameObject));
        ModLog.Verbose($"AshlandsTestHooks.PutFiresOut: returns {near.Count}");
        return near.Count;
    }

    private static void RemoveObject(GameObject go)
    {
        ZNetView view = go.GetComponent<ZNetView>();
        bool networked = view != null && view.IsValid();
        if (networked)
        {
            view.ClaimOwnership();
            view.Destroy();
        }
        else
        {
            Object.Destroy(go);
        }

        ModLog.Verbose($"AshlandsTestHooks.RemoveObject: networked {networked}");
    }
}
