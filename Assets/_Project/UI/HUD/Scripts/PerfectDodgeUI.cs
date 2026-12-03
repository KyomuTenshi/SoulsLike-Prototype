using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Нет в оригинале: вспышка точного уклонения (NieR) — светлая виньетка по краям экрана и надпись,
    // пока идёт замедление. Звук — UI_Transition из меню EIDOLON.
    public class PerfectDodgeUI : MonoBehaviour
    {
        public CanvasGroup group;
        public Text label;
        public AudioSource audioSource;
        public AudioClip sound;
        public float fadeIn = 0.06f;
        public float hold = 0.8f;
        public float fadeOut = 0.5f;

        Coroutine routine;

        void OnEnable()
        {
            PlayerCombatManager.PerfectDodgeTriggered += OnPerfectDodge;
            if (group != null)
                group.alpha = 0;
        }

        void OnDisable()
        {
            PlayerCombatManager.PerfectDodgeTriggered -= OnPerfectDodge;
        }

        void OnPerfectDodge(PlayerCombatManager player)
        {
            if (audioSource != null && sound != null)
                audioSource.PlayOneShot(sound);

            if (routine != null)
                StopCoroutine(routine);
            routine = StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            for (float t = 0; t < fadeIn; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / fadeIn;
                yield return null;
            }

            group.alpha = 1;
            yield return new WaitForSecondsRealtime(hold);

            for (float t = 0; t < fadeOut; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - t / fadeOut;
                yield return null;
            }

            group.alpha = 0;
            routine = null;
        }
    }
}
