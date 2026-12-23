// RainBarrel.cs - The Rain Barrel piece (D-009, D-010, D-012): collects water by itself while it rains ...

// kydl:read-only-observer - Humanoid here is only the player who uses the item; no creature is moved, commanded or
// spawned

using System;
using System.Globalization;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Water.Domain;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GunPowdered.Features.Water.Infrastructure;

/// <summary>
///     The Rain Barrel piece (D-009, D-010, D-012): collects water by itself while it rains and nothing covers it, and
///     the player takes the water by interacting. Server-authoritative (D-005): only the client that owns the barrel's
///     network object fills it (so one barrel is filled once); taking goes through the owner, which answers with the
///     amount the asking player may add. State lives in the barrel's ZDO: "gp_water" (units) and "gp_time" (world time
///     of the last fill step, milliseconds).
/// </summary>
internal sealed class RainBarrel : MonoBehaviour, Hoverable, Interactable
{
    private const string KeyWater = "gp_water", KeyTime = "gp_time", RpcTake = "GP_RainTake", RpcTaken = "GP_RainTaken";
    private const float TickSeconds = 2f;

    private const int
        // sanity cap; the player takes ALL the water that fits in the inventory in one go (user, 2026-11-18)
        MaxTake = 1000;

    private ZNetView _nview;

    private float Water => _nview.GetZDO().GetFloat(KeyWater);

