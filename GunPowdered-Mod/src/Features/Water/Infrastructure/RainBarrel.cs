// kydl:read-only-observer - Humanoid here is only the player who uses the item; no creature is moved, commanded or spawned
using System;
using KydlCore.Common;
using KydlCore.Core;
using UnityEngine;
using GunPowdered.Configuration;
using GunPowdered.Core;
using GunPowdered.Features.Water.Domain;

namespace GunPowdered.Features.Water.Infrastructure
{
    /// <summary>
    /// The Rain Barrel piece (D-009, D-010, D-012): collects water by itself while it rains and nothing covers it, and the player takes the water by
    /// interacting. Server-authoritative (D-005): only the client that owns the barrel's network object fills it (so one barrel is filled once);
    /// taking goes through the owner, which answers with the amount the asking player may add. State lives in the barrel's ZDO: "gp_water" (units) and
    /// "gp_time" (world time of the last fill step, milliseconds).
    /// </summary>
    internal sealed class RainBarrel : MonoBehaviour, Hoverable, Interactable
    {
        const string KeyWater = "gp_water", KeyTime = "gp_time", RpcTake = "GP_RainTake", RpcTaken = "GP_RainTaken";
        const float TickSeconds = 2f;
        const int MaxTake = 1000;                   // sanity cap; the player takes ALL the water that fits in the inventory in one go (user, 2026-11-18)
        ZNetView _nview;

        void Awake()
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.Awake()");
            _nview = GetComponent<ZNetView>();
            if (_nview == null || !_nview.IsValid()) { if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.Awake: returns because _nview == null || !_nview.IsValid() (line 29)"); return; }
            _nview.Register<int>(RpcTake, OnTake);
            _nview.Register<int>(RpcTaken, OnTaken);
            InvokeRepeating("Tick", UnityEngine.Random.Range(0.5f, TickSeconds), TickSeconds);
        }

        float Water { get { return _nview.GetZDO().GetFloat(KeyWater, 0f); } }

