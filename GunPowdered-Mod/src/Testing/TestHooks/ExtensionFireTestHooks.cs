// ExtensionFireTestHooks.cs - TestLab hooks for the fire of the Flametal Heater and the Flametal Drying Oven ...

// kydl:read-only-observer - test-only, drives no creature: reads the oven fire's state, measures what a camera in front
// of the panes sees, points the camera for the GameProbe pictures

using System;
using System.Collections.Generic;
using System.Globalization;
using GunPowdered.Core;
using GunPowdered.Integrations.Valheim;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GunPowdered.Testing.TestHooks;

/// <summary>
///     TestLab hooks for the fire of the Flametal Heater and the Flametal Drying Oven (D-138). <c>fireState</c> reads
///     the ExtensionFire component; the picture hooks render the oven's see-through panes with a test camera 0.9 m in
///     front of them (the way a player sees them) and average the middle of the picture: a lit fire must make the panes
///     clearly brighter and more orange than the same oven idle, measured the same way.
/// </summary>
internal static class ExtensionFireTestHooks
{
    private const double NoPicture = -2d;
    private const double RedShare = 0.2126d;
    private const double GreenShare = 0.7152d;
    private const double BlueShare = 0.0722d;
    private const float CameraView = 30f;
    private const float CameraNear = 0.05f;
    private const float CameraFar = 30f;
    private const float ViewDistance = 0.9f;
    private const int Quarter = 4;
    private const int ThreeQuarters = 3;

    private const int Size = 128;

    // where the picture camera stands: in front of the panes and a little above them (m)
    private const float CameraDistance = 2.5f, CameraHeight = 0.6f;
    private static readonly Dictionary<int, Color> Idle = new();

    private static readonly AccessTools.FieldRef<Character, GameObject> Visual =
        AccessTools.FieldRefAccess<Character, GameObject>("m_visual");


    /// "burning &lt;bool&gt;, flames &lt;bool&gt;, light &lt;intensity&gt;" of the tagged oven, or why not.
    [TestHook("GunPowdered.fireState")]
    private static string FireState(GameObject target)
    {
        ExtensionFire fire = target != null ? target.GetComponent<ExtensionFire>() : null;
        if (fire == null)
        {
            string fireStateResult = "no oven fire on " + (target != null ? target.name : "null");
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"ExtensionFireTestHooks.FireState: returns {fireStateResult} because fire == null (line 31)");
            }

