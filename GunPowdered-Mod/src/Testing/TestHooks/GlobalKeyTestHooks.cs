// GlobalKeyTestHooks.cs - world keys set for a test and put back after it

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GunPowdered.Core;
using GunPowdered.Features.Dynamite.Infrastructure;
using GunPowdered.Integrations.HarmonyPatches;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Sets world keys for a test. Expected outcome: after the restore the world has the keys it had before.
/// </summary>
internal static class GlobalKeyTestHooks
{
    private static readonly Dictionary<string, bool> KeysAtStart = new();

    /// <summary>
    ///     Sets or clears a world key; the first call per key remembers how it was (globalKeysRestore). Returns "key K
    ///     was X, now Y".
    /// </summary>
    [TestHook("GunPowdered.globalKey")]
    private static string GlobalKey(string key, bool on)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.GlobalKey(key={key}, on={on})");
        }

        ZoneSystem zs = ZoneSystem.instance;
        if (zs == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose("Target.GlobalKey: returns \"no zone system\" because zs == null (line 97)");
            }

            return "no zone system";
        }

        bool was = zs.GetGlobalKey(key);
        if (!KeysAtStart.ContainsKey(key))
        {
            KeysAtStart[key] = was;
        }

        if (on)
        {
            zs.SetGlobalKey(key);
        }
        else
        {
            zs.RemoveGlobalKey(key);
        }

        string globalKeyResult = "key " + key + " was " + was + ", now " + zs.GetGlobalKey(key);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.GlobalKey: returns {globalKeyResult} (line 101)");
        }

        return globalKeyResult;
    }

    /// <summary>Puts every key globalKey touched back the way it was. Returns "restored N".</summary>
    [TestHook("GunPowdered.globalKeysRestore")]
    private static string GlobalKeysRestore()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose("Target.GlobalKeysRestore()");
        }

        ZoneSystem zs = ZoneSystem.instance;
        int n = 0;
        if (zs != null)
        {
            foreach (KeyValuePair<string, bool> kv in KeysAtStart)
            {
                if (kv.Value)
                {
                    zs.SetGlobalKey(kv.Key);
                }
                else
                {
                    zs.RemoveGlobalKey(kv.Key);
                }

                n++;
            }
        }

        KeysAtStart.Clear();
        string globalKeysRestoreResult = "restored " + n;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Target.GlobalKeysRestore: returns {globalKeysRestoreResult} (line 114)");
        }

        return globalKeysRestoreResult;
    }
}
