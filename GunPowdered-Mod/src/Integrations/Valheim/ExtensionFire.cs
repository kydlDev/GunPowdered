// ExtensionFire.cs - The fire behind the see-through panes of the Flametal Heater (Leaching Station) and ...

using System;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Integrations.Valheim;

/// <summary>
///     The fire behind the see-through panes of the Flametal Heater (Leaching Station) and the Flametal Drying Oven
///     (Powder Mill), D-138: while a station of its kind within <see cref="BatchStationExtension.Range" /> m runs, the
///     model part "fire" (emissive flame shapes) is shown, flickers, and a flickering orange point light burns inside.
///     No particles, so no smoke (user: "if possible without smoke"). Every client decides for itself from the
///     station's ZDO state (BatchStation.AnyRunningNear), so every player sees the same fire. A build ghost never
///     burns.
/// </summary>
internal sealed class ExtensionFire : MonoBehaviour
{
    private const float SeedRange = 100f;
    private const float FlameHeight = 0.25f;
    private const float WidthLeast = 0.95f;
    private const float WidthNoise = 0.1f;
    private const float HeightLeast = 0.8f;
    private const float HeightNoise = 0.4f;
    private const float LightLeast = 0.75f;
    private const float LightNoise = 0.5f;
    private const double StatusLogSeconds = 30d;

    private const float CheckSeconds = 1f, LightRange = 3f, LightIntensity = 2.2f;
    private static readonly Color FireColour = new(1f, 0.55f, 0.18f);

    private GameObject _fire;
    private Vector3 _fireScale = Vector3.one;
    private Light _light;
    private float _nextCheck, _seed;

    private string _station;

    /// <summary>True while the fire burns (a station of its kind within range runs).</summary>
    internal bool Burning { get; private set; }

    /// <summary>True when the model part "fire" is shown.</summary>
    internal bool FlamesShown => _fire != null && _fire.activeSelf;

    /// <summary>The fire light's intensity now; 0 when it is off or not made yet.</summary>
    internal float LightNow => _light != null && _light.enabled ? _light.intensity : 0f;

    private void Start()
    {
        BatchStationExtension extension = GetComponent<BatchStationExtension>();
        _station = extension != null ? extension.Station : null;
        _fire = FindFire(transform);
        _seed = Random.value * SeedRange;
        if (_fire != null)
        {
            _fireScale = _fire.transform.localScale;
            _fire.SetActive(false);
        }

        ModLog.Check("extension fire: model part 'fire' found on " + Utils.GetPrefabName(gameObject),
            _fire != null ? 1 : 0, 1, 0f, "parts");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"ExtensionFire.Start({Utils.GetPrefabName(gameObject)}): station {_station}, fire part " +
                    $"{_fire != null}");
        }
    }

    private void Update()
    {
        try
        {
            if (_fire == null || _station == null || Player.IsPlacementGhost(gameObject))
            {
                if (RuleLog.Due("ExtensionFire.Update:none", RuleLog.StatusSeconds))
                {
                    ModLog.Every("ExtensionFire.Update:none", RuleLog.StatusSeconds,
                        $"ExtensionFire.Update: no fire part or a build ghost - returns - tick " +
                            $"{System.Environment.TickCount}");
                }

                return;
            }

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + CheckSeconds;
                SetBurning(BatchStation.AnyRunningNear(_station, transform.position, BatchStationExtension.Range));
            }

            if (Burning)
            {
                Flicker();
            }
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn(
                $"ExtensionFire.Update: {e.GetType().FullName}: {e.Message} - the fire keeps its last state this " +
                    $"frame\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn(
                $"ExtensionFire.Update: {e.GetType().FullName}: {e.Message} - the fire keeps its last state this " +
                    $"frame\n" + e.StackTrace);
        }
    }

    private static GameObject FindFire(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "fire")
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ExtensionFire.FindFire: returns the 'fire' part - root={RuleLog.Shown(root)}");
                }

                return t.gameObject;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExtensionFire.FindFire: returns null (no 'fire' part) - root={RuleLog.Shown(root)}");
        }

        return null;
    }

    private void SetBurning(bool burning)
    {
        if (burning == Burning)
        {
            if (RuleLog.Due("ExtensionFire.SetBurning:same", RuleLog.StatusSeconds))
            {
                ModLog.Every("ExtensionFire.SetBurning:same", RuleLog.StatusSeconds,
                    $"ExtensionFire.SetBurning({burning}): unchanged - returns");
            }

            return;
        }

        Burning = burning;
        _fire.SetActive(burning);
        if (burning && _light == null)
        {
            _light = MakeLight();
        }

        if (_light != null)
        {
            _light.enabled = burning;
        }

        ModLog.State("extension fire " + Utils.GetPrefabName(gameObject), burning ? "out" : "burning",
            burning ? "burning" : "out",
            (burning ? "a " : "no ") + _station + " within " + BatchStationExtension.Range + " m runs");
    }

    private Light MakeLight()
    {
        var go = new GameObject("fire_light");
        go.transform.SetParent(_fire.transform.parent, false);
        go.transform.position = _fire.transform.position + Vector3.up * FlameHeight;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = FireColour;
        light.range = LightRange;
        light.intensity = LightIntensity;
        light.shadows = LightShadows.None;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExtensionFire.MakeLight: point light {LightRange} m, intensity {LightIntensity}");
        }

        return light;
    }

    // the flames stretch and the light breathes with smooth noise (no allocation, cheap per frame)
    private void Flicker()
    {
        float n = Mathf.PerlinNoise(_seed, Time.time * 3.5f);
        _fire.transform.localScale = new Vector3(_fireScale.x * (WidthLeast + WidthNoise * n),
            _fireScale.y * (HeightLeast + HeightNoise * n),
            _fireScale.z);
        if (_light != null)
        {
            _light.intensity = LightIntensity * (LightLeast + LightNoise * n);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("extension-fire-" + gameObject.GetInstanceID(), StatusLogSeconds,
                $"extension fire {Utils.GetPrefabName(gameObject)} burning, flicker {n:0.00}, light " +
                    $"{(_light != null ? _light.intensity : 0f):0.00}");
        }
    }
}
