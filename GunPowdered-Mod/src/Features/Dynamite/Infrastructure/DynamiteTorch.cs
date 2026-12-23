// DynamiteTorch.cs - is there a lit torch in the hand

using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Domain;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     Lighting a fuse needs a torch. Expected outcome: true for a torch in either hand.
/// </summary>
internal static class DynamiteTorch
{
    // a Torch type item equipped in either hand (the hand cannon's rule, CannonInventory.HoldsTorch)
    internal static bool TorchInHand(Humanoid user)
    {
        Inventory inv = user != null ? user.GetInventory() : null;
        bool torch = inv != null && inv.GetAllItems()
            .Exists(i => i.m_equipped && i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch);
        ModLog.Verbose($"DynamiteTorch.TorchInHand: inventory {inv != null}, returns {torch}");
        return torch;
    }
}
