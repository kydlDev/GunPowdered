// CoreTestHooks.cs - TestLab hooks for the core behaviours (Rain Barrel, Leaching Station, bucket, ...

// kydl:read-only-observer - test-only reads and writes on the mod's own pieces and the local player's inventory

using System.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Water.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the core behaviours (Rain Barrel, Leaching Station, bucket, deposits). They only read state,
///     set up a starting state the game would reach slowly (water in a barrel, a batch that started a day ago) or call
///     the mod's REAL code path (BucketUse.Use). The tests themselves use the game's own interaction, crafting and
///     Bjornita's RPCs.
/// </summary>
internal static partial class CoreTestHooks
{
    private const float KillFactor = 10f;
    private const float KillExtra = 1000f;
    private const float NearMetres = 30f;
    private const float SearchStep = 3f;
    private const float ShoreHeight = 0.2f;
    private const int Directions = 8;
    private const float WadeDepth = 0.3f;

    /// The value of one ZDO key of a tagged object as text ("int:1", "float:30", "long:123"; "none" when the key is not
    /// set, "no object" without one).
    [TestHook("GunPowdered.zdoValue")]
    private static string ZdoValue(GameObject target, string key)
    {
        ZNetView view = target != null ? target.GetComponentInParent<ZNetView>() : null;
        if (view == null || !view.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CoreTestHooks.ZdoValue: returns \"no object\" because view == null || !view.IsValid() (line 22)");
            }

