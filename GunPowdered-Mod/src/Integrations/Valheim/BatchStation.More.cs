// BatchStation.More.cs - Batch station, second half (G04 split)

using System;
using System.Globalization;
using GunPowdered.Core;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Valheim;

/// <summary>Batch station, second half (G04 split).</summary>
internal partial class BatchStation
{
    public string GetHoverName()
    {
        string getHoverNameResult = Config.HoverName;
        if (RuleLog.Take("BatchStation.GetHoverName:1", RuleLog.StatusSeconds))
        {
            ModLog.Every("BatchStation.GetHoverName:1", RuleLog.StatusSeconds,
                $"BatchStation.GetHoverName: returns {RuleLog.Shown(getHoverNameResult)}");
        }

        return getHoverNameResult;
    }

    public float GetHoverOffset()
    {
        if (RuleLog.Take("BatchStation.GetHoverOffset:3", RuleLog.StatusSeconds))
        {
            ModLog.Every("BatchStation.GetHoverOffset:3", RuleLog.StatusSeconds,
                $"BatchStation.GetHoverOffset: returns 0f - tick {System.Environment.TickCount}");
        }

        return 0f;
    }

    public string GetHoverText()
    {
        BatchStationConfig c = Config;
        if (!_nview.IsValid())
        {
            if (RuleLog.Take("BatchStation.GetHoverText:invalid", RuleLog.StatusSeconds))
            {
                ModLog.Every("BatchStation.GetHoverText:invalid", RuleLog.StatusSeconds,
                    $"BatchStation.GetHoverText({c.Label}): no network view - returns the name");
            }

            return GetHoverName();
        }

        int step = Step, ready = Ready;
        BatchAmounts held = Held, unit = c.Unit(), full = BatchStationRules.FullBatch(c.Spec, unit, step);
        string run = BatchStationHover.RunLine(c, _nview.GetZDO(), State == StateRunning, held, unit);
        string text = GetHoverName() + "\n" + BatchStationHover.UpgradeLine(c, step) + "\n" + run + "\nHolds " +
                      BatchStationHover.Holds(c, held, full) + "\n" + UseKey + "Fill";
        if (ready > 0)
        {
            text += "\n" + UseKey + "Collect " + ready + " " + c.OutputName;
        }

        text = Localization.instance.Localize(PlayerText.Shown(text));
        if (RuleLog.IsOn())
        {
            ModLog.Every("BatchStation.GetHoverText:" + c.Label, RuleLog.StatusSeconds,
                $"BatchStation.GetHoverText({c.Label}): returns {RuleLog.Shown(text)}");
        }

        return text;
    }

    // ---------- use ----------

    // E takes the whole pile and puts in half a batch (up to what the station holds), at any time; nothing to take and
    // nothing to add says why
    public bool Interact(Humanoid user, bool hold, bool alt)
    {
        if (RuleLog.Take("BatchStation.Interact", RuleLog.StatusSeconds))
        {
            ModLog.Every("BatchStation.Interact", RuleLog.StatusSeconds,
                $"BatchStation.Interact({Config.Label}, user={RuleLog.Shown(user)}, hold={hold}, alt={alt})");
        }

        if (hold || user == null || !_nview.IsValid())
        {
            if (RuleLog.Take("BatchStation.Interact:no", RuleLog.StatusSeconds))
            {
                ModLog.Every("BatchStation.Interact:no", RuleLog.StatusSeconds,
                    $"BatchStation.Interact: held, no user or no network view - returns false - " +
                        $"user={RuleLog.Shown(user)}, hold={RuleLog.Shown(hold)}, alt={RuleLog.Shown(alt)}");
            }

            return false;
        }

        int collected = Collect(user);
        int sent = Fill(user, -1);
        if (collected == 0 && sent == 0)
        {
            TellWhyNothing(user);
        }

        if (RuleLog.Take("BatchStation.Interact:end", RuleLog.StatusSeconds))
        {
            ModLog.Every("BatchStation.Interact:end", RuleLog.StatusSeconds,
                $"BatchStation.Interact({Config.Label}): collected {collected}, put in {sent} - returns " +
                    $"{collected + sent >= 0}");
        }

        return collected + sent >= 0;
    }

    // holding the station's held input (the Leaching Station's Wood) and using the station puts in that input only
    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        BatchStationConfig c = Config;
        int slot = c.HeldInputSharedName == null || item == null
            ? -1
            : Array.IndexOf(c.InputSharedNames, item.m_shared.m_name);
        bool held = user != null && item != null && item.m_shared.m_name == c.HeldInputSharedName;
        if (!held || slot < 0 || !_nview.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BatchStation.UseItem({c.Label}): not the held input or no station - returns false");
            }

