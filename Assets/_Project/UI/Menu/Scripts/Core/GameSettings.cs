using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenMenu
{
    /// <summary>All persistent options. Values are edited on a working copy and committed with Apply.</summary>
    [Serializable]
    public class GameSettings
    {
        const string Prefix = "ashen.settings.";

        // Graphics
        public float brightness = 1f;      // 0.5 .. 1.5
        public int resolutionIndex = -1;   // index into AvailableResolutions, -1 = current
        public bool fullscreen = true;
        public int qualityIndex = -1;      // -1 = current
        public bool vSync = true;
        public int shadowQuality = 3;      // 0 выкл .. 3 высокие
        public int antiAliasing = 1;       // 0 выкл, 1 FXAA, 2 SMAA
        public float renderScale = 1f;     // 0.5 .. 1
        public int textureQuality = 0;     // 0 полное, 1 половина, 2 четверть
        public int fpsLimit = 1;           // индекс GraphicsApplier.FpsOptions (60)
        public int grassQuality = 2;       // 0 .. 2
        // Audio (0..1)
        public float masterVolume = 0.8f;
        public float musicVolume = 0.7f;
        public float effectsVolume = 0.8f;
        // Gameplay
        public int sensitivity = 4;        // 1 .. 10
        public bool invertY = false;
        public int language = 0;           // Language

        public static GameSettings Current { get; private set; } = new GameSettings();
        public static event Action<GameSettings> Changed;

        static List<Resolution> resolutions;
        public static IReadOnlyList<Resolution> AvailableResolutions
        {
            get
            {
                if (resolutions == null)
                {
                    resolutions = new List<Resolution>();
                    var seen = new HashSet<long>();
                    foreach (var r in Screen.resolutions)
                    {
                        long key = (long)r.width * 100000 + r.height;
                        if (seen.Add(key)) resolutions.Add(r);
                    }
                    if (resolutions.Count == 0)
                        resolutions.Add(new Resolution { width = Screen.width, height = Screen.height });
                }
                return resolutions;
            }
        }

        public GameSettings Clone() => (GameSettings)MemberwiseClone();

        public bool SameAs(GameSettings o) =>
            Mathf.Approximately(brightness, o.brightness) && resolutionIndex == o.resolutionIndex && fullscreen == o.fullscreen &&
            qualityIndex == o.qualityIndex && vSync == o.vSync && Mathf.Approximately(masterVolume, o.masterVolume) &&
            Mathf.Approximately(musicVolume, o.musicVolume) && Mathf.Approximately(effectsVolume, o.effectsVolume) &&
            sensitivity == o.sensitivity && invertY == o.invertY &&
            shadowQuality == o.shadowQuality && antiAliasing == o.antiAliasing && Mathf.Approximately(renderScale, o.renderScale) &&
            textureQuality == o.textureQuality && fpsLimit == o.fpsLimit && grassQuality == o.grassQuality && language == o.language;

        public static GameSettings Defaults()
        {
            var d = new GameSettings();
            d.fullscreen = true;
            d.qualityIndex = QualitySettings.names.Length - 1;
            d.resolutionIndex = NativeResolutionIndex();
            return d;
        }

        public static int NativeResolutionIndex()
        {
            var list = AvailableResolutions;
            int best = list.Count - 1;
            for (int i = 0; i < list.Count; i++)
                if (list[i].width == Screen.currentResolution.width && list[i].height == Screen.currentResolution.height) best = i;
            return best;
        }

        public static void Load()
        {
            var s = Defaults();
            s.brightness = PlayerPrefs.GetFloat(Prefix + "brightness", s.brightness);
            s.resolutionIndex = PlayerPrefs.GetInt(Prefix + "resolution", s.resolutionIndex);
            s.fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", s.fullscreen ? 1 : 0) == 1;
            s.qualityIndex = PlayerPrefs.GetInt(Prefix + "quality", QualitySettings.GetQualityLevel());
            s.vSync = PlayerPrefs.GetInt(Prefix + "vsync", s.vSync ? 1 : 0) == 1;
            s.masterVolume = PlayerPrefs.GetFloat(Prefix + "master", s.masterVolume);
            s.musicVolume = PlayerPrefs.GetFloat(Prefix + "music", s.musicVolume);
            s.effectsVolume = PlayerPrefs.GetFloat(Prefix + "effects", s.effectsVolume);
            s.sensitivity = PlayerPrefs.GetInt(Prefix + "sensitivity", s.sensitivity);
            s.invertY = PlayerPrefs.GetInt(Prefix + "invertY", 0) == 1;
            s.shadowQuality = PlayerPrefs.GetInt(Prefix + "shadows", s.shadowQuality);
            s.antiAliasing = PlayerPrefs.GetInt(Prefix + "aa", s.antiAliasing);
            s.renderScale = PlayerPrefs.GetFloat(Prefix + "renderScale", s.renderScale);
            s.textureQuality = PlayerPrefs.GetInt(Prefix + "textures", s.textureQuality);
            s.fpsLimit = PlayerPrefs.GetInt(Prefix + "fps", s.fpsLimit);
            s.grassQuality = PlayerPrefs.GetInt(Prefix + "grass", s.grassQuality);
            s.language = PlayerPrefs.GetInt(Prefix + "language", s.language);
            s.Sanitize();
            Current = s;
            AudioListener.volume = s.masterVolume; // общая громкость — сразу при запуске, а не только после смены в меню
            GraphicsApplier.Apply(s);
        }

        public void Sanitize()
        {
            brightness = Mathf.Clamp(brightness, 0.5f, 1.5f);
            resolutionIndex = Mathf.Clamp(resolutionIndex, 0, AvailableResolutions.Count - 1);
            qualityIndex = Mathf.Clamp(qualityIndex, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            effectsVolume = Mathf.Clamp01(effectsVolume);
            sensitivity = Mathf.Clamp(sensitivity, 1, 10);
            shadowQuality = Mathf.Clamp(shadowQuality, 0, 3);
            antiAliasing = Mathf.Clamp(antiAliasing, 0, 2);
            renderScale = Mathf.Clamp(Mathf.Round(renderScale * 10f) / 10f, 0.5f, 1f);
            textureQuality = Mathf.Clamp(textureQuality, 0, 2);
            fpsLimit = Mathf.Clamp(fpsLimit, 0, GraphicsApplier.FpsOptions.Length - 1);
            grassQuality = Mathf.Clamp(grassQuality, 0, 2);
            language = Mathf.Clamp(language, 0, 1);
        }

        /// <summary>Makes <paramref name="s"/> the current settings, saves them and applies the display options.</summary>
        public static void Commit(GameSettings s, bool applyDisplay = true)
        {
            s.Sanitize();
            bool languageChanged = Current.language != s.language;
            Current = s.Clone();
            PlayerPrefs.SetFloat(Prefix + "brightness", s.brightness);
            PlayerPrefs.SetInt(Prefix + "resolution", s.resolutionIndex);
            PlayerPrefs.SetInt(Prefix + "fullscreen", s.fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "quality", s.qualityIndex);
            PlayerPrefs.SetInt(Prefix + "vsync", s.vSync ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "master", s.masterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", s.musicVolume);
            PlayerPrefs.SetFloat(Prefix + "effects", s.effectsVolume);
            PlayerPrefs.SetInt(Prefix + "sensitivity", s.sensitivity);
            PlayerPrefs.SetInt(Prefix + "invertY", s.invertY ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "shadows", s.shadowQuality);
            PlayerPrefs.SetInt(Prefix + "aa", s.antiAliasing);
            PlayerPrefs.SetFloat(Prefix + "renderScale", s.renderScale);
            PlayerPrefs.SetInt(Prefix + "textures", s.textureQuality);
            PlayerPrefs.SetInt(Prefix + "fps", s.fpsLimit);
            PlayerPrefs.SetInt(Prefix + "grass", s.grassQuality);
            PlayerPrefs.SetInt(Prefix + "language", s.language);
            PlayerPrefs.Save();
            if (applyDisplay) ApplyDisplay(s);
            Preview(s);
            if (languageChanged) Loc.NotifyChanged();
        }

        /// <summary>Applies the options that can be previewed live (audio, brightness) without saving.</summary>
        public static void Preview(GameSettings s)
        {
            AudioListener.volume = s.masterVolume;
            Changed?.Invoke(s);
        }

        public static void ApplyDisplay(GameSettings s)
        {
            if (QualitySettings.GetQualityLevel() != s.qualityIndex)
                QualitySettings.SetQualityLevel(s.qualityIndex, true);
            QualitySettings.vSyncCount = s.vSync ? 1 : 0;
            GraphicsApplier.Apply(s);
            var r = AvailableResolutions[s.resolutionIndex];
#if !UNITY_EDITOR
            Screen.SetResolution(r.width, r.height, s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
        }

        public static string ResolutionLabel(int index)
        {
            var list = AvailableResolutions;
            if (index < 0 || index >= list.Count) return $"{Screen.width} × {Screen.height}";
            return $"{list[index].width} × {list[index].height}";
        }

        public static string QualityLabel(int index)
        {
            var names = QualitySettings.names;
            return index >= 0 && index < names.Length ? names[index] : "—";
        }
    }
}
