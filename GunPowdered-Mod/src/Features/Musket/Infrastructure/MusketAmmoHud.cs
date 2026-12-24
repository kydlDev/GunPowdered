// MusketAmmoHud.cs - The musket's load next to the crosshair, "3/5" (user 2026-11-19 12:32, D-099): shown ...

using System;
using GunPowdered.Features.Musket.Domain;
using KydlCore.Common;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Features.Musket.Infrastructure;

/// <summary>
///     The musket's load next to the crosshair, "3/5" (user 2026-11-19 12:32, D-099): shown while the local player
///     holds the musket, it follows every shot and every cartridge loaded. The text is a copy of the game's own
///     hover-name text, so it has the HUD's font, size and colour; this class only places it right below the crosshair
///     and sets the words.
/// </summary>
internal static class MusketAmmoHud
{
    private static readonly Vector2 Offset = new(45f, -30f);
    private static TMP_Text _text;
    private static int _shown = int.MinValue;

    /// <summary>What the counter shows now, or "hidden" (for test hooks).</summary>
    internal static string Current => _text != null && _text.gameObject.activeSelf ? _text.text : "hidden";

    /// <summary>
    ///     Once per frame for the local player. Expected outcome: the counter shows the held musket's load, or is
    ///     hidden without a musket.
    /// </summary>
    internal static void Refresh(Player local)
    {
        ItemDrop.ItemData musket = MusketGun.Held(local);
        if (!HasText(musket))
        {
            if (RuleLog.Take("MusketAmmoHud.Refresh:29", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketAmmoHud.Refresh:29", RuleLog.StatusSeconds,
                    $"MusketAmmoHud.Refresh: returns, no text yet - local={RuleLog.Shown(local)}, " +
                    $"musket={RuleLog.Shown(musket)}");
            }

            return;
        }

        bool show = musket != null && !AnyWindowOpen();
        if (_text.gameObject.activeSelf != show)
        {
            _text.gameObject.SetActive(show);
        }

        if (!show)
        {
            if (RuleLog.Take("MusketAmmoHud.Refresh:33", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketAmmoHud.Refresh:33", RuleLog.StatusSeconds,
                    $"MusketAmmoHud.Refresh: returns because !show (line 33) - local={RuleLog.Shown(local)}, " +
                    $"show={RuleLog.Shown(show)}");
            }

            return;
        }

        int loaded = MusketGun.Loaded(musket);
        if (loaded == _shown)
        {
            if (RuleLog.Take("MusketAmmoHud.Refresh:35", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketAmmoHud.Refresh:35", RuleLog.StatusSeconds,
                    $"MusketAmmoHud.Refresh: returns because loaded == _shown (line 35) - " +
                    $"local={RuleLog.Shown(local)}, loaded={RuleLog.Shown(loaded)}, _shown={RuleLog.Shown(_shown)}");
            }

            return;
        }

        _text.text = MusketRules.LoadText(loaded);
        _shown = loaded;
        ModLog.Verbose("MusketAmmoHud: " + _text.text);
    }

    private static bool HasText(ItemDrop.ItemData musket)
    {
        bool has = _text != null || (musket != null && Make());
        if (RuleLog.Take("MusketAmmoHud.HasText", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketAmmoHud.HasText", RuleLog.StatusSeconds,
                $"MusketAmmoHud.HasText: musket {RuleLog.Shown(musket)}, returns {has}");
        }

        return has;
    }

    private static bool AnyWindowOpen()
    {
        bool open = InventoryGui.IsVisible() || Menu.IsVisible();
        if (RuleLog.Take("MusketAmmoHud.AnyWindowOpen", RuleLog.StatusSeconds))
        {
            ModLog.Every("MusketAmmoHud.AnyWindowOpen", RuleLog.StatusSeconds,
                $"MusketAmmoHud.AnyWindowOpen: returns {RuleLog.Shown(open)}");
        }

        return open;
    }

    private static bool Make()
    {
        Hud hud = Hud.instance;
        if (hud == null || hud.m_hoverName == null || hud.m_crosshair == null)
        {
            if (RuleLog.Take("MusketAmmoHud.Make:44", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketAmmoHud.Make:44", RuleLog.StatusSeconds,
                    "MusketAmmoHud.Make: returns false because hud == null || hud.m_hoverName == null || " +
                    "hud.m_crosshair == null (line 44)");
            }

            return false;
        }

        GameObject go = Object.Instantiate(hud.m_hoverName.gameObject, hud.m_crosshair.transform.parent, false);
        go.name = "gp_musket_load";
        _text = go.GetComponent<TMP_Text>();
        if (_text == null)
        {
            Object.Destroy(go);
            if (RuleLog.Take("MusketAmmoHud.Make:51", RuleLog.StatusSeconds))
            {
                ModLog.Every("MusketAmmoHud.Make:51", RuleLog.StatusSeconds,
                    $"MusketAmmoHud.Make: returns false (line 51) - tick {Environment.TickCount}");
            }

            return false;
        }

        RectTransform cross = hud.m_crosshair.rectTransform, rt = (RectTransform)go.transform;
        rt.anchorMin = cross.anchorMin;
        rt.anchorMax = cross.anchorMax;
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(160f, 40f);
        rt.anchoredPosition = cross.anchoredPosition + Offset;
        _text.alignment = TextAlignmentOptions.TopLeft;
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _shown = int.MinValue;
        ModLog.Verbose($"MusketAmmoHud: counter made next to the crosshair - tick {Environment.TickCount}");
        return true;
    }
}
