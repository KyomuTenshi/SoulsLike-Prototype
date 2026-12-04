using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Tools/SoulsLike/Setup Seraphim Model — текстуры Серафимы были зашиты в seraphim.fbx и не подключались.
    // Они извлечены в Art/Models/SeraphimTextures; здесь — импорт текстур, материал M_Seraphim (URP Lit)
    // и подмена встроенного материала модели на него.
    public static class SeraphimModelSetup
    {
        const string ModelPath = "Assets/_Project/Art/Models/seraphim.fbx";
        const string Dir = "Assets/_Project/Art/Models/SeraphimTextures/";
        const string MaterialPath = Dir + "M_Seraphim.mat";

        const string CompanionPrefab = "Assets/_Project/Gameplay/Enemies/Prefabs/Companion.prefab";

        // Модель Серафимы на скелете Mixamo → гуманоид, и замена ею манекена в префабе компаньона
        // (Seraphima в сценах — это экземпляр Companion.prefab). Хитбоксы пересобираются по новым костям.
        [MenuItem("Tools/SoulsLike/Apply Seraphim Model To Companion")]
        public static void ApplyToCompanion()
        {
            Setup();
            if (!MakeHumanoid()) return;
            PrinceModelSetup.ApplyModelToPrefab(CompanionPrefab, ModelPath, "Seraphim", -1);
            LimbHitboxBuilder.BuildHitboxes(CompanionPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Seraphim] Модель компаньона заменена на seraphim.fbx");
        }

        static bool MakeHumanoid()
        {
            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.bakeAxisConversion = false;
            mi.humanDescription = new HumanDescription
            {
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.optimizeGameObjects = false;
            mi.SaveAndReimport();
            if (ValidAvatar()) return true;

            mi.humanDescription = MixamoDescription(mi);
            mi.SaveAndReimport();
            if (ValidAvatar()) return true;
            Debug.LogError("[Seraphim] Не удалось собрать гуманоидный аватар для " + ModelPath);
            return false;
        }

        static bool ValidAvatar()
        {
            Avatar a = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            return a != null && a.isValid && a.isHuman;
        }

        static HumanDescription MixamoDescription(ModelImporter mi)
        {
            var map = new Dictionary<string, string>
            {
                {"Hips","Hips"},{"Spine","Spine"},{"Spine1","Chest"},{"Spine2","UpperChest"},{"Neck","Neck"},{"Head","Head"},
                {"LeftShoulder","LeftShoulder"},{"LeftArm","LeftUpperArm"},{"LeftForeArm","LeftLowerArm"},{"LeftHand","LeftHand"},
                {"RightShoulder","RightShoulder"},{"RightArm","RightUpperArm"},{"RightForeArm","RightLowerArm"},{"RightHand","RightHand"},
                {"LeftUpLeg","LeftUpperLeg"},{"LeftLeg","LeftLowerLeg"},{"LeftFoot","LeftFoot"},{"LeftToeBase","LeftToes"},
                {"RightUpLeg","RightUpperLeg"},{"RightLeg","RightLowerLeg"},{"RightFoot","RightFoot"},{"RightToeBase","RightToes"},
            };
            string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
            string[] mix = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
            string[] seg = { "Proximal", "Intermediate", "Distal" };
            foreach (string side in new[] { "Left", "Right" })
                for (int f = 0; f < 5; f++)
                    for (int sg = 0; sg < 3; sg++)
                        map[side + "Hand" + mix[f] + (sg + 1)] = side + " " + fingers[f] + " " + seg[sg];

            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone>();
            foreach (Transform t in src.GetComponentsInChildren<Transform>(true))
            {
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
                if (map.TryGetValue(t.name.Replace("mixamorig:", ""), out string hn))
                {
                    var hb = new HumanBone { boneName = t.name, humanName = hn };
                    hb.limit.useDefaultValues = true;
                    human.Add(hb);
                }
            }
            HumanDescription d = mi.humanDescription;
            d.human = human.ToArray();
            d.skeleton = skeleton.ToArray();
            return d;
        }

        [MenuItem("Tools/SoulsLike/Setup Seraphim Model")]
        public static void Setup()
        {
            Texture(Dir + "Seraphim_BaseColor.png", true);
            Texture(Dir + "Seraphim_MetallicSmoothness.png", false);
            Texture(Dir + "Seraphim_Metallic.png", false);
            Texture(Dir + "Seraphim_Roughness.png", false);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Seraphim_BaseColor.png"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Seraphim_MetallicSmoothness.png"));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);              // множитель альфы карты (гладкость = 1 − шероховатость)
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            // Волосы и подол — тонкие поверхности: видны с обеих сторон
            mat.SetFloat("_Cull", 0f);
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var kv in mi.GetExternalObjectMap())
                if (kv.Key.type == typeof(Material))
                    mi.RemoveRemap(kv.Key);
            // У модели один материал — «seraphim»; на всякий случай подменяем все материалы, что есть в файле
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (o is Material m)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mat);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "seraphim"), mat);
            mi.SaveAndReimport();

            Debug.Log("[Seraphim] Материал M_Seraphim подключён к seraphim.fbx");
        }

        // Снимки модели в Temp/SeraphimPreview_*.png (спереди и сзади), чтобы проверить материал без окна сцены
        [MenuItem("Tools/SoulsLike/Debug/Render Seraphim Preview")]
        public static void RenderPreview()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var pru = new PreviewRenderUtility();
            try
            {
                GameObject go = (GameObject)Object.Instantiate(prefab);
                pru.AddSingleGO(go);
                Bounds b = new Bounds(go.transform.position, Vector3.zero);
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                float h = Mathf.Max(b.size.y, 0.5f);
                pru.camera.fieldOfView = 28f; pru.camera.nearClipPlane = 0.01f; pru.camera.farClipPlane = h * 20f;
                pru.camera.clearFlags = CameraClearFlags.SolidColor; pru.camera.backgroundColor = new Color(0.55f, 0.6f, 0.66f);
                pru.lights[0].intensity = 1.3f; pru.lights[0].transform.rotation = Quaternion.Euler(35f, -30f, 0f);
                pru.lights[1].intensity = 0.6f;
                pru.ambientColor = new Color(0.4f, 0.4f, 0.42f);
                float dist = h * 2.3f;
                foreach (var (name, dir) in new[] { ("front", new Vector3(0.35f, 0.15f, 1f)), ("back", new Vector3(-0.35f, 0.15f, -1f)), ("face", new Vector3(0.2f, 0.05f, 1f)) })
                {
                    bool face = name == "face";
                    Vector3 target = face ? new Vector3(b.center.x, b.max.y - h * 0.1f, b.center.z) : b.center;
                    pru.BeginStaticPreview(new Rect(0, 0, 900, 900));
                    pru.camera.transform.position = target + dir.normalized * (face ? h * 0.7f : dist);
                    pru.camera.transform.LookAt(target);
                    pru.camera.Render();
                    Texture2D tex = pru.EndStaticPreview();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Temp/SeraphimPreview_" + name + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                Debug.Log($"[Seraphim] Превью сохранено, размер модели {b.size}");
            }
            finally { pru.Cleanup(); }
        }

        static void Texture(string path, bool srgb)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.maxTextureSize = 2048;
            if (!srgb) ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.SaveAndReimport();
        }
    }
}
