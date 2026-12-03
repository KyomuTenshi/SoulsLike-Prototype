using System.Collections;
using UnityEngine;

namespace SG {
    // Нет в оригинале: всплывающие окна HUD (подсказка взаимодействия, подобранный предмет) появляются
    // как бумажные листки в главном меню EIDOLON — с проявлением, небольшим сдвигом и звуком.
    [RequireComponent(typeof(CanvasGroup))]
    public class HUDPopup : MonoBehaviour
    {
        public float fadeDuration = 0.25f;
        public Vector2 slideFrom = new Vector2(0f, -14f);

        [Header("Sound")]
        public AudioSource audioSource;
        public AudioClip showSound;

        CanvasGroup group;
        RectTransform rect;
        Vector2 restPosition;
        bool initialized;

        void Initialize()
        {
            if (initialized)
                return;

            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            restPosition = rect.anchoredPosition;
            initialized = true;
        }

        void OnEnable()
        {
            Initialize();

            if (audioSource != null && showSound != null)
                audioSource.PlayOneShot(showSound);

            StopAllCoroutines();
            StartCoroutine(Show());
        }

        void OnDisable()
        {
            if (!initialized)
                return;

            rect.anchoredPosition = restPosition;
            group.alpha = 1f;
        }

        IEnumerator Show()
        {
            float time = 0f;

            while (time < fadeDuration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / fadeDuration);
                float eased = 1f - (1f - t) * (1f - t);
                group.alpha = eased;
                rect.anchoredPosition = restPosition + slideFrom * (1f - eased);
                yield return null;
            }

            group.alpha = 1f;
            rect.anchoredPosition = restPosition;
        }
    }
}
