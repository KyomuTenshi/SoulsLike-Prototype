using System.Collections;
using UnityEngine;

namespace AshenMenu
{
    /// <summary>A screen or layer that fades (and optionally drifts) in and out. Hidden panels never block the pointer.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenPanel : MonoBehaviour
    {
        public float showDuration = 0.55f;
        public float hideDuration = 0.35f;
        public Vector2 hiddenOffset = new Vector2(0f, -18f);
        public bool startVisible;

        CanvasGroup group;
        RectTransform rect;
        Vector2 home;
        Coroutine routine;
        bool initialised;

        public bool IsVisible { get; private set; }
        public CanvasGroup Group { get { Init(); return group; } }

        void Init()
        {
            if (initialised) return;
            initialised = true;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        void Awake()
        {
            Init();
            if (startVisible) Show(true); else Hide(true);
        }

        public void Show(bool instant = false) => Set(true, instant, 0f);
        public void Hide(bool instant = false) => Set(false, instant, 0f);
        public void ShowDelayed(float delay) => Set(true, false, delay);

        public void Set(bool visible, bool instant, float delay)
        {
            Init();
            IsVisible = visible;
            if (routine != null) { StopCoroutine(routine); routine = null; }
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (instant || !gameObject.activeInHierarchy)
            {
                group.alpha = visible ? 1f : 0f;
                rect.anchoredPosition = visible ? home : home + hiddenOffset;
                return;
            }
            routine = StartCoroutine(Animate(visible, delay));
        }

        IEnumerator Animate(bool visible, float delay)
        {
            float fromA = group.alpha;
            Vector2 fromP = rect.anchoredPosition;
            float toA = visible ? 1f : 0f;
            Vector2 toP = visible ? home : home + hiddenOffset;
            if (visible && fromA <= 0.001f) fromP = home + hiddenOffset;
            float duration = visible ? showDuration : hideDuration;
            yield return Tween.Run(duration, k =>
            {
                group.alpha = Mathf.Lerp(fromA, toA, k);
                rect.anchoredPosition = Vector2.LerpUnclamped(fromP, toP, k);
            }, visible ? (System.Func<float, float>)Tween.EaseOutCubic : Tween.EaseInOutSine, delay);
            routine = null;
        }
    }
}