    private void Awake()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.Awake - tick {System.Environment.TickCount}");
        }

        _nview = GetComponent<ZNetView>();
        if (_nview == null || !_nview.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"RainBarrel.Awake: returns because _nview == null || !_nview.IsValid() (line 29) - " +
                    $"_nview={RuleLog.Shown(_nview)}");
            }

            return;
        }

        _nview.Register<int>(RpcTake, OnTake);
        _nview.Register<int>(RpcTaken, OnTaken);
        InvokeRepeating("Tick", Random.Range(0.5f, TickSeconds), TickSeconds);
    }

    public string GetHoverText()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.GetHoverText - tick {System.Environment.TickCount}");
        }

        string line = Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Take all water");
        string getHoverText = ItemCatalog.RainBarrel.Name + " (" + Mathf.FloorToInt(Water) + "/" +
                              Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value) + ")\n" + line;
        if (RuleLog.Due("RainBarrel.GetHoverText:85", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverText:85", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverText: returns {getHoverText} (line 85)");
        }

        return getHoverText;
    }

    public string GetHoverName()
    {
        string getHoverNameResult = ItemCatalog.RainBarrel.Name;
        if (RuleLog.Due("RainBarrel.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverName:1", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverName: returns {RuleLog.Shown(getHoverNameResult)}");
        }

        return getHoverNameResult;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Due("RainBarrel.GetHoverOffset:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverOffset:3", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Due("RainBarrel.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.Interact", RuleLog.StatusSeconds,
                $"RainBarrel.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, " +
                    $"alt={RuleLog.Shown(alt)})");
        }

        if (hold || user == null || !_nview.IsValid())
        {
            if (RuleLog.Due("RainBarrel.Interact:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.Interact:4", RuleLog.StatusSeconds,
                    $"RainBarrel.Interact: returns false because hold || user == null || !_nview.IsValid() - " +
                        $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return false;
        }

        int fits = FreeRoom(user.GetInventory());
        if (fits <= 0)
        {
            user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_inventory_full"));
            if (RuleLog.Due("RainBarrel.Interact:97", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.Interact:97", RuleLog.StatusSeconds,
                    $"RainBarrel.Interact: returns true because fits <= 0 (line 97) - user={RuleLog.Shown(user)}, " +
                        $"hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return true;
        }

        _nview.InvokeRPC(RpcTake, fits);
        if (RuleLog.Due("RainBarrel.Interact:99", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.Interact:99", RuleLog.StatusSeconds,
                $"RainBarrel.Interact: returns true (line 99) - user={RuleLog.Shown(user)}, " +
                    $"hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
        }

        return true;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Due("RainBarrel.UseItem:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.UseItem:5", RuleLog.StatusSeconds,
                $"RainBarrel.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }

    private void Tick()
    {
        try
        {
            if (!_nview.IsValid() || !_nview.IsOwner() || ZNet.instance == null)
            {
                if (RuleLog.Due("RainBarrel.Tick:41", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RainBarrel.Tick:41", RuleLog.StatusSeconds,
                        "RainBarrel.Tick: returns because !_nview.IsValid() || !_nview.IsOwner() || ZNet.instance == " +
                            "null (line 41)");
                }

                return;
            }

            double now = ZNet.instance.GetTimeSeconds();
            ZDO zdo = _nview.GetZDO();
            long last = zdo.GetLong(KeyTime);
            zdo.Set(KeyTime, (long)(now * 1000d));
            if (last == 0L)
            {
                if (RuleLog.Due("RainBarrel.Tick:46", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RainBarrel.Tick:46", RuleLog.StatusSeconds,
                        $"RainBarrel.Tick: returns because last == 0L (line 46) - last={RuleLog.Shown(last)}");
                }

                return;
            } // first step only starts the clock

            bool wet = EnvMan.instance != null && EnvMan.IsWet();
            OperationResponse<float> r = RainBarrelRules.Fill(Water, ModSettings.RainBarrelCapacity.Value,
                ModSettings.RainBarrelRatePerMinute.Value,
                (float)(now - last / 1000d), wet && ModSettings.FeatureOn(ModSettings.EnableWater), IsCovered());
            if (r.Status == ResponseStatus.Success && Math.Abs(r.Value - Water) > 0.001f)
            {
                zdo.Set(KeyWater, r.Value);

                if (RuleLog.IsOn())
                {
                    ModLog.Every("rain-barrel-" + gameObject.GetInstanceID(), 30d,
                        "rain barrel " + r.Value.ToString("0.#") + " water");
                }
            }
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("RainBarrel.Tick: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("RainBarrel.Tick: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("RainBarrel.Tick: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
    }

    // A roof, a floor or the terrain within 20 m straight above blocks the rain (D-010). The barrel's own colliders do
    // not count.
    private bool IsCovered()
    {
        if (RuleLog.Due("RainBarrel.IsCovered", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.IsCovered", RuleLog.StatusSeconds,
                $"RainBarrel.IsCovered - tick {System.Environment.TickCount}");
        }

        Vector3 from = transform.position + Vector3.up * 1.2f;
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.up, 20f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider != null && !h.collider.transform.IsChildOf(transform))
            {
                if (RuleLog.Due("RainBarrel.IsCovered:77", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RainBarrel.IsCovered:77", RuleLog.StatusSeconds,
                        "RainBarrel.IsCovered: returns true because h.collider != null && " +
                            "!h.collider.transform.IsChildOf(transform) (line 77)");
                }

                return true;
            }
        }

        if (RuleLog.Due("RainBarrel.IsCovered:78", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.IsCovered:78", RuleLog.StatusSeconds,
                $"RainBarrel.IsCovered: returns false (line 78) - tick {System.Environment.TickCount}");
        }

        return false;
    }

    // owner: take the water out of the barrel and tell the asking player how much arrived
    private void OnTake(long sender, int requested)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.OnTake(sender={RuleLog.Shown(sender)}, requested={RuleLog.Shown(requested)})");
        }

        if (!_nview.IsOwner())
        {
            if (RuleLog.Due("RainBarrel.OnTake:6", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.OnTake:6", RuleLog.StatusSeconds,
                    $"RainBarrel.OnTake: returns because !_nview.IsOwner() - sender={RuleLog.Shown(sender)}, " +
                        $"requested={RuleLog.Shown(requested)}");
            }

            return;
        }

        OperationResponse<int> r = RainBarrelRules.Take(Water, Mathf.Clamp(requested, 0, MaxTake));
        if (r.Status != ResponseStatus.Success)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"RainBarrel.OnTake: returns because r.Status != ResponseStatus.Success (line 110) - " +
                    $"sender={RuleLog.Shown(sender)}, requested={RuleLog.Shown(requested)}");
            }

            return;
        }

        _nview.GetZDO().Set(KeyWater, Water - r.Value);
        _nview.InvokeRPC(sender, RpcTaken, r.Value);
    }

    // the asking player's client: add the water to the inventory
    private void OnTaken(long sender, int amount)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.OnTaken(sender={RuleLog.Shown(sender)}, amount={RuleLog.Shown(amount)})");
        }

        Player p = Player.m_localPlayer;
        GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
        if (p == null || water == null || amount <= 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"RainBarrel.OnTaken: returns because p == null || water == null || amount <= 0 (line 121) - " +
                        $"sender={RuleLog.Shown(sender)}, amount={RuleLog.Shown(amount)}, p={RuleLog.Shown(p)}, " +
                        $"water={RuleLog.Shown(water)}");
            }

            return;
        }

        for (int left = amount; left > 0; left -= ItemCatalog.Water.Stack)
        {
            p.GetInventory().AddItem(water, Mathf.Min(left, ItemCatalog.Water.Stack));
        }

        p.Message(MessageHud.MessageType.TopLeft,
            Loc.T("gunpowdered_msg_took_water", amount.ToString(CultureInfo.InvariantCulture)));
    }

    private static int FreeRoom(Inventory inv)
    {
        if (RuleLog.Due("RainBarrel.FreeRoom", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.FreeRoom", RuleLog.StatusSeconds,
                $"RainBarrel.FreeRoom(inv={RuleLog.Shown(inv)})");
        }

        GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
        if (inv == null || water == null)
        {
            if (RuleLog.Due("RainBarrel.FreeRoom:130", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.FreeRoom:130", RuleLog.StatusSeconds,
                    $"RainBarrel.FreeRoom: returns 0 because inv == null || water == null (line 130) - " +
                        $"inv={RuleLog.Shown(inv)}, water={RuleLog.Shown(water)}");
            }

            return 0;
        }

        for (int n = Mathf.Min(MaxTake, Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value)); n > 0; n--)
        {
            if (inv.CanAddItem(water, n))
            {
                int freeRoom = n;
                if (RuleLog.Due("RainBarrel.FreeRoom:131", RuleLog.StatusSeconds))
                {
                    ModLog.Every("RainBarrel.FreeRoom:131", RuleLog.StatusSeconds,
                        $"RainBarrel.FreeRoom: returns {freeRoom} because inv.CanAddItem(water, n) (line 131)");
                }

                return freeRoom;
            }
        }

        if (RuleLog.Due("RainBarrel.FreeRoom:132", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.FreeRoom:132", RuleLog.StatusSeconds,
                $"RainBarrel.FreeRoom: returns 0 (line 132) - inv={RuleLog.Shown(inv)}");
        }

        return 0;
    }
}
