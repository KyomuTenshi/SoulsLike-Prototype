using System.Collections;
using UnityEngine;

namespace AshenMenu
{
    public enum Sfx { Move, Confirm, Back, PageTurn, Tick, Stamp, Transition }

    /// <summary>Music + UI sound effects. Volumes follow <see cref="GameSettings"/>.</summary>
    public class MenuAudio : MonoBehaviour
    {
        public static MenuAudio Instance { get; private set; }

        public AudioSource musicSource;
        public AudioSource sfxSource;
        public AudioClip music;
        public AudioClip move, confirm, back, pageTurn, tick, stamp, transition;
        [Range(0f, 1f)] public float musicBaseVolume = 0.55f;
        public float musicFadeIn = 4f;

        float musicFader = 0f;
        float musicSetting = 1f;
        float sfxSetting = 1f;
        Coroutine fadeRoutine;

        void Awake()
        {
            Instance = this;
            GameSettings.Changed += OnSettingsChanged;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= OnSettingsChanged;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            OnSettingsChanged(GameSettings.Current);
            if (musicSource != null && music != null)
            {
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.volume = 0f;
                musicSource.Play();
                FadeMusic(1f, musicFadeIn);
            }
        }

        void OnSettingsChanged(GameSettings s)
        {
            musicSetting = s.musicVolume;
            sfxSetting = s.effectsVolume;
            UpdateMusicVolume();
        }

        void UpdateMusicVolume()
        {
            if (musicSource != null) musicSource.volume = musicBaseVolume * musicSetting * musicFader;
        }

        public void FadeMusic(float to, float duration)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeRoutine(to, duration));
        }

        IEnumerator FadeRoutine(float to, float duration)
        {
            float from = musicFader;
            yield return Tween.Run(duration, k => { musicFader = Mathf.Lerp(from, to, k); UpdateMusicVolume(); }, Tween.EaseInOutSine);
        }

        public static void Play(Sfx sfx, float volume = 1f)
        {
            if (Instance == null || Instance.sfxSource == null) return;
            AudioClip clip = sfx switch
            {
                Sfx.Move => Instance.move,
                Sfx.Confirm => Instance.confirm,
                Sfx.Back => Instance.back,
                Sfx.PageTurn => Instance.pageTurn,
                Sfx.Tick => Instance.tick,
                Sfx.Stamp => Instance.stamp,
                Sfx.Transition => Instance.transition,
                _ => null
            };
            if (clip != null) Instance.sfxSource.PlayOneShot(clip, volume * Instance.sfxSetting);
        }
    }
}
