// DepositMaker.cs - makes one deposit of the catalog (something to pick in the world) from a vanilla prefab

using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Integrations.KyRegistry;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Items;

/// <summary>
///     Deposits are Pickables: the vanilla Pickable respawns by itself, so the refill (D-154) is its respawn time.
/// </summary>
internal static class DepositMaker
{
    private const double SecondsPerMinute = 60d;

    /// <summary>Expected outcome: true when the deposit was made and added to the network scene.</summary>
    internal static bool Make(ItemSpec s)
    {
        GameObject prefab = KyPrefabs.Clone(s.Id, s.CloneOf);
        if (prefab == null)
        {
            ModLog.Warn("DepositMaker: could not clone " + s.CloneOf + " for " + s.Id);
        }
        else
        {
            StopSmashing(prefab);
            Pickable pick = prefab.GetComponent<Pickable>();
            if (pick != null)
            {
                SetPick(s, pick);
            }

            BundleVisuals.Apply(s.Id, prefab);
            HideWhenPicked(prefab, pick);
            KyPrefabs.Add(prefab);

            // listed in KY-Items (Materials); the prefab itself goes into the network scene through KyPrefabs
            KyItemsContributions.Contribute(s, prefab, false);
        }

        ModLog.Verbose($"DepositMaker.Make: {s.Id} from {s.CloneOf}, returns {prefab != null}");
        return prefab != null;
    }

    /// <summary>
    ///     The vanilla sulfur rock can also be smashed for its drops; a deposit of ours is only picked, with the tool
    ///     the PickablePatch asks for.
    /// </summary>
    private static void StopSmashing(GameObject prefab)
    {
        Destructible smash = prefab.GetComponent<Destructible>();
        if (smash != null)
        {
            Object.DestroyImmediate(smash);
        }

        DropOnDestroyed drops = prefab.GetComponent<DropOnDestroyed>();
        if (drops != null)
        {
            Object.DestroyImmediate(drops);
        }

        ModLog.Verbose($"DepositMaker.StopSmashing: {prefab.name}");
    }

    private static void SetPick(ItemSpec s, Pickable pick)
    {
        string yields = s.Id == GunPowderedPrefabs.GuanoDeposit ? GunPowderedPrefabs.BatGuano : ItemCatalog.Sulfur;
        GameObject drop = KyPrefabs.Get(yields);
        if (drop != null)
        {
            pick.m_itemPrefab = drop;
        }

        pick.m_amount = 1;
        pick.m_overrideName = s.Name; // else the hover still says "Sulfur Rock"

        // the vanilla sulfur rock also drops extra Sulfur from its own table: a mud pick gave 4 instead of 2 and a
        // guano pick dropped Sulfur (run core1)
        pick.m_extraDrops = new DropTable();
        pick.m_respawnTimeMinutes = (float)(DepositRefill.RefillAt(0d, ModSettings.DepositRefillDays.Value,
            DepositRefill.DefaultDayLengthSeconds) / SecondsPerMinute);
        pick.m_hideWhenPicked = null;
        ModLog.Verbose($"DepositMaker.SetPick: {s.Id} gives {yields} (found {drop != null}), respawn " +
                       $"{pick.m_respawnTimeMinutes:0.#} min");
    }

    /// <summary>
    ///     A deposit is hidden while it is not full (D-056 d): the Pickable hides its model when picked and shows it
    ///     again at the refill.
    /// </summary>
    private static void HideWhenPicked(GameObject prefab, Pickable pick)
    {
        Transform model = prefab.transform.Find("gp_model");
        bool hides = pick != null && model != null;
        if (hides)
        {
            pick.m_hideWhenPicked = model.gameObject;
        }

        ModLog.Verbose($"DepositMaker.HideWhenPicked: {prefab.name}, hides its model {hides}");
    }
}
