// MusketReloader.cs - The musket's reload (D-087, D-095): the reload key ([Musket] Reload Key, MusketInput; ...

using System;
using System.Collections;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The musket's reload (D-087, D-095): the reload key ([Musket] Reload Key, MusketInput; D-100) starts it; one
///     Paper Cartridge goes from the backpack into the musket at the end of each 1.2 s ramrod stroke, until it holds 5,
///     the backpack has none left, the player fires, or the musket is put away. What is loaded stays. The arms play the
///     reload strokes meanwhile. Sits on the local player only.
/// </summary>
internal sealed class MusketReloader : MonoBehaviour
{
    private bool _active;
    private int _done;
    private Player _player;
    private float _started;
    private float _stroke = MusketRules.ReloadSecondsPerCartridge;

    /// <summary>Why the last reload ended (for test hooks).</summary>
    internal static string LastEnd { get; private set; } = "no reload yet";

    /// <summary>What the last automatic reload after a shot did (for test hooks).</summary>
    internal static string LastAuto { get; private set; } = "no automatic reload yet";

    /// <summary>What the last press of the reload key did (for test hooks).</summary>
    internal static string LastBegin { get; private set; } = "not pressed yet";

    private static string Start(Player player)
    {
        MusketReloader r = player.GetComponent<MusketReloader>();
        if (r == null)
        {
            r = player.gameObject.AddComponent<MusketReloader>();
        }

        r._player = player;
        r._started = Time.time;
        r._done = 0;
        r._active = true;

        // D-157: the Muskets skill sets the time per cartridge (1.8 s at level 0 .. 1.2 s at level 100), fixed for this
        // reload
        r._stroke = SkillRules.MusketReloadSeconds(GunSkills.Level(player, GunSkills.Muskets));
        MusketRig rig = player.GetComponent<MusketRig>();
        if (rig != null)
        {
            rig.Play(MusketAction.Reload, r._stroke);
        }

        ModLog.Verbose($"MusketReloader.Start: {player.GetPlayerName()}, {r._stroke:0.00} s per cartridge (Muskets " +
                       $"skill), returns reloading");
        return "reloading";
    }

    private void Update()
    {
        if (_active)
        {
            ItemDrop.ItemData musket = MusketGun.Held(_player);
            string moving = musket != null
                ? MusketRules.WhyNotReloadMoving(_player.IsOnGround(), _player.IsSwimming())
                : null;
            if (musket == null)
            {
                End("the musket was put away");
            }
            else if (moving != null)
            {
                // D-155: a jump or a swim stops the reload (running does not); what is in stays in
                _player.Message(MessageHud.MessageType.Center, PlayerText.Shown(moving));
                End(moving);
            }
            else
            {
                Ram(musket);
            }
        }

        if (RuleLog.Take("MusketReloader.Update", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Update", RuleLog.StatusSeconds,
                $"MusketReloader.Update: reloading {_active}, {_done} cartridge(s) in");
        }
    }

    /// <summary>Puts the cartridges in that are due by now; ends when the musket is full or none is left.</summary>
    private void Ram(ItemDrop.ItemData musket)
    {
        int due = MusketRules.CartridgesDue(_started, Time.time, _stroke);
        string why = MusketRules.WhyNotReload(MusketGun.Loaded(musket), Carried(_player));
        while (_done < due && why == null)
        {
            int loaded = MusketGun.Loaded(musket) + 1;
            _player.GetInventory().RemoveItem(CartridgeName(), 1);
            MusketGun.SetLoaded(musket, loaded);
            _done++;

            // D-157: each cartridge rammed home trains Muskets a little
            GunSkills.Raise(_player, GunSkills.Muskets, SkillRules.GainCartridge);
            why = MusketRules.WhyNotReload(loaded, Carried(_player));
            ModLog.Verbose($"MusketReloader: cartridge {_done} in, loaded {loaded}, {Carried(_player)} left in the " +
                           $"backpack");
        }

        if (why != null)
        {
            End(why);
        }

        if (RuleLog.Take("musket-reload", 1d))
        {
            ModLog.Every("musket-reload", 1d,
                $"MusketReloader.Ram: {Time.time - _started:0.0} s in, {_done} of {due} due cartridge(s) in");
        }
    }

