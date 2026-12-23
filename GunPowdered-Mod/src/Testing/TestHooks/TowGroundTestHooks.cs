// TowGroundTestHooks.cs - Test only: the ground and the obstacles of the Mobile Cannon towing tests - slope and ...

using System.Collections.Generic;
using System.Text;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Test only: the ground and the obstacles of the Mobile Cannon towing tests - slope and height readings, the
///     KydlFlat template's mountain cliff (there and back), and trees beside the tow path. Split from
///     AsksvinTowTestHooks (class size, PROJECT_RULES 7); the Asksvin itself stays there.
/// </summary>
internal static class TowGroundTestHooks
{
    private const float RiseWay = 12f;

    private const float SlopeProbe = 4f;
    private const float ProbeSpan = 8f;
    private const float TowLength = 12f;
    private const float SmallestSquare = 0.0001f;
    private const float FirstRing = 10f;
    private const float Diameter = 2f;
    private const float RingStep = 5f;
    private const int SpotsPerRing = 24;
    private const float WidestRing = 90f;
    private const float WideRingStep = 15f;
    private const int Directions = 8;
    private const int DirectionDegrees = 45;
    private const float ArriveHeight = 0.5f;
    private const float ArenaHeight = 0.3f;

    // ---- slopes: the KydlFlat template's baked cliffs ---- The test world is levelled on purpose (KydlFlat,
    // Claude\shared\TestLab\templates\README.md: "tests do not build terrain ... they use the flat ground and the baked
    // cliffs"). a9slope5..8 built a tilted slab instead: the game's grass threw ~800 NullReferenceExceptions on it
    // (ClutterSystem.GetGroundInfo wants a Heightmap under every terrain hit). The slope test now uses the template's
    // mountain cliff: bottom (200, -116), top (200, -145), 20 m rise over a 25 m run (about 39 degrees), flat top 20 m
    // wide (bake.txt).
    internal static readonly Vector3 MountainCliffBottom = new(200f, 53f, -116f),
        MountainCliffTop = new(200f, 73f, -145f);

    private static Vector3 _arenaSpot;
    private static Quaternion _arenaRot = Quaternion.identity;


    private static readonly List<GameObject> Trees = new();

    /// <summary>
    ///     Sends the towing Asksvin onto the steepest ground near it: the player (its follow target) goes
    ///     <paramref name="metres" /> away, uphill (<paramref name="mode" /> "up") or along the slope ("across", the
    ///     side-slope case that tips carts). Returns "slope mode, rise R m over M m (G deg)".
    /// </summary>
    [TestHook("GunPowdered.asksvinFollowSlope")]
    private static string FollowSlope(string mode, double metres)
    {
        Player p = Player.m_localPlayer;
        GameObject animal = AsksvinTowTestHooks.Animal;
        MonsterAI ai = animal != null ? animal.GetComponent<MonsterAI>() : null;
        string answer = "no player or no asksvin";
        if (p != null && ai != null && ZoneSystem.instance != null)
        {
            Vector3 from = animal.transform.position;
            Vector3 at = mode == "across"
                ? Across(from, animal.transform.forward, (float)metres, out float rise)
                : Uphill(from, (float)metres, out rise);
            at.y = GroundY(at);
            PutPlayer(p, at);
            GameObject cannon = MobileCannonTestHooks.Cannon;
            if (cannon != null)
            {
                AsksvinTowTestHooks.CannonStart = cannon.transform.position;
            }

            ai.SetFollowTarget(p.gameObject);
            float way = Vector3.Distance(AsksvinTowTestHooks.Flat(at), AsksvinTowTestHooks.Flat(from));
            answer = $"slope {mode}, rise {at.y - GroundY(from):0.0} m over {way:0} m, gradient as rise per 12 m " +
                     $"{rise:0.0} m ({Mathf.Atan2(rise, RiseWay) * Mathf.Rad2Deg:0} deg), asksvin {from:0.0} facing " +
                     $"{animal.transform.forward:0.0} -> player {at:0.0}";
        }

        ModLog.Info("TowGroundTestHooks.FollowSlope: returns " + answer);
        return answer;
    }