            return fireStateResult;
        }

        string answer = string.Format(CultureInfo.InvariantCulture, "burning {0}, flames {1}, light {2:0.00}",
            fire.Burning, fire.FlamesShown, fire.LightNow);
        ModLog.Verbose("ExtensionFireTestHooks: " + target.name + " " + answer);
        return answer;
    }

    /// Renders the panes of the tagged oven now and keeps the result as its IDLE picture. Returns the brightness (0..1,
    /// the panes' mean luminance).
    [TestHook("GunPowdered.fireMarkIdle")]
    private static double FireMarkIdle(GameObject target)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExtensionFireTestHooks.FireMarkIdle(target={target})");
        }

        Color c = Panes(target);
        if (target != null)
        {
            Idle[target.GetInstanceID()] = c;
        }

        double fireMarkIdleResult = Luma(c);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExtensionFireTestHooks.FireMarkIdle: returns {fireMarkIdleResult} (line 44)");
        }

        return fireMarkIdleResult;
    }

    /// Renders the panes now and returns how many times brighter they are than the oven's IDLE picture (fireMarkIdle);
    /// -1 without one.
    [TestHook("GunPowdered.fireBrightnessGain")]
    private static double FireBrightnessGain(GameObject target)
    {
        if (target == null || !Idle.TryGetValue(target.GetInstanceID(), out Color idle))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ExtensionFireTestHooks.FireBrightnessGain: returns -1d because target == null || " +
                        "!Idle.TryGetValue(target.GetInstanceID(), out Color idle) (line 51)");
            }

            return -1d;
        }

        double gain = Luma(Panes(target)) / Math.Max(0.01d, Luma(idle));
        ModLog.Verbose($"ExtensionFireTestHooks: {target.name} brightness x{gain:0.00} of idle");
        return gain;
    }

    /// Renders the panes now and returns how much more orange they are than the IDLE picture: the gain of (red - blue),
    /// in 0..1 units; -2 without an idle picture.
    [TestHook("GunPowdered.fireOrangeGain")]
    private static double FireOrangeGain(GameObject target)
    {
        if (target == null || !Idle.TryGetValue(target.GetInstanceID(), out Color idle))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ExtensionFireTestHooks.FireOrangeGain: returns -2d because target == null || " +
                        "!Idle.TryGetValue(target.GetInstanceID(), out Color idle) (line 61)");
            }

            return NoPicture;
        }

        Color now = Panes(target);
        double gain = now.r - now.b - (idle.r - idle.b);
        ModLog.Verbose(
            $"ExtensionFireTestHooks: {target.name} orange {now.r - now.b:0.000} now, {idle.r - idle.b:0.000} idle, " +
                $"gain {gain:0.000}");
        return gain;
    }

    /// <summary>
    ///     Points the game camera at the tagged oven's panes for a GameProbe screenshot (ProbeApi.Screenshot, named by
    ///     GameProbe in the mod's _testruns session): the game's camera script (GameCamera) is paused and the camera
    ///     stands <see cref="CameraDistance" /> m in front of the panes, a little above them, looking at them; the
    ///     player's body is hidden. Valheim's own third-person camera could not be aimed reliably: it stayed behind the
    ///     oven (a14fire1, a14fire3) or swung over it (a14fire2 idle, a14fire4, a14fire5). <c>viewBack</c> gives the
    ///     camera back to the game. Returns "in front of &lt;oven&gt;" or why not.
    /// </summary>
    [TestHook("GunPowdered.viewPanes")]
    private static string ViewPanes(GameObject target)
    {
        Player p = Player.m_localPlayer;
        Renderer glass = Glass(target);
        if (p == null || glass == null)
        {
            ModLog.Verbose("ExtensionFireTestHooks.ViewPanes: no player or no panes");
            return "no player or no panes";
        }

        Vector3 centre = glass.bounds.center, front = Front(target, centre);
        if (!TestCamera.Place(centre + front * CameraDistance + Vector3.up * CameraHeight, centre,
                "panes of " + target.name))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ExtensionFireTestHooks.ViewPanes: returns \"no game camera\" because !TestCamera.Place(centre + " +
                        "front * CameraDistance + Vector3.up * CameraHeight, centre, \"panes of \" + target.name) " +
                        "(line 82)");
            }

            return "no game camera";
        }

        if (Visual(p) != null)
        {
            Visual(p).SetActive(false); // only for the picture: viewBack shows the body again
        }

        ModLog.Verbose($"ExtensionFireTestHooks: camera in front of the panes of {target.name} at {centre:0.00}");
        return "in front of " + Utils.GetPrefabName(target);
    }

    /// Gives the camera back to the game and shows the player's body again (after viewPanes). Returns "back" or why
    /// not.
    [TestHook("GunPowdered.viewBack")]
    private static string ViewBack()
    {
        Player p = Player.m_localPlayer;
        if (p != null && Visual(p) != null)
        {
            Visual(p).SetActive(true);
        }

        bool running = TestCamera.GiveBack("viewBack");
        ModLog.Verbose("ExtensionFireTestHooks.ViewBack: game camera running " + running);
        return running ? "back" : "no game camera";
    }

    private static Renderer Glass(GameObject oven)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ExtensionFireTestHooks.Glass(oven={oven})");
        }

        if (oven != null)
        {
            foreach (Renderer r in oven.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.EndsWith("_glass"))
                {
                    return r;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose("ExtensionFireTestHooks.Glass: returns null (line 103)");
        }

        return null;
    }

    // the panes face the side of the oven they sit on (both ovens: the glass is at local +z, a14fire2 logged +0.33 m
    // for the Drying Oven)
    private static Vector3 Front(GameObject oven, Vector3 centre)
    {
        Vector3 local = oven.transform.InverseTransformPoint(centre);
        Vector3 front = oven.transform.TransformDirection(new Vector3(0f, 0f, local.z >= 0f ? 1f : -1f));
        ModLog.Verbose(
            $"ExtensionFireTestHooks.Front({oven.name}): glass at {local:0.000} (local) -> front {front:0.00} (world)");
        return front;
    }

    /// <summary>
    ///     For the screenshot: whether the game camera looks at the panes from their front, so the picture shows the
    ///     fire. Valheim's third-person camera follows the look direction over a few frames and was once behind the
    ///     oven (a14fire1 shot 4: the Drying Oven's back wall, the picture looked idle while the fire burned). Returns
    ///     "camera in front (N deg)" when the camera is on the panes' side within 60 degrees of their facing, else
    ///     "camera behind (N deg)" - pair it with a wait-until before the screenshot.
    /// </summary>
    [TestHook("GunPowdered.cameraOnPanes")]
    private static string CameraOnPanes(GameObject target)
    {
        Renderer glass = Glass(target);
        Camera cam = GameCamera.instance != null ? GameCamera.instance.GetComponent<Camera>() : Camera.main;
        if (glass == null || cam == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    "ExtensionFireTestHooks.CameraOnPanes: returns \"no panes or no camera\" because glass == null " +
                        "|| cam == null (line 126)");
            }

            return "no panes or no camera";
        }

        Vector3 centre = glass.bounds.center, front = Front(target, centre);
        var toCamera = Vector3.ProjectOnPlane(cam.transform.position - centre, Vector3.up);
        float angle = Vector3.Angle(Vector3.ProjectOnPlane(front, Vector3.up), toCamera);
        string answer = (angle <= 60f ? "camera in front (" : "camera behind (") +
                        angle.ToString("0", CultureInfo.InvariantCulture) + " deg)";
        ModLog.Verbose(
            $"ExtensionFireTestHooks: camera at {cam.transform.position:0.00}, panes of {target.name} at " +
                $"{centre:0.00} facing {front:0.00}: {answer}");
        return answer;
    }

    private static double Luma(Color c)
    {
        return RedShare * c.r + GreenShare * c.g + BlueShare * c.b;
    }

    // the mean colour of the middle half of a picture of the panes, taken by a test camera in front of them
    private static Color Panes(GameObject oven)
    {
        Renderer glass = Glass(oven);
        if (glass == null)
        {
            ModLog.Warn("ExtensionFireTestHooks: no panes ('*_glass') on " + (oven != null ? oven.name : "null"));
            return Color.black;
        }

        Vector3 centre = glass.bounds.center;
        Vector3 front = Front(oven, centre);

        var go = new GameObject("gp_test_fire_camera");
        var rt = RenderTexture.GetTemporary(Size, Size, 24);
        var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        RenderTexture before = RenderTexture.active;
        try
        {
            Camera cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = CameraView;
            cam.nearClipPlane = CameraNear;
            cam.farClipPlane = CameraFar;
            cam.transform.position = centre + front * ViewDistance;
            cam.transform.LookAt(centre);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(go);
        }

        float r0 = 0f, g0 = 0f, b0 = 0f;
        int n = 0;
        for (int y = Size / Quarter; y < Size * ThreeQuarters / Quarter; y++)
        {
            for (int x = Size / Quarter; x < Size * ThreeQuarters / Quarter; x++)
            {
                Color c = tex.GetPixel(x, y);
                r0 += c.r;
                g0 += c.g;
                b0 += c.b;
                n++;
            }
        }

        Object.Destroy(tex);
        var mean = new Color(r0 / n, g0 / n, b0 / n);
        ModLog.Verbose(
            $"ExtensionFireTestHooks: panes of {oven.name} rendered from {front:0.0}: mean {mean.r:0.000} / " +
                $"{mean.g:0.000} / {mean.b:0.000}, luma {Luma(mean):0.000}");
        return mean;
    }
}
