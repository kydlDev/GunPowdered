// AsksvinHarnessPatch.cs - D-116: every Asksvin gets the harness state component (ZDO flag, RPC, model)

// kydl:read-only-observer - adds the harness state to Asksvins and handles the harness item; vanilla saddle, taming and
// cart behaviour are unchanged

using UnityEngine;
using System;
using GunPowdered.Core;
using GunPowdered.Features.MobileCannon.Domain;
using GunPowdered.Features.MobileCannon.Infrastructure;
using HarmonyLib;
using KydlCore.Common;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>D-116: every Asksvin gets the harness state component (ZDO flag, RPC, model).</summary>
[HarmonyPatch(typeof(Tameable), "Awake")]
internal static class AsksvinHarnessAwakePatch
{
    [HarmonyPostfix]
    private static void Postfix(Tameable __instance)
    {
        if (RuleLog.Due("AsksvinHarnessAwakePatch.Postfix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarnessAwakePatch.Postfix", RuleLog.StatusSeconds,
                $"AsksvinHarnessAwakePatch.Postfix(__instance={RuleLog.Shown(__instance)})");
        }

        if (__instance == null || Utils.GetPrefabName(__instance.gameObject) != AsksvinHarness.AnimalPrefab)
        {
            if (RuleLog.Due("AsksvinHarnessAwakePatch.Postfix:1", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarnessAwakePatch.Postfix:1", RuleLog.StatusSeconds,
                    $"AsksvinHarnessAwakePatch.Postfix: returns because __instance == null || " +
                        $"Utils.GetPrefabName(__instance.gameObject) != AsksvinHarness.AnimalPrefab - " +
                        $"__instance={RuleLog.Shown(__instance)}");
            }

            return;
        }

        if (__instance.GetComponent<AsksvinHarness>() == null)
        {
            __instance.gameObject.AddComponent<AsksvinHarness>();
        }

        if (__instance.GetComponent<AsksvinReverse>() == null)
        {
            __instance.gameObject.AddComponent<AsksvinReverse>(); // D-144: backing up (rider's S, chest rope)
        }
    }
}

/// <summary>
///     D-116: using the Asksvin Harness item on a saddled tame Asksvin puts it on (like the saddle); on any other
///     animal it is refused.
/// </summary>
[HarmonyPatch(typeof(Tameable), nameof(Tameable.UseItem))]
internal static class AsksvinHarnessUsePatch
{
    [HarmonyPrefix]
    private static bool Prefix(Tameable __instance, Humanoid user, ItemDrop.ItemData item, ref bool __result)
    {
        if (item == null || item.m_dropPrefab == null || item.m_dropPrefab.name != GunPowderedPrefabs.AsksvinHarness)
        {
            if (RuleLog.Due("AsksvinHarnessUsePatch.Prefix:31", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarnessUsePatch.Prefix:31", RuleLog.StatusSeconds,
                    "AsksvinHarnessUsePatch.Prefix: returns true because item == null || item.m_dropPrefab == null " +
                        "|| item.m_dropPrefab.name != GunPowderedPrefabs.AsksvinHarness (line 31)");
            }

            return true;
        }

        __result = true;
        try
        {
            AsksvinHarness h = __instance.GetComponent<AsksvinHarness>();
            ZNetView nview = __instance.GetComponent<ZNetView>();
            if (h == null || nview == null || !nview.IsValid())
            {
                user.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_asksvin_only"));
                if (RuleLog.Due("AsksvinHarnessUsePatch.Prefix:40", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarnessUsePatch.Prefix:40", RuleLog.StatusSeconds,
                        $"AsksvinHarnessUsePatch.Prefix: returns false (line 40) - " +
                            $"__instance={RuleLog.Shown(__instance)}, user={RuleLog.Shown(user)}, " +
                            $"item={RuleLog.Shown(item)}, __result={RuleLog.Shown(__result)}");
                }

                return false;
            }

            string why = AsksvinTowRules.WhyNotHarness(__instance.IsTamed(),
                nview.GetZDO().GetBool(ZDOVars.s_haveSaddleHash), h.Harnessed);
            ModLog.Decision("asksvin harness", why == null ? "put on" : "refused", why ?? __instance.GetHoverName());
            if (why != null)
            {
                user.Message(MessageHud.MessageType.Center, why);
                if (RuleLog.Due("AsksvinHarnessUsePatch.Prefix:47", RuleLog.StatusSeconds))
                {
                    ModLog.Every("AsksvinHarnessUsePatch.Prefix:47", RuleLog.StatusSeconds,
                        $"AsksvinHarnessUsePatch.Prefix: returns false (line 47) - " +
                            $"__instance={RuleLog.Shown(__instance)}, user={RuleLog.Shown(user)}, " +
                            $"item={RuleLog.Shown(item)}, __result={RuleLog.Shown(__result)}");
                }

                return false;
            }

            h.PutOn();
            user.GetInventory().RemoveOneItem(item);
            user.Message(MessageHud.MessageType.Center, __instance.GetHoverName() + " wears the cannon harness");
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("AsksvinHarnessUsePatch: a destroyed Unity object was used - " + e.Message
                + " - harness not put on\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("AsksvinHarnessUsePatch: " + e.GetType().Name + ": " + e.Message + " - harness not put on\n"
                + e.StackTrace);
        }

        if (RuleLog.Due("AsksvinHarnessUsePatch.Prefix:57", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarnessUsePatch.Prefix:57", RuleLog.StatusSeconds,
                $"AsksvinHarnessUsePatch.Prefix: returns false (line 57) - __instance={RuleLog.Shown(__instance)}, " +
                    $"user={RuleLog.Shown(user)}, item={RuleLog.Shown(item)}, __result={RuleLog.Shown(__result)}");
        }

        return false;
    }
}

