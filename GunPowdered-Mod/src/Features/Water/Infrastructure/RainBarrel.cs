// RainBarrel.cs - The Rain Barrel piece (D-009, D-010, D-012): collects water by itself while it rains ...

// kydl:read-only-observer - Humanoid here is only the player who uses the item; no creature is moved, commanded or
// spawned

using GunPowdered.Integrations.Valheim;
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
    private const string UseKey = "[<color=yellow><b>$KEY_Use</b></color>] ";
    private const float FirstTickSeconds = 0.5f;
    private const double MillisecondsPerSecond = 1000d;
    private const float SmallestChange = 0.001f;
    private const double StatusLogSeconds = 30d;

    private const string KeyWater = "gp_water", KeyTime = "gp_time", RpcTake = "GP_RainTake", RpcTaken = "GP_RainTaken";
    private const float TickSeconds = 2f;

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
        InvokeRepeating("Tick", Random.Range(FirstTickSeconds, TickSeconds), TickSeconds);
    }

    public string GetHoverText()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.GetHoverText - tick {System.Environment.TickCount}");
        }

        string line = Localization.instance.Localize(PlayerText.Shown(UseKey + Loc.T("gunpowdered_use_take_water")));
        string getHoverText = ItemCatalog.RainBarrel.Name + " (" + Mathf.FloorToInt(Water) + "/" +
                              Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value) + ")\n" + line;
        if (RuleLog.Take("RainBarrel.GetHoverText:85", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverText:85", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverText: returns {getHoverText} (line 85)");
        }

        return getHoverText;
    }

    public string GetHoverName()
    {
        string getHoverNameResult = ItemCatalog.RainBarrel.Name;
        if (RuleLog.Take("RainBarrel.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverName:1", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverName: returns {RuleLog.Shown(getHoverNameResult)}");
        }

        return getHoverNameResult;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Take("RainBarrel.GetHoverOffset:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.GetHoverOffset:3", RuleLog.StatusSeconds,
                $"RainBarrel.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Take("RainBarrel.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.Interact", RuleLog.StatusSeconds,
                $"RainBarrel.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, " +
                    $"alt={RuleLog.Shown(alt)})");
        }

        if (hold || user == null || !_nview.IsValid())
        {
            if (RuleLog.Take("RainBarrel.Interact:4", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.Interact:4", RuleLog.StatusSeconds,
                    $"RainBarrel.Interact: returns false because hold || user == null || !_nview.IsValid() - " +
                        $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return false;
        }

        int fits = WaterRoom.FreeRoom(user.GetInventory());
        if (fits <= 0)
        {
            user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_inventory_full"));
            if (RuleLog.Take("RainBarrel.Interact:97", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.Interact:97", RuleLog.StatusSeconds,
                    $"RainBarrel.Interact: returns true because fits <= 0 (line 97) - user={RuleLog.Shown(user)}, " +
                        $"hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return true;
        }

        _nview.InvokeRPC(RpcTake, fits);
        if (RuleLog.Take("RainBarrel.Interact:99", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.Interact:99", RuleLog.StatusSeconds,
                $"RainBarrel.Interact: returns true (line 99) - user={RuleLog.Shown(user)}, " +
                    $"hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
        }

        return true;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        if (RuleLog.Take("RainBarrel.UseItem:5", RuleLog.StatusSeconds))
        {
            ModLog.Every("RainBarrel.UseItem:5", RuleLog.StatusSeconds,
                $"RainBarrel.UseItem: returns false - user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}");
        }

        return false;
    }

    /// <summary>The rain since the last step; the first step only starts the clock.</summary>
    private void Collect(ZDO zdo, double now)
    {
        long last = zdo.GetLong(KeyTime);
        zdo.Set(KeyTime, (long)(now * MillisecondsPerSecond));
        if (last != 0L)
        {
            bool wet = EnvMan.instance != null && EnvMan.IsWet();
            OperationResponse<float> r = RainBarrelRules.Fill(Water, ModSettings.RainBarrelCapacity.Value,
                ModSettings.RainBarrelRatePerMinute.Value, (float)(now - last / 1000d),
                wet && ModSettings.FeatureOn(ModSettings.EnableWater), RainCover.IsCovered(transform));
            if (r.Status == ResponseStatus.Success && Math.Abs(r.Value - Water) > SmallestChange)
            {
                zdo.Set(KeyWater, r.Value);
            }
        }

        ModLog.Verbose($"RainBarrel.Collect: clock running {last != 0L}, water {Water:0.00}");
    }

    private void Tick()
    {
        try
        {
            bool ours = _nview.IsValid() && _nview.IsOwner() && ZNet.instance != null;
            if (ours)
            {
                Collect(_nview.GetZDO(), ZNet.instance.GetTimeSeconds());
            }

            if (RuleLog.Take("RainBarrel.Tick", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.Tick", RuleLog.StatusSeconds, $"RainBarrel.Tick: kept by this client {ours}");
            }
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

    // owner: take the water out of the barrel and tell the asking player how much arrived
    private void OnTake(long sender, int requested)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"RainBarrel.OnTake(sender={RuleLog.Shown(sender)}, requested={RuleLog.Shown(requested)})");
        }

        if (!_nview.IsOwner())
        {
            if (RuleLog.Take("RainBarrel.OnTake:6", RuleLog.StatusSeconds))
            {
                ModLog.Every("RainBarrel.OnTake:6", RuleLog.StatusSeconds,
                    $"RainBarrel.OnTake: returns because !_nview.IsOwner() - sender={RuleLog.Shown(sender)}, " +
                        $"requested={RuleLog.Shown(requested)}");
            }

            return;
        }

        OperationResponse<int> r = RainBarrelRules.Take(Water, Mathf.Clamp(requested, 0, WaterRoom.MaxTake));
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
        if (p == null || !WaterRoom.Add(p.GetInventory(), amount))
        {
            ModLog.Verbose($"RainBarrel.OnTaken: returns, no player or no water - amount={amount}, " +
                $"p={RuleLog.Shown(p)}");
            return;
        }

        p.Message(MessageHud.MessageType.TopLeft,
            Loc.T("gunpowdered_msg_took_water", amount.ToString(CultureInfo.InvariantCulture)));
    }

}
