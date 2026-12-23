// MusketGun.cs - The Iron Musket's shot and magazine (D-087, D-095). The load (0..5 paper cartridges) ...

using System;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The Iron Musket's shot and magazine (D-087, D-095). The load (0..5 paper cartridges) is stored on the musket
///     item itself (custom data "gp_loaded"), so it stays with the item through saves, chests and trades. A shot (the
///     attack button, see MusketAttackPatch) uses one loaded cartridge: the bullet flies from the muzzle along the
///     player's aim as a projectile with the game's own flight and hit rules (friendly fire, blocking, skills), the
///     muzzle blast plays and the arms kick back. Only the local player fires; the bullet and the effects reach the
///     others through the network.
/// </summary>
internal static class MusketGun
{
    internal const string LoadedKey = "gp_loaded";
    private static readonly string[] MuzzleEffects = { "fx_turret_fire", "vfx_arbalest_fire", "sfx_arbalest_fire" };
    private static float _lastShot = -99f;

    /// <summary>How many shots were fired since the start, and what the last one did (for test hooks).</summary>
    internal static int Shots { get; private set; }

    internal static string LastShot { get; private set; } = "no shot yet";
    internal static GameObject LastBullet { get; private set; }

    /// <summary>
    ///     Where the last bullet left the muzzle, and the farthest it got from there (m) - kept after it hit something
    ///     (test hooks).
    /// </summary>
    internal static Vector3 LastMuzzle { get; private set; }

    internal static float LastBulletReach { get; private set; }

    /// <summary>What the last press of the attack button with the musket did (for test hooks).</summary>
    internal static string LastAttempt { get; private set; } = "not pressed yet";

    internal static void NoteReach(float metres)
    {
        if (RuleLog.Due("MusketGun.NoteReach", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.NoteReach", RuleLog.StatusSeconds,
                $"MusketGun.NoteReach(metres={RuleLog.Shown(metres)})");
        }

        if (metres > LastBulletReach)
        {
            LastBulletReach = metres;
        }
    }

    /// <summary>
    ///     Raised on the shooter's client after every shot: shooter, musket, muzzle, direction, cartridges left,
    ///     bullet. The public API passes it on (GunPowderedApi.Musket.ShotFired, D-097); a failing listener is logged
    ///     and does not stop the shot.
    /// </summary>
    internal static event Action<Player, ItemDrop.ItemData, Vector3, Vector3, int, GameObject> Fired;

    /// <summary>True for the Iron Musket item.</summary>
    internal static bool IsMusket(ItemDrop.ItemData item)
    {
        bool isMusketResult = item != null && item.m_dropPrefab != null
            && item.m_dropPrefab.name == GunPowderedPrefabs.Musket;
        if (RuleLog.Due("MusketGun.IsMusket:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.IsMusket:1", RuleLog.StatusSeconds,
                $"MusketGun.IsMusket: returns {RuleLog.Shown(isMusketResult)}");
        }

        return isMusketResult;
    }

