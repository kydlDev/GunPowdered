// MobileCannonPart.cs - A part of the Mobile Cannon the player looks at and uses (muzzle: load, touch hole: ...

using GunPowdered.Integrations.Valheim;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.MobileCannon.Infrastructure;

/// <summary>
///     A part of the Mobile Cannon the player looks at and uses (muzzle: load, touch hole: light the fuse). The cart
///     itself keeps its own E (grab).
/// </summary>
internal abstract class MobileCannonPart : MonoBehaviour, Hoverable, Interactable
{
    internal MobileCannonGun Gun { get; set; }

    public abstract string GetHoverName();

    public abstract string GetHoverText();

    public float GetHoverOffset()
    {
        if (RuleLog.Due("MobileCannonPart.GetHoverOffset:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPart.GetHoverOffset:1", RuleLog.StatusSeconds,
                $"MobileCannonPart.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Due("MobileCannonPart.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPart.Interact", RuleLog.StatusSeconds,
                $"MobileCannonPart.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, " +
                    $"alt={RuleLog.Shown(alt)})");
        }

        var p = user as Player;
        if (hold || p == null || Gun == null)
        {
            if (RuleLog.Due("MobileCannonPart.Interact:22", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonPart.Interact:22", RuleLog.StatusSeconds,
                    $"MobileCannonPart.Interact: returns false because hold || p == null || Gun == null (line 22) - " +
                        $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}, " +
                        $"p={RuleLog.Shown(p)}");
            }

            return false;
        }

        bool interact = Use(p);
        if (RuleLog.Due("MobileCannonPart.Interact:23", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPart.Interact:23", RuleLog.StatusSeconds,
                $"MobileCannonPart.Interact: returns {interact} (line 23)");
        }

        return interact;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("MobileCannonPart.UseItem:2", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPart.UseItem:2", RuleLog.StatusSeconds,
                $"MobileCannonPart.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }

    protected abstract bool Use(Player p);

    protected string LoadState()
    {
        string loadStateResult = Gun == null ? "?" : Gun.StateText;
        if (RuleLog.Due("MobileCannonPart.LoadState:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonPart.LoadState:3", RuleLog.StatusSeconds,
                $"MobileCannonPart.LoadState: returns {RuleLog.Shown(loadStateResult)}");
        }

        return loadStateResult;
    }
}

/// <summary>The muzzle: E loads gunpowder and one Cannon Ball.</summary>
internal sealed class MobileCannonMuzzle : MobileCannonPart
{
    public override string GetHoverName()
    {
        if (RuleLog.Due("MobileCannonMuzzle.GetHoverName:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonMuzzle.GetHoverName:5", RuleLog.StatusSeconds,
                $"MobileCannonMuzzle.GetHoverName: returns 'Mobile Cannon muzzle' - tick " +
                    $"{System.Environment.TickCount}");
        }

        return PlayerText.Shown("Mobile Cannon muzzle");
    }

    public override string GetHoverText()
    {
        string getHoverTextResult = Gun != null ? Gun.LoadHoverText() : PlayerText.Shown("Mobile Cannon muzzle");
        if (RuleLog.Due("MobileCannonMuzzle.GetHoverText:6", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonMuzzle.GetHoverText:6", RuleLog.StatusSeconds,
                $"MobileCannonMuzzle.GetHoverText: returns {RuleLog.Shown(getHoverTextResult)}");
        }

        return getHoverTextResult;
    }

    protected override bool Use(Player p)
    {
        bool useResult = Gun.Load(p);
        if (RuleLog.Due("MobileCannonMuzzle.Use:8", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonMuzzle.Use:8", RuleLog.StatusSeconds,
                $"MobileCannonMuzzle.Use: returns {RuleLog.Shown(useResult)}");
        }

        return useResult;
    }
}

/// <summary>The touch hole: E with a torch in hand lights the fuse.</summary>
internal sealed class MobileCannonTouchHole : MobileCannonPart
{
    public override string GetHoverName()
    {
        if (RuleLog.Due("MobileCannonTouchHole.GetHoverName:10", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTouchHole.GetHoverName:10", RuleLog.StatusSeconds,
                $"MobileCannonTouchHole.GetHoverName: returns 'Mobile Cannon touch hole' - tick " +
                    $"{System.Environment.TickCount}");
        }

        return PlayerText.Shown("Mobile Cannon touch hole");
    }

    public override string GetHoverText()
    {
        string getHoverTextResult2 = Localization.instance.Localize(PlayerText.Shown("Mobile Cannon (" + LoadState() +
                                              ")\n[<color=yellow><b>$KEY_Use</b></color>] Light the fuse (torch in " +
                                                  "hand)"));
        if (RuleLog.Due("MobileCannonTouchHole.GetHoverText:11", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTouchHole.GetHoverText:11", RuleLog.StatusSeconds,
                $"MobileCannonTouchHole.GetHoverText: returns {RuleLog.Shown(getHoverTextResult2)}");
        }

        return getHoverTextResult2;
    }

    protected override bool Use(Player p)
    {
        bool useResult2 = Gun.Light(p) == null;
        if (RuleLog.Due("MobileCannonTouchHole.Use:13", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTouchHole.Use:13", RuleLog.StatusSeconds,
                $"MobileCannonTouchHole.Use: returns {RuleLog.Shown(useResult2)}");
        }

        return useResult2;
    }
}