            return false;
        }

        int sent = Fill(user, slot);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BatchStation.UseItem({c.Label}): {sent} of input {slot} put in - returns {sent >= 0}");
        }

        return sent >= 0;
    }

    // nothing collected and nothing put in: say why (what is missing for a base batch, the run is going, or the next
    // run starts)
    private void TellWhyNothing(Humanoid user)
    {
        BatchStationConfig c = Config;
        BatchAmounts held = Held;
        string missing = BatchStationRules.Missing(c.Spec, held, c.Unit());
        string text;
        if (missing.Length > 0)
        {
            text = missing;
        }
        else if (State == StateRunning)
        {
            text = Loc.T(c.RunningKey);
        }
        else
        {
            text = c.HoverName + " starts";
        }

        user.Message(MessageHud.MessageType.Center, PlayerText.Shown(text));
        ModLog.Decision(c.Label + " use", "nothing to take or add",
            $"told '{text}', state {State}, holds {BatchStationRules.Text(held)}");
    }

    // client: half a full batch per use, or what the player has; only one input when onlySlot is 0..2; returns how many
    // items went in
    private int Fill(Humanoid user, int onlySlot)
    {
        BatchStationConfig c = Config;
        int step = Step;
        Inventory inv = user.GetInventory();
        BatchAmounts unit = c.Unit(), held = Held;
        var player = new BatchAmounts(
            onlySlot < 0 || onlySlot == 0 ? inv.CountItems(c.InputSharedNames[0]) : 0,
            onlySlot < 0 || onlySlot == 1 ? inv.CountItems(c.InputSharedNames[1]) : 0,
            onlySlot < 0 || onlySlot == 2 ? inv.CountItems(c.InputSharedNames[2]) : 0);
        BatchAmounts take = BatchStationRules.Take(held, BatchStationRules.FullBatch(c.Spec, unit, step),
            BatchStationRules.FillPerUse(c.Spec, unit, step), player);
        int first = SendItems(user, 0, take.First);
        int second = SendItems(user, 1, take.Second);
        int third = SendItems(user, 2, take.Third);
        int sent = first + second + third;
        ModLog.Decision(c.Label + " fill",
            $"{first} {c.Spec.FirstName} + {second} {c.Spec.SecondName} + {third} {c.Spec.ThirdName} sent",
            $"step {step}, station held {BatchStationRules.Text(held)}, player had {BatchStationRules.Text(player)}");
        if (sent > 0)
        {
            user.Message(MessageHud.MessageType.Center,
                Loc.T("gunpowdered_msg_batch_added", first.ToString(CultureInfo.InvariantCulture), c.Spec.FirstName,
                    second.ToString(CultureInfo.InvariantCulture), c.Spec.SecondName,
                    third.ToString(CultureInfo.InvariantCulture), c.Spec.ThirdName));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BatchStation.Fill({c.Label}): returns {sent}");
        }

        return sent;
    }

    // up to `wanted` items of one input: each one is removed from the inventory and announced to the owner by its
    // prefab name
    private int SendItems(Humanoid user, int slot, int wanted)
    {
        BatchStationConfig c = Config;
        string sharedName = c.InputSharedNames[slot], prefab = c.InputPrefabs[slot];
        Inventory inv = user.GetInventory();
        int before = inv.CountItems(sharedName);
        int give = Mathf.Min(Mathf.Max(wanted, 0), before);
        int sent = 0;
        bool removed = true;
        for (int i = 0; i < give && removed; i++)
        {
            // the item itself is removed (like the game's Smelter does for ore): removing by name left every item in
            // the inventory in the test profile (run core4, another mod may patch that overload), and an item is only
            // announced when it really left the inventory
            ItemDrop.ItemData stack = FirstStack(inv, sharedName);
            int stackBefore = stack != null ? stack.m_stack : -1;
            removed = stack != null && inv.RemoveItem(stack, 1);
            if (i == 0 || !removed)
            {
                ModLog.Verbose(
                    $"BatchStation.SendItems({c.Label}): {prefab} #{i} stack {stackBefore} -> " +
                        $"{(stack != null ? stack.m_stack : -1)}, removed {removed}, inventory count now " +
                        $"{inv.CountItems(sharedName)}, user is the local player {user == Player.m_localPlayer}");
            }

            if (removed)
            {
                _nview.InvokeRPC(c.RpcAdd, prefab);
                sent++;
            }
        }

        int after = inv.CountItems(sharedName);
        ModLog.Check(c.Label + ": " + prefab + " left in the inventory of " + user.GetHoverName(), after, before - sent,
            0f, "items");
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BatchStation.SendItems({c.Label}, {prefab}, wanted {wanted}): returns {sent}");
        }

        return sent;
    }

    private static ItemDrop.ItemData FirstStack(Inventory inv, string sharedName)
    {
        foreach (ItemDrop.ItemData item in inv.GetAllItems())
        {
            if (item.m_shared.m_name == sharedName && item.m_stack > 0)
            {
                if (RuleLog.Take("BatchStation.FirstStack", RuleLog.StatusSeconds))
                {
                    ModLog.Every("BatchStation.FirstStack", RuleLog.StatusSeconds,
                        $"BatchStation.FirstStack({sharedName}): returns a stack of {item.m_stack}");
                }

                return item;
            }
        }

        if (RuleLog.Take("BatchStation.FirstStack:none", RuleLog.StatusSeconds))
        {
            ModLog.Every("BatchStation.FirstStack:none", RuleLog.StatusSeconds,
                $"BatchStation.FirstStack({sharedName}): returns null");
        }

        return null;
    }

    // client: ask the owner for the whole pile; returns how much was asked for (0 = nothing waiting or no room)
    private int Collect(Humanoid user)
    {
        BatchStationConfig c = Config;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(c.OutputPrefab) : null;
        int amount = Ready;
        if (prefab == null || amount < 1)
        {
            if (RuleLog.Take("BatchStation.Collect:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("BatchStation.Collect:none", RuleLog.StatusSeconds,
                    $"BatchStation.Collect({c.Label}): nothing waiting (pile {amount}) - returns 0");
            }

            return 0;
        }

        if (!user.GetInventory().CanAddItem(prefab, amount))
        {
            user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_inventory_full"));
            ModLog.Decision(c.Label + " collect", "not asked", $"inventory has no room for {amount} {c.OutputName}");
            return 0;
        }

        _nview.InvokeRPC(c.RpcCollect);
        ModLog.Decision(c.Label + " collect", "asked the owner", $"{amount} {c.OutputName} waiting");
        return amount;
    }

    // owner: one item arrived; it counts only if it is one of the station's inputs and that slot has room up to the
    // full batch (else refused and logged)
    private void OnAdd(long sender, string prefab)
    {
        BatchStationConfig c = Config;
        if (!_nview.IsOwner())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BatchStation.OnAdd({c.Label}): not the owner - returns");
            }

            return;
        }

        ZDO zdo = _nview.GetZDO();
        int step = Step;
        BatchAmounts have = Held, full = BatchStationRules.FullBatch(c.Spec, c.Unit(), step);
        int slot = BatchStationRules.SlotOf(prefab, c.InputPrefabs);
        bool took = slot >= 0 && BatchStationRules.HasRoom(have, full, slot);
        if (took)
        {
            BatchAmounts after = BatchStationRules.AddOne(have, slot);
            zdo.Set(c.KeyFirst, after.First);
            zdo.Set(c.KeySecond, after.Second);
            zdo.Set(c.KeyThird, after.Third);
        }

        ModLog.Decision(c.Label + " item", took ? "took " + prefab : "refused",
            $"item {prefab} (slot {slot}) from {sender}, state {State}, step {step}, now " +
                $"{BatchStationRules.Text(Held)} of {BatchStationRules.Text(full)}");
    }

    // owner: hand the whole pile over (collect always takes all); a running run and the inputs inside are not touched
    private void OnCollect(long sender)
    {
        BatchStationConfig c = Config;
        if (!_nview.IsOwner())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BatchStation.OnCollect({c.Label}): not the owner - returns");
            }

            return;
        }

        ZDO zdo = _nview.GetZDO();
        int amount = zdo.GetInt(c.KeyReady);
        if (amount < 1)
        {
            ModLog.Decision(c.Label + " collect", "nothing sent", "the pile is empty, asked by " + sender);
            return;
        }

        zdo.Set(c.KeyReady, 0);
        ModLog.Decision(c.Label + " collect", "sent " + amount + " " + c.OutputName,
            $"to {sender}, state {State}, holds {BatchStationRules.Text(Held)}");
        _nview.InvokeRPC(sender, c.RpcCollected, amount);
    }

    // the collecting player's client: add the output to the inventory
    private void OnCollected(long sender, int amount)
    {
        BatchStationConfig c = Config;
        Player p = Player.m_localPlayer;
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(c.OutputPrefab) : null;
        if (p == null || prefab == null || amount <= 0)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BatchStation.OnCollected({c.Label}, {amount}): no player, prefab or amount - returns");
            }

            return;
        }

        p.GetInventory().AddItem(prefab, amount);
        p.Message(MessageHud.MessageType.TopLeft,
            Loc.T("gunpowdered_msg_collected", amount.ToString(CultureInfo.InvariantCulture), c.OutputName));
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BatchStation.OnCollected({c.Label}): {amount} {c.OutputName} added");
        }
    }
}
