using System.IO;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Этажи замка (по планам «First floor» и «Second floor», снаружи — по гравюре: башня, скатные крыши, башенки): модели FirstFloor.obj и SecondFloor.obj собраны скриптом из планов,
    // у обеих общая точка отсчёта — второй этаж встаёт точно на первый при одинаковой позиции.
    // Tools ▸ SoulsLike ▸ Setup Castle Floors
    //  1) текстуры камня и досок — как 3D-текстуры (мип-мапы, повтор, карты нормалей);
    //  2) материалы URP Lit M_FirstFloor_Stone / M_FirstFloor_Wood / M_Castle_Roof (общие для обоих этажей), двусторонние;
    //  3) модели: материалы подключены, коллайдеры по геометрии включены;
    //  4) префабы FirstFloor.prefab, SecondFloor.prefab и CastleHouse.prefab (оба этажа вместе) на слое Environment, статичные;
    //  5) обстановка (CastleInteriorBuilder): мебель и свет из пропсов zamok.fbx, вложена в CastleHouse.
    //  Окна: деревянные рамы с переплётом и стекло M_Castle_Glass.
    // Повторный запуск безопасен.
    public static class FirstFloorSetup
    {
        const string Root = "Assets/_Project/Art/Models/FirstFloor";
        const string ModelPath = Root + "/FirstFloor.obj";
        const string TexturesDir = Root + "/Textures";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabPath = Root + "/FirstFloor.prefab";
        const string Root2 = "Assets/_Project/Art/Models/SecondFloor";
        const string Model2Path = Root2 + "/SecondFloor.obj";
        const string Prefab2Path = Root2 + "/SecondFloor.prefab";
        const string HousePrefabPath = "Assets/_Project/Art/Models/CastleHouse.prefab";
        const int EnvironmentLayer = 3;

        [MenuItem("Tools/SoulsLike/Setup Castle Floors")]
        public static void Setup()
        {
            // 1. Текстуры
            ConfigureTexture(TexturesDir + "/T_Castle_Stone_BaseColor.png", false);
            ConfigureTexture(TexturesDir + "/T_Castle_Stone_Normal.png", true);
            ConfigureTexture(TexturesDir + "/T_Castle_Wood_BaseColor.png", false);
            ConfigureTexture(TexturesDir + "/T_Castle_Wood_Normal.png", true);
            ConfigureTexture(TexturesDir + "/T_Castle_Roof_BaseColor.png", false);
            ConfigureTexture(TexturesDir + "/T_Castle_Roof_Normal.png", true);

            // 2. Материалы
            if (!AssetDatabase.IsValidFolder(MaterialsDir))
                AssetDatabase.CreateFolder(Root, "Materials");
            Material stone = MakeMaterial("M_FirstFloor_Stone", "T_Castle_Stone", 0.12f);
            Material wood = MakeMaterial("M_FirstFloor_Wood", "T_Castle_Wood", 0.22f);
            Material roof = MakeMaterial("M_Castle_Roof", "T_Castle_Roof", 0.3f);      // сланцевая черепица
            Material glass = MakeGlass();

            // 3–4. Модели и префабы
            GameObject first = SetupModel(ModelPath, PrefabPath, "First Floor", stone, wood, roof, glass);
            GameObject second = SetupModel(Model2Path, Prefab2Path, "Second Floor", stone, wood, roof, glass);

            // Оба этажа одним префабом: вложенные префабы, правки в FirstFloor/SecondFloor подхватываются сами
            if (first != null && second != null)
            {
                GameObject house = new GameObject("Castle House");
                house.layer = EnvironmentLayer;
                PrefabUtility.InstantiatePrefab(first, house.transform);
                PrefabUtility.InstantiatePrefab(second, house.transform);
                PrefabUtility.SaveAsPrefabAsset(house, HousePrefabPath);
                Object.DestroyImmediate(house);
            }

            AssetDatabase.SaveAssets();
            CastleInteriorBuilder.Build();      // мебель, свет и декор — в тот же CastleHouse
            Debug.Log("[CastleFloors] Готово: " + HousePrefabPath + " (или этажи по отдельности — FirstFloor.prefab и SecondFloor.prefab в одной позиции). " +
                      "Перепеките NavMesh, чтобы враги и Серафима ходили по этажам.");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(first != null && second != null ? HousePrefabPath : PrefabPath);
        }

        static GameObject SetupModel(string modelPath, string prefabPath, string name, Material stone, Material wood, Material roof, Material glass)
        {
            ModelImporter model = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (model == null)
            {
                Debug.LogError("[CastleFloors] Нет модели " + modelPath);
                return null;
            }

            // Свои материалы вместо тех, что описаны в .mtl, и коллайдеры по геометрии
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "FirstFloor_Stone"), stone);
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "FirstFloor_Wood"), wood);
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Castle_Roof"), roof);
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Castle_Glass"), glass);
            model.addCollider = true;
            model.importNormals = ModelImporterNormals.Import;
            model.SaveAndReimport();

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = name;
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = EnvironmentLayer;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        // Оконное стекло: прозрачный URP Lit, почти зеркальный, видно с обеих сторон.
        static Material MakeGlass()
        {
            string path = MaterialsDir + "/M_Castle_Glass.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Castle_Glass" };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(0.62f, 0.72f, 0.78f, 0.22f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.92f);
            m.SetFloat("_Surface", 1f);                 // Transparent
            m.SetFloat("_Blend", 0f);                   // Alpha
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ConfigureTexture(string path, bool normal)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("[CastleFloors] Нет текстуры " + path);
                return;
            }
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.alphaIsTransparency = false;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }

        static Material MakeMaterial(string name, string texture, float smoothness)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(lit) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }

            Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{texture}_BaseColor.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{texture}_Normal.png");
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", Color.white);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_WorkflowMode", 1f);
            // Двусторонние: камера от третьего лица иногда заходит в стену или в перекрытие —
            // тогда видна изнанка грани, а не дыра насквозь.
            m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
