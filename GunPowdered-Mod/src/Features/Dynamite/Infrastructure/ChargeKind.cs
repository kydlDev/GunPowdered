// ChargeKind.cs - what one dynamite item is made of: its prefabs, ids and live settings

using System;
using UnityEngine;

namespace GunPowdered.Features.Dynamite.Infrastructure;

/// <summary>
///     One kind of charge: the stick (D-100) or the Deep North Dynamite Pack (D-108). Each has its own item, the object
///     set down, the blast and the crater; the numbers come from its Tunables at <see cref="Apply" />.
/// </summary>
internal sealed class ChargeKind
{
    internal float ExplosionScale = 1f;
    internal GameObject Item, Charge, Explosion, Crater;
    internal string ItemId, ChargeId, ExplosionId, CraterId, Name;
    internal Func<float> Radius, Blunt, Chop, Pickaxe, CreatureFirePerSecond, CraterRadius, CraterDepth;
    internal bool ShowsTimer; // D-108: a burning pack shows its countdown on screen
    internal Func<int> ToolTier;
}
