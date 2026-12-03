using System;
using System.Collections;
using UnityEngine;

namespace AshenMenu
{
    /// <summary>Small coroutine tween helpers. Everything runs on unscaled time so menus work while paused.</summary>
    public static class Tween
    {
        public static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
        public static float EaseInOutSine(float t) { t = Mathf.Clamp01(t); return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f; }
        public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }

        public static IEnumerator Run(float duration, Action<float> step, Func<float, float> ease = null, float delay = 0f)
        {
            if (delay > 0f)
            {
                float d = 0f;
                while (d < delay) { d += Time.unscaledDeltaTime; yield return null; }
            }
            ease ??= EaseOutCubic;
            if (duration <= 0f) { step(1f); yield break; }
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                step(ease(t / duration));
                yield return null;
            }
            step(1f);
        }

        public static IEnumerator Fade(CanvasGroup group, float to, float duration, float delay = 0f, Func<float, float> ease = null)
        {
            if (group == null) yield break;
            float from = group.alpha;
            yield return Run(duration, k => group.alpha = Mathf.Lerp(from, to, k), ease ?? EaseInOutSine, delay);
        }

        public static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
