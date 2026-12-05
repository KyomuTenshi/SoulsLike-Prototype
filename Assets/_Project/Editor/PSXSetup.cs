using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SG {
    // Tools/SoulsLike/Setup PSX Look — материал M_PSX_Retro и полноэкранный проход «PSX Retro» во всех рендерерах URP проекта.
    // Сила эффекта — в материале (Art/Materials/M_PSX_Retro): Strength, Pixel Height, Color Steps, Dither.
    // Выключить: снять галочку у прохода «PSX Retro» в Settings/PC_Renderer (или Strength = 0).
    public static class PSXSetup
    {
        const string ShaderName = "Hidden/SoulsLike/PSXRetro";
        const string MaterialPath = "Assets/_Project/Art/Materials/M_PSX_Retro.mat";
        const string FeatureName = "PSX Retro";

        [MenuItem("Tools/SoulsLike/Setup PSX Look")]
        public static void Setup()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError("[PSX] Нет шейдера " + ShaderName); return; }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            // Мягко: 540 строк (ровно ×2 на 1080p), 40 оттенков на канал, слабый дизеринг, палитра на 60%
            mat.SetFloat("_PixelHeight", 540f);
            mat.SetFloat("_ColorSteps", 40f);
            mat.SetFloat("_Dither", 0.3f);
            mat.SetFloat("_Strength", 0.6f);
            EditorUtility.SetDirty(mat);

            int added = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                FullScreenPassRendererFeature feature = null;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                    if (f is FullScreenPassRendererFeature fs && f.name == FeatureName) feature = fs;
                if (feature == null)
                {
                    feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                    feature.name = FeatureName;
                    AssetDatabase.AddObjectToAsset(feature, data);
                    data.rendererFeatures.Add(feature);
                    var mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (mapField != null && mapField.GetValue(data) is List<long> map
                        && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId))
                        map.Add(localId);
                    added++;
                }
                feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
                feature.fetchColorBuffer = true;
                feature.requirements = ScriptableRenderPassInput.Color;
                feature.passMaterial = mat;
                feature.passIndex = 0;
                feature.SetActive(true);
                data.SetDirty();
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[PSX] Готово: проход «{FeatureName}» ({added} новых), материал {MaterialPath}");
        }
    }
}
