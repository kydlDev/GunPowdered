// GrenadeLookPatch.cs - The mouse on its way into the camera (Player.SetMouseLook): while a grenade is being ...

using System;
using GunPowdered.Features.Grenades.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.HarmonyPatches;

/// <summary>
///     The mouse on its way into the camera (Player.SetMouseLook): while a grenade is being aimed it moves the landing
///     spot and the camera stays (D-050).
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.SetMouseLook))]
internal static class GrenadeLookPatch
{
    [HarmonyPrefix]
    private static void Prefix(Player __instance, ref Vector2 mouseLook)
    {
        try
        {
            GrenadeAim.FilterLook(__instance, ref mouseLook);
        }
        catch (NullReferenceException e)
        {
            ModLog.Warn("GrenadeLookPatch: NullReferenceException - an object it used is not set or was taken away - " +
                        e.GetType().FullName + " filtering the mouse look: " + e.Message +
                        " - the camera turns as usual" + "\n" + e.StackTrace);
        }
        catch (MissingReferenceException e)
        {
            ModLog.Warn("GrenadeLookPatch: MissingReferenceException - a destroyed Unity object was used - " +
                        e.GetType().FullName + " filtering the mouse look: " + e.Message +
                        " - the camera turns as usual" + "\n" + e.StackTrace);
        }
        catch (Exception e)
        {
            ModLog.Warn("GrenadeLookPatch: " + e.GetType().FullName + " filtering the mouse look: " + e.Message +
                        " - the camera turns as usual" + "\n" + e.StackTrace);
        }
    }
}
