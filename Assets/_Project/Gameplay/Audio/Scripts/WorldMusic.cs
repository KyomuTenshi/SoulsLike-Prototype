using System.Collections;
using AshenMenu;
using UnityEngine;

namespace SG {
    // Музыка локации: спокойная тема и тема боя с боссом, плавный переход между ними.
    // Громкость — из настроек (Громкость музыки), общая громкость действует через AudioListener.
    public class WorldMusic : MonoBehaviour
    {
        public static WorldMusic Instance { get; private set; }

        public AudioClip explorationMusic;
        public AudioClip bossMusic;
        [Range(0f, 1f)] public float baseVolume = 0.5f;
        public float crossFade = 2.5f;

        AudioSource[] sources;
        int active;
        float fader = 1f;
        Coroutine fadeRoutine;

        void Awake()
        {
            Instance = this;
            sources = new[] { CreateSource(), CreateSource() };
            GameSettings.Changed += OnSettingsChanged;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= OnSettingsChanged;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            PlayExploration();
        }

        AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        void OnSettingsChanged(GameSettings settings) => ApplyVolume();

        float Target => baseVolume * GameSettings.Current.musicVolume * fader;

        void ApplyVolume()
        {
            if (sources != null && sources[active] != null && sources[active].isPlaying)
                sources[active].volume = Target;
        }

        public void PlayExploration() => Play(explorationMusic);
        public void PlayBoss() => Play(bossMusic);

        // Музыка затихает (смерть игрока)
        public void FadeOut(float duration = 1.5f)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeAll(duration));
        }

        void Play(AudioClip clip)
        {
            if (clip == null || sources[active].clip == clip && sources[active].isPlaying)
                return;

            fader = 1f;
            int next = 1 - active;
            sources[next].clip = clip;
            sources[next].volume = 0f;
            sources[next].Play();

            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Cross(sources[active], sources[next]));
            active = next;
        }

        IEnumerator Cross(AudioSource from, AudioSource to)
        {
            float startFrom = from.volume;
            for (float t = 0f; t < crossFade; t += Time.unscaledDeltaTime)
            {
                float k = t / crossFade;
                from.volume = Mathf.Lerp(startFrom, 0f, k);
                to.volume = Mathf.Lerp(0f, Target, k);
                yield return null;
            }
            from.Stop();
            to.volume = Target;
        }

        IEnumerator FadeAll(float duration)
        {
            float start = fader;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                fader = Mathf.Lerp(start, 0f, t / duration);
                ApplyVolume();
                yield return null;
            }
            fader = 0f;
            ApplyVolume();
        }
    }
}
