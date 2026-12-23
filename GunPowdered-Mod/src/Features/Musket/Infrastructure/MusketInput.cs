// MusketInput.cs - The musket's own reload key (user 2026-11-19 13:14, D-100: "a separate reload key (R) ...

using BepInEx.Configuration;
using GunPowdered.Configuration;
using GunPowdered.Core;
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
    private static KyKeyHint _reload, _aim;
    private static bool _registered;

    /// <summary>D-155: the aim button ([Musket] Aim Key, default the mouse wheel button), also used by the key
    /// hint.</summary>
    internal static KyKeyHint AimHint
    {
        get
        {
            if (_aim == null && ModSettings.MusketAimKey != null)
            {
                _aim = new KyKeyHint
                {
                    Key = ModSettings.MusketAimKey, Hint = MusketRules.HintAim,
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
            string s = key == KeyCode.Mouse2 ? "mouse wheel button" : key == KeyCode.None ? "" : key.ToString();
            if (RuleLog.Due("MusketInput.AimKeyText", RuleLog.StatusSeconds))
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
                    Key = ModSettings.MusketReloadKey, Hint = MusketRules.HintReload,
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
            if (RuleLog.Due("MusketInput.PollAim:none", RuleLog.StatusSeconds))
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

    /// <summary>D-155: the aim key pressed (test hooks call this too). Expected outcome: what MusketRig.Aim
    /// answered.</summary>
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

        if (RuleLog.Due("MusketInput.PadDown", RuleLog.StatusSeconds))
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
        if (local == null || MusketGun.Held(local) == null)
        {
            ModLog.Verbose($"MusketInput.PadPressed(reload={reload}): no musket in hand - nothing");
            return null;
        }

        string blocked = Blocker();
        if (blocked != null)
        {
            ModLog.Verbose($"MusketInput.PadPressed(reload={reload}): blocked by {blocked}");
            return null;
        }

        if (!reload)
        {
            string aim = AimPressed(local);
            ModLog.Info($"MusketInput: aim gamepad button -> {aim}");
            return aim;
        }

        bool hovering = local.GetHoverObject() != null;
        if (!MusketRules.PadReloadAllowed(ModSettings.MusketReloadPad?.Value, hovering))
        {
            ModLog.Verbose(
                $"MusketInput: reload gamepad button '{ModSettings.MusketReloadPad?.Value}' pressed while hovering " +
                    $"'{local.GetHoverObject()?.name}' - the game uses it, no reload");
            return null;
        }

        string result = ReloadPressed(local);
        ModLog.Info($"MusketInput: reload gamepad button -> {result}");
        return result;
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
                $"{System.Environment.TickCount}");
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

        if (PadDown(ModSettings.MusketReloadPad))
        {
            string padResult = PadPressed(local, true);
            ModLog.Verbose($"MusketInput.Poll: returns the reload gamepad button's result '{padResult ?? "nothing"}'");
            return padResult;
        }

        KeyCode key = ModSettings.MusketReloadKey != null ? ModSettings.MusketReloadKey.Value : KeyCode.None;
        // the game's own key read (ZInput.GetKeyDown, like KydlCore's hub key) is what starts the reload (user
        // 2026-11-20 09:08, lab a10rkey1)
        bool gameKey = key != KeyCode.None && ZInput.GetKeyDown(key);
        bool raw = key != KeyCode.None && Input.GetKeyDown(key);
        if (!gameKey && !raw)
        {
            if (RuleLog.Due("MusketInput.Poll:108", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Poll:108", RuleLog.StatusSeconds,
                    $"MusketInput.Poll: returns null because !gameKey && !raw (line 108) - " +
                        $"local={RuleLog.Shown(local)}, gameKey={RuleLog.Shown(gameKey)}, raw={RuleLog.Shown(raw)}");
            }

            return null;
        } // nothing pressed this frame: nothing to log

        bool held = MusketGun.Held(local) != null;
        string blocked = Blocker();
        ModLog.Verbose("MusketInput: reload key " + key + " down - game key " + gameKey + ", raw key " + raw
                       + ", musket in hand " + held + ", blocked by " + (blocked ?? "nothing"));
        if (!held || blocked != null)
        {
            if (RuleLog.Due("MusketInput.Poll:113", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Poll:113", RuleLog.StatusSeconds,
                    $"MusketInput.Poll: returns null because !held || blocked != null (line 113) - " +
                        $"local={RuleLog.Shown(local)}, held={RuleLog.Shown(held)}, blocked={RuleLog.Shown(blocked)}");
            }

            return null;
        }

        if (!gameKey)
        {
            ModLog.Verbose($"MusketInput: only the raw key saw the press, the game's input did not - no reload - " +
                $"local={RuleLog.Shown(local)}");
            return null;
        }

        string result = ReloadPressed(local);
        ModLog.Verbose("MusketInput: reload key -> " + result);
        return result;
    }

    /// <summary>The reload key pressed (test hooks call this too). Expected outcome: what MusketReloader.Begin
    /// answered.</summary>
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
        if (RuleLog.Due("MusketInput.Blocker", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketInput.Blocker", RuleLog.StatusSeconds,
                $"MusketInput.Blocker - tick {System.Environment.TickCount}");
        }

        if (Chat.instance != null && Chat.instance.HasFocus())
        {
            if (RuleLog.Due("MusketInput.Blocker:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:1", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns 'chat' because Chat.instance != null && Chat.instance.HasFocus() " +
                        $"- tick {System.Environment.TickCount}");
            }

            return "chat";
        }

        if (Console.IsVisible())
        {
            if (RuleLog.Due("MusketInput.Blocker:137", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:137", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns \"console\" because Console.IsVisible() (line 137) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return "console";
        }

        if (Menu.IsVisible())
        {
            if (RuleLog.Due("MusketInput.Blocker:138", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:138", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns \"menu\" because Menu.IsVisible() (line 138) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return "menu";
        }

        if (InventoryGui.IsVisible())
        {
            if (RuleLog.Due("MusketInput.Blocker:139", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:139", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns \"inventory\" because InventoryGui.IsVisible() (line 139) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return "inventory";
        }

        if (TextInput.IsVisible())
        {
            if (RuleLog.Due("MusketInput.Blocker:140", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:140", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns \"text input\" because TextInput.IsVisible() (line 140) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return "text input";
        }

        if (Minimap.IsOpen())
        {
            if (RuleLog.Due("MusketInput.Blocker:141", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketInput.Blocker:141", RuleLog.StatusSeconds,
                    $"MusketInput.Blocker: returns \"map\" because Minimap.IsOpen() (line 141) - tick " +
                        $"{System.Environment.TickCount}");
            }

            return "map";
        }

        if (RuleLog.Due("MusketInput.Blocker:142", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketInput.Blocker:142", RuleLog.StatusSeconds,
                $"MusketInput.Blocker: returns null (line 142) - tick {System.Environment.TickCount}");
        }

        return null;
    }
}
