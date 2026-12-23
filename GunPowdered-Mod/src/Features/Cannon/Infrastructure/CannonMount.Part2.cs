// CannonMount.Part2.cs - more members of CannonMount (class split: no class over 500 lines)

using GunPowdered.Integrations.Valheim;
using System;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

internal sealed partial class CannonMount
{
    private bool Mount(Player p, CannonStatus s)
    {
        string why =
            CannonStateRules.WhyNotMount(s, CannonInventory.Count(p.GetInventory(), GunPowderedPrefabs.Cannon) > 0);
        if (why != null)
        {
            bool tell = CannonMountText.Tell(p, why);
            if (RuleLog.Due("CannonMount.Mount:191", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Mount:191", RuleLog.StatusSeconds,
                    $"CannonMount.Mount: returns {tell} because why != null (line 191)");
            }

            return tell;
        }

        if (!CannonInventory.Take(p.GetInventory(), GunPowderedPrefabs.Cannon, 1))
        {
            bool mountResult = CannonMountText.Tell(p, CannonStateRules.NeedCannon);
            if (RuleLog.Due("CannonMount.Mount:192", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Mount:192", RuleLog.StatusSeconds,
                    $"CannonMount.Mount: returns {mountResult} because !CannonInventory.Take(p.GetInventory(), " +
                        $"GunPowderedPrefabs.Cannon, 1) (line 192)");
            }

            return mountResult;
        }

        Claim();
        _nview.GetZDO().Set(KeyMounted, true);
        _nview.GetZDO().Set(KeyLoaded, false);
        ModLog.Verbose("CannonMount: cannon mounted at " + transform.position.ToString("0.0"));
        p.Message(MessageHud.MessageType.TopLeft, PlayerText.Shown(ItemCatalog.Cannon.Name + " mounted"));
        if (RuleLog.Due("CannonMount.Mount:198", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Mount:198", RuleLog.StatusSeconds,
                $"CannonMount.Mount: returns true (line 198) - p={RuleLog.Shown(p)}, s={RuleLog.Shown(s)}");
        }

        return true;
    }

    private bool Unmount(Player p, CannonStatus s)
    {
        string why = CannonStateRules.WhyNotUnmount(s);
        if (why != null || Loading)
        {
            bool unmount = CannonMountText.Tell(p, why ?? "Wait for the loading to finish");
            if (RuleLog.Due("CannonMount.Unmount:204", RuleLog.StatusSeconds))
            {
                ModLog.Every("CannonMount.Unmount:204", RuleLog.StatusSeconds,
                    $"CannonMount.Unmount: returns {unmount} because why != null || _loading (line 204)");
            }

            return unmount;
        }

        if (CannonAim.Current == this)
        {
            CannonAim.End("the cannon was taken off");
        }

        Claim();
        _nview.GetZDO().Set(KeyMounted, false);
        _nview.GetZDO().Set(KeyLoaded, false);
        CannonInventory.Give(p, GunPowderedPrefabs.Cannon, 1);
        if (s.Loaded)
        {
            GiveLoad(p);
        }

        ModLog.Verbose("CannonMount: cannon taken off" + (s.Loaded ? " with its load" : ""));
        p.Message(MessageHud.MessageType.TopLeft, PlayerText.Shown(ItemCatalog.Cannon.Name + " taken off"));
        if (RuleLog.Due("CannonMount.Unmount:213", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.Unmount:213", RuleLog.StatusSeconds,
                $"CannonMount.Unmount: returns true (line 213) - p={RuleLog.Shown(p)}, s={RuleLog.Shown(s)}");
        }

        return true;
    }

    /// <summary>The ball in the barrel (D-145; a cannon loaded before D-145 holds an Iron Cannon Ball).</summary>
    internal string LoadedBall()
    {
        if (RuleLog.Due("CannonMount.LoadedBall", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMount.LoadedBall", RuleLog.StatusSeconds,
                $"CannonMount.LoadedBall - tick {System.Environment.TickCount}");
        }

        return CannonAmmoRules.LoadedOrOld(IsValid ? _nview.GetZDO().GetString(KeyBall) : "");
    }
}
