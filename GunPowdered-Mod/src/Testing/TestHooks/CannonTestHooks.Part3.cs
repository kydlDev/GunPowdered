// CannonTestHooks.Part3.cs - more members of CannonTestHooks (class split: no class over 500 lines)

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Cannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class CannonTestHooks
{
    private const float StockDropMetres = 4f;

    /// Removes the stock with the hammer's own remove (WearNTear.Remove: resources and the mounted cannon drop).
    /// Returns "removed".
    [TestHook("GunPowdered.cannonDismantle")]
    private static string Dismantle()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.Dismantle()");
        }

        WearNTear w = _stock != null ? _stock.GetComponent<WearNTear>() : null;
        if (w == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CannonTestHooks.Dismantle: returns \"no stock\" because w == null (line 218)");
            }

            return "no stock";
        }

        w.Remove();
        _stock = null;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CannonTestHooks.Dismantle: returns \"removed\" (line 221)");
        }

        return "removed";
    }

    /// Items of a prefab lying within 4 m of where the stock stood plus those the player already carries (the auto
    /// pickup takes drops at the feet).
    [TestHook("GunPowdered.recoveredNearStock")]
    private static int RecoveredNearStock(string prefab)
    {
        return Drops(prefab, _stockAt, StockDropMetres) + InvCount(prefab);
    }

    /// Puts a prefab (creature, tree or piece) on the shot line, distance metres in front of the stock, facing it.
    /// Creatures stand still.
    [TestHook("GunPowdered.cannonPlaceOnLine")]
    private static string PlaceOnLine(string prefab, double distance)
    {
        GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (go == null || _stock == null)
        {
            string placeOnLine = "no prefab " + prefab + " or no stock";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"CannonTestHooks.PlaceOnLine: returns {placeOnLine} because go == null || _stock == null (line " +
                        $"233)");
            }

            return placeOnLine;
        }

        Vector3 fwd = _stock.transform.forward;
        Vector3 at = _stock.transform.position + fwd * (float)distance;
        at.y = Ground(at);
        GameObject made = Object.Instantiate(go, at, Quaternion.LookRotation(-fwd));
        Placed.Add(made);
        Character c = made.GetComponent<Character>();
        if (c != null)
        {
            foreach (BaseAI ai in made.GetComponentsInChildren<BaseAI>())
            {
                ai.enabled = false;
            }

            FlightRecorder.Track(c, "cannon test target " + prefab,
                () => "AI off, stands on the shot line, health " + F(c.GetHealth()));
        }

        string standing;
        if (c != null)
        {
            standing = "creature";
        }
        else if (made.GetComponent<Piece>() != null)
        {
            standing = StandOnGround(made, at.y);
        }
        else
        {
            standing = "not a building piece, left as placed";
        }

        ModLog.Info("CannonTestHooks: placed " + prefab + " at " + F((float)distance) + " m on the line, " +
                    at.ToString("0.0") + ", " + standing);
        return "placed " + prefab;
    }
}
