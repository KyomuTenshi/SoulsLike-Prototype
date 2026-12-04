using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Imported FBX models: double-sided materials with correct PBR maps.
    // Tools ▸ SoulsLike ▸ Make Model Double-Sided
    //  1) extracts the textures and materials embedded in the FBX into Assets/_Project/Art/Models/<model>/
    //     (embedded materials cannot be edited in Unity);
    //  2) imports the textures as 3D textures: mipmaps, repeat wrap, normal maps as Normal Map,
    //     data maps (roughness / metallic) as linear — not as UI sprites;
    //  3) URP Lit has no roughness slot: for every material it packs <name>_Metallic (R) and 1 - <name>_Roughness (A)
    //     into <name>_MetallicSmoothness.png and assigns it, so each surface gets the smoothness its maps intend
    //     instead of a flat 0.5;
    //  4) turns on normal maps and emission, and sets Render Face: Both.
    // Works on the selected model (in Project or an instance in the scene); with nothing selected — zamok.fbx.
    // Safe to run again.
    public static class DoubleSidedModelTool
    {
        const string DefaultModel = "Assets/_Project/Scenes/zamok.fbx";
        public const string ModelsRoot = "Assets/_Project/Art/Models";

        // Множитель гладкости поверх карты: в Unity гладкие поверхности сильнее отражают небо,
        // чем в 3D-редакторе, — с 1.0 камень стен (гладкость по карте ~0.4) в тени выглядел голубым.
        const float SmoothnessScale = 0.5f;

        [MenuItem("Tools/SoulsLike/Make Model Double-Sided")]
        static void Run()
        {
            List<string> models = SelectedModels();
            if (models.Count == 0)
                models.Add(DefaultModel);

            foreach (string path in models)
                Process(path);

            AssetDatabase.SaveAssets();
        }

        static List<string> SelectedModels()
        {
            var result = new List<string>();
            foreach (Object obj in Selection.objects)
            {
                Object source = obj;
                if (obj is GameObject go && !EditorUtility.IsPersistent(go))
                    source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
                if (source == null)
                    continue;

                string path = AssetDatabase.GetAssetPath(source);
                if (!string.IsNullOrEmpty(path) && AssetImporter.GetAtPath(path) is ModelImporter && !result.Contains(path))
                    result.Add(path);
            }
            return result;
        }

        static void Process(string modelPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("[DoubleSided] Not a model: " + modelPath);
                return;
            }

            string modelName = Path.GetFileNameWithoutExtension(modelPath);
            string root = EnsureFolder(ModelsRoot + "/" + modelName);
            string texturesDir = EnsureFolder(root + "/Textures");
            string materialsDir = EnsureFolder(root + "/Materials");

            // 1. Embedded textures -> files
            if (importer.ExtractTextures(texturesDir))
                AssetDatabase.Refresh();

            // 2. Texture import settings for a 3D model (also repairs textures that were imported as sprites)
            ConfigureTextures(texturesDir);

            // 3. Embedded materials -> .mat files
            int extracted = 0;
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (!(sub is Material embedded))
                    continue;
                string matPath = AssetDatabase.GenerateUniqueAssetPath($"{materialsDir}/{Safe(embedded.name)}.mat");
                string error = AssetDatabase.ExtractAsset(embedded, matPath);
                if (string.IsNullOrEmpty(error))
                    extracted++;
                else
                    Debug.LogWarning($"[DoubleSided] {embedded.name}: {error}");
            }
            if (extracted > 0)
            {
                AssetDatabase.WriteImportSettingsIfDirty(modelPath);
                AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
                importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            }

            // 4. Every material of the model: PBR maps, keywords, double-sided
            var report = new List<string>();
            foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> pair in importer.GetExternalObjectMap())
            {
                if (!(pair.Value is Material material))
                    continue;
                string details = SetupPbr(material, texturesDir);
                if (MakeDoubleSided(material))
                    report.Add(material.name + details);
            }

            Debug.Log(report.Count > 0
                ? $"[DoubleSided] {modelName}: {report.Count} materials — {string.Join("; ", report)}"
                : $"[DoubleSided] {modelName}: no materials found");
        }

        // ---------- Textures ----------

        static void ConfigureTextures(string texturesDir)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texturesDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null)
                    continue;

                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                bool normal = file.EndsWith("_normal");
                bool data = file.EndsWith("_roughness") || file.EndsWith("_metallic") || file.EndsWith("_metallicsmoothness")
                            || file.EndsWith("_alpha") || file.EndsWith("_ao") || file.EndsWith("_height");

                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool srgb = !normal && !data;
                if (ti.textureType == type && ti.sRGBTexture == srgb && ti.mipmapEnabled && ti.wrapMode == TextureWrapMode.Repeat
                    && ti.filterMode == FilterMode.Trilinear && ti.isReadable == false)
                    continue;

                ti.textureType = type;
                ti.sRGBTexture = srgb;
                ti.alphaIsTransparency = false;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 4;
                ti.isReadable = false;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
        }

        // URP Lit: _MetallicGlossMap = metallic in R, smoothness in A (we pack it from the Roughness map)
        static Texture2D PackMetallicSmoothness(string texturesDir, string baseName)
        {
            string roughPath = FindTexture(texturesDir, baseName + "_Roughness");
            if (roughPath == null)
                return null;
            string metalPath = FindTexture(texturesDir, baseName + "_Metallic");
            string outPath = $"{texturesDir}/{baseName}_MetallicSmoothness.png";

            // Re-pack only if the sources are newer than the packed map
            if (File.Exists(outPath) && File.GetLastWriteTimeUtc(outPath) >= File.GetLastWriteTimeUtc(roughPath)
                && (metalPath == null || File.GetLastWriteTimeUtc(outPath) >= File.GetLastWriteTimeUtc(metalPath)))
                return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);

            Texture2D rough = LoadRaw(roughPath);
            Texture2D metal = metalPath != null ? LoadRaw(metalPath) : null;
            int w = rough.width, h = rough.height;
            Color32[] r = rough.GetPixels32();
            var packed = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                byte m = 0;
                if (metal != null)
                    m = (byte)Mathf.RoundToInt(metal.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r * 255f);
                byte smooth = (byte)(255 - r[i].r);
                px[i] = new Color32(m, m, m, smooth);
            }
            packed.SetPixels32(px);
            packed.Apply();
            File.WriteAllBytes(outPath, packed.EncodeToPNG());
            Object.DestroyImmediate(packed);
            Object.DestroyImmediate(rough);
            if (metal != null)
                Object.DestroyImmediate(metal);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextures(texturesDir);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        // Pixel values exactly as stored in the file (no import settings involved)
        static Texture2D LoadRaw(string assetPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            tex.LoadImage(File.ReadAllBytes(assetPath));
            return tex;
        }

        static string FindTexture(string dir, string name)
        {
            foreach (string ext in new[] { ".png", ".tga", ".jpg", ".jpeg", ".tif", ".tiff", ".psd" })
            {
                string p = $"{dir}/{name}{ext}";
                if (File.Exists(p))
                    return p;
            }
            // case-insensitive fallback (e.g. "ceiling" vs "Ceiling")
            foreach (string guid in AssetDatabase.FindAssets(name, new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileNameWithoutExtension(p), name, System.StringComparison.OrdinalIgnoreCase))
                    return p;
            }
            return null;
        }

        // ---------- Materials ----------

        static string SetupPbr(Material material, string texturesDir)
        {
            // "Walls.002" uses the same textures as "Walls"
            string baseName = material.name.Split('.')[0];
            var notes = new List<string>();

            Texture2D metallicSmoothness = PackMetallicSmoothness(texturesDir, baseName);
            if (metallicSmoothness != null && material.HasProperty("_MetallicGlossMap"))
            {
                material.SetTexture("_MetallicGlossMap", metallicSmoothness);
                material.SetFloat("_WorkflowMode", 1f);              // metallic
                material.SetFloat("_SmoothnessTextureChannel", 0f);  // smoothness from the map's alpha
                material.SetFloat("_Smoothness", SmoothnessScale);   // multiplier over the map (see SmoothnessScale)
                material.SetFloat("_Metallic", 1f);                  // ignored when the map is set
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                notes.Add("roughness map");
            }
            else if (material.HasProperty("_Smoothness"))
            {
                // No roughness map: a matte default is safer than URP's 0.5
                material.SetFloat("_Smoothness", 0.2f);
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (material.HasProperty("_BumpMap"))
            {
                Texture bump = material.GetTexture("_BumpMap");
                if (bump == null)
                {
                    string p = FindTexture(texturesDir, baseName + "_Normal");
                    if (p != null)
                        material.SetTexture("_BumpMap", bump = AssetDatabase.LoadAssetAtPath<Texture2D>(p));
                }
                if (bump != null)
                {
                    material.SetFloat("_BumpScale", 1f);
                    material.EnableKeyword("_NORMALMAP");
                    notes.Add("normal");
                }
            }

            if (material.HasProperty("_EmissionMap"))
            {
                Texture emission = material.GetTexture("_EmissionMap");
                if (emission == null)
                {
                    string p = FindTexture(texturesDir, baseName + "_Emission");
                    if (p != null)
                        material.SetTexture("_EmissionMap", emission = AssetDatabase.LoadAssetAtPath<Texture2D>(p));
                }
                if (emission != null)
                {
                    material.SetColor("_EmissionColor", Color.white);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    notes.Add("emission");
                }
            }

            EditorUtility.SetDirty(material);
            return notes.Count > 0 ? " (" + string.Join(", ", notes) + ")" : "";
        }

        static bool MakeDoubleSided(Material material)
        {
            // URP Lit / Simple Lit / Unlit and Shader Graph with override: Render Face lives in _Cull (0 = Both)
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            else if (material.HasProperty("_CullMode"))
                material.SetFloat("_CullMode", 0f);
            else
            {
                Debug.LogWarning($"[DoubleSided] Material {material.name} (shader {material.shader.name}) has no face setting. " +
                                 "Switch it to Universal Render Pipeline/Lit and run again.");
                return false;
            }

            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
            return true;
        }

        static string EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return path;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            return path;
        }

        static string Safe(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return string.IsNullOrEmpty(name) ? "Material" : name;
        }
    }
}
