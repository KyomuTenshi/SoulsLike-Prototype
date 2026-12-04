using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SG {
    // Tools/SoulsLike/Fix Map — приводит в порядок импортированную карту (map (1).fbx):
    //  - ели и сосны (плоскости с картинкой) — альфа-отсечение и двусторонний рендер, вместо прямоугольников;
    //  - карты нормалей импортируются как Normal Map, у Structural подключены металл и гладкость;
    //  - у руин/обломков без текстур — камень вместо белого пластика, у снега — матовая поверхность;
    //  - в открытой сцене у карты слой Environment и MeshCollider на всём, кроме деревьев (по земле можно ходить);
    //  - лишняя «Main Camera» новой сцены выключается, если в сцене уже есть камера игрока.
    public static class MapFixer
    {
        const string ModelPath = "Assets/_Project/Art/Models/map (1).fbx";
        const string Tex = "Assets/_Project/Art/textures/";
        const string Mat = "Assets/_Project/Art/Materials/";

        static readonly string[] TreeMaterials = { "ель", "Заснеженная одинокая сосна" };
        static readonly string[] TreeTextures = { "ель.png", "Заснеженная одинокая сосна.png" };
        static readonly string[] NormalMaps = { "Structural_Normal 1.png", "object_Normal.png" };

        // Материалы без текстур в FBX: цвет камня/дерева/металла и гладкость
        static readonly Dictionary<string, (Color color, float smooth)> Plain = new Dictionary<string, (Color, float)>
        {
            { "debris_building01", (new Color(0.56f, 0.54f, 0.51f), 0.12f) },
            { "builddest01_ny", (new Color(0.6f, 0.58f, 0.55f), 0.12f) },
            { "london_rubble_001a", (new Color(0.5f, 0.48f, 0.45f), 0.1f) },
            { "debrispile01_ny", (new Color(0.47f, 0.45f, 0.42f), 0.1f) },
            { "cargo01", (new Color(0.42f, 0.3f, 0.22f), 0.25f) },
            { "Props", (new Color(0.38f, 0.33f, 0.28f), 0.2f) },
        };

        [MenuItem("Tools/SoulsLike/Fix Map")]
        public static void Fix()
        {
            FixTextures();
            FixMaterials();
            AssetDatabase.SaveAssets();
            int scene = FixSceneInstances();
            Debug.Log($"[Map] Материалы и текстуры карты исправлены; экземпляров карты в сцене обработано: {scene}.");
        }

        static void FixTextures()
        {
            foreach (string n in NormalMaps)
            {
                if (!(AssetImporter.GetAtPath(Tex + n) is TextureImporter ti)) continue;
                if (ti.textureType == TextureImporterType.NormalMap) continue;
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            foreach (string n in TreeTextures)
            {
                if (!(AssetImporter.GetAtPath(Tex + n) is TextureImporter ti)) continue;
                ti.textureType = TextureImporterType.Default;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;          // без светлой каймы по краю хвои
                ti.mipMapsPreserveCoverage = true;      // вдали деревья не «тают»
                ti.alphaTestReferenceValue = 0.5f;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            string ms = Tex + "Structural_MetallicSmoothness.png";
            if (AssetImporter.GetAtPath(ms) is TextureImporter mi)
            {
                mi.sRGBTexture = false;
                mi.alphaSource = TextureImporterAlphaSource.FromInput;
                mi.SaveAndReimport();
            }
        }

        static void FixMaterials()
        {
            foreach (string n in TreeMaterials)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(Mat + n + ".mat");
                if (m == null) continue;
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.doubleSidedGI = true;
                m.SetFloat("_Smoothness", 0.08f);
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(m);
            }

            Material structural = AssetDatabase.LoadAssetAtPath<Material>(Mat + "Structural.mat");
            Texture2D msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "Structural_MetallicSmoothness.png");
            if (structural != null && msTex != null)
            {
                structural.SetTexture("_MetallicGlossMap", msTex);
                structural.EnableKeyword("_METALLICSPECGLOSSMAP");
                structural.SetFloat("_Smoothness", 1f);            // множитель альфы карты
                structural.SetFloat("_SmoothnessTextureChannel", 0f); // гладкость из альфы карты металла
                structural.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                if (structural.GetTexture("_BumpMap") != null) structural.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(structural);
            }

            Material obj = AssetDatabase.LoadAssetAtPath<Material>(Mat + "object.mat");
            if (obj != null)
            {
                if (obj.GetTexture("_BumpMap") != null) obj.EnableKeyword("_NORMALMAP");
                obj.SetFloat("_Smoothness", 0.3f);
                EditorUtility.SetDirty(obj);
            }

            Material grass = AssetDatabase.LoadAssetAtPath<Material>(Mat + "Grass.mat");
            if (grass != null)
            {
                grass.SetFloat("_Smoothness", 0.12f);   // снег матовый, без пластикового блеска
                EditorUtility.SetDirty(grass);
            }

            foreach (var kv in Plain)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(Mat + kv.Key + ".mat");
                if (m == null || m.GetTexture("_BaseMap") != null) continue; // у материала уже есть текстура — не трогаем
                m.SetColor("_BaseColor", kv.Value.color);
                m.SetFloat("_Smoothness", kv.Value.smooth);
                m.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(m);
            }
        }

        static int FixSceneInstances()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) return 0;
            var treeMats = new HashSet<Material>();
            foreach (string n in TreeMaterials)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(Mat + n + ".mat");
                if (m != null) treeMats.Add(m);
            }

            int count = 0;
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
                    if (PrefabUtility.GetCorrespondingObjectFromOriginalSource(go) != model) continue;
                    FixInstance(go, treeMats);
                    count++;
                }
            }

            // Камера новой сцены мешает камере игрока (два AudioListener, два рендера)
            if (Object.FindAnyObjectByType<CameraHandler>() != null)
            {
                foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                {
                    if (cam.name != "Main Camera" || cam.GetComponentInParent<CameraHandler>() != null) continue;
                    if (cam.transform.parent != null) continue;
                    Undo.RecordObject(cam.gameObject, "Disable extra camera");
                    cam.gameObject.SetActive(false);
                    Debug.Log("[Map] Выключена лишняя Main Camera (в сцене уже есть камера игрока).");
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return count;
        }

        static void FixInstance(GameObject root, HashSet<Material> treeMats)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                Undo.RecordObject(t.gameObject, "Fix map");
                t.gameObject.layer = 3; // Environment: по нему ходят, о него упирается камера
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }

            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Material[] mats = r.sharedMaterials;

                int trees = 0;
                foreach (Material m in mats)
                    if (m != null && treeMats.Contains(m)) trees++;

                Mesh collision;
                if (trees == 0)
                    collision = mf.sharedMesh;
                else if (trees == mats.Length)
                    continue; // только деревья — без коллайдера (иначе камера и игрок спотыкаются о плоскости)
                else
                    collision = CollisionMeshWithout(mf.sharedMesh, mats, treeMats); // земля вместе с деревьями — берём только землю

                if (collision == null) continue;
                MeshCollider mc = r.GetComponent<MeshCollider>();
                if (mc == null) mc = Undo.AddComponent<MeshCollider>(r.gameObject);
                Undo.RecordObject(mc, "Fix map");
                mc.sharedMesh = collision;
            }
        }

        // Меш для коллайдера: только подсетки, у которых материал не дерево. Сохраняется рядом с моделью.
        static Mesh CollisionMeshWithout(Mesh src, Material[] mats, HashSet<Material> skip)
        {
            string dir = "Assets/_Project/Art/Models/MapCollision";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Models", "MapCollision");
            string path = $"{dir}/{src.name}_Collision.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Vector3[] verts = src.vertices;
            var tris = new List<int>();
            for (int i = 0; i < src.subMeshCount; i++)
            {
                Material m = i < mats.Length ? mats[i] : null;
                if (m != null && skip.Contains(m)) continue;
                tris.AddRange(src.GetTriangles(i));
            }
            if (tris.Count == 0) return null;

            var mesh = new Mesh { name = src.name + "_Collision", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            Debug.Log($"[Map] Коллизия для {src.name}: {tris.Count / 3} треугольников без деревьев → {path}");
            return mesh;
        }
    }
}
