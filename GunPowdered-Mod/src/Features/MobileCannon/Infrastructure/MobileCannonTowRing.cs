// MobileCannonTowRing.cs - The tow ring a player looks at to hitch or unhitch a Mobile Cannon

using GunPowdered.Core;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>The cannon's tow ring at the end of the trail: E hitches the cannon to a harnessed Asksvin or unhitches
/// it.</summary>
internal sealed class MobileCannonTowRing : MonoBehaviour, Hoverable, Interactable
{
    internal MobileCannonTow Tow { get; set; }

    public string GetHoverName()
    {
        if (RuleLog.Due("MobileCannonTowRing.GetHoverName:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverName:8", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverName: returns 'Mobile Cannon tow ring' - tick " +
                    $"{System.Environment.TickCount}");
        }

        return PlayerText.Shown("Mobile Cannon tow ring");
    }

    public string GetHoverText()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MobileCannonTowRing.GetHoverText - tick {System.Environment.TickCount}");
        }

        string what = Tow != null && Tow.Towed ? "Unhitch from the Asksvin" : "Hitch to a harnessed Asksvin";
        string getHoverText =
            Localization.instance.Localize(
                PlayerText.Shown("Mobile Cannon tow ring\n[<color=yellow><b>$KEY_Use</b></color>] " + what));
        if (RuleLog.Due("MobileCannonTowRing.GetHoverText:420", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverText:420", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverText: returns {getHoverText} (line 420)");
        }

        return getHoverText;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("MobileCannonTowRing.GetHoverOffset:9", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.GetHoverOffset:9", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        bool interactResult = !hold && Tow != null && Tow.Use(user as Player);
        if (RuleLog.Due("MobileCannonTowRing.Interact:10", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.Interact:10", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.Interact: returns {RuleLog.Shown(interactResult)}");
        }

        return interactResult;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("MobileCannonTowRing.UseItem:12", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowRing.UseItem:12", RuleLog.StatusSeconds,
                $"MobileCannonTowRing.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }
}
