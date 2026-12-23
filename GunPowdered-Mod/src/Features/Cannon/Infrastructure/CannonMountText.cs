// CannonMountText.cs - Short texts of the Cannon Stock

using GunPowdered.Integrations.Valheim;
using System;
using System.Globalization;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Cannon.Domain;
using GunPowdered.Features.Grenades.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Cannon.Infrastructure;

/// <summary>
///     Messages to the player and numbers as text for the Cannon Stock.
/// </summary>
internal static class CannonMountText
{
    internal static bool Tell(Player p, string why)
    {
        if (RuleLog.Due("CannonMountText.Tell", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMountText.Tell", RuleLog.StatusSeconds,
                $"CannonMountText.Tell(p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)})");
        }

        p.Message(MessageHud.MessageType.Center, PlayerText.Shown(why));
        if (RuleLog.Due("CannonMountText.Tell:397", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMountText.Tell:397", RuleLog.StatusSeconds,
                $"CannonMountText.Tell: returns false (line 397) - p={RuleLog.Shown(p)}, why={RuleLog.Shown(why)}");
        }

        return false;
    }

    internal static string Fmt(float f)
    {
        string fmtResult = f.ToString("0.0", CultureInfo.InvariantCulture);
        if (RuleLog.Due("CannonMountText.Fmt:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMountText.Fmt:6", RuleLog.StatusSeconds,
                $"CannonMountText.Fmt: returns {RuleLog.Shown(fmtResult)}");
        }

        return fmtResult;
    }

    internal static string StockName => ItemCatalog.CannonStock.Name;

    /// <summary>What the player sees looking at the stock, in his language.</summary>
    internal static string Hover(CannonStatus s, bool loading, bool aiming)
    {
        string text = Describe(s, loading, aiming);
        string shown = Localization.instance != null ? Localization.instance.Localize(PlayerText.Shown(text)) : text;
        if (RuleLog.Due("CannonMountText.Hover", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMountText.Hover", RuleLog.StatusSeconds,
                $"CannonMountText.Hover: {s}, returns {shown.Length} letters");
        }

        return shown;
    }

    internal static void TellLoaded(Player p)
    {
        p.Message(MessageHud.MessageType.TopLeft, PlayerText.Shown(ItemCatalog.Cannon.Name + " loaded"));
        ModLog.Verbose($"CannonMountText.TellLoaded: told {p.GetPlayerName()}");
    }

    private static string Describe(CannonStatus s, bool loading, bool aiming)
    {
        const string Use = "[<color=yellow><b>$KEY_Use</b></color>] ";
        const string TakeOff = "\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Take the cannon off";
        string text;
        if (!s.Mounted)
        {
            text = ItemCatalog.CannonStock.Name + "\n" + Use + "Mount " + ItemCatalog.Cannon.Name;
        }
        else if (loading)
        {
            text = ItemCatalog.Cannon.Name + " (loading ...)";
        }
        else if (s.Lit)
        {
            text = ItemCatalog.Cannon.Name + " (the fuse burns!)";
        }
        else if (!s.Loaded)
        {
            text = ItemCatalog.Cannon.Name + " (empty)\n" + Use + "Load (" + CannonLoading.PowderPerShot()
                + " Gunpowder + 1 " +
                   ItemCatalog.CannonBall.Name + " or better)" + TakeOff;
        }
        else
        {
            text = ItemCatalog.Cannon.Name + " (loaded)\n" + Use +
                   (aiming ? "Stop aiming" : "Aim") + TakeOff;
        }

        if (RuleLog.Due("CannonMountText.Describe", RuleLog.StatusSeconds))
        {
            ModLog.Every("CannonMountText.Describe", RuleLog.StatusSeconds,
                $"CannonMountText.Describe: returns '{text}'");
        }

        return text;
    }
}
