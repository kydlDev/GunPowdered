// AsksvinLeadRope.cs - D-144 (T-014): the saddle's chest rope as something to take hold of: a small trigger ...

using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     D-144 (T-014): the saddle's chest rope as something to take hold of: a small trigger box in front of the saddle
///     (child "gp_lead_rope" of the Asksvin) that answers the player's look like any piece ("[E] Lead ..."). E toggles
///     leading the Asksvin by it (<see cref="AsksvinReverse.ToggleLead" />). Only an Asksvin with a saddle has it; the
///     saddle itself (mount) and the animal (pet) keep their own E.
/// </summary>
internal sealed class AsksvinLeadRope : MonoBehaviour, Hoverable, Interactable
{
    private const string ObjectName = "gp_lead_rope";

    /// <summary>
    ///     Where the rope sits when the saddle cannot be measured (Asksvin space: centre line, chest height, in front
    ///     of the saddle).
    /// </summary>
    internal static readonly Vector3 FallbackLocal = new(0f, 1.0f, 0.6f);

    /// <summary>From the rider's seat to the chest rope, in the Asksvin's space (forward and down to the
    /// chest).</summary>
    internal static readonly Vector3 SeatToRope = new(0f, -0.7f, 0.8f);

    private BoxCollider _box;
    private bool _placed;

    private AsksvinReverse _reverse;

    private void Update()
    {
        bool saddled = _reverse != null && _reverse.Saddled;
        if (_box == null)
        {
            _box = GetComponent<BoxCollider>();
        }

        if (_box != null && _box.enabled != saddled)
        {
            _box.enabled = saddled; // without a saddle the box must not catch the look meant for the animal
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("asksvin-rope-" + GetInstanceID(), 10d,
                "AsksvinLeadRope: rope box " + (_box != null && _box.enabled ? "on" : "off") + ", saddled " + saddled +
                ", at " + transform.localPosition.ToString("0.00"));
        }

        if (_placed || !saddled)
        {
            if (RuleLog.Due("AsksvinLeadRope.Update:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinLeadRope.Update:1", RuleLog.StatusSeconds,
                    $"AsksvinLeadRope.Update: returns because _placed || !saddled - " +
                        $"_placed={RuleLog.Shown(_placed)}, saddled={RuleLog.Shown(saddled)}");
            }

            return;
        }

        _placed = true;
        // the rider's seat (Sadle.m_attachPoint) is on the saddle; the chest rope runs round the chest just in front of
        // and below it. (The saddle's skinned renderer bounds were tried first, a14back1: they are inflated, the rope
        // landed 3 m ahead of the root, in front of the head.)
        Transform a = _reverse.transform;
        Tameable tame = _reverse.GetComponent<Tameable>();
        Transform seat = tame != null && tame.m_saddle != null ? tame.m_saddle.m_attachPoint : null;
        if (seat == null)
        {
            ModLog.Info("AsksvinLeadRope: no saddle seat on " + _reverse.name + ", the chest rope stays at " +
                        FallbackLocal);
            return;
        }

        Vector3 s = a.InverseTransformPoint(seat.position);
        Collider body = _reverse.GetComponent<Collider>();
        float front = float.MinValue;
        if (body != null)
        {
            for (int i = 0; i < 8; i++)
            {
                front = Mathf.Max(front,
                    a.InverseTransformPoint(body.bounds.center + Vector3.Scale(body.bounds.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))).z);
            }
        }

