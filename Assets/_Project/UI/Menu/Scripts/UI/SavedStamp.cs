using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Red seal "記録" pressed onto the page when settings are applied.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SavedStamp : MonoBehaviour
    {
        public Text caption;
        public float holdTime = 1.4f;
        CanvasGroup group;
        Coroutine routine;
        float baseRotation;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            baseRotation = transform.localEulerAngles.z;
        }

        public void Play()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var t = transform;
            float rot = baseRotation + Random.Range(-6f, 6f);
            MenuAudio.Play(Sfx.Stamp);
            yield return Tween.Run(0.16f, k =>
            {
                group.alpha = k;
                float s = Mathf.Lerp(1.35f, 1f, k);
                t.localScale = new Vector3(s, s, 1f);
                t.localEulerAngles = new Vector3(0f, 0f, rot);
            }, Tween.EaseInCubic);
            yield return Tween.Wait(holdTime);
            yield return Tween.Run(0.6f, k => group.alpha = 1f - k, Tween.EaseInOutSine);
            routine = null;
        }
    }
}
