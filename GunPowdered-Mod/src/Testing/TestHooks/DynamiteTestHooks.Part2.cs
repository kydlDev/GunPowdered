// DynamiteTestHooks.Part2.cs - more members of DynamiteTestHooks (class split: no class over 500 lines)

using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Dynamite.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

internal static partial class DynamiteTestHooks
{
    private const float UnhurtShare = 0.999f;
    private const float FarMetres = 30f;

    /// <summary>Places a piece <paramref name="metres" /> to the right of the stick. Returns "placed
    /// &lt;prefab&gt;".</summary>
    [TestHook("GunPowdered.placePieceNearDynamite")]
    private static string PlacePieceNear(string prefab, double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.PlacePieceNear(prefab={prefab}, metres={metres})");
        }

        Player p = Player.m_localPlayer;
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (!_placed.HasValue || p == null || source == null)
        {
            string placePieceNear = "no stick or no prefab " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"DynamiteTestHooks.PlacePieceNear: returns {placePieceNear} because !_placed.HasValue || p == " +
                        $"null || source == null (line 205)");
            }

            return placePieceNear;
        }

        Vector3 at = _placed.Value + p.transform.right * (float)metres;
        float g = Ground(at);
        if (!float.IsNaN(g))
        {
            at.y = g;
        }

        GameObject go = Object.Instantiate(source, at, Quaternion.LookRotation(-p.transform.forward));
        if (go != null)
        {
            Pieces.Add(go);
        }

        string placePieceNearResult = go != null ? "placed " + prefab : "could not place " + prefab;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.PlacePieceNear: returns {placePieceNearResult} (line 211)");
        }

        return placePieceNearResult;
    }

    /// <summary>True when the piece the test placed was damaged or destroyed by the blast.</summary>
    [TestHook("GunPowdered.dynamitePieceHurt")]
    private static bool PieceHurt()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.PieceHurt()");
        }

        foreach (GameObject go in Pieces)
        {
            if (go == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose("DynamiteTestHooks.PieceHurt: returns true because go == null (line 221)");
                }

                return true;
            } // destroyed

            WearNTear w = go.GetComponent<WearNTear>();
            if (w != null && w.GetHealthPercentage() < UnhurtShare)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "DynamiteTestHooks.PieceHurt: returns true because w != null && w.GetHealthPercentage() < " +
                            "0.999f (line 223)");
                }

                return true;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.PieceHurt: returns false (line 225)");
        }

        return false;
    }

    /// <summary>Removes what placePieceNearDynamite placed. Returns "removed N".</summary>
    [TestHook("GunPowdered.dynamiteRemovePieces")]
    private static string RemovePieces()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.RemovePieces()");
        }

        int n = 0;
        foreach (GameObject go in Pieces)
        {
            if (go == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "DynamiteTestHooks.RemovePieces: skips to the next item (continue) because go == null (line " +
                            "236)");
                }

                continue;
            }

            ZNetView nv = go.GetComponent<ZNetView>();
            if (nv != null && nv.IsValid())
            {
                nv.ClaimOwnership();
                ZNetScene.instance.Destroy(go);
            }
            else
            {
                Object.Destroy(go);
            }

            n++;
        }

        Pieces.Clear();
        string removePieces = "removed " + n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.RemovePieces: returns {removePieces} (line 243)");
        }

        return removePieces;
    }

    /// <summary>
    ///     True when the nearest living creature of this prefab lost between <paramref name="min" /> and
    ///     <paramref name="max" /> health (the creatures' share of the blast is a fifth of the building damage). Logs
    ///     the numbers.
    /// </summary>
    [TestHook("GunPowdered.creatureLostBetween")]
    private static bool CreatureLostBetween(string prefab, double min, double max)
    {
        Player p = Player.m_localPlayer;
        Character best = null;
        float bestDist = 40f;
        foreach (Character c in Character.GetAllCharacters())
        {
            if (c == null || c.IsDead() || Utils.GetPrefabName(c.gameObject) != prefab)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "DynamiteTestHooks.CreatureLostBetween: skips to the next item (continue) because c == null " +
                            "|| c.IsDead() || Utils.GetPrefabName(c.gameObject) != prefab (line 258)");
                }

                continue;
            }

            float d = p != null ? Vector3.Distance(p.transform.position, c.transform.position) : 0f;
            if (d < bestDist)
            {
                best = c;
                bestDist = d;
            }
        }

        if (best == null)
        {
            ModLog.Info("DynamiteTestHooks: no living " + prefab);
            return false;
        }

        float lost = best.GetMaxHealth() - best.GetHealth();
        ModLog.Info("DynamiteTestHooks: " + prefab + " lost " + lost.ToString("0.0") + " of " +
                    best.GetMaxHealth().ToString("0"));
        return lost >= min && lost <= max;
    }

    /// <summary>
    ///     Removes every unlit or lit charge (stick or pack) within 30 m of the local player, so a visual test leaves
    ///     none for the next test. Returns "removed N".
    /// </summary>
    [TestHook("GunPowdered.dynamiteRemoveSticks")]
    private static string RemoveSticks()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.RemoveSticks()");
        }

        Player p = Player.m_localPlayer;
        int n = 0;
        foreach (DynamiteCharge c in Object.FindObjectsByType<DynamiteCharge>(FindObjectsSortMode.None))
        {
            if (p != null && Vector3.Distance(c.transform.position, p.transform.position) > FarMetres)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "DynamiteTestHooks.RemoveSticks: skips to the next item (continue) because p != null && " +
                            "Vector3.Distance(c.transform.position, p.transform.position) > 30f (line 277)");
                }

                continue;
            }

            ZNetView v = c.GetComponent<ZNetView>();
            if (v != null && v.IsValid())
            {
                v.ClaimOwnership();
                ZNetScene.instance.Destroy(c.gameObject);
            }
            else
            {
                Object.Destroy(c.gameObject);
            }

            n++;
        }

        string removeSticks = "removed " + n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.RemoveSticks: returns {removeSticks} (line 282)");
        }

        return removeSticks;
    }

    /// <summary>
    ///     What the local player holds in the right hand: the item's prefab name and whether its model is shown, or
    ///     "none" (also no model).
    /// </summary>
    [TestHook("GunPowdered.rightHand")]
    private static string RightHand()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("DynamiteTestHooks.RightHand()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("DynamiteTestHooks.RightHand: returns \"no player\" because p == null (line 291)");
            }

            return "no player";
        }

        var item = AccessTools.Field(typeof(Humanoid), "m_rightItem")
            .GetValue(p) as ItemDrop.ItemData; // private in the game
        VisEquipment vis = p.GetComponent<VisEquipment>();
        GameObject inst = vis != null
            ? AccessTools.Field(typeof(VisEquipment), "m_rightItemInstance")?.GetValue(vis) as GameObject
            : null;
        string s;
        if (item == null)
        {
            s = "none";
        }
        else if (item.m_dropPrefab != null)
        {
            s = item.m_dropPrefab.name;
        }
        else
        {
            s = item.m_shared.m_name;
        }

        string rightHandResult = s + ", model " + (inst != null);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.RightHand: returns {rightHandResult} (line 296)");
        }

        return rightHandResult;
    }

    private static DynamiteCharge Nearest(Vector3 at)
    {
        if (RuleLog.Due("DynamiteTestHooks.Nearest", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteTestHooks.Nearest", RuleLog.StatusSeconds, $"DynamiteTestHooks.Nearest(at={at})");
        }

        DynamiteCharge best = null;
        float bestDist = 3f;
        foreach (DynamiteCharge c in Object.FindObjectsByType<DynamiteCharge>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(c.transform.position, at);
            if (d < bestDist)
            {
                best = c;
                bestDist = d;
            }
        }

        DynamiteCharge nearestResult = best;
        if (RuleLog.Due("DynamiteTestHooks.Nearest:309", RuleLog.StatusSeconds))
        {
            ModLog.Every("DynamiteTestHooks.Nearest:309", RuleLog.StatusSeconds,
                $"DynamiteTestHooks.Nearest: returns {nearestResult} (line 309)");
        }

        return nearestResult;
    }

    /// <summary>
    ///     D-182: remembers <paramref name="at" /> as the blast spot and its ground height, for blasts made by other
    ///     hooks (BlastDepthTestHooks). Returns "marked G" or why not.
    /// </summary>
    internal static string MarkAt(Vector3 at)
    {
        _placed = at;
        _ground = Ground(at);
        string markAt = float.IsNaN(_ground) ? "ground not loaded" : "marked " + _ground.ToString("0.00");
        ModLog.Verbose($"DynamiteTestHooks.MarkAt: returns {markAt} (line 311)");
        return markAt;
    }

    internal static float Ground(Vector3 at)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.Ground(at={at})");
        }

        float h;
        float groundResult = ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h)
            ? h
            : float.NaN;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"DynamiteTestHooks.Ground: returns {groundResult} (line 316)");
        }

        return groundResult;
    }
}