        // a14back2: from the seat alone the box sat inside the body collider (front 1.23 m), where the player's look
        // hits the body first: it goes just outside the body's front, on the chest
        float z = Mathf.Max(s.z + SeatToRope.z, front + 0.1f + 0.175f);
        transform.localPosition = new Vector3(0f, s.y + SeatToRope.y, z);
        ModLog.Info(
            $"AsksvinLeadRope: chest rope of {_reverse.name} at {transform.localPosition:0.00} (seat {s:0.00}; body " +
                $"collider "
            + (body != null
                ? a.InverseTransformPoint(body.bounds.min).ToString("0.00") + ".." +
                  a.InverseTransformPoint(body.bounds.max).ToString("0.00")
                : "none") + ")");
    }

    public string GetHoverText()
    {
        if (RuleLog.Due("AsksvinLeadRope.GetHoverText", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.GetHoverText", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.GetHoverText - tick {System.Environment.TickCount}");
        }

        if (_reverse == null || !_reverse.Saddled)
        {
            if (RuleLog.Due("AsksvinLeadRope.GetHoverText:2", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinLeadRope.GetHoverText:2", RuleLog.StatusSeconds,
                    $"AsksvinLeadRope.GetHoverText: returns '' because _reverse == null || !_reverse.Saddled - " +
                        $"_reverse={RuleLog.Shown(_reverse)}");
            }

            return "";
        }

        Player p = Player.m_localPlayer;
        bool mine = p != null && _reverse.Leader == p.GetZDOID();
        string getHoverText = Localization.instance.Localize(
            "Chest rope\n[<color=yellow><b>$KEY_Use</b></color>] " +
            (mine ? AsksvinReverseRules.LetGoHover : AsksvinReverseRules.LeadHover));
        if (RuleLog.Due("AsksvinLeadRope.GetHoverText:84", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.GetHoverText:84", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.GetHoverText: returns {getHoverText} (line 84)");
        }

        return getHoverText;
    }

    public string GetHoverName()
    {
        if (RuleLog.Due("AsksvinLeadRope.GetHoverName:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.GetHoverName:3", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.GetHoverName: returns 'Chest rope' - tick {System.Environment.TickCount}");
        }

        return "Chest rope";
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("AsksvinLeadRope.GetHoverOffset:4", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.GetHoverOffset:4", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (hold || _reverse == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AsksvinLeadRope.Interact: held or no animal - returns false - " +
                    $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return false;
        }

        bool done = _reverse.ToggleLead(user as Player);
        ModLog.Verbose("AsksvinLeadRope.Interact: returns " + done);
        return done;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("AsksvinLeadRope.UseItem:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.UseItem:5", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }

    /// <summary>
    ///     Puts the rope box on the Asksvin (once). Expected outcome: the child exists, a trigger, on a layer the
    ///     player's look can hit.
    /// </summary>
    internal static void AddTo(AsksvinReverse reverse)
    {
        if (reverse == null || reverse.transform.Find(ObjectName) != null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"AsksvinLeadRope.AddTo: none or already there - returns - " +
                    $"reverse={RuleLog.Shown(reverse)}");
            }

            return;
        }

        var go = new GameObject(ObjectName);
        go.layer = LayerMask.NameToLayer("piece_nonsolid");
        go.transform.SetParent(reverse.transform, false);
        go.transform.localPosition = FallbackLocal;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(0.9f, 0.7f, 0.35f);
        go.AddComponent<AsksvinLeadRope>()._reverse = reverse;
        ModLog.Verbose("AsksvinLeadRope.AddTo: rope box on " + reverse.name + " - returns");
    }

    /// <summary>
    ///     The rope's world position (the point the leading player is measured from). Expected outcome: the box's
    ///     centre, or the fallback place.
    /// </summary>
    internal static Vector3 WorldPoint(AsksvinReverse reverse)
    {
        if (RuleLog.Due("AsksvinLeadRope.WorldPoint", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.WorldPoint", RuleLog.StatusSeconds,
                "AsksvinLeadRope.WorldPoint(reverse=" + RuleLog.Shown(reverse) + ")");
        }

        Transform t = reverse != null ? reverse.transform.Find(ObjectName) : null;
        Vector3 worldPoint = t != null ? t.position :
            reverse != null ? reverse.transform.TransformPoint(FallbackLocal) : Vector3.zero;
        if (RuleLog.Due("AsksvinLeadRope.WorldPoint:47", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinLeadRope.WorldPoint:47", RuleLog.StatusSeconds,
                $"AsksvinLeadRope.WorldPoint: returns {worldPoint} (line 47)");
        }

        return worldPoint;
    }
}
