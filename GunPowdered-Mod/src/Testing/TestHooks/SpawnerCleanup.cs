// SpawnerCleanup.cs - takes creature spawners out of the test arena

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GunPowdered.Bootstrap;
using GunPowdered.Core;
using GunPowdered.Features.Musket.Infrastructure;
using GunPowdered.Presentation.Hub.Registration;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Removes the spawners near the arena. Expected outcome: how many were removed.
/// </summary>
internal static class SpawnerCleanup
{
    /// <summary>
    ///     User 2026-11-23 ("test cleanup does also removes any spawners created by the previous tests"): every
    ///     creature spawner (CreatureSpawner) and spawn area (SpawnArea, e.g. a bone pile) loaded within
    ///     <see cref="SpawnerMetres" /> of the player is destroyed with its networked object. The baked world has none
    ///     within 360 m of the lab start (templates README), so anything found here was left by a test (a generated
    ///     cave / crypt, a spawned pile). Expected outcome: the number destroyed.
    /// </summary>
    private const float SpawnerMetres = 300f;

    internal static int CleanSpawners(Vector3 at)
    {
        var seen = new HashSet<ZNetView>();
        foreach (CreatureSpawner c in Object.FindObjectsByType<CreatureSpawner>(FindObjectsSortMode.None))
        {
            Mark(c, at, seen);
        }

        foreach (SpawnArea a in Object.FindObjectsByType<SpawnArea>(FindObjectsSortMode.None))
        {
            Mark(a, at, seen);
        }

        foreach (ZNetView nv in seen)
        {
            ModLog.Verbose("SpawnerCleanup.CleanSpawners: destroys " + nv.name + " at " +
                           nv.transform.position.ToString("0"));
            nv.ClaimOwnership();
            ZNetScene.instance.Destroy(nv.gameObject);
        }

        int cleanSpawners = seen.Count;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SpawnerCleanup.CleanSpawners: returns {cleanSpawners} (line 136)");
        }

        return cleanSpawners;
    }

    private static void Mark(Component c, Vector3 at, HashSet<ZNetView> seen)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"SpawnerCleanup.Mark(c={c}, at={at}, seen={seen})");
        }

        if (c == null || Vector3.Distance(c.transform.position, at) > SpawnerMetres)
        {
            return;
        }

        ZNetView nv = c.GetComponentInParent<ZNetView>();
        if (nv != null && nv.IsValid())
        {
            seen.Add(nv);
        }
    }
}