    /// <summary>
    ///     The local fall line from height differences 4 m around the animal; along the contour (90 degrees to it), the
    ///     way the animal already faces, not back past the cannon (a9slope5).
    /// </summary>
    private static Vector3 Across(Vector3 from, Vector3 facing, float metres, out float rise)
    {
        var grad = new Vector3(
            GroundY(from + Vector3.right * SlopeProbe) - GroundY(from - Vector3.right * SlopeProbe), 0f,
            GroundY(from + Vector3.forward * SlopeProbe) - GroundY(from - Vector3.forward * SlopeProbe));
        rise = grad.magnitude / ProbeSpan * TowLength;
        Vector3 up = grad.sqrMagnitude > SmallestSquare ? grad.normalized : Vector3.forward;
        Vector3 along = Vector3.Cross(Vector3.up, up).normalized;
        along *= Vector3.Dot(along, facing) < 0f ? -1f : 1f;
        ModLog.Verbose($"TowGroundTestHooks.Across: along {along:0.00}, rise {rise:0.0} m per 12 m");
        return from + along * metres;
    }

    /// <summary>The highest ground within 2x metres (the arena itself is flat): the animal runs there,
    /// uphill.</summary>
    private static Vector3 Uphill(Vector3 from, float metres, out float rise)
    {
        float h0 = GroundY(from);
        Vector3 at = from + Vector3.forward * metres;
        rise = -1f;
        for (float r = FirstRing; r <= Diameter * metres; r += RingStep)
        {
            for (int i = 0; i < SpotsPerRing; i++)
            {
                Vector3 spot = from + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * r;
                float here = (GroundY(spot) - h0) / r * TowLength;
                at = here > rise ? spot : at;
                rise = Mathf.Max(rise, here);
            }
        }

        ModLog.Verbose($"TowGroundTestHooks.Uphill: to {at:0.0}, rise {rise:0.0} m per 12 m");
        return at;
    }

    private static void PutPlayer(Player p, Vector3 at)
    {
        Rigidbody body = p.GetComponent<Rigidbody>();
        p.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        ModLog.Verbose($"TowGroundTestHooks.PutPlayer: at {at:0.0}");
    }


