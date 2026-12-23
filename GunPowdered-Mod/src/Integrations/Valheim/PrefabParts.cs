// PrefabParts.cs - takes parts off a prefab copy and puts parts on it

using KydlCore.Common;
using UnityEngine;

namespace GunPowdered.Integrations.Valheim;

/// <summary>Small steps every prefab set-up needs: remove, add once, layer.</summary>
internal static class PrefabParts
{
    /// <summary>Removes every part of this kind from the prefab and its children.</summary>
    internal static void RemoveAll<T>(GameObject root) where T : Component
    {
        T[] parts = root.GetComponentsInChildren<T>(true);
        foreach (T part in parts)
        {
            Object.DestroyImmediate(part);
        }

        ModLog.Verbose($"PrefabParts.RemoveAll: {parts.Length} {typeof(T).Name} of {root.name}");
    }

    /// <summary>Expected outcome: the prefab has the part (added once).</summary>
    internal static T Ensure<T>(GameObject root) where T : Component
    {
        T part = root.GetComponent<T>();
        bool there = part != null;
        if (!there)
        {
            part = root.AddComponent<T>();
        }

        ModLog.Verbose($"PrefabParts.Ensure: {typeof(T).Name} on {root.name}, there before {there}");
        return part;
    }

    /// <summary>Puts the prefab and its children on a layer (a layer below 0 changes nothing).</summary>
    internal static void SetLayer(GameObject root, int layer)
    {
        if (layer >= 0)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
            }
        }

        ModLog.Verbose($"PrefabParts.SetLayer: {root.name}, layer {layer}");
    }
}
