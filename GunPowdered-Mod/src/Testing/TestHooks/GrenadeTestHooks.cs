// GrenadeTestHooks.cs - TestLab hooks for the Spiked Grenade (D-047). The throw goes through the game's own ...

// kydl:read-only-observer - test-only: the local player throws a grenade like a player would; the hooks read where it
// lands

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Grenades.Infrastructure;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the Spiked Grenade (D-047). The throw goes through the game's own attack (Humanoid.StartAttack
///     with the grenade in hand), so the animation, the attack's spawn point and the flight are the real ones; the
///     hooks then compare where the blast appeared with where the drawn arc said it would land (user: "have them throw
///     the explosives and it to follow the arch").
/// </summary>
internal static partial class GrenadeTestHooks
{
    private const float StandHeight = 0.1f;
    private const float ArrivedMetres = 0.5f;

    /// How far the real blast may be from the drawn landing point (the attack starts a few frames after the arc was
    /// read; the player turns to the aim).
    private const float Tolerance = 0.75f, WaitBlast = 10f;

    private static Vector3? _predicted;
    private static Vector3? _blast;
    private static bool _running;

    private static float _thrownAt;

    // the throw flew with grenadeTestDrag on (the negative test meta-grenade-arc-check-fails): its miss is intended, so
    // it is not a CHECK OFF (a11gate: that one intended miss was the only CHECK OFF of every session and turned G06 /
    // G12 into WARN)
    private static float _throwTestDrag;
    private static string _note = "no throw yet";

    private static readonly List<GameObject> Placed = new();

    // blasts that already existed at the throw (an earlier test's blast lives 3 s): never taken for this throw's (runs
    // gren1: meta + creature test read a stale one)
    private static readonly HashSet<int> OldBlasts = new();

