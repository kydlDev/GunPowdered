// MobileCannonHandles.cs - The muzzle and the touch hole a player looks at on a Mobile Cannon

using GunPowdered.Core;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     Makes the muzzle and the touch hole of a Mobile Cannon: empties of the model that ride on the barrel, so they
///     follow the crank, each with a small box to look at.
/// </summary>
internal static class MobileCannonHandles
{
    private const string MuzzleName = "Muzzle", TouchHoleName = "TouchHole";

    /// <summary>
    ///     D-182: the muzzle keeps its small box - a 0.7 m solid box is part of the cart's body and tipped its nose
    ///     down (a19play1 mobilecannon-fire: the ball landed 2 m away); looking anywhere on the cannon but its handle
    ///     loads it instead (MobileCannonUsePatch).
    /// </summary>
    internal static Transform Muzzle(MobileCannonGun gun, Transform model, Transform barrel)
    {
        Transform point = Point(barrel, model.Find(MuzzleName), "gp_muzzle");
        Handle<MobileCannonMuzzle>(gun, point, new Vector3(0.3f, 0.3f, 0.35f));
        ModLog.Verbose($"MobileCannonHandles.Muzzle: made {point != null}");
        return point;
    }

    internal static Transform TouchHole(MobileCannonGun gun, Transform model, Transform barrel)
    {
        Transform point = Point(barrel, model.Find(TouchHoleName), "gp_touchhole");
        Handle<MobileCannonTouchHole>(gun, point, new Vector3(0.2f, 0.2f, 0.2f));
        ModLog.Verbose($"MobileCannonHandles.TouchHole: made {point != null}");
        return point;
    }

    /// <summary>The text at the muzzle; no refill prompt until it is empty (user 2026-11-26).</summary>
    internal static string HoverText(string state, bool offersLoad)
    {
        string text = Localization.instance.Localize(PlayerText.Shown("Mobile Cannon (" + state + ")" + (offersLoad
            ? "\n[<color=yellow><b>$KEY_Use</b></color>] Load gunpowder and a Flametal Cannon Ball"
            : "")));
        if (RuleLog.Due("MobileCannonHandles.HoverText", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHandles.HoverText", RuleLog.StatusSeconds,
                $"MobileCannonHandles.HoverText: returns '{text}'");
        }

        return text;
    }

    private static Transform Point(Transform barrel, Transform empty, string name)
    {
        Transform point = null;
        if (empty != null)
        {
            point = new GameObject(name).transform;
            point.SetParent(barrel, false);
            point.position = empty.position;
            point.rotation = barrel.rotation;
        }

        ModLog.Verbose($"MobileCannonHandles.Point: {name}, the model has it {empty != null}");
        return point;
    }

    private static void Handle<T>(MobileCannonGun gun, Transform at, Vector3 size) where T : MobileCannonPart
    {
        if (RuleLog.Due("MobileCannonHandles.Handle", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonHandles.Handle", RuleLog.StatusSeconds,
                $"MobileCannonHandles.Handle(at={RuleLog.Shown(at)}, size={RuleLog.Shown(size)})");
        }

        if (at == null)
        {
            if (RuleLog.Due("MobileCannonHandles.Handle:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonHandles.Handle:4", RuleLog.StatusSeconds,
                    $"MobileCannonHandles.Handle: returns because at == null - at={RuleLog.Shown(at)}, " +
                        $"size={RuleLog.Shown(size)}");
            }

            return;
        }

        at.gameObject.layer = gun.gameObject.layer;
        BoxCollider box = at.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        at.gameObject.AddComponent<T>().Gun = gun;
    }
}
