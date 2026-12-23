// GrenadeFuse.cs - D-157 (user 2026-11-23: the Explosives skill, grenade = "Add a fuse after landing"): a ...

using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Features.Skilling.Domain;
using GunPowdered.Features.Skilling.Infrastructure;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Grenades.Infrastructure;

/// <summary>
///     D-157 (user 2026-11-23: the Explosives skill, grenade = "Add a fuse after landing"): a Spiked Grenade no longer
///     bursts the moment it hits. Where its flight ends this landed grenade appears (the flight's spawn-on-hit), lies
///     on the ground with its fuse sparking, and bursts after 3 s (Explosives level 0) down to 1 s (level 100) of the
///     THROWER - worked out on the thrower's client (the game hands it the owner through IProjectile.Setup) and kept in
///     the object's ZDO, so whoever owns it later counts the same fuse. The burst is the grenade's own blast prefab,
///     set up with the thrower as its owner.
/// </summary>
internal sealed class GrenadeFuse : MonoBehaviour, IProjectile
{
    private const double MillisecondsPerSecond = 1000d;
    private const float EffectHeight = 0.15f;

    internal const string LitKey = "gp_gren_lit", FuseKey = "gp_gren_fuse";
    private const float SparkEvery = 0.35f;
    private bool _burst;
    private float _nextSpark;

    private ZNetView _nview;
    private Character _owner;

    /// <summary>How many landed grenades this client has seen burst (test hooks).</summary>
    internal static int Bursts { get; private set; }

    /// <summary>The fuse (s) of the last landed grenade this client set up (test hooks).</summary>
    internal static float LastFuse { get; private set; }

    private void Awake()
    {
        _nview = GetComponent<ZNetView>();
        ModLog.Verbose("GrenadeFuse.Awake: at " + transform.position.ToString("0.0") + ", network view " +
                       (_nview != null && _nview.IsValid()));
    }

    private void Update()
    {
        if (_burst || _nview == null || !_nview.IsValid() || !_nview.IsOwner())
        {
            if (RuleLog.Due("GrenadeFuse.Update:skip", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeFuse.Update:skip", RuleLog.StatusSeconds,
                    $"GrenadeFuse.Update: burst, no view or not the owner - returns - tick " +
                        $"{System.Environment.TickCount}");
            }

            return;
        }

        ZDO zdo = _nview.GetZDO();
        long litMs = zdo.GetLong(LitKey, -1L);
        if (litMs < 0L)
        {
            zdo.Set(LitKey, (long)(ZNet.instance.GetTimeSeconds() * MillisecondsPerSecond));
            ModLog.Verbose($"GrenadeFuse: no lit time (set up on another client) - starts now - tick " +
                $"{System.Environment.TickCount}");
            return;
        }

        float fuse = zdo.GetFloat(FuseKey, SkillRules.GrenadeFuseAtZero);
        double left = fuse - (ZNet.instance.GetTimeSeconds() - litMs / 1000d);
        if (Time.time >= _nextSpark)
        {
            _nextSpark = Time.time + SparkEvery;
            Spark();
        }

        if (left > 0d)
        {
            if (RuleLog.Due("GrenadeFuse.Update:burning", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeFuse.Update:burning", RuleLog.StatusSeconds,
                    "GrenadeFuse: " + left.ToString("0.0") + " s of fuse left");
            }

            return;
        }

        Burst();
    }

    /// <summary>
    ///     The game's spawn-on-hit hands over the thrower: the fuse is set here, on the thrower's client, from the
    ///     thrower's Explosives level.
    /// </summary>
    public void Setup(Character owner, Vector3 velocity, float hitNoise, HitData hitData, ItemDrop.ItemData item,
        ItemDrop.ItemData ammo)
    {
        _owner = owner;
        float fuse = SkillRules.GrenadeFuseSeconds(GunSkills.Level(owner, GunSkills.Explosives));
        LastFuse = fuse;
        if (_nview != null && _nview.IsValid() && _nview.IsOwner())
        {
            _nview.GetZDO().Set(FuseKey, fuse);
            _nview.GetZDO().Set(LitKey, (long)(ZNet.instance.GetTimeSeconds() * MillisecondsPerSecond));
        }

        if (owner == Player.m_localPlayer)
        {
            GunSkills.Raise(owner, GunSkills.Explosives, SkillRules.GainLight);
        }

        ModLog.Info("GrenadeFuse: a Spiked Grenade landed at " + transform.position.ToString("0.0") + ", fuse " +
                    fuse.ToString("0.00") + " s (thrower " + (owner != null ? owner.name : "nobody") + ")");
    }

    public string GetTooltipString(int itemQuality)
    {
        if (RuleLog.Due("GrenadeFuse.GetTooltipString:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("GrenadeFuse.GetTooltipString:1", RuleLog.StatusSeconds,
                $"GrenadeFuse.GetTooltipString: returns '' - itemQuality={RuleLog.Shown(itemQuality)}");
        }

        return "";
    }

    // the fuse's sparks (a vanilla effect with a network view: made by the owner, seen by everyone)
    private void Spark()
    {
        GameObject fx = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("vfx_torch_hit") : null;
        if (fx == null)
        {
            if (RuleLog.Due("GrenadeFuse.Spark:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("GrenadeFuse.Spark:none", RuleLog.StatusSeconds,
                    $"GrenadeFuse.Spark: no vfx_torch_hit - returns - tick {System.Environment.TickCount}");
            }

            return;
        }

        Instantiate(fx, transform.position + Vector3.up * EffectHeight, Quaternion.identity);
    }

    private void Burst()
    {
        _burst = true;
        GameObject blast = GrenadeSetup.Explosion;
        if (blast != null)
        {
            GameObject b = Instantiate(blast, transform.position, Quaternion.identity);
            IProjectile p = b.GetComponentInChildren<IProjectile>();
            if (p != null)
            {
                p.Setup(_owner, Vector3.zero, 0f, null, null,
                    null); // the thrower owns the blast (friendly fire, who gets the kill)
            }
        }

        bool hole = CraterPlacer.Place(GrenadeSetup.Crater, transform.position, ModSettings.GrenadeCraterDepth.Value,
            "Spiked Grenade"); // D-182
        Bursts++;
        ModLog.Info("GrenadeFuse: burst at " + transform.position.ToString("0.0") + ", hole " + hole +
                    (blast == null ? " (no blast prefab!)" : ""));
        _nview.Destroy();
    }
}
