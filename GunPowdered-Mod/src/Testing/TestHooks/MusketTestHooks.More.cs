// MusketTestHooks.More.cs - Musket test hooks, second half (G04 split)

using System;
using System.Collections.Generic;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using TMPro;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>Musket test hooks, second half (G04 split).</summary>
internal static partial class MusketTestHooks
{
    private static int _apiShots, _apiLastLeft = -1;

    private static bool _apiListening;

    // Open for the whole test session: the failing listener below makes ShotFired warn ON PURPOSE; the warning is
    // written as Info and counted here (T-023).
    private static ExpectedWarning _apiExpectedFailure;

    /// <summary>
    ///     Listens to the public GunPowderedApi.Musket.ShotFired like another mod would (D-097), plus one listener that
    ///     always throws (it must not stop the shot). Returns "listening".
    /// </summary>
    [TestHook("GunPowdered.apiShotListen")]
    private static string ApiShotListen()
    {
        _apiShots = 0;
        _apiLastLeft = -1;
        if (!_apiListening)
        {
            GunPowderedApi.Musket.ShotFired += s =>
            {
                _apiShots++;
                _apiLastLeft = s.CartridgesLeft;
            };
            GunPowderedApi.Musket.ShotFired += s =>
            {
                throw new InvalidOperationException("test listener that fails on purpose");
            };
            _apiExpectedFailure = ModLog.ExpectWarning("a listener failed");
            _apiListening = true;
        }

        ModLog.Verbose("GunPowdered.apiShotListen: listening, the failing listener's warning is expected");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.ApiShotListen: returns \"listening\" (line 249)");
        }

        return "listening";
    }

    /// <summary>The shots the API listener saw since apiShotListen: "N shot(s), last left L".</summary>
    [TestHook("GunPowdered.apiShots")]
    private static string ApiShots()
    {
        return _apiShots + " shot(s), last left " + _apiLastLeft + ", " +
               (_apiExpectedFailure == null ? 0 : _apiExpectedFailure.Count) + " expected listener warning(s)";
    }

    /// <summary>Sets the held musket's load through the public API and reads it back: "set S, read R" (-1 = not a
    /// musket).</summary>
    [TestHook("GunPowdered.apiSetLoaded")]
    private static string ApiSetLoaded(int loaded)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.ApiSetLoaded(loaded={loaded})");
        }

        ItemDrop.ItemData m = GunPowderedApi.Musket.HeldBy(Player.m_localPlayer);
        int set = GunPowderedApi.Musket.SetLoaded(m, loaded);
        string apiSetLoadedResult = "set " + set + ", read " + GunPowderedApi.Musket.GetLoaded(m);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.ApiSetLoaded: returns {apiSetLoadedResult} (line 263)");
        }

        return apiSetLoadedResult;
    }

    /// <summary>What the load counter next to the crosshair shows ("3/5"), or "hidden".</summary>
    [TestHook("GunPowdered.musketLoadText")]
    private static string LoadText()
    {
        return MusketAmmoHud.Current;
    }

    /// <summary>The key hint texts shown at the bottom right right now (active ones only), joined with " | ".</summary>
    [TestHook("GunPowdered.keyHintTexts")]
    private static string KeyHintTexts()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.KeyHintTexts()");
        }

        if (KeyHints.instance == null)
        {
            return "no key hints";
        }

        var texts = new List<string>();
        foreach (TMP_Text t in KeyHints.instance.GetComponentsInChildren<TMP_Text>(false))
        {
            if (!string.IsNullOrWhiteSpace(t.text) && !texts.Contains(t.text.Trim()))
            {
                texts.Add(t.text.Trim());
            }
        }

        string join = string.Join(" | ", texts);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.KeyHintTexts: returns {join} (line 279)");
        }

        return join;
    }

    /// <summary>
    ///     D-198: a press of the musket's gamepad button (action "aim" or "reload") through the same path as the real
    ///     gamepad read (no controller in the lab). Returns "aim -> ..." / "reload -> ..." with what the press did, or
    ///     "... -> nothing" (no musket, blocked, or Use while hovering something).
    /// </summary>
    [TestHook("GunPowdered.musketPadPress")]
    private static string MusketPadPress(string action)
    {
        bool reload = string.Equals(action, "reload", StringComparison.OrdinalIgnoreCase);
        string result = MusketInput.PadPressed(Player.m_localPlayer, reload);
        string text = (reload ? "reload" : "aim") + " -> " + (result ?? "nothing");
        ModLog.Verbose($"MusketTestHooks.MusketPadPress(action={action}): returns {text}");
        return text;
    }

    /// <summary>Starts a new shake measurement on the local player's musket rig (D-099).</summary>
    [TestHook("GunPowdered.musketShakeReset")]
    private static string ShakeReset()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.ShakeReset()");
        }

        MusketRig rig = Player.m_localPlayer != null ? Player.m_localPlayer.GetComponent<MusketRig>() : null;
        if (rig == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("MusketTestHooks.ShakeReset: returns \"no musket rig\" because rig == null (line 288)");
            }

            return "no musket rig";
        }

        rig.ResetMeasure();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.ShakeReset: returns \"measuring\" (line 290)");
        }

        return "measuring";
    }

    /// <summary>
    ///     How much the musket moved up and down since musketShakeReset: "frames N, skipped S, range R mm, max step M
    ///     mm".
    /// </summary>
    [TestHook("GunPowdered.musketShake")]
    private static string Shake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.Shake()");
        }

        MusketRig rig = Player.m_localPlayer != null ? Player.m_localPlayer.GetComponent<MusketRig>() : null;
        string shakeResult = rig == null ? "no musket rig" : rig.ShakeReport();
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.Shake: returns {shakeResult} (line 299)");
        }

        return shakeResult;
    }

    /// <summary>
    ///     Test switch: off = the old behaviour (the pose is read back and written every frame) to compare. Returns the
    ///     state.
    /// </summary>
    [TestHook("GunPowdered.musketSkipGuard")]
    private static string SkipGuard(bool on)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.SkipGuard(on={on})");
        }

        MusketRig.NoSkipGuard = !on;
        string skipGuard = "skip guard " + (on ? "on" : "off");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.SkipGuard: returns {skipGuard} (line 308)");
        }

        return skipGuard;
    }

    /// <summary>What the last shot did (muzzle, direction, flight, effects, load left).</summary>
    [TestHook("GunPowdered.musketLastShot")]
    private static string LastShot()
    {
        return MusketGun.LastShot;
    }

    /// <summary>What the local player's musket rig did in the last frame.</summary>
    [TestHook("GunPowdered.musketRig")]
    private static string Rig()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("MusketTestHooks.Rig()");
        }

        Player p = Player.m_localPlayer;
        MusketRig rig = p != null ? p.GetComponent<MusketRig>() : null;
        string rigResult = rig == null ? "no musket rig" : rig.LastReport;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MusketTestHooks.Rig: returns {rigResult} (line 322)");
        }

        return rigResult;
    }

    // ---- D-155 aim / side carry / off-hand / reload while moving / block stats

    /// <summary>
    ///     Presses the aim key the way the game does (MusketInput.AimPressed -> MusketRig.Aim): "raising", "running",
    ///     "already aimed".
    /// </summary>
    [TestHook("GunPowdered.musketAim")]
    private static string Aim()
    {
        ModLog.Verbose("MusketTestHooks.Aim()");
        string s = MusketInput.AimPressed(Player.m_localPlayer);
        ModLog.Info("MusketTestHooks.Aim: returns " + s);
        return s;
    }

    /// <summary>The local player's musket state: "raised R, ready F; REPORT".</summary>
    [TestHook("GunPowdered.musketRaised")]
    private static string RaisedState()
    {
        ModLog.Verbose("MusketTestHooks.RaisedState()");
        MusketRig rig = Player.m_localPlayer != null ? Player.m_localPlayer.GetComponent<MusketRig>() : null;
        string s = rig == null
            ? "no musket rig"
            : "raised " + rig.Raised + ", ready " + rig.ReadyToFire + "; " + rig.LastReport;
        ModLog.Info("MusketTestHooks.RaisedState: returns " + s);
        return s;
    }

    /// <summary>
    ///     The rig takes this ground speed (m/s) as the local player's (above 5 = running) instead of the real one;
    ///     below 0 switches it off. Returns "speed S".
    /// </summary>
    [TestHook("GunPowdered.musketTestSpeed")]
    private static string TestSpeed(double speed)
    {
        ModLog.Verbose("MusketTestHooks.TestSpeed(speed=" + speed + ")");
        MusketRig.TestSpeed = (float)speed;
        string s = "speed " + MusketRig.TestSpeed.ToString("0.0");
        ModLog.Info("MusketTestHooks.TestSpeed: returns " + s);
        return s;
    }

    /// <summary>Whether the game counts the local player as on the ground right now: "on ground G".</summary>
    [TestHook("GunPowdered.onGround")]
    private static string OnGround()
    {
        ModLog.Verbose("MusketTestHooks.OnGround()");
        Player p = Player.m_localPlayer;
        string s = p == null ? "no player" : "on ground " + p.IsOnGround();
        ModLog.Verbose("MusketTestHooks.OnGround: returns " + s);
        return s;
    }

    /// <summary>
    ///     The Iron Musket item's block and speed values: "block B, per level L, parry P, parry adrenaline A, block
    ///     adrenaline D, movement M".
    /// </summary>
    [TestHook("GunPowdered.musketStats")]
    private static string Stats()
    {
        ModLog.Verbose("MusketTestHooks.Stats()");
        GameObject item = MusketSetup.Item;
        ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
        if (drop == null)
        {
            ModLog.Verbose("MusketTestHooks.Stats: no musket item - returns why");
            return "no musket item";
        }

        ItemDrop.ItemData.SharedData sh = drop.m_itemData.m_shared;
        string s =
            $"block {sh.m_blockPower:0.##}, per level {sh.m_blockPowerPerLevel:0.##}, parry " +
                $"{sh.m_timedBlockBonus:0.##}, parry adrenaline {sh.m_perfectBlockAdrenaline:0.##}, block adrenaline " +
                $"{sh.m_blockAdrenaline:0.##}, movement {sh.m_movementModifier:0.##}";
        ModLog.Info("MusketTestHooks.Stats: returns " + s);
        return s;
    }

    /// <summary>
    ///     Another player's musket rig as THIS client renders it (DrakesTestLab virtual player Bjornita, peerMirror):
    ///     the action it plays and what it posed last frame - "player P: action A, holding H; REPORT". The other
    ///     client's actions arrive through the player's ZDO (D-098).
    /// </summary>
    [TestHook("GunPowdered.musketRigOf")]
    private static string RigOf(string name)
    {
        ModLog.Verbose("MusketTestHooks.RigOf(name=" + name + ")");
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == Player.m_localPlayer ||
                p.GetPlayerName().IndexOf(name ?? "", StringComparison.OrdinalIgnoreCase) < 0)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "MusketTestHooks.RigOf: skips to the next item (continue) because p == null || p == " +
                            "Player.m_localPlayer || p.GetPlayerName().IndexOf(name ?? \"\", " +
                            "System.StringComparison.OrdinalIgnoreCase) < 0 (line 394)");
                }

                continue;
            }

            MusketRig rig = p.GetComponent<MusketRig>();
            string s = rig == null
                ? "player " + p.GetPlayerName() + ": no musket rig"
                : "player " + p.GetPlayerName() + ": action " + rig.CurrentAction + ", musket model shown " +
                  rig.TryMuzzle(out _) + ", slots " + Shown(p) + ", skipped frames " + rig.SkippedFrames + "; " +
                  rig.LastReport;
            ModLog.Info("MusketTestHooks.RigOf: returns " + s);
            return s;
        }

        ModLog.Verbose("MusketTestHooks.RigOf: no other player named " + name + " - returns why");
        return "no player " + name;
    }

    /// <summary>
    ///     Switches the musket data sync to a virtual player on or off. DrakesTestLab 0.8.0 peerMirror copies nothing
    ///     on this game (its ZdoRaw reads ZDOExtraData.GetData into List&lt;KeyValuePair&gt;, the game now returns
    ///     FastIterableKeyValues), so this test helper copies what the musket rig needs from the local player's ZDO to
    ///     the named player every frame (T-119, D-114). Expected outcome: "sync on/off for NAME".
    /// </summary>
    [TestHook("GunPowdered.musketZdoSync")]
    private static string ZdoSync(string name, bool on)
    {
        ModLog.Verbose("MusketTestHooks.ZdoSync(name=" + name + ", on=" + on + ")");
        Player me = Player.m_localPlayer;
        if (me == null)
        {
            ModLog.Info($"MusketTestHooks.ZdoSync: returns no local player because me == null ({name})");
            return "no local player";
        }

        MusketZdoSync sync = me.GetComponent<MusketZdoSync>();
        if (sync == null)
        {
            sync = me.gameObject.AddComponent<MusketZdoSync>();
        }

        sync.PeerName = on ? name : null;
        string s = "sync " + (on ? "on" : "off") + " for " + name;
        ModLog.Info("MusketTestHooks.ZdoSync: returns " + s);
        return s;
    }

    // what the player's character shows in the right hand (a remote player's inventory is not synced, its VisEquipment
    // is)
    private static string Shown(Player p)
    {
        VisEquipment vis = p.GetComponent<VisEquipment>();
        // VisEquipment.m_rightItem is the item's prefab hash (int) in this game version, not a name (lab a17bjornita1:
        // "Specified cast is not valid") the musket is a bow-type item: the game puts it in the LEFT hand slot
        // (MusketRig moves the model to the right hand), so both slots are read
        string s = "right " + ItemIn(vis, "m_rightItem") + ", left " + ItemIn(vis, "m_leftItem");
        ModLog.Verbose("MusketTestHooks.Shown: returns " + s);
        return s;
    }

    // the prefab name behind a VisEquipment item slot (the slot keeps the item's prefab hash)
    private static string ItemIn(VisEquipment vis, string field)
    {
        int hash = vis != null ? Traverse.Create(vis).Field(field).GetValue<int>() : 0;
        GameObject prefab = hash != 0 && ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(hash) : null;
        string s = hash == 0 ? "nothing" : prefab != null ? prefab.name : "item hash " + hash;
        ModLog.Verbose("MusketTestHooks.ItemIn(" + field + "): returns " + s);
        return s;
    }
}

