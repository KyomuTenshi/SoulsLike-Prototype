using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AshenMenu
{
    /// <summary>
    /// Применяет настройки графики: тени, сглаживание, масштаб рендера, качество текстур, ограничение кадров, дальность травы.
    /// Меняется копия URP-ассета, созданная при запуске, — сам ассет проекта остаётся нетронутым.
    /// </summary>
    public static class GraphicsApplier
    {
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };
        static UniversalRenderPipelineAsset runtimeAsset;
        static UniversalRenderPipelineAsset sourceAsset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            runtimeAsset = null;
            sourceAsset = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= Restore;
            Application.quitting += Restore;
        }

        // В редакторе после выхода из Play Mode у уровня качества снова исходный ассет
        static void Restore()
        {
            if (sourceAsset != null && QualitySettings.renderPipeline == runtimeAsset)
                QualitySettings.renderPipeline = sourceAsset;
        }

        // Камеры и трава новой сцены получают текущие настройки
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyScene(GameSettings.Current);

        public static void Apply(GameSettings s)
        {
            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(s.textureQuality, 0, 2);
            Application.targetFrameRate = s.vSync ? -1 : FpsOptions[Mathf.Clamp(s.fpsLimit, 0, FpsOptions.Length - 1)];

            UniversalRenderPipelineAsset urp = RuntimeAsset();
            if (urp != null)
            {
                urp.renderScale = Mathf.Clamp(s.renderScale, 0.5f, 1f);
                switch (s.shadowQuality)
                {
                    case 0: urp.shadowDistance = 0f; break;
                    case 1: urp.shadowDistance = 25f; urp.mainLightShadowmapResolution = 1024; urp.shadowCascadeCount = 1; break;
                    case 2: urp.shadowDistance = 40f; urp.mainLightShadowmapResolution = 2048; urp.shadowCascadeCount = 2; break;
                    default: urp.shadowDistance = 60f; urp.mainLightShadowmapResolution = 2048; urp.shadowCascadeCount = 3; break;
                }
            }

            ApplyScene(s);
        }

        static void ApplyScene(GameSettings s)
        {
            AntialiasingMode aa = s.antiAliasing == 1 ? AntialiasingMode.FastApproximateAntialiasing
                : s.antiAliasing == 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            foreach (Camera cam in Camera.allCameras)
            {
                if (cam.TryGetComponent(out UniversalAdditionalCameraData data))
                    data.antialiasing = aa;
            }

            float[] distance = { 40f, 80f, 120f };
            float[] density = { 0.5f, 0.8f, 1f };
            int g = Mathf.Clamp(s.grassQuality, 0, 2);
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                terrain.detailObjectDistance = distance[g];
                terrain.detailObjectDensity = density[g];
            }
        }

        // Копия ассета текущего уровня качества; при смене уровня качества копия пересоздаётся
        static UniversalRenderPipelineAsset RuntimeAsset()
        {
            var current = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (current == null) current = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (current == null) return null;
            if (current == runtimeAsset) return runtimeAsset;

            sourceAsset = current;
            runtimeAsset = Object.Instantiate(sourceAsset);
            runtimeAsset.name = sourceAsset.name + " (Runtime)";
            QualitySettings.renderPipeline = runtimeAsset;
            return runtimeAsset;
        }
    }
}
