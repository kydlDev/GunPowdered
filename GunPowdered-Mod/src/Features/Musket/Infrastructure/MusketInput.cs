// MusketInput.cs - The musket's own reload key (user 2026-11-19 13:14, D-100: "a separate reload key (R) ...

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Features.Musket.Domain;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The musket's own reload key (user 2026-11-19 13:14, D-100: "a separate reload key (R) instead of middle mouse"):
///     [Musket] Reload Key, default R, shown in the key hint (KyKeyHints) with whatever key the player bound. Read once
///     per frame for the local player while the musket is in hand and no chat, console, menu, inventory, text box or
///     map is open.
/// </summary>
internal static class MusketInput
{
    internal const string ReloadButtonName = "GunPowdered_MusketReload", AimButtonName = "GunPowdered_MusketAim";

    /// <summary>The windows that take the keys, in the order they are named.</summary>
    private static readonly List<KeyValuePair<string, Func<bool>>> Windows = new()
    {
        new KeyValuePair<string, Func<bool>>("chat", () => Chat.instance != null && Chat.instance.HasFocus()),
        new KeyValuePair<string, Func<bool>>("console", () => Console.IsVisible()),
        new KeyValuePair<string, Func<bool>>("menu", () => Menu.IsVisible()),
        new KeyValuePair<string, Func<bool>>("inventory", () => InventoryGui.IsVisible()),
        new KeyValuePair<string, Func<bool>>("text input", () => TextInput.IsVisible()),
        new KeyValuePair<string, Func<bool>>("map", () => Minimap.IsOpen())
    };

    private static KyKeyHint _reload, _aim;
    private static bool _registered;

    /// <summary>
    ///     D-155: the aim button ([Musket] Aim Key, default the mouse wheel button), also used by the key hint.
    /// </summary>
    internal static KyKeyHint AimHint
    {
        get
        {
            if (_aim == null && ModSettings.MusketAimKey != null)
            {
                _aim = new KyKeyHint
                {
                    Key = ModSettings.MusketAimKey,
                    Hint = Loc.Token(MusketRules.HintAim),
                    GamepadButton = PadHintButton(ModSettings.MusketAimPad)
                };
            }

            return _aim;
        }
    }

    /// <summary>D-155: the aim key as the player bound it, for messages ("Mouse2" reads as "Mouse wheel").</summary>
    internal static string AimKeyText
    {
        get
        {
            KeyCode key = ModSettings.MusketAimKey != null ? ModSettings.MusketAimKey.Value : KeyCode.None;
            string s;
            if (key == KeyCode.Mouse2)
            {
                s = "mouse wheel button";
            }
            else if (key == KeyCode.None)
            {
                s = "";
            }
            else
            {
                s = key.ToString();
            }

            if (RuleLog.Take("MusketInput.AimKeyText", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.AimKeyText", RuleLog.StatusSeconds, "MusketInput.AimKeyText: returns " + s);
            }

            return s;
        }
    }

    /// <summary>The reload key row of the key hint.</summary>
    internal static KyKeyHint ReloadHint
    {
        get
        {
            if (_reload == null && ModSettings.MusketReloadKey != null)
            {
                _reload = new KyKeyHint
                {
                    Key = ModSettings.MusketReloadKey,
                    Hint = Loc.Token(MusketRules.HintReload),
                    GamepadButton = PadHintButton(ModSettings.MusketReloadPad)
                };
            }

            return _reload;
        }
    }

    /// <summary>
    ///     D-155: once per frame for the local player: the aim key raises the musket from the side (MusketRig.Aim). The
    ///     game's own key read, like the reload key. Expected outcome: what the press did, or null without a press.
    /// </summary>
    private static string PollAim(Player local)
    {
        KeyCode key = ModSettings.MusketAimKey != null ? ModSettings.MusketAimKey.Value : KeyCode.None;
        bool down = key != KeyCode.None && (ZInput.GetKeyDown(key) || Input.GetKeyDown(key));
        if (!down)
        {
            if (RuleLog.Take("MusketInput.PollAim:none", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.PollAim:none", RuleLog.StatusSeconds,
                    $"MusketInput.PollAim: returns null (no press) - local={RuleLog.Shown(local)}");
            }

            return null;
        }

        string blocked = Blocker();
        if (MusketGun.Held(local) == null || blocked != null)
        {
            ModLog.Verbose("MusketInput: aim key " + key + " down - no musket in hand or blocked by " +
                           (blocked ?? "nothing"));
            return null;
        }

        string result = AimPressed(local);
        ModLog.Info("MusketInput: aim key " + key + " down -> " + result);
        return result;
    }

    /// <summary>
    ///     D-155: the aim key pressed (test hooks call this too). Expected outcome: what MusketRig.Aim answered.
    /// </summary>
    internal static string AimPressed(Player local)
    {
        MusketRig rig = local != null ? local.GetComponent<MusketRig>() : null;
        string result = rig != null ? rig.Aim() : "no musket rig";
        ModLog.Verbose("MusketInput: AimPressed for " + (local != null ? local.GetPlayerName() : "nobody") + " -> " +
                       result);
        return result;
    }

    /// <summary>
    ///     D-198: the game button a hint row shows on the gamepad side ("" for None: the row then shows the keyboard
    ///     key there).
    /// </summary>
    private static string PadHintButton(ConfigEntry<string> setting)
    {
        string button = setting != null && MusketRules.PadBinding(setting.Value) != null ? setting.Value.Trim() : "";
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"MusketInput.PadHintButton({(setting != null ? setting.Definition.Key : "<no setting>")}): returns " +
                $"'{button}'");
        }

