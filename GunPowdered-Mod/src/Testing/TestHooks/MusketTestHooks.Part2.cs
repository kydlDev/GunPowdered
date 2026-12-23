// MusketTestHooks.Part2.cs - more members of MusketTestHooks (class split: no class over 500 lines)

using System;
using System.IO;
using System.Text;
using BepInEx;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Musket.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

internal static partial class MusketTestHooks
{
    /// <summary>
    ///     Presses the attack button (secondary = false: fire, the way the game does: Humanoid.StartAttack, so
    ///     MusketAttackPatch runs) or the reload key (secondary = true: the same code the [Musket] Reload Key runs,
    ///     D-100). Returns what the press did, the load and whether a reload runs: "&lt;result&gt;; loaded N; reloading
    ///     B" (D-095).
    /// </summary>
    [TestHook("GunPowdered.musketPress")]
    private static string Press(bool secondary)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.Press(secondary={secondary})");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.Press: returns \"no player\" because p == null (line 171)");
            }

            return "no player";
        }

        if (secondary)
        {
            MusketInput.ReloadPressed(p);
        }
        else
        {
            p.StartAttack(null, false);
        }

        string result = secondary ? MusketReloader.LastBegin : MusketGun.LastAttempt;
        string pressed = result + "; loaded " + MusketGun.Loaded(MusketGun.Held(p)) + "; reloading " +
                         MusketReloader.IsReloading(p);
        ModLog.Verbose("MusketTestHooks.Press: returns " + pressed);
        return pressed;
    }

    /// <summary>
    ///     Presses the game's secondary attack (middle mouse) with the musket in hand: it must do nothing now (D-100).
    ///     Returns "loaded N; reloading B".
    /// </summary>
    [TestHook("GunPowdered.musketSecondaryAttack")]
    private static string SecondaryAttack()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.SecondaryAttack()");
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.SecondaryAttack: returns \"no player\" because p == null (line 186)");
            }

            return "no player";
        }

        p.StartAttack(null, true);
        string state = "loaded " + MusketGun.Loaded(MusketGun.Held(p)) + "; reloading " + MusketReloader.IsReloading(p);
        ModLog.Verbose("MusketTestHooks.SecondaryAttack: returns " + state);
        return state;
    }

    /// <summary>The key bound to the musket reload ([Musket] Reload Key).</summary>
    [TestHook("GunPowdered.musketReloadKey")]
    private static string ReloadKey()
    {
        return ModSettings.MusketReloadKey != null
            ? ModSettings.MusketReloadKey.Value.ToString()
            : "none";
    }

    /// <summary>
    ///     What the last reload start did (MusketReloader.Begin): "reloading", "already reloading", the refusal, or
    ///     "not pressed yet".
    /// </summary>
    [TestHook("GunPowdered.musketLastBegin")]
    private static string LastBegin()
    {
        return MusketReloader.LastBegin;
    }

    /// <summary>How many cartridges the musket in hand holds (-1 without a musket in hand).</summary>
    [TestHook("GunPowdered.musketLoaded")]
    private static int Loaded()
    {
        if (RuleLog.Due("MusketTestHooks.Loaded", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketTestHooks.Loaded", RuleLog.StatusSeconds, "MusketTestHooks.Loaded()");
        }

        ItemDrop.ItemData m = MusketGun.Held(Player.m_localPlayer);
        int loadedResult = m != null ? MusketGun.Loaded(m) : -1;
        if (RuleLog.Due("MusketTestHooks.Loaded:207", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketTestHooks.Loaded:207", RuleLog.StatusSeconds,
                $"MusketTestHooks.Loaded: returns {loadedResult} (line 207)");
        }

        return loadedResult;
    }

    /// <summary>Why the last reload ended and how many cartridges it moved in.</summary>
    [TestHook("GunPowdered.musketReloadEnd")]
    private static string ReloadEnd()
    {
        return MusketReloader.LastEnd;
    }

    /// <summary>
    ///     Whether the last bullet flew at least <paramref name="metres" /> from where it was fired (it may have hit
    ///     something since: then false unless it got that far before). Returns true / false.
    /// </summary>
    [TestHook("GunPowdered.musketBulletFlew")]
    private static bool BulletFlew(double metres)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.BulletFlew(metres={metres})");
        }

        GameObject b = MusketGun.LastBullet;
        if (b == null)
        {
            bool bulletFlew = MusketGun.LastBulletReach >= metres;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketTestHooks.BulletFlew: returns {bulletFlew} because b == null (line 223)");
            }

            return bulletFlew;
        }

        bool bulletFlewResult = Vector3.Distance(b.transform.position, MusketGun.LastMuzzle) >= metres ||
                                MusketGun.LastBulletReach >= metres;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.BulletFlew: returns {bulletFlewResult} (line 224)");
        }

        return bulletFlewResult;
    }
}