        void Tick()
        {
            try
            {
                if (!_nview.IsValid() || !_nview.IsOwner() || ZNet.instance == null) { if (RuleLog.Due("RainBarrel.Tick:41", 2d)) ModLog.Every("RainBarrel.Tick:41", 2d, $"RainBarrel.Tick: returns because !_nview.IsValid() || !_nview.IsOwner() || ZNet.instance == null (line 41)"); return; }
                double now = ZNet.instance.GetTimeSeconds();
                var zdo = _nview.GetZDO();
                long last = zdo.GetLong(KeyTime, 0L);
                zdo.Set(KeyTime, (long)(now * 1000d));
                if (last == 0L) { if (RuleLog.Due("RainBarrel.Tick:46", 2d)) ModLog.Every("RainBarrel.Tick:46", 2d, $"RainBarrel.Tick: returns because last == 0L (line 46)"); return; }                                  // first step only starts the clock

                bool wet = EnvMan.instance != null && EnvMan.IsWet();
                var r = RainBarrelRules.Fill(Water, ModSettings.RainBarrelCapacity.Value, ModSettings.RainBarrelRatePerMinute.Value,
                    (float)(now - last / 1000d), wet && ModSettings.FeatureOn(ModSettings.EnableWater), IsCovered());
                if (r.Status == ResponseStatus.Success && Math.Abs(r.Value - Water) > 0.001f)
                {
                    zdo.Set(KeyWater, r.Value);
                    ModLog.Every("rain-barrel-" + gameObject.GetInstanceID(), 30d, "rain barrel " + r.Value.ToString("0.#") + " water");
                }
            }
            catch (System.NullReferenceException e)
            {
                ModLog.Warn("RainBarrel.Tick: NullReferenceException - an object it used is not set or was taken away - " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            catch (UnityEngine.MissingReferenceException e)
            {
                ModLog.Warn("RainBarrel.Tick: MissingReferenceException - a destroyed Unity object was used - " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            catch (Exception e)
            {
                ModLog.Warn("RainBarrel.Tick: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }

        // A roof, a floor or the terrain within 20 m straight above blocks the rain (D-010). The barrel's own colliders do not count.
        bool IsCovered()
        {
            if (RuleLog.Due("RainBarrel.IsCovered", 2d)) ModLog.Every("RainBarrel.IsCovered", 2d, $"RainBarrel.IsCovered()");
            Vector3 from = transform.position + Vector3.up * 1.2f;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.up, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit h in hits) if (h.collider != null && !h.collider.transform.IsChildOf(transform)) { if (RuleLog.Due("RainBarrel.IsCovered:77", 2d)) ModLog.Every("RainBarrel.IsCovered:77", 2d, $"RainBarrel.IsCovered: returns true because h.collider != null && !h.collider.transform.IsChildOf(transform) (line 77)"); return true; }
            { if (RuleLog.Due("RainBarrel.IsCovered:78", 2d)) ModLog.Every("RainBarrel.IsCovered:78", 2d, $"RainBarrel.IsCovered: returns false (line 78)"); return false; }
        }

        public string GetHoverText()
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.GetHoverText()");
            string line = Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Take all water");
            { var getHoverText = ItemCatalog.RainBarrel.Name + " (" + Mathf.FloorToInt(Water) + "/" + Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value) + ")\n" + line; if (RuleLog.Due("RainBarrel.GetHoverText:85", 2d)) ModLog.Every("RainBarrel.GetHoverText:85", 2d, $"RainBarrel.GetHoverText: returns {getHoverText} (line 85)"); return getHoverText; }
        }

        public string GetHoverName() { return ItemCatalog.RainBarrel.Name; }

        public float GetHoverOffset() { return 0f; }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (RuleLog.Due("RainBarrel.Interact", 2d)) ModLog.Every("RainBarrel.Interact", 2d, $"RainBarrel.Interact(user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)})");
            if (hold || user == null || !_nview.IsValid()) return false;
            int fits = FreeRoom(user.GetInventory());
            if (fits <= 0) { user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_inventory_full")); { if (RuleLog.Due("RainBarrel.Interact:97", 2d)) ModLog.Every("RainBarrel.Interact:97", 2d, $"RainBarrel.Interact: returns true because fits <= 0 (line 97)"); return true; } }
            _nview.InvokeRPC(RpcTake, fits);
            { if (RuleLog.Due("RainBarrel.Interact:99", 2d)) ModLog.Every("RainBarrel.Interact:99", 2d, $"RainBarrel.Interact: returns true (line 99)"); return true; }
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }

        // owner: take the water out of the barrel and tell the asking player how much arrived
        void OnTake(long sender, int requested)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.OnTake(sender={RuleLog.Shown(sender)}, requested={RuleLog.Shown(requested)})");
            if (!_nview.IsOwner()) return;
            var r = RainBarrelRules.Take(Water, Mathf.Clamp(requested, 0, MaxTake));
            if (r.Status != ResponseStatus.Success) { if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.OnTake: returns because r.Status != ResponseStatus.Success (line 110)"); return; }
            _nview.GetZDO().Set(KeyWater, Water - r.Value);
            _nview.InvokeRPC(sender, RpcTaken, r.Value);
        }

        // the asking player's client: add the water to the inventory
        void OnTaken(long sender, int amount)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.OnTaken(sender={RuleLog.Shown(sender)}, amount={RuleLog.Shown(amount)})");
            Player p = Player.m_localPlayer;
            GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
            if (p == null || water == null || amount <= 0) { if (RuleLog.IsOn()) ModLog.Verbose($"RainBarrel.OnTaken: returns because p == null || water == null || amount <= 0 (line 121)"); return; }
            for (int left = amount; left > 0; left -= ItemCatalog.Water.Stack) p.GetInventory().AddItem(water, Mathf.Min(left, ItemCatalog.Water.Stack));
            p.Message(MessageHud.MessageType.TopLeft, Loc.T("gunpowdered_msg_took_water", amount.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        static int FreeRoom(Inventory inv)
        {
            if (RuleLog.Due("RainBarrel.FreeRoom", 2d)) ModLog.Every("RainBarrel.FreeRoom", 2d, $"RainBarrel.FreeRoom(inv={RuleLog.Shown(inv)})");
            GameObject water = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(GunPowderedPrefabs.Water) : null;
            if (inv == null || water == null) { if (RuleLog.Due("RainBarrel.FreeRoom:130", 2d)) ModLog.Every("RainBarrel.FreeRoom:130", 2d, $"RainBarrel.FreeRoom: returns 0 because inv == null || water == null (line 130)"); return 0; }
            for (int n = Mathf.Min(MaxTake, Mathf.FloorToInt(ModSettings.RainBarrelCapacity.Value)); n > 0; n--) if (inv.CanAddItem(water, n)) { var freeRoom = n; if (RuleLog.Due("RainBarrel.FreeRoom:131", 2d)) ModLog.Every("RainBarrel.FreeRoom:131", 2d, $"RainBarrel.FreeRoom: returns {freeRoom} because inv.CanAddItem(water, n) (line 131)"); return freeRoom; }
            { if (RuleLog.Due("RainBarrel.FreeRoom:132", 2d)) ModLog.Every("RainBarrel.FreeRoom:132", 2d, $"RainBarrel.FreeRoom: returns 0 (line 132)"); return 0; }
        }
    }
}