        return button;
    }

    /// <summary>D-198: a gamepad button setting changed: the hint rows show the new button at once (rule 17).</summary>
    private static void PadSettingChanged()
    {
        if (_aim != null)
        {
            _aim.GamepadButton = PadHintButton(ModSettings.MusketAimPad);
        }

        if (_reload != null)
        {
            _reload.GamepadButton = PadHintButton(ModSettings.MusketReloadPad);
        }

        int panels = KyKeyHints.Redraw();
        ModLog.Info(
            $"MusketInput: gamepad buttons - aim '{ModSettings.MusketAimPad?.Value}', reload " +
            $"'{ModSettings.MusketReloadPad?.Value}' ({panels} key-hint panel(s) redrawn)");
    }

    /// <summary>
    ///     D-198: once per frame: was the gamepad button of a musket action pressed (the game's binding of that game
    ///     button, any controller layout)?
    /// </summary>
    private static bool PadDown(ConfigEntry<string> setting)
    {
        string binding = setting != null ? MusketRules.PadBinding(setting.Value) : null;
        bool down = binding != null && ZInput.GetButtonDown(binding);
        if (down)
        {
            ModLog.Verbose($"MusketInput.PadDown: {setting.Definition.Key} '{setting.Value}' ({binding}) pressed");
        }

        if (RuleLog.Take("MusketInput.PadDown", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketInput.PadDown", RuleLog.StatusSeconds,
                $"MusketInput.PadDown: {(setting != null ? setting.Definition.Key : "<no setting>")} " +
                $"({binding ?? "no gamepad button"}) -> {down}");
        }

        return down;
    }

    /// <summary>
    ///     D-198: a gamepad press as the game's own key read (test hooks call it with the setting's button). Expected
    ///     outcome: what the press did, or null.
    /// </summary>
    internal static string PadPressed(Player local, bool reload)
    {
        string blocked = PadBlocker(local, reload);

        string result = null;
        if (blocked == null)
        {
            result = reload ? ReloadPressed(local) : AimPressed(local);
        }

        ModLog.Verbose($"MusketInput.PadPressed: reload {reload}, blocked by {blocked ?? "nothing"}, returns " +
                       (result ?? "null"));
        return result;
    }

    private static string PadBlocker(Player local, bool reload)
    {
        string blocked = local == null || MusketGun.Held(local) == null ? "no musket in hand" : Blocker();
        if (blocked == null && reload &&
            !MusketRules.PadReloadAllowed(ModSettings.MusketReloadPad?.Value, local.GetHoverObject() != null))
        {
            blocked = "the thing under the crosshair (the game uses the button)";
        }

        ModLog.Verbose($"MusketInput.PadBlocker: reload {reload}, returns {blocked ?? "null"}");
        return blocked;
    }

    /// <summary>
    ///     Checks the key settings the hint rows follow (once, at start). Expected outcome: true when the reload key
    ///     setting exists.
    /// </summary>
    internal static bool Register()
    {
        if (_registered)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"MusketInput.Register: returns true because _registered (line 84) - " +
                               $"_registered={RuleLog.Shown(_registered)}");
            }

            return true;
        }

        ModLog.Verbose("MusketInput: Register - key setting " + (ModSettings.MusketReloadKey != null
            ? ModSettings.MusketReloadKey.Value.ToString()
            : "missing"));
        if (ReloadHint == null)
        {
            ModLog.Warn($"MusketInput: no [Musket] Reload Key setting - the musket has no reload key - tick " +
                        $"{Environment.TickCount}");
            return false;
        }

        _ = AimHint; // D-155: the aim row of the key hint
        if (ModSettings.MusketAimPad != null)
        {
            ModSettings.MusketAimPad.SettingChanged += (s, e) => PadSettingChanged(); // D-198
        }

        if (ModSettings.MusketReloadPad != null)
        {
            ModSettings.MusketReloadPad.SettingChanged += (s, e) => PadSettingChanged();
        }

        _registered = true;
        ModLog.Verbose("MusketInput: reload key " + ModSettings.MusketReloadKey.Value + " ready");
        return true;
    }

    /// <summary>
    ///     Once per frame for the local player: the reload key starts a reload. Expected outcome: what the press did,
    ///     or null without a press.
    /// </summary>
    internal static string Poll(Player local)
    {
        PollAim(local);

        // D-198: the gamepad buttons (the game's bindings of the chosen game buttons); the same paths as the keys
        if (PadDown(ModSettings.MusketAimPad))
        {
            PadPressed(local, false);
        }

        string result = PadDown(ModSettings.MusketReloadPad) ? PadPressed(local, true) : PollReloadKey(local);
        if (RuleLog.Take("MusketInput.Poll", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketInput.Poll", RuleLog.StatusSeconds,
                $"MusketInput.Poll: returns {result ?? "null (no press)"}");
        }

        return result;
    }

    /// <summary>
    ///     The game's own key read (ZInput.GetKeyDown, like KydlCore's hub key) is what starts the reload (user
    ///     2026-11-20 09:08, lab a10rkey1).
    /// </summary>
    private static string PollReloadKey(Player local)
    {
        KeyCode key = ModSettings.MusketReloadKey != null ? ModSettings.MusketReloadKey.Value : KeyCode.None;
        string result = null;
        if (key != KeyCode.None && ZInput.GetKeyDown(key))
        {
            string blocked = Blocker();
            bool held = MusketGun.Held(local) != null;
            result = held && blocked == null ? ReloadPressed(local) : null;
            ModLog.Verbose($"MusketInput: reload key {key} down, musket in hand {held}, blocked by " +
                           $"{blocked ?? "nothing"} -> {result ?? "nothing"}");
        }

        if (RuleLog.Take("MusketInput.PollReloadKey", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketInput.PollReloadKey", RuleLog.StatusSeconds,
                $"MusketInput.PollReloadKey: key {key}, returns {result ?? "null"}");
        }

        return result;
    }

    /// <summary>
    ///     The reload key pressed (test hooks call this too). Expected outcome: what MusketReloader.Begin answered.
    /// </summary>
    internal static string ReloadPressed(Player local)
    {
        string result = MusketReloader.Begin(local);
        ModLog.Verbose("MusketInput: ReloadPressed for " + (local != null ? local.GetPlayerName() : "nobody") + " -> " +
                       result);
        return result;
    }

    /// <summary>
    ///     The window that takes the keys right now (chat, console, menu, inventory, text box, map), or null when none
    ///     does.
    /// </summary>
    private static string Blocker()
    {
        string open = Windows.Where(window => window.Value()).Select(window => window.Key).FirstOrDefault();
        ModLog.Verbose($"MusketInput.Blocker: returns {open ?? "null (no window open)"}");
        return open;
    }
}