    /// What the arc shows right now: "hidden", or "landing at (x, z), N m, red=True/False".
    [TestHook("GunPowdered.arcShown")]
    private static string ArcShown()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("GrenadeTestHooks.ArcShown()");
        }

        Vector3? l = ThrowArcView.LastLanding;
        Player p = Player.m_localPlayer;
        if (!l.HasValue || p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "GrenadeTestHooks.ArcShown: returns \"hidden\" because !l.HasValue || p == null (line 40)");
            }

            return "hidden";
        }

        return "landing at (" + l.Value.x.ToString("0.0", CultureInfo.InvariantCulture) + ", " +
               l.Value.z.ToString("0.0", CultureInfo.InvariantCulture) + "), "
               + Vector3.Distance(p.transform.position, l.Value).ToString("0.0", CultureInfo.InvariantCulture) +
               " m, red=" + ThrowArcView.LastInBlast;
    }

    /// Throws the held grenade through the game's attack and follows its flight. Expected outcome: true when the attack
    /// started.
    [TestHook("GunPowdered.throwGrenade")]
    private static bool ThrowGrenade()
    {
        Player p = Player.m_localPlayer;
        if (p == null || !GrenadeSetup.IsGrenade(p.GetCurrentWeapon()))
        {
            _note = "no grenade in hand";
            ModLog.Verbose("GrenadeTestHooks: throw refused - " + _note);
            return false;
        }

        BeginWatch(ThrowArcView.LastLanding);
        bool started = p.StartAttack(null, false);
        _note = started ? "thrown" : "the attack did not start";
        ModLog.Verbose("GrenadeTestHooks: throw " + _note);
        if (started)
        {
            WatchBlastOnce();
        }

        bool throwGrenadeResult = started;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadeTestHooks.ThrowGrenade: returns {throwGrenadeResult} (line 56)");
        }

        return throwGrenadeResult;
    }

    /// Starts following a throw that is about to happen (the aimed throw lets the game start the attack itself):
    /// remembers where it should land and which blasts are old.
    internal static void BeginWatch(Vector3? predicted)
    {
        _predicted = predicted;
        _blast = null;
        _thrownAt = Time.time;
        _throwTestDrag = GrenadeSetup.TestFlightDrag;
        OldBlasts.Clear();
        foreach (Aoe a in Object.FindObjectsByType<Aoe>(FindObjectsSortMode.None))
        {
            OldBlasts.Add(a.GetInstanceID());
        }

        ModLog.Verbose("GrenadeTestHooks: watching a throw, predicted landing " +
                       (predicted.HasValue ? predicted.Value.ToString("0.00") : "none") + ", " + OldBlasts.Count +
                       " older blast(s) ignored");
    }

    /// Starts the blast watcher unless it already runs.
    internal static void WatchBlastOnce()
    {
        if (!_running)
        {
            Plugin.Instance.StartCoroutine(WatchBlast());
        }
        else
        {
            ModLog.Verbose("GrenadeTestHooks: the blast watcher already runs");
        }
    }

    /// Test only: gives the grenade's flight a drag the drawn arc does not model ("0" switches it off again). Returns
    /// the drag now in use.
    [TestHook("GunPowdered.grenadeTestDrag")]
    private static string GrenadeTestDrag(string value)
    {
        GrenadeSetup.TestFlightDrag = float.Parse(value, CultureInfo.InvariantCulture);
        bool applied = GrenadeSetup.ApplyIfChanged();
        ModLog.Verbose("GrenadeTestHooks: test flight drag " + GrenadeSetup.TestFlightDrag + ", applied " + applied);
        return GrenadeSetup.Projectile != null
            ? GrenadeSetup.Projectile.GetComponent<Projectile>().m_drag.ToString("0.###", CultureInfo.InvariantCulture)
            : "no flight prefab";
    }

    /// Is the last throw's blast known yet (for a wait-until step).
    [TestHook("GunPowdered.grenadeBlastSeen")]
    private static bool BlastSeen()
    {
        return _blast.HasValue;
    }

    /// "ok" when the blast appeared within the tolerance of the drawn landing point; else "bad: " and why (with the
    /// numbers).
    [TestHook("GunPowdered.grenadeFollowedArc")]
    private static string FollowedArc()
    {
        if (!_predicted.HasValue)
        {
            string followedArc = "bad: no landing was drawn when it was thrown (" + _note + ")";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"GrenadeTestHooks.FollowedArc: returns {followedArc} because !_predicted.HasValue (line 96)");
            }

            return followedArc;
        }

        if (!_blast.HasValue)
        {
            string followedArcResult = "bad: no blast seen (" + _note + ")";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"GrenadeTestHooks.FollowedArc: returns {followedArcResult} because !_blast.HasValue (line 97)");
            }

            return followedArcResult;
        }

        float flat = Vector2.Distance(new Vector2(_predicted.Value.x, _predicted.Value.z),
            new Vector2(_blast.Value.x, _blast.Value.z));
        string nums = "drawn " + _predicted.Value.ToString("0.00") + ", blast " + _blast.Value.ToString("0.00") + ", " +
                      flat.ToString("0.00", CultureInfo.InvariantCulture) + " m apart";
        if (_throwTestDrag > 0f)
        {
            ModLog.Info("GrenadeTestHooks: intended miss of the negative test (test flight drag " +
                        _throwTestDrag.ToString("0.###", CultureInfo.InvariantCulture) + " at the throw): " + nums);
        }
        else
        {
            ModLog.Check("grenade blast distance from the drawn landing", flat, 0d, Tolerance, "m");
        }

        ModLog.Verbose("GrenadeTestHooks: " + nums);
        return flat <= Tolerance ? "ok" : "bad: " + nums;
    }

    /// <summary>
    ///     D-100 diagnosis: what a blast of <paramref name="radius" /> m at the last burst point collects with the
    ///     game's Aoe masks (characters, and props: Default, static_solid, Default_small, piece, hitbox,
    ///     character_noenv, vehicle). The game's Aoe keeps only the first 100 colliders. Returns "chars C, props P,
    ///     first: name, name, ...".
    /// </summary>
    [TestHook("GunPowdered.blastProbe")]
    private static string BlastProbe(double radius)
    {
        if (!_blast.HasValue)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "GrenadeTestHooks.BlastProbe: returns \"no burst seen\" because !_blast.HasValue (line 114)");
            }

            return "no burst seen";
        }

        int chars = Physics.OverlapSphere(_blast.Value, (float)radius,
            LayerMask.GetMask("character", "character_net", "character_ghost")).Length;
        Collider[] props = Physics.OverlapSphere(_blast.Value, (float)radius,
            LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "hitbox", "character_noenv",
                "vehicle"));
        var names = new Dictionary<string, int>();
        foreach (Collider c in props)
        {
            string n = LayerMask.LayerToName(c.gameObject.layer) + ":" +
                       Utils.GetPrefabName(Projectile.FindHitObject(c) ?? c.gameObject);
            names[n] = names.TryGetValue(n, out int k) ? k + 1 : 1;
        }

        var top = new List<string>();
        foreach (KeyValuePair<string, int> kv in names)
        {
            top.Add(kv.Key + " x" + kv.Value);
        }

        top.Sort((a, b) => string.CompareOrdinal(a, b));
        string r = "chars " + chars + ", props " + props.Length + ", first: " +
                   string.Join(", ", top.GetRange(0, Math.Min(12, top.Count)).ToArray());
        ModLog.Info("GrenadeTestHooks: blastProbe " + r);
        return r;
    }

    /// <summary>
    ///     True when the nearest piece of this prefab (within 20 m) has lost health (D-100: blasts damage buildings);
    ///     false when it is whole or missing.
    /// </summary>
    [TestHook("GunPowdered.pieceDamaged")]
    private static bool PieceDamaged(string prefab)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadeTestHooks.PieceDamaged(prefab={prefab})");
        }

        float pct = PieceHealth(prefab);
        bool pieceDamagedResult = pct >= 0f && pct < 99.9f;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"GrenadeTestHooks.PieceDamaged: returns {pieceDamagedResult} (line 137)");
        }

        return pieceDamagedResult;
    }

    /// Health of the nearest piece of a prefab within 20 m, in percent (100 = untouched), or -1 when there is none.
    [TestHook("GunPowdered.pieceHealth")]
    private static float PieceHealth(string prefab)
    {
        Player p = Player.m_localPlayer;
        WearNTear best = null;
        float bestDist = 20f;
        foreach (WearNTear w in Object.FindObjectsByType<WearNTear>(FindObjectsSortMode.None))
        {
            float d = p != null ? Vector3.Distance(p.transform.position, w.transform.position) : 0f;
            if (Utils.GetPrefabName(w.gameObject) == prefab && d < bestDist)
            {
                best = w;
                bestDist = d;
            }
        }

        float pct = best != null ? best.GetHealthPercentage() * 100f : -1f;
        ModLog.Verbose("GrenadeTestHooks: pieceHealth " + prefab + " = " + pct.ToString("0.0") + " % at " +
                       bestDist.ToString("0.0") + " m");
        return pct;
    }

    /// Moves the nearest creature of a prefab onto the drawn landing point (the target of a damage test). Expected
    /// outcome: true when one was moved.
    [TestHook("GunPowdered.creatureToLanding")]
    private static bool CreatureToLanding(string prefab)
    {
        Vector3? l = ThrowArcView.LastLanding;
        Player p = Player.m_localPlayer;
        if (!l.HasValue || p == null)
        {
            ModLog.Verbose("GrenadeTestHooks: creatureToLanding - no landing drawn");
            return false;
        }

        Character best = null;
        float bestDist = 40f;
        foreach (Character c in Character.GetAllCharacters())
        {
            float d = Vector3.Distance(p.transform.position, c.transform.position);
            if (c != p && Utils.GetPrefabName(c.gameObject) == prefab && d < bestDist)
            {
                best = c;
                bestDist = d;
            }
        }

        if (best == null)
        {
            ModLog.Verbose("GrenadeTestHooks: creatureToLanding - no " + prefab + " within 40 m");
            return false;
        }

        best.transform.position = l.Value + Vector3.up * StandHeight;
        best.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        ModLog.Verbose("GrenadeTestHooks: " + prefab + " moved onto the landing " + l.Value.ToString("0.00"));
        return Vector3.Distance(best.transform.position, l.Value) < ArrivedMetres;
    }

    /// Places a prefab (a piece, through the game's own ZNetScene prefab) on the drawn landing point. Returns "placed
    /// &lt;prefab&gt;" or why not.
    [TestHook("GunPowdered.spawnAtLanding")]
    private static string SpawnAtLanding(string prefab)
    {
        Vector3? l = ThrowArcView.LastLanding;
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (!l.HasValue)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "GrenadeTestHooks.SpawnAtLanding: returns \"no landing drawn\" because !l.HasValue (line 184)");
            }

            return "no landing drawn";
        }

        if (source == null)
        {
            string spawnAtLandingResult = "no prefab " + prefab;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"GrenadeTestHooks.SpawnAtLanding: returns {spawnAtLandingResult} because source == null (line " +
                        $"185)");
            }

            return spawnAtLandingResult;
        }

        GameObject go = Object.Instantiate(source, l.Value, Quaternion.identity);
        if (go != null)
        {
            Placed.Add(go);
        }

        ModLog.Verbose("GrenadeTestHooks: " + prefab + " placed on the landing " + l.Value.ToString("0.00"));
        return go != null ? "placed " + prefab : "could not place " + prefab;
    }

    /// Removes what spawnAtLanding placed (pieces stay on the arena otherwise; cleanArena only removes creatures and
    /// loose items). Returns "removed N".
    [TestHook("GunPowdered.removeLandingPieces")]
    private static string RemoveLandingPieces()
    {
        int n = 0;
        foreach (GameObject go in Placed)
        {
            if (go == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "GrenadeTestHooks.RemoveLandingPieces: skips to the next item (continue) because go == null " +
                            "(line 199)");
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

        Placed.Clear();
        ModLog.Verbose("GrenadeTestHooks: removed " + n + " piece(s) placed on landings");
        return "removed " + n;
    }
}