/// <summary>D-116: taking the saddle off drops the harness too.</summary>
[HarmonyPatch(typeof(Tameable), nameof(Tameable.DropSaddle))]
internal static class AsksvinHarnessDropPatch
{
    [HarmonyPostfix]
    private static void Postfix(Tameable __instance, bool __result)
    {
        if (RuleLog.Due("AsksvinHarnessDropPatch.Postfix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarnessDropPatch.Postfix", RuleLog.StatusSeconds,
                $"AsksvinHarnessDropPatch.Postfix(__instance={RuleLog.Shown(__instance)}, " +
                    $"__result={RuleLog.Shown(__result)})");
        }

        if (!__result || __instance == null)
        {
            if (RuleLog.Due("AsksvinHarnessDropPatch.Postfix:2", RuleLog.StatusSeconds))
            {
                ModLog.Every("AsksvinHarnessDropPatch.Postfix:2", RuleLog.StatusSeconds,
                    $"AsksvinHarnessDropPatch.Postfix: returns because !__result || __instance == null - " +
                        $"__instance={RuleLog.Shown(__instance)}, __result={RuleLog.Shown(__result)}");
            }

            return;
        }

        AsksvinHarness h = __instance.GetComponent<AsksvinHarness>();
        if (h != null)
        {
            h.Drop();
        }
    }
}

/// <summary>The tame Asksvin's hover text says when it wears the harness.</summary>
[HarmonyPatch(typeof(Tameable), nameof(Tameable.GetHoverText))]
internal static class AsksvinHarnessHoverPatch
{
    [HarmonyPostfix]
    private static void Postfix(Tameable __instance, ref string __result)
    {
        if (RuleLog.Due("AsksvinHarnessHoverPatch.Postfix", RuleLog.StatusSeconds))
        {
            ModLog.Every("AsksvinHarnessHoverPatch.Postfix", RuleLog.StatusSeconds,
                $"AsksvinHarnessHoverPatch.Postfix(__instance={RuleLog.Shown(__instance)}, " +
                    $"__result={RuleLog.Shown(__result)})");
        }

        AsksvinHarness h = __instance != null ? __instance.GetComponent<AsksvinHarness>() : null;
        if (h != null && h.Harnessed && !string.IsNullOrEmpty(__result))
        {
            __result += "\nWears a cannon harness";
        }
    }
}

/// <summary>
///     D-116: a Mobile Cannon hitched to an Asksvin cannot be grabbed by hand (the cart's own E) until it is unhitched
///     at the tow ring.
/// </summary>
[HarmonyPatch(typeof(Vagon), nameof(Vagon.Interact))]
internal static class MobileCannonTowedGrabPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Vagon __instance, Humanoid character, ref bool __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            if (RuleLog.Due("MobileCannonTowedGrabPatch.Prefix:answered", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTowedGrabPatch.Prefix:answered", RuleLog.StatusSeconds,
                    "MobileCannonTowedGrabPatch.Prefix: returns false because !__runOriginal - MobileCannonUsePatch " +
                        "already loaded instead of grabbing (line 92)");
            }

            return false;
        }

        if (RuleLog.Due("MobileCannonTowedGrabPatch.Prefix", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowedGrabPatch.Prefix", RuleLog.StatusSeconds,
                $"MobileCannonTowedGrabPatch.Prefix(__instance={RuleLog.Shown(__instance)}, " +
                    $"character={RuleLog.Shown(character)}, __result={RuleLog.Shown(__result)})");
        }

        MobileCannonTow tow = __instance != null ? __instance.GetComponent<MobileCannonTow>() : null;
        if (tow == null || !tow.Towed)
        {
            if (RuleLog.Due("MobileCannonTowedGrabPatch.Prefix:94", RuleLog.StatusSeconds))
            {
                ModLog.Every("MobileCannonTowedGrabPatch.Prefix:94", RuleLog.StatusSeconds,
                    $"MobileCannonTowedGrabPatch.Prefix: returns true because tow == null || !tow.Towed (line 94) - " +
                        $"__instance={RuleLog.Shown(__instance)}, character={RuleLog.Shown(character)}, " +
                        $"__result={RuleLog.Shown(__result)}, __runOriginal={RuleLog.Shown(__runOriginal)}, " +
                        $"tow={RuleLog.Shown(tow)}");
            }

            return true;
        }

        if (character != null)
        {
            character.Message(MessageHud.MessageType.Center, Loc.T("gunpowdered_msg_hitched_asksvin"));
        }

        __result = false;
        if (RuleLog.Due("MobileCannonTowedGrabPatch.Prefix:97", RuleLog.StatusSeconds))
        {
            ModLog.Every("MobileCannonTowedGrabPatch.Prefix:97", RuleLog.StatusSeconds,
                $"MobileCannonTowedGrabPatch.Prefix: returns false (line 97) - " +
                    $"__instance={RuleLog.Shown(__instance)}, character={RuleLog.Shown(character)}, " +
                    $"__result={RuleLog.Shown(__result)}, __runOriginal={RuleLog.Shown(__runOriginal)}");
        }

        return false;
    }
}