            return "no object";
        }

        ZDO zdo = view.GetZDO();
        string value;
        if (zdo.GetInt(key, int.MinValue) != int.MinValue)
        {
            value = zdo.GetInt(key).ToString();
        }
        else if (!float.IsNaN(zdo.GetFloat(key, float.NaN)))
        {
            value = zdo.GetFloat(key).ToString("0.###");
        }
        else if (zdo.GetLong(key, long.MinValue) != long.MinValue)
        {
            value = zdo.GetLong(key).ToString();
        }
        else
        {
            value = "none";
        }

        ModLog.Verbose("CoreTestHooks: zdo " + key + " of " + target.name + " = " + value + ", owner me " +
                       view.IsOwner());
        return value;
    }

    /// Writes one ZDO value on a tagged object (type int / float / long) as its owner would: a starting state for a
    /// test. Returns "set" or why not.
    [TestHook("GunPowdered.setZdo")]
    private static string SetZdo(GameObject target, string key, string type, double value)
    {
        ZNetView view = target != null ? target.GetComponentInParent<ZNetView>() : null;
        if (view == null || !view.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CoreTestHooks.SetZdo: returns \"no object\" because view == null || !view.IsValid() (line 37)");
            }

            return "no object";
        }

        if (!view.IsOwner())
        {
            view.ClaimOwnership();
        }

        ZDO zdo = view.GetZDO();
        switch (type)
        {
            case "int":
                zdo.Set(key, (int)value);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.SetZdo: leaves the loop / case (break) (line 42)");
            }

            break;

            case "float":
                zdo.Set(key, (float)value);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.SetZdo: leaves the loop / case (break) (line 43)");
            }

            break;

            case "long":
                zdo.Set(key, (long)value);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.SetZdo: leaves the loop / case (break) (line 44)");
            }

            break;

            default:
            {
                string setZdoResult = "unknown type " + type;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"CoreTestHooks.SetZdo: returns {setZdoResult} (line 45)");
                }

                return setZdoResult;
            }
        }

        ModLog.Verbose("CoreTestHooks: set " + key + " (" + type + ") of " + target.name + " to " + value);
        return view.IsOwner() ? "set" : "not owner";
    }

    /// Uses the held item through the mod's real bucket code (BucketUse.Use). Returns "handled &lt;prefab before&gt;"
    /// or "not a bucket".
    [TestHook("GunPowdered.bucketUse")]
    private static string BucketUseHook()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.BucketUseHook: returns \"no player\" because p == null (line 56)");
            }

            return "no player";
        }

        ItemDrop.ItemData held = p.GetCurrentWeapon();
        string before = BucketUse.PrefabOf(held);
        bool handled = BucketUse.Use(p, held);
        ModLog.Verbose("CoreTestHooks: bucket use with " + before + " -> handled " + handled);
        return handled ? "handled " + before : "not a bucket (" + before + ")";
    }

    /// The prefab of the item in the player's hand ("" with an empty hand).
    [TestHook("GunPowdered.heldPrefab")]
    private static string HeldPrefab()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("CoreTestHooks.HeldPrefab()");
        }

        Player p = Player.m_localPlayer;
        string heldPrefabResult = p != null ? BucketUse.PrefabOf(p.GetCurrentWeapon()) : "no player";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"CoreTestHooks.HeldPrefab: returns {heldPrefabResult} (line 70)");
        }

        return heldPrefabResult;
    }

    /// One ZDO value of a tagged object as a number (float, then int), for checks with min / max; -1 without an object.
    [TestHook("GunPowdered.zdoNumber")]
    private static double ZdoNumber(GameObject target, string key)
    {
        ZNetView view = target != null ? target.GetComponentInParent<ZNetView>() : null;
        if (view == null || !view.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "CoreTestHooks.ZdoNumber: returns -1d because view == null || !view.IsValid() (line 78)");
            }

            return -1d;
        }

        float f = view.GetZDO().GetFloat(key, float.NaN);
        double value = !float.IsNaN(f) ? f : view.GetZDO().GetInt(key);
        ModLog.Verbose("CoreTestHooks: zdo number " + key + " of " + target.name + " = " + value.ToString("0.###"));
        return value;
    }

    /// Sets a float Tunable of ModSettings by its field name for the test ("reset" puts every touched one back).
    /// Returns the value now in use.
    [TestHook("GunPowdered.setTunable")]
    private static string SetTunable(string field, string value)
    {
        FieldInfo info = AccessTools.Field(typeof(ModSettings), field);
        if (!(info?.GetValue(null) is Tunable<float> t))
        {
            string setTunableResult = "no float Tunable " + field;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"CoreTestHooks.SetTunable: returns {setTunableResult} because !(info?.GetValue(null) is " +
                        $"Tunable<float> t) (line 90)");
            }

            return setTunableResult;
        }

        if (value == "reset")
        {
            t.Reset();
        }
        else
        {
            t.Value = float.Parse(value, CultureInfo.InvariantCulture);
        }

        ModLog.Verbose("CoreTestHooks: Tunable " + field + " = " + t.Value);
        return t.Value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// Kills the nearest creature of a prefab within 30 m through the game's own damage (so its death drops run).
    /// Returns "killed &lt;name&gt;" or why not.
    [TestHook("GunPowdered.killNearest")]
    private static string KillNearest(string prefab)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.KillNearest: returns \"no player\" because p == null (line 102)");
            }

            return "no player";
        }

        Character best = null;
        float bestDist = 30f;
        foreach (Character c in Character.GetAllCharacters())
        {
            float d = Vector3.Distance(c.transform.position, p.transform.position);
            if (c != p && Utils.GetPrefabName(c.gameObject) == prefab && d < bestDist)
            {
                best = c;
                bestDist = d;
            }
        }

        if (best == null)
        {
            string killNearestResult = "no " + prefab + " within 30 m";
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"CoreTestHooks.KillNearest: returns {killNearestResult} because best == null (line 110)");
            }

            return killNearestResult;
        }

        var hit = new HitData { m_point = best.transform.position, m_dir = Vector3.down };
        hit.m_damage.m_blunt = best.GetHealth() * KillFactor + KillExtra;
        hit.SetAttacker(p);
        best.Damage(hit);
        ModLog.Verbose("CoreTestHooks: killed " + prefab + " at " + bestDist.ToString("0.0") + " m (health was " +
                       best.GetHealth().ToString("0") + ")");
        return "killed " + prefab;
    }

    /// How many living creatures of a prefab are within 30 m of the player (e.g. the Blobs an Oozer splits into when it
    /// dies).
    [TestHook("GunPowdered.countCreatures")]
    private static int CountCreatures(string prefab)
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("CoreTestHooks.CountCreatures: returns -1 because p == null (line 124)");
            }

            return -1;
        }

        int n = 0;
        foreach (Character c in Character.GetAllCharacters())
        {
            if (c != null && !c.IsDead() && Utils.GetPrefabName(c.gameObject) == prefab &&
                Vector3.Distance(c.transform.position, p.transform.position) < NearMetres)
            {
                n++;
            }
        }

        ModLog.Verbose("CoreTestHooks: " + n + " living " + prefab + " within 30 m");
        return n;
    }

    /// Removes (without a death, so without drops) every creature of a prefab within 30 m: the Blobs an earlier Oozer
    /// test left alive (run regress1).
    [TestHook("GunPowdered.removeCreatures")]
    private static int RemoveCreatures(string prefab)
    {
        Player p = Player.m_localPlayer;
        int removed = -1;
        if (p != null && ZNetScene.instance != null)
        {
            List<Character> doomed = Character.GetAllCharacters().FindAll(c =>
                c != null && c != p && Utils.GetPrefabName(c.gameObject) == prefab &&
                Vector3.Distance(c.transform.position, p.transform.position) < NearMetres);
            doomed.ForEach(RemoveCreature);
            removed = doomed.Count;
        }

        ModLog.Verbose("CoreTestHooks.RemoveCreatures: " + prefab + " within 30 m, returns " + removed);
        return removed;
    }

    private static void RemoveCreature(Character c)
    {
        ZNetView view = c.GetComponent<ZNetView>();
        if (view != null && view.IsValid())
        {
            view.ClaimOwnership();
        }

        ModLog.Verbose($"CoreTestHooks.RemoveCreature: {c.name}");
        ZNetScene.instance.Destroy(c.gameObject);
    }

    /// Moves the player to the nearest shore within `radius` m and turns them to the water: open water lies 1.5-2.5 m
    /// ahead (where the bucket looks). Uses the game's own teleport. Returns "shore at (x, z), water ahead" or "no
    /// water within N m".
    [TestHook("GunPowdered.goToWater")]
    private static string GoToWater(double radius)
    {
        Player p = Player.m_localPlayer;
        string answer = "no player";
        if (p != null && ZoneSystem.instance != null)
        {
            answer = NearestShore(p.transform.position, (float)radius, out Vector3 stand, out Vector3 dir)
                ? "shore at (" + stand.x.ToString("0") + ", " + stand.z.ToString("0") + "), water ahead"
                : "no water within " + radius.ToString("0") + " m";
            if (dir != Vector3.zero)
            {
                p.TeleportTo(stand, Quaternion.LookRotation(dir), true);
            }
        }

        ModLog.Verbose("CoreTestHooks.GoToWater: returns " + answer);
        return answer;
    }

    private static bool NearestShore(Vector3 from, float radius, out Vector3 stand, out Vector3 dir)
    {
        float best = float.MaxValue;
        stand = from;
        dir = Vector3.zero;
        for (float x = -radius; x <= radius; x += SearchStep)
        {
            for (float z = -radius; z <= radius; z += SearchStep)
            {
                float distance = new Vector2(x, z).magnitude;
                var at = new Vector3(from.x + x, 0f, from.z + z);
                if (distance < best && IsShore(ref at, out Vector3 water))
                {
                    best = distance;
                    stand = at;
                    dir = water;
                }
            }
        }

        ModLog.Verbose($"CoreTestHooks.NearestShore: {best:0} m away at {stand:0.0}, facing {dir:0.0}");
        return dir != Vector3.zero;
    }

    /// <summary>
    ///     Dry, loaded ground (an unloaded point reads 0 m and looked like water, run core4) with water 2 m ahead in
    ///     one of the directions.
    /// </summary>
    private static bool IsShore(ref Vector3 at, out Vector3 dir)
    {
        float sea = ZoneSystem.instance.m_waterLevel;
        bool dry = ZoneSystem.instance.GetGroundHeight(at, out float ground) && ground > sea + ShoreHeight;
        dir = Vector3.zero;
        for (int a = 0; a < Directions && dry && dir == Vector3.zero; a++)
        {
            Vector3 ahead = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward;
            bool wet = ZoneSystem.instance.GetGroundHeight(at + ahead * 2f, out float under)
                && under <= sea - WadeDepth;
            dir = wet ? ahead : Vector3.zero;
        }

        at.y = ground + ShoreHeight;
        if (RuleLog.Due("CoreTestHooks.IsShore", RuleLog.StatusSeconds))
        {
            ModLog.Every("CoreTestHooks.IsShore", RuleLog.StatusSeconds,
                $"CoreTestHooks.IsShore: {at:0.0}, dry {dry}, returns {dir != Vector3.zero}");
        }

        return dir != Vector3.zero;
    }
}
