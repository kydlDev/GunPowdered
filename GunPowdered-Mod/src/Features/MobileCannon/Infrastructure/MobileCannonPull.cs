// MobileCannonPull.cs - The player who moves a Mobile Cannon by hand (D-105, D-106): the cart joint does the ...

using System.Collections.Generic;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     The player who moves a Mobile Cannon by hand (D-105, D-106): the cart joint does the moving; this part caps the
///     walking speed (through the Harmony speed patch), turns the player to face the cannon, uses stamina while moving,
///     and lets go when the stamina is gone.
/// </summary>
internal sealed class MobileCannonPull : MonoBehaviour
{
    private static readonly AccessTools.FieldRef<Vagon, GameObject> AttachedRef =
        AccessTools.FieldRefAccess<Vagon, GameObject>("m_attachedObject");

    private static readonly List<MobileCannonPull> Instances = new();

    private Transform _gripA, _gripB;
    private GameObject _lastHitched;

    private Vagon _vagon;

    /// <summary>
    ///     Since the last hitch: the fastest the hitched local player moved (m/s) and the stamina used (for the test
    ///     hooks).
    /// </summary>
    internal float MaxSpeedSeen { get; private set; }

    internal float StaminaUsed { get; private set; }

    /// <summary>True when the hands were put on the push handle in the last frame (for the test hooks).</summary>
    internal bool HandsOnHandle { get; private set; }

