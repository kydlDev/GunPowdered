// MineRockBlastPatch.cs - D-182: a blast (HitData with a radius) on a mine rock (copper, tin, big rocks) hits ...

using System;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     D-182: a blast (HitData with a radius) on a mine rock (copper, tin, big rocks) hits EVERY rock piece within its
///     reach. The game searches with a 128-collider buffer (<see cref="BlastRockRules" />); when that buffer would be
///     full this prefix does the same search with a big buffer and damages each piece once, exactly like the game does
///     below the limit. Below the limit the game's own code runs.
/// </summary>
[HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Damage))]
internal static class MineRockBlastPatch
{
    private const double FullLogSeconds = 5d;

    private static readonly Collider[] Found = new Collider[2048];
    private static readonly List<Collider> Pieces = new();

    private static readonly AccessTools.FieldRef<MineRock5, ZNetView> View =
        AccessTools.FieldRefAccess<MineRock5, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<MineRock5, bool> AllDestroyed =
        AccessTools.FieldRefAccess<MineRock5, bool>("m_allDestroyed");

    private static readonly FieldInfo
        Areas = AccessTools.Field(typeof(MineRock5), "m_hitAreas"); // List<MineRock5.HitArea>, a private type

    private static readonly Func<MineRock5, Collider, int> AreaIndex =
        AccessTools.MethodDelegate<Func<MineRock5, Collider, int>>(
            AccessTools.Method(typeof(MineRock5), "GetAreaIndex"));

    private static int _mask;

    [HarmonyPrefix]
    private static bool Prefix(MineRock5 __instance, HitData hit)
    {
        bool blast = __instance != null && hit != null && hit.m_radius > 0f && IsReady(__instance);
        int n = blast ? Look(__instance, hit) : 0;
        bool ours = blast && BlastRockRules.GameMissesPieces(n);
        if (ours)
        {
            int hitPieces = HitPieces(__instance, hit, PiecesOf(__instance.transform, n));
            ModLog.Decision("blast on mine rock", "all pieces",
                $"{__instance.name}: {n} colliders in {hit.m_radius:0.#} m (the game's buffer holds " +
                $"{BlastRockRules.GameBuffer}), {Pieces.Count} rock pieces found, {hitPieces} hit");
        }

        if (RuleLog.Due("MineRockBlastPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("MineRockBlastPatch.Prefix", RuleLog.StatusSeconds,
                $"MineRockBlastPatch.Prefix: a blast {blast}, {n} collider(s), the game does it itself {!ours}");
        }

        return !ours;
    }

    private static bool IsReady(MineRock5 rock)
    {
        ZNetView view = View(rock);
        bool ready = view != null && view.IsValid() && Areas != null && Areas.GetValue(rock) != null;
        if (RuleLog.Due("MineRockBlastPatch.IsReady", RuleLog.StatusSeconds))
        {
            ModLog.Every("MineRockBlastPatch.IsReady", RuleLog.StatusSeconds,
                $"MineRockBlastPatch.IsReady: {rock.name}, returns {ready}");
        }

        return ready;
    }

    /// <summary>Fills the big buffer with the game's own MineRock5 mask; returns how many colliders are in
    /// it.</summary>
    private static int Look(MineRock5 rock, HitData hit)
    {
        if (_mask == 0)
        {
            _mask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
        }

        int n = Physics.OverlapSphereNonAlloc(hit.m_point, hit.m_radius, Found, _mask);
        if (n == Found.Length && ModLog.IsDue("MineRockBlastPatch.full", FullLogSeconds))
        {
            ModLog.Warn($"MineRockBlastPatch: {n} colliders fill the big buffer too - pieces of {rock.name} may " +
                        $"still be missed");
        }

        ModLog.Verbose($"MineRockBlastPatch.Look: {rock.name}, radius {hit.m_radius:0.#} m, returns {n}");
        return n;
    }

    private static List<Collider> PiecesOf(Transform rock, int n)
    {
        Pieces.Clear();
        for (int i = 0; i < n; i++)
        {
            Transform parent = Found[i].transform.parent;
            bool ofRock = parent == rock || (parent != null && parent.parent == rock);
            if (ofRock && !Pieces.Contains(Found[i]))
            {
                Pieces.Add(Found[i]);
            }
        }

        ModLog.Verbose($"MineRockBlastPatch.PiecesOf: {rock.name}, returns {Pieces.Count} piece(s)");
        return Pieces;
    }

    private static int HitPieces(MineRock5 rock, HitData hit, List<Collider> pieces)
    {
        ZNetView view = View(rock);
        int done = 0;
        for (int i = 0; i < pieces.Count && !AllDestroyed(rock); i++)
        {
            int area = AreaIndex(rock, pieces[i]);
            if (area >= 0)
            {
                view.InvokeRPC("RPC_Damage", hit, area);
                done++;
            }
        }

        ModLog.Verbose($"MineRockBlastPatch.HitPieces: {rock.name}, returns {done} of {pieces.Count}");
        return done;
    }
}