    /// <summary>The musket the player has in hand, or null.</summary>
    internal static ItemDrop.ItemData Held(Player player)
    {
        if (RuleLog.Due("MusketGun.Held", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Held", RuleLog.StatusSeconds, $"MusketGun.Held(player={RuleLog.Shown(player)})");
        }

        ItemDrop.ItemData weapon = player != null ? player.GetCurrentWeapon() : null;
        // D-155: with a torch next to the lowered musket the current weapon is the torch; the musket is still in the
        // hand (the bow-type left slot)
        if (!IsMusket(weapon) && player != null && IsMusket(player.LeftItem))
        {
            weapon = player.LeftItem;
        }

        ItemDrop.ItemData held = IsMusket(weapon) ? weapon : null;
        if (RuleLog.Due("MusketGun.Held:51", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Held:51", RuleLog.StatusSeconds, $"MusketGun.Held: returns {held} (line 51)");
        }

        return held;
    }

    /// <summary>How many cartridges this musket holds (0 when nothing is stored).</summary>
    internal static int Loaded(ItemDrop.ItemData musket)
    {
        if (RuleLog.Due("MusketGun.Loaded", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Loaded", RuleLog.StatusSeconds,
                $"MusketGun.Loaded(musket={RuleLog.Shown(musket)})");
        }

        if (musket == null || musket.m_customData == null)
        {
            if (RuleLog.Due("MusketGun.Loaded:3", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.Loaded:3", RuleLog.StatusSeconds,
                    $"MusketGun.Loaded: returns 0 because musket == null || musket.m_customData == null - " +
                        $"musket={RuleLog.Shown(musket)}");
            }

            return 0;
        }

        string stored;
        int loadedResult = musket.m_customData.TryGetValue(LoadedKey, out stored)
            ? MusketRules.ParseLoaded(stored)
            : 0;
        if (RuleLog.Due("MusketGun.Loaded:60", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Loaded:60", RuleLog.StatusSeconds,
                $"MusketGun.Loaded: returns {loadedResult} (line 60)");
        }

        return loadedResult;
    }

    /// <summary>Stores a load on the musket (kept inside 0..5). Expected outcome: the load stored.</summary>
    internal static int SetLoaded(ItemDrop.ItemData musket, int loaded)
    {
        if (RuleLog.Due("MusketGun.SetLoaded", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.SetLoaded", RuleLog.StatusSeconds,
                $"MusketGun.SetLoaded(musket={RuleLog.Shown(musket)}, loaded={RuleLog.Shown(loaded)})");
        }

        if (musket == null)
        {
            if (RuleLog.Due("MusketGun.SetLoaded:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.SetLoaded:4", RuleLog.StatusSeconds,
                    $"MusketGun.SetLoaded: returns 0 because musket == null - musket={RuleLog.Shown(musket)}, " +
                        $"loaded={RuleLog.Shown(loaded)}");
            }

            return 0;
        }

        int v = MusketRules.ClampLoaded(loaded);
        if (musket.m_customData == null)
        {
            musket.m_customData = new Dictionary<string, string>();
        }

        musket.m_customData[LoadedKey] = v.ToString(CultureInfo.InvariantCulture);
        int setLoaded = v;
        if (RuleLog.Due("MusketGun.SetLoaded:71", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.SetLoaded:71", RuleLog.StatusSeconds,
                $"MusketGun.SetLoaded: returns {setLoaded} (line 71)");
        }

        return setLoaded;
    }

    /// <summary>
    ///     The attack button with the musket in hand. Expected outcome: "fired, N left", or why not ("too soon", the
    ///     empty message, no musket / bullet) - a refused shot tells the player in the middle of the screen. A running
    ///     reload stops first (what is loaded stays).
    /// </summary>
    internal static string Fire(Player player)
    {
        if (RuleLog.Due("MusketGun.Fire", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Fire", RuleLog.StatusSeconds, $"MusketGun.Fire(player={RuleLog.Shown(player)})");
        }

        LastAttempt = FireCore(player);
        string fireResult = LastAttempt;
        if (RuleLog.Due("MusketGun.Fire:82", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketGun.Fire:82", RuleLog.StatusSeconds, $"MusketGun.Fire: returns {fireResult} (line 82)");
        }

        return fireResult;
    }

    private static string FireCore(Player player)
    {
        ItemDrop.ItemData musket = Held(player);
        if (musket == null)
        {
            if (RuleLog.Due("MusketGun.FireCore:91", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.FireCore:91", RuleLog.StatusSeconds,
                    $"MusketGun.FireCore: returns \"no musket in hand\" because musket == null (line 91) - " +
                        $"player={RuleLog.Shown(player)}, musket={RuleLog.Shown(musket)}");
            }

            return "no musket in hand";
        }

        MusketRig aimRig = player.GetComponent<MusketRig>();
        if (aimRig != null && !aimRig.ReadyToFire)
        {
            // D-155: the musket fires only when raised (the aim key) and the raise has finished
            string notAimed = MusketRules.AimFirst(MusketInput.AimKeyText);
            player.Message(MessageHud.MessageType.Center, notAimed);
            ModLog.Verbose("MusketGun: fire refused - the musket is not raised (" +
                           (aimRig.Raised ? "still coming up" : "at the side") + ")");
            return notAimed;
        }

        MusketReloader.Stop(player, "a shot");
        if (!MusketRules.ShotIntervalOver(Time.time, _lastShot))
        {
            if (RuleLog.Due("MusketGun.FireCore:102", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.FireCore:102", RuleLog.StatusSeconds,
                    $"MusketGun.FireCore: returns \"too soon\" because !MusketRules.ShotIntervalOver(Time.time, " +
                        $"_lastShot) (line 102) - player={RuleLog.Shown(player)}");
            }

            return "too soon";
        }

        int loaded = Loaded(musket);
        string why = MusketRules.WhyNotFire(loaded);
        if (why != null)
        {
            player.Message(MessageHud.MessageType.Center, why);
            string fireCore = why;
            if (RuleLog.Due("MusketGun.FireCore:108", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.FireCore:108", RuleLog.StatusSeconds,
                    $"MusketGun.FireCore: returns {fireCore} (line 108)");
            }

            return fireCore;
        }

        GameObject prefab = MusketSetup.Bullet;
        if (prefab == null)
        {
            ModLog.Warn($"MusketGun: no bullet prefab - the musket cannot fire - player={RuleLog.Shown(player)}");
            return "no bullet prefab";
        }

        MusketRig rig = player.GetComponent<MusketRig>();
        Vector3 muzzle;
        if (rig == null || !rig.TryMuzzle(out muzzle))
        {
            muzzle = player.GetEyePoint() + player.GetLookDir() * 0.8f;
        }

        Vector3 aim = player.GetAimDir(muzzle);
        Vector3 dir = Spread(aim, MusketRules.BulletSpreadDegrees);

        GameObject bullet = Object.Instantiate(prefab, muzzle, Quaternion.LookRotation(dir));
        GunNoise.Alert(muzzle, NoiseRules.MusketShotRadius, player, "musket shot"); // D-149: mobs hear it
        Projectile flight = bullet.GetComponent<Projectile>();
        var hit = new HitData();
        hit.m_damage.m_pierce = MusketRules.BulletPierce;
        hit.m_damage.m_fire = BurnRules.Total(MusketRules.BulletFirePerSecond);
        hit.m_pushForce = musket.m_shared.m_attackForce;
        hit.m_skill = GunSkills.Muskets; // D-157: a hit trains Muskets (the game raises it on a creature hit)
        hit.m_blockable = true;
        hit.m_dodgeable = true;
        if (flight != null)
        {
            flight.Setup(player, dir * MusketRules.BulletSpeed, -1f, hit, musket, null);
        }

        int left = SetLoaded(musket, MusketRules.AfterShot(loaded));
        _lastShot = Time.time;
        Shots++;
        LastBullet = bullet;
        LastMuzzle = muzzle;
        LastBulletReach = 0f;
        bullet.AddComponent<MusketBulletTrace>().From = muzzle;
        int fx = PlayMuzzle(muzzle, dir);
        if (rig != null)
        {
            rig.Play(MusketAction.Fire);
        }

        float push = Shove(player, dir);
        LastShot = "fired from " + muzzle.ToString("0.00") + " along " + dir.ToString("0.00") + ", flight " +
                   (flight != null) + ", effects " + fx + ", shove " + push.ToString("0.0") + ", " + left + " left";
        ModLog.Info("MusketGun: " + player.GetPlayerName() + " " + LastShot);
        RaiseFired(player, musket, muzzle, dir, left, bullet);
        MusketReloader.AfterShot(player, left); // D-182: empty -> reload by itself
        {
            string fireCoreResult = "fired, " + left + " left";
            if (RuleLog.Due("MusketGun.FireCore:147", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.FireCore:147", RuleLog.StatusSeconds,
                    $"MusketGun.FireCore: returns {fireCoreResult} (line 147)");
            }

            return fireCoreResult;
        }
    }

    // the recoil shoves the shooter back along the flat shot direction (D-087 "recoil pushback"), through the game's
    // own pushback
    private static float Shove(Player player, Vector3 dir)
    {
        if (RuleLog.Due("MusketBulletTrace.Shove", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Shove", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Shove(player={RuleLog.Shown(player)}, dir={RuleLog.Shown(dir)})");
        }

        Rigidbody body = player.GetComponent<Rigidbody>();
        float push = MusketRules.RecoilPushForce(MusketRules.RecoilShoveMetres, body != null ? body.mass : 0f,
            player.GetEquipmentMovementModifier());
        if (push > 0f)
        {
            player.ApplyPushback(-dir, push);
        }

        float shoveResult = push;
        if (RuleLog.Due("MusketBulletTrace.Shove:169", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Shove:169", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Shove: returns {shoveResult} (line 169)");
        }

        return shoveResult;
    }

    private static void RaiseFired(Player player, ItemDrop.ItemData musket, Vector3 muzzle, Vector3 dir, int left,
        GameObject bullet)
    {
        Action<Player, ItemDrop.ItemData, Vector3, Vector3, int, GameObject> listeners = Fired;
        if (listeners == null)
        {
            if (RuleLog.Due("MusketBulletTrace.RaiseFired:175", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketBulletTrace.RaiseFired:175", RuleLog.StatusSeconds,
                    $"MusketBulletTrace.RaiseFired: returns because listeners == null (line 175) - " +
                        $"player={RuleLog.Shown(player)}, musket={RuleLog.Shown(musket)}, " +
                        $"muzzle={RuleLog.Shown(muzzle)}, dir={RuleLog.Shown(dir)}, left={RuleLog.Shown(left)}, " +
                        $"bullet={RuleLog.Shown(bullet)}");
            }

            return;
        }

        foreach (Delegate d in listeners.GetInvocationList())
        {
            try
            {
                ((Action<Player, ItemDrop.ItemData, Vector3, Vector3, int, GameObject>)d)(player, musket, muzzle, dir,
                    left, bullet);
            }
            catch (Exception e)
            {
                // foreign code: another mod's listener ran here - its exception types are not ours to know, so the
                // catch-all is the only catch
                ModLog.Warn("MusketGun: a shot listener failed (" + d.Method.DeclaringType + "." + d.Method.Name +
                            "): " + e.GetType().FullName + ": " + e.Message + "\n" + e.StackTrace);
            }
        }
    }

    private static Vector3 Spread(Vector3 aim, float degrees)
    {
        if (RuleLog.Due("MusketBulletTrace.Spread", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Spread", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Spread(aim={RuleLog.Shown(aim)}, degrees={RuleLog.Shown(degrees)})");
        }

        var side = Vector3.Cross(aim, Vector3.up);
        if (side.sqrMagnitude < 1e-6f)
        {
            side = Vector3.right;
        }

        Vector3 d = Quaternion.AngleAxis(Random.Range(-degrees, degrees), side) * aim;
        Vector3 spread = (Quaternion.AngleAxis(Random.Range(-degrees, degrees), Vector3.up) * d).normalized;
        if (RuleLog.Due("MusketBulletTrace.Spread:189", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.Spread:189", RuleLog.StatusSeconds,
                $"MusketBulletTrace.Spread: returns {spread} (line 189)");
        }

        return spread;
    }

    private static int PlayMuzzle(Vector3 at, Vector3 forward)
    {
        if (RuleLog.Due("MusketBulletTrace.PlayMuzzle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.PlayMuzzle", RuleLog.StatusSeconds,
                $"MusketBulletTrace.PlayMuzzle(at={RuleLog.Shown(at)}, forward={RuleLog.Shown(forward)})");
        }

        if (ZNetScene.instance == null)
        {
            if (RuleLog.Due("MusketGun.PlayMuzzle:5", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketGun.PlayMuzzle:5", RuleLog.StatusSeconds,
                    $"MusketGun.PlayMuzzle: returns 0 because ZNetScene.instance == null - at={RuleLog.Shown(at)}, " +
                        $"forward={RuleLog.Shown(forward)}");
            }

            return 0;
        }

        int made = 0;
        foreach (string n in MuzzleEffects)
        {
            GameObject fx = ZNetScene.instance.GetPrefab(n);
            if (fx == null)
            {
                if (RuleLog.Due("MusketBulletTrace.PlayMuzzle:200", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MusketBulletTrace.PlayMuzzle:200", RuleLog.StatusSeconds,
                        "MusketBulletTrace.PlayMuzzle: skips to the next item (continue) because fx == null (line " +
                            "200)");
                }

                continue;
            }

            Object.Instantiate(fx, at, Quaternion.LookRotation(forward));
            made++;
        }

        int playMuzzle = made;
        if (RuleLog.Due("MusketBulletTrace.PlayMuzzle:204", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketBulletTrace.PlayMuzzle:204", RuleLog.StatusSeconds,
                $"MusketBulletTrace.PlayMuzzle: returns {playMuzzle} (line 204)");
        }

        return playMuzzle;
    }

    /// <summary>On the bullet this client fired: notes how far it got (MusketGun.LastBulletReach).</summary>
    internal sealed class MusketBulletTrace : MonoBehaviour
    {
        internal Vector3 From;

        internal void LateUpdate()
        {
            NoteReach(Vector3.Distance(transform.position, From));

            if (RuleLog.IsOn())
            {
                ModLog.Every("musket-bullet", 0.5f,
                    "MusketGun: bullet " + LastBulletReach.ToString("0.0") + " m from the muzzle");
            }
        }
    }
}
