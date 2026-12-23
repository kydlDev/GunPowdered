// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using GunPowdered.Features.Cannon.Infrastructure;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Features.ExplosiveArrows.Infrastructure;
using GunPowdered.Features.Grenades.Infrastructure;
using GunPowdered.Features.Guano.Infrastructure;
using GunPowdered.Features.Gunpowder.Infrastructure;
using GunPowdered.Features.MobileCannon.Infrastructure;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Features.Saltpeter.Infrastructure;
using GunPowdered.Features.Skilling.Infrastructure;
using GunPowdered.Features.Sulfur.Infrastructure;
using GunPowdered.Features.Water.Infrastructure;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace GunPowdered.Bootstrap;

/// <summary>
///     Starts and stops the mod: its page in the F6 menu and its features (through KydlCore's KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 100;

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features = new IFeature[]
        {
            new GuanoFeature(),
            new WaterFeature(),
            new SaltpeterFeature(),
            new SulfurFeature(),
            new GunpowderFeature(),
            new GrenadesFeature(),
            new CannonFeature(),
            new MusketFeature(),
            new ExplosiveArrowsFeature(),
            new DynamiteFeature(),
            new MobileCannonFeature(),
            new SkillingFeature()
        };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