    /// <summary>The character hitched to this cannon (null when none).</summary>
    internal Character Hitched
    {
        get
        {
            GameObject go = _vagon != null ? AttachedRef(_vagon) : null;
            return go != null ? go.GetComponent<Character>() : null;
        }
    }

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonPull.Awake - tick {System.Environment.TickCount}");
        }

        _vagon = GetComponent<Vagon>();
        Instances.Add(this);
    }

    private void Update()
    {
        Character c = Hitched;
        NoticeHitch(c);

        var p = c as Player;
        if (p == null || p != Player.m_localPlayer)
        {
            if (RuleLog.Due("MobileCannonPull.Update:103", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonPull.Update:103", RuleLog.StatusSeconds,
                    $"MobileCannonPull.Update: returns because p == null || p != Player.m_localPlayer (line 103) - " +
                        $"p={RuleLog.Shown(p)}");
            }

            return;
        }

        Vector3 v = p.GetVelocity();
        float speed = new Vector3(v.x, 0f, v.z).magnitude;
        float cost =
            MobileCannonPullRules.StaminaCost(speed, Time.deltaTime, ModSettings.MobileCannonPullStamina.Value);
        if (cost > 0f)
        {
            p.UseStamina(cost);
        }

        StaminaUsed += cost;
        if (speed > MaxSpeedSeen)
        {
            MaxSpeedSeen = speed;
        }

        if (RuleLog.Due("mobilecannon-pull", RuleLog.StatusSeconds))
        {
            ModLog.Every("mobilecannon-pull", RuleLog.StatusSeconds,
                "MobileCannonPull: " + p.GetPlayerName() + " moves the cannon at " + speed.ToString("0.0") +
                " m/s, stamina " + p.GetStamina().ToString("0"));
        }

        if (MobileCannonPullRules.LetsGo(p.GetStamina()))
        {
            _vagon.Interact(p, false, false); // a second use lets go (the cart detaches in its Update)
            p.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_too_tired"));
            ModLog.Decision("mobile cannon pull", "let go", "no stamina left");
        }
    }

    private void NoticeHitch(Character c)
    {
        GameObject now = c != null ? c.gameObject : null;
        if (now != _lastHitched)
        {
            ModLog.Verbose("MobileCannonPull: " + name + " " + (c != null ? "hitched to " + c.name : "let go"));
            _lastHitched = now;
            MaxSpeedSeen = 0f;
            StaminaUsed = 0f;
        }
        if (RuleLog.Due("MobileCannonPull.NoticeHitch", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.NoticeHitch", RuleLog.StatusSeconds,
                $"MobileCannonPull.NoticeHitch: hitched to {RuleLog.Shown(c)}");
        }
    }

    private void LateUpdate()
    {
        if (RuleLog.Due("MobileCannonPull.LateUpdate", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.LateUpdate", RuleLog.StatusSeconds,
                $"MobileCannonPull.LateUpdate - tick {System.Environment.TickCount}");
        }

        Character c = Hitched;
        if (c == null)
        {
            HandsOnHandle = false;
            if (RuleLog.Due("MobileCannonPull.LateUpdate:49", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonPull.LateUpdate:49", RuleLog.StatusSeconds,
                    $"MobileCannonPull.LateUpdate: returns (line 49) - tick {System.Environment.TickCount}");
            }

            return;
        }

        if (_gripA == null)
        {
            Transform model = transform.Find(MobileCannonSetup.ModelName);
            _gripA = model != null ? model.Find(MobileCannonSetup.GripA) : null;
            _gripB = model != null ? model.Find(MobileCannonSetup.GripB) : null;
        }

        Vector3 towards = transform.position - c.transform.position;
        towards.y = 0f;
        HandsOnHandle =
            MobileCannonHands.Hold(c.GetComponentInChildren<Animator>(), _gripA, _gripB, towards.normalized);
    }

    private void OnDestroy()
    {
        if (RuleLog.Due("MobileCannonPull.OnDestroy", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.OnDestroy", RuleLog.StatusSeconds,
                $"MobileCannonPull.OnDestroy: tick {System.Environment.TickCount}");
        }

        Instances.Remove(this);
    }

    /// <summary>The cannon a character is hitched to (null when none): used by the speed and turning patches.</summary>
    internal static MobileCannonPull PulledBy(Character c)
    {
        if (RuleLog.Due("MobileCannonPull.PulledBy", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.PulledBy", RuleLog.StatusSeconds,
                $"MobileCannonPull.PulledBy(c={RuleLog.Shown(c)})");
        }

        if (c == null)
        {
            if (RuleLog.Due("MobileCannonPull.PulledBy:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonPull.PulledBy:1", RuleLog.StatusSeconds,
                    $"MobileCannonPull.PulledBy: returns null because c == null - c={RuleLog.Shown(c)}");
            }

            return null;
        }

        foreach (MobileCannonPull p in Instances)
        {
            if (p != null && p.Hitched == c)
            {
                MobileCannonPull pulledBy = p;
                if (RuleLog.Due("MobileCannonPull.PulledBy:78", RuleLog.StatusSeconds))
                {
                    ModLog.Every("MobileCannonPull.PulledBy:78", RuleLog.StatusSeconds,
                        $"MobileCannonPull.PulledBy: returns {pulledBy} because p != null && p.Hitched == c (line 78)");
                }

                return pulledBy;
            }
        }

        if (RuleLog.Due("MobileCannonPull.PulledBy:79", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.PulledBy:79", RuleLog.StatusSeconds,
                $"MobileCannonPull.PulledBy: returns null (line 79) - c={RuleLog.Shown(c)}");
        }

        return null;
    }

    /// <summary>Where the character should face: towards the cannon's body, flat.</summary>
    internal Quaternion FacingFor(Character c)
    {
        if (RuleLog.Due("MobileCannonPull.FacingFor", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.FacingFor", RuleLog.StatusSeconds,
                $"MobileCannonPull.FacingFor(c={RuleLog.Shown(c)})");
        }

        Vector3 to = transform.position - c.transform.position;
        to.y = 0f;
        Quaternion facingFor = to.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(to.normalized)
            : c.transform.rotation;
        if (RuleLog.Due("MobileCannonPull.FacingFor:88", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPull.FacingFor:88", RuleLog.StatusSeconds,
                $"MobileCannonPull.FacingFor: returns {facingFor} (line 88)");
        }

        return facingFor;
    }
}