    /// <summary>True while this player reloads.</summary>
    internal static bool IsReloading(Player player)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketReloader.IsReloading(player={RuleLog.Shown(player)})");
        }

        MusketReloader r = player != null ? player.GetComponent<MusketReloader>() : null;
        bool isReloading = r != null && r._active;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketReloader.IsReloading: returns {isReloading} (line 31)");
        }

        return isReloading;
    }

    /// <summary>
    ///     The reload key. Expected outcome: "reloading", "already reloading", or why not (full, no cartridges - also
    ///     told on screen).
    /// </summary>
    internal static string Begin(Player player)
    {
        if (RuleLog.Take("MusketReloader.Begin", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Begin", RuleLog.StatusSeconds,
                $"MusketReloader.Begin(player={RuleLog.Shown(player)})");
        }

        LastBegin = BeginCore(player);
        string begin = LastBegin;
        if (RuleLog.Take("MusketReloader.Begin:39", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Begin:39", RuleLog.StatusSeconds,
                $"MusketReloader.Begin: returns {begin} (line 39)");
        }

        return begin;
    }

    /// <summary>
    ///     D-182: called after the local player's shot. When the shot left the musket empty and the player carries a
    ///     cartridge, the reload starts by itself after the fire pose (<see cref="MusketRules.AutoReloadDelay" />),
    ///     exactly as if the reload key was pressed. Expected outcome: "starts in N s" or why not.
    /// </summary>
    internal static string AfterShot(Player player, int left)
    {
        int carried = player != null ? Carried(player) : 0;
        if (player == null || !MusketRules.AutoReloads(left, carried))
        {
            if (player == null)
            {
                LastAuto = "no player";
            }
            else if (left > 0)
            {
                LastAuto = left + " still loaded";
            }
            else
            {
                LastAuto = "no cartridges";
            }

            ModLog.Decision("musket auto reload", "no", $"{left} left, carries {carried} cartridge(s) - {LastAuto}");
            return LastAuto;
        }

        Plugin.Instance.StartCoroutine(AutoReload(player));
        LastAuto = "starts in " + MusketRules.AutoReloadDelay.ToString("0.00") + " s";
        ModLog.Decision("musket auto reload", "yes",
            $"empty after the shot, carries {carried} cartridge(s) - {LastAuto}");
        return LastAuto;
    }

    private static IEnumerator AutoReload(Player player)
    {
        yield return new WaitForSeconds(MusketRules.AutoReloadDelay);
        if (player == null || player.IsDead())
        {
            ModLog.Verbose($"MusketReloader.AutoReload: the player is gone or dead - stops (yield break) - " +
                           $"player={RuleLog.Shown(player)}");
            yield break;
        }

        LastAuto = "began: " + Begin(player);
        ModLog.Info("MusketReloader: automatic reload after the last shot - " + LastAuto);
    }

    private static string BeginCore(Player player)
    {
        ItemDrop.ItemData musket = MusketGun.Held(player);
        string result;
        if (musket == null)
        {
            result = "no musket in hand";
        }
        else if (IsReloading(player))
        {
            result = "already reloading";
        }
        else
        {
            result = WhyNotNow(player, MusketGun.Loaded(musket)) ?? Start(player);
        }

        ModLog.Verbose($"MusketReloader.BeginCore: musket in hand {musket != null}, returns {result}");
        return result;
    }

    /// <summary>D-155: reloading while running is fine, not while swimming or in the air. Told on screen.</summary>
    private static string WhyNotNow(Player player, int loaded)
    {
        int carried = Carried(player);
        string why = MusketRules.WhyNotReloadMoving(player.IsOnGround(), player.IsSwimming()) ??
                     MusketRules.WhyNotReload(loaded, carried);
        if (why != null)
        {
            player.Message(MessageHud.MessageType.Center, PlayerText.Shown(why));
        }

        ModLog.Decision("musket reload", why == null ? "start" : "refused",
            $"loaded {loaded}/{MusketRules.Capacity}, carries {carried} cartridge(s) - {why ?? "nothing in the way"}");
        return why;
    }

    /// <summary>
    ///     Stops a running reload (a shot, the musket put away). Expected outcome: true when one was running.
    /// </summary>
    internal static bool Stop(Player player, string why)
    {
        MusketReloader r = player != null ? player.GetComponent<MusketReloader>() : null;
        if (r == null || !r._active)
        {
            ModLog.Verbose("MusketReloader: Stop (" + why + ") - no reload running");
            return false;
        }

        r.End("stopped by " + why);
        if (RuleLog.Take("MusketReloader.Stop:91", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Stop:91", RuleLog.StatusSeconds,
                $"MusketReloader.Stop: returns true (line 91) - player={RuleLog.Shown(player)}, " +
                $"why={RuleLog.Shown(why)}");
        }

        return true;
    }

    private void End(string why)
    {
        _active = false;
        LastEnd = why + " after " + _done + " cartridge(s), loaded " + MusketGun.Loaded(MusketGun.Held(_player));
        MusketRig rig = _player != null ? _player.GetComponent<MusketRig>() : null;
        if (rig != null && rig.CurrentAction == MusketAction.Reload)
        {
            rig.Play(MusketAction.Hold);
        }

        ModLog.Verbose("MusketReloader: " + LastEnd);
    }

    /// <summary>How many Paper Cartridges the player carries.</summary>
    internal static int Carried(Player player)
    {
        if (RuleLog.Take("MusketReloader.Carried", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Carried", RuleLog.StatusSeconds,
                $"MusketReloader.Carried(player={RuleLog.Shown(player)})");
        }

        string name = CartridgeName();
        int carriedResult = player != null && name != null ? player.GetInventory().CountItems(name) : 0;
        if (RuleLog.Take("MusketReloader.Carried:141", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.Carried:141", RuleLog.StatusSeconds,
                $"MusketReloader.Carried: returns {carriedResult} (line 141)");
        }

        return carriedResult;
    }

    private static string CartridgeName()
    {
        if (RuleLog.Take("MusketReloader.CartridgeName", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.CartridgeName", RuleLog.StatusSeconds,
                $"MusketReloader.CartridgeName - tick {Environment.TickCount}");
        }

        GameObject prefab = ObjectDB.instance != null
            ? ObjectDB.instance.GetItemPrefab(GunPowderedPrefabs.PaperCartridge)
            : null;
        ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
        string cartridgeName = drop != null ? drop.m_itemData.m_shared.m_name : null;
        if (RuleLog.Take("MusketReloader.CartridgeName:149", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketReloader.CartridgeName:149", RuleLog.StatusSeconds,
                $"MusketReloader.CartridgeName: returns {cartridgeName} (line 149)");
        }

        return cartridgeName;
    }
}
