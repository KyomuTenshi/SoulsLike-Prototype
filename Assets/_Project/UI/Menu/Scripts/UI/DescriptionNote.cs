using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Taped paper note that explains the highlighted option; text cross-fades when it changes.</summary>
    public class DescriptionNote : MonoBehaviour
    {
        public Text text;
        public float fadeTime = 0.18f;
        Coroutine routine;
        string pending;

        public void SetText(string value, bool instant = false)
        {
            value ??= string.Empty;
            if (text == null || text.text == value && pending == null) return;
            pending = value;
            if (instant || !gameObject.activeInHierarchy)
            {
                if (routine != null) { StopCoroutine(routine); routine = null; }
                text.text = value; SetAlpha(1f); pending = null; return;
            }
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Swap());
        }

        IEnumerator Swap()
        {
            float a0 = text.color.a;
            yield return Tween.Run(fadeTime * a0, k => SetAlpha(Mathf.Lerp(a0, 0f, k)), Tween.EaseInOutSine);
            text.text = pending ?? string.Empty;
            pending = null;
            yield return Tween.Run(fadeTime, SetAlpha, Tween.EaseInOutSine);
            routine = null;
        }

        void SetAlpha(float a)
        {
            var c = text.color; c.a = a; text.color = c;
        }
    }
}