/// <summary>
///     Test helper (T-119): copies the musket rig's ZDO values (held item hashes, action, counter, stroke) from the
///     local player to a virtual player, every frame.
/// </summary>
internal sealed class MusketZdoSync : MonoBehaviour
{
    /// <summary>Name part of the virtual player to feed; null = off.</summary>
    internal string PeerName;

    private void Update()
    {
        if (RuleLog.Due("MusketZdoSync.Update", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketZdoSync.Update", RuleLog.StatusSeconds,
                $"MusketZdoSync.Update: feeds {PeerName ?? "nobody"}");
        }

        if (PeerName == null)
        {
            if (RuleLog.Due("MusketZdoSync.Update:off", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketZdoSync.Update:off", RuleLog.StatusSeconds,
                    $"MusketZdoSync.Update: returns because PeerName == null ({PeerName ?? "null"})");
            }

            return;
        }

        Player me = GetComponent<Player>();
        ZNetView src = me != null ? me.GetComponent<ZNetView>() : null;
        ZDO from = src != null && src.IsValid() ? src.GetZDO() : null;
        if (from == null)
        {
            if (RuleLog.Due("MusketZdoSync.Update:nozdo", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketZdoSync.Update:nozdo", RuleLog.StatusSeconds,
                    $"MusketZdoSync.Update: returns because from == null (player {(me != null ? me.name : "none")})");
            }

            return;
        }

        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == me || p.GetPlayerName().IndexOf(PeerName, StringComparison.OrdinalIgnoreCase) < 0)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"MusketZdoSync.Update: skips to the next item (continue) because the player is not " +
                            $"{PeerName} ({(p != null ? p.GetPlayerName() : "null")})");
                }

                continue;
            }

            ZNetView nv = p.GetComponent<ZNetView>();
            ZDO to = nv != null && nv.IsValid() ? nv.GetZDO() : null;
            if (to == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"MusketZdoSync.Update: skips to the next item (continue) because to == null " +
                            $"({p.GetPlayerName()})");
                }

                continue;
            }

            to.Set(ZDOVars.s_leftItem, from.GetInt(ZDOVars.s_leftItem));
            to.Set(ZDOVars.s_rightItem, from.GetInt(ZDOVars.s_rightItem));
            to.Set(MusketRig.ActionKey, from.GetInt(MusketRig.ActionKey));
            to.Set(MusketRig.ActionSeqKey, from.GetInt(MusketRig.ActionSeqKey));
            to.Set(MusketRig.StrokeKey, from.GetFloat(MusketRig.StrokeKey));
            to.Set(MusketRig.LoweredKey, from.GetBool(MusketRig.LoweredKey));
        }
    }
}
