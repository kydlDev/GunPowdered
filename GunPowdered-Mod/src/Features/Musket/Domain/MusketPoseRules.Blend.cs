// MusketPoseRules.Blend.cs - Mixing two musket poses into one (class split: no class over 500 lines)

namespace GunPowdered.Features.Musket.Domain;

internal static partial class MusketPoseRules
{
    private static void Blend(float[] a, float[] b, float w, float[] into)
    {
        if (RuleLog.Take("MusketPoseRules.Blend", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.Blend", RuleLog.StatusSeconds,
                $"MusketPoseRules.Blend(a={RuleLog.Shown(a)}, b={RuleLog.Shown(b)}, w={RuleLog.Shown(w)}, " +
                $"into={RuleLog.Shown(into)})");
        }

        for (int i = 0; i < MusketPoses.Count; i++)
        {
            into[i] = a[i] + (b[i] - a[i]) * w;
        }
    }

    private static void BlendOnto(float[] target, float w, float[] into)
    {
        if (RuleLog.Take("MusketPoseRules.BlendOnto", RuleLog.StatusSeconds))
        {
            RuleLog.Every("MusketPoseRules.BlendOnto", RuleLog.StatusSeconds,
                $"MusketPoseRules.BlendOnto(target={RuleLog.Shown(target)}, w={RuleLog.Shown(w)}, " +
                $"into={RuleLog.Shown(into)})");
        }

        for (int i = 0; i < MusketPoses.Count; i++)
        {
            into[i] += (target[i] - into[i]) * w;
        }
    }
}