    /// <summary>
    ///     The real (loaded) ground slope under the player, from heights 4 m around: "ground slope S deg". For checking
    ///     goToSlope after the zone loaded.
    /// </summary>
    [TestHook("GunPowdered.groundSlopeHere")]
    private static string GroundSlopeHere()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("TowGroundTestHooks.GroundSlopeHere: returns \"no player\" because p == null (line 73)");
            }

            return "no player";
        }

        Vector3 c = p.transform.position;
        float dx = GroundY(c + Vector3.right * 4f) - GroundY(c - Vector3.right * 4f),
            dz = GroundY(c + Vector3.forward * 4f) - GroundY(c - Vector3.forward * 4f);
        float deg = Mathf.Atan(new Vector2(dx, dz).magnitude / 8f) * Mathf.Rad2Deg;
        ModLog.Info("TowGroundTestHooks: ground slope " + deg.ToString("0") + " deg at " + c.ToString("0"));
        return "ground slope " + deg.ToString("0") + " deg";
    }

    /// <summary>
    ///     Diagnostics: ground heights in rings round the player by three methods (ZoneSystem.GetGroundHeight, a
    ///     terrain raycast, the world generator). Logged; returns the summary.
    /// </summary>
    [TestHook("GunPowdered.groundProfile")]
    private static string GroundProfile()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("TowGroundTestHooks.GroundProfile: returns \"no player\" because p == null (line 86)");
            }

            return "no player";
        }

        Vector3 o = p.transform.position;
        var sb = new StringBuilder("ground profile at " + o.ToString("0") + ":");
        int mask = LayerMask.GetMask("terrain");
        for (float r = 0f; r <= WidestRing; r += WideRingStep)
        {
            for (int i = 0; i < (r == 0f ? 1 : Directions); i++)
            {
                Vector3 c = o + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * r;
                float zs;
                bool ok = ZoneSystem.instance.GetGroundHeight(c, out zs);
                RaycastHit hit;
                string ray = Physics.Raycast(new Vector3(c.x, 1000f, c.z), Vector3.down, out hit, 2000f, mask)
                    ? hit.point.y.ToString("0.0")
                    : "-";
                sb.Append(" [r" + r.ToString("0") + " a" + i * DirectionDegrees + " zs "
                    + (ok ? zs.ToString("0.0") : "-") + " ray " +
                          ray + " gen " + WorldGenerator.instance.GetHeight(c.x, c.z).ToString("0.0") + "]");
            }
        }

        ModLog.Info("TowGroundTestHooks: " + sb);
        return sb.ToString();
    }

    /// <summary>
    ///     Ground height: the loaded ground where there is one, else the world generator's (GetGroundHeight answered
    ///     false everywhere in a9slope1).
    /// </summary>
    internal static float GroundY(Vector3 at)
    {
        if (RuleLog.Due("TowGroundTestHooks.GroundY", RuleLog.StatusSeconds))
        {
            ModLog.Every("TowGroundTestHooks.GroundY", RuleLog.StatusSeconds, $"TowGroundTestHooks.GroundY(at={at})");
        }

        float h;
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out h) && h != 0f)
        {
            float groundY = h;
            if (RuleLog.Due("TowGroundTestHooks.GroundY:109", RuleLog.StatusSeconds))
            {
                ModLog.Every("TowGroundTestHooks.GroundY:109", RuleLog.StatusSeconds,
                    $"TowGroundTestHooks.GroundY: returns {groundY} because ZoneSystem.instance != null && " +
                        $"ZoneSystem.instance.GetGroundHeight(at, out h) && h != 0f (line 109)");
            }

            return groundY;
        }

        float groundYResult =
            WorldGenerator.instance != null ? WorldGenerator.instance.GetHeight(at.x, at.z) : at.y;
        if (RuleLog.Due("TowGroundTestHooks.GroundY:110", RuleLog.StatusSeconds))
        {
            ModLog.Every("TowGroundTestHooks.GroundY:110", RuleLog.StatusSeconds,
                $"TowGroundTestHooks.GroundY: returns {groundYResult} (line 110)");
        }

        return groundYResult;
    }

    /// <summary>
    ///     Teleports the player onto the mountain cliff's flat top, <paramref name="metres" /> back from its edge (z
    ///     -145). The cannon is always placed south of the player and the Asksvin north of it, facing north
    ///     (a9cliff1/2: the teleport's facing is not used), so on the top the Asksvin faces the edge: the test first
    ///     tows DOWN the 39 degree face, turns round on the flat ground below and tows back UP. Returns "on the
    ///     mountain cliff top, M m from the edge".
    /// </summary>
    [TestHook("GunPowdered.goToMountainCliffTop")]
    private static string GoToMountainCliffTop(double metres)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TowGroundTestHooks.GoToMountainCliffTop: returns \"no player\" because p == null (line 129)");
            }

            return "no player";
        }

        _arenaSpot = p.transform.position;
        _arenaRot = p.transform.rotation;
        Vector3 at = MountainCliffTop + Vector3.back * (float)metres;
        p.TeleportTo(at + Vector3.up * ArriveHeight, p.transform.rotation, true);
        ModLog.Info("TowGroundTestHooks: teleport to " + at.ToString("0") + ", " + metres.ToString("0") +
                    " m behind the mountain cliff's edge");
        return "on the mountain cliff top, " + metres.ToString("0") + " m from the edge";
    }

    /// <summary>
    ///     True when the lab's cannon stands between <paramref name="min" /> and <paramref name="max" /> m height (for
    ///     "wait until" on the cliff: the Asksvin picks its own way down, a fixed wait caught it half way, a9g16g).
    /// </summary>
    [TestHook("GunPowdered.cannonHeightBetween")]
    private static bool CannonHeightBetween(double min, double max)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TowGroundTestHooks.CannonHeightBetween(min={min}, max={max})");
        }

        GameObject cannon = MobileCannonTestHooks.Cannon;
        bool cannonHeightBetweenResult = cannon != null && cannon.transform.position.y >= min &&
                                         cannon.transform.position.y <= max;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"TowGroundTestHooks.CannonHeightBetween: returns {cannonHeightBetweenResult} (line 143)");
        }

        return cannonHeightBetweenResult;
    }

    /// <summary>
    ///     Back from the cliff to where goToMountainCliffTop started (the arena spot), with the game's own distant
    ///     teleport, which waits for the ground there. Without it the next test's arena jump (270 m, instant) landed
    ///     before the arena ground had loaded: the player and the cannon fell through (a9g16e: mobilecannon-tow-break
    ///     after tow-slope, the cannon 23 m off, upright False). Pair it with a "wait until" on groundUnderPlayer.
    ///     Returns "back to the arena spot".
    /// </summary>
    [TestHook("GunPowdered.backFromCliff")]
    private static string BackFromCliff()
    {
        Player p = Player.m_localPlayer;
        if (p == null || _arenaSpot == Vector3.zero)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TowGroundTestHooks.BackFromCliff: returns \"no player or no arena spot\" because p == null || " +
                        "_arenaSpot == Vector3.zero (line 158)");
            }

            return "no player or no arena spot";
        }

        p.TeleportTo(_arenaSpot + Vector3.up * ArenaHeight, _arenaRot, true);
        ModLog.Info("TowGroundTestHooks: back to the arena spot " + _arenaSpot.ToString("0"));
        return "back to the arena spot";
    }

    /// <summary>True when the player is not teleporting and loaded ground (terrain layer) lies within 3 m under
    /// them.</summary>
    [TestHook("GunPowdered.groundUnderPlayer")]
    private static bool GroundUnderPlayer()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TowGroundTestHooks.GroundUnderPlayer()");
        }

        Player p = Player.m_localPlayer;
        if (p == null || p.IsTeleporting())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TowGroundTestHooks.GroundUnderPlayer: returns false because p == null || p.IsTeleporting() " +
                        "(line 170)");
            }

            return false;
        }

        bool groundUnderPlayerResult = Physics.Raycast(p.transform.position + Vector3.up * 1f, Vector3.down, 4f,
            LayerMask.GetMask("terrain"));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TowGroundTestHooks.GroundUnderPlayer: returns {groundUnderPlayerResult} (line 171)");
        }

        return groundUnderPlayerResult;
    }

    /// <summary>
    ///     Spawns <paramref name="count" /> trees (Beech1) on both sides of the line from the Asksvin to the player,
    ///     1.2-1.8 m off it, so the cannon's wheels and trail brush them. Returns "trees N".
    /// </summary>
    [TestHook("GunPowdered.treesOnPath")]
    private static string TreesOnPath(double count)
    {
        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("Beech1") : null;
        if (p == null || AsksvinTowTestHooks.Animal == null || prefab == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "TowGroundTestHooks.TreesOnPath: returns \"no player, asksvin or tree prefab\" because p == null " +
                        "|| AsksvinTowTestHooks.Animal == null || prefab == null (line 183)");
            }

            return "no player, asksvin or tree prefab";
        }

        Vector3 a = AsksvinTowTestHooks.Animal.transform.position, b = p.transform.position;
        var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(b - a, Vector3.up).normalized);
        int n = (int)count;
        for (int i = 0; i < n; i++)
        {
            Vector3 at = Vector3.Lerp(a, b, (i + 1f) / (n + 1f)) +
                         side * ((i % 2 == 0 ? 1f : -1f) * (1.2f + 0.3f * (i % 3)));
            float h;
            if (ZoneSystem.instance.GetGroundHeight(at, out h))
            {
                at.y = h;
            }

            Trees.Add(Object.Instantiate(prefab, at, Quaternion.identity));
        }

        ModLog.Info("TowGroundTestHooks: " + n + " trees beside the path");
        return "trees " + n;
    }

    /// <summary>Removes the trees treesOnPath spawned. Returns "trees removed N".</summary>
    [TestHook("GunPowdered.treesRemove")]
    private static string TreesRemove()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("TowGroundTestHooks.TreesRemove()");
        }

        int n = 0;
        foreach (GameObject t in Trees)
        {
            if (t == null)
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        "TowGroundTestHooks.TreesRemove: skips to the next item (continue) because t == null (line " +
                            "206)");
                }

                continue;
            }

            ZNetView v = t.GetComponent<ZNetView>();
            if (v != null && v.IsValid())
            {
                v.ClaimOwnership();
                ZNetScene.instance.Destroy(t);
                n++;
            }
        }

        Trees.Clear();
        string treesRemoveResult = "trees removed " + n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TowGroundTestHooks.TreesRemove: returns {treesRemoveResult} (line 211)");
        }

        return treesRemoveResult;
    }
}
