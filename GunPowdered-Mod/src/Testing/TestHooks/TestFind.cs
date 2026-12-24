// TestFind.cs - the lookups the test helpers share: components, prefabs, the nearest object, the ground

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     Small lookups for the test helpers. Expected outcome: null (never an exception) when the game object, the world
///     or the component is not there.
/// </summary>
internal static class TestFind
{
    internal static T On<T>(GameObject go) where T : Component
    {
        return go != null ? go.GetComponent<T>() : null;
    }

    internal static T On<T>(Component part) where T : Component
    {
        return part != null ? part.GetComponent<T>() : null;
    }

    internal static GameObject Prefab(string prefab)
    {
        return ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
    }

    /// <summary>The closest of <paramref name="all" /> within the given metres; null when none is that close.</summary>
    internal static T Nearest<T>(IEnumerable<T> all, Vector3 to, float within = float.MaxValue) where T : Component
    {
        T best = null;
        float bestDistance = within;
        foreach (T one in all)
        {
            float distance = Vector3.Distance(one.transform.position, to);
            if (distance < bestDistance)
            {
                best = one;
                bestDistance = distance;
            }
        }

        ModLog.Verbose($"TestFind.Nearest: {typeof(T).Name}, returns {RuleLog.Shown(best)}");
        return best;
    }

    /// <summary>
    ///     Puts the point on the ground (plus <paramref name="above" /> m); unchanged where none is loaded.
    /// </summary>
    internal static void PutOnGround(ref Vector3 at, float above = 0f)
    {
        if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(at, out float ground))
        {
            at.y = ground + above;
        }

        ModLog.Verbose($"TestFind.PutOnGround: {RuleLog.Shown(at)}");
    }

    internal static void Own(ZNetView view)
    {
        bool mine = view.IsOwner();
        if (!mine)
        {
            view.ClaimOwnership();
        }

        ModLog.Verbose($"TestFind.Own: {view.name}, was mine {mine}");
    }
}
