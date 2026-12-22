using System;
using System.Collections;
using UnityEngine;

namespace Luo2.Core
{
    /// <summary>
    /// Standard easing & unscaled-by-default tween helper per Unity craft-game-floors (game-feel.md).
    /// </summary>
    public static class Ease
    {
        /// <summary>Spindle trail profile: narrow head, wide middle, pointed tail (HANDOFF wind-blade fix).</summary>
        public static AnimationCurve SpindleTrailCurve(float maxWidth)
        {
            return new AnimationCurve(
                new Keyframe(0f, maxWidth * 0.22f),
                new Keyframe(0.30f, maxWidth),
                new Keyframe(0.65f, maxWidth * 0.55f),
                new Keyframe(1f, 0f));
        }

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t == 0f || t == 1f) return t;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            float dur = Mathf.Max(0.01f, duration);
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / dur)
            {
                apply(ease != null ? ease(t) : t);
                yield return null;
            }
            apply(1f);
        }
    }
}
