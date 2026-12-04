using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SG
{
    // Ландшафт в духе NieR: побережье, кратер «короны» с ареной босса на северо-западе,
    // озеро с островом-руинами, южный скальный хребет, каньон на востоке, река к морю.
    // Строится в открытую сцену в корень "Landscape" (старый корень заменяется).
    public static class LandscapeBuilder
    {
        const string MeshDir = "Assets/_ThirdParty/Meshes/fbx/";
        const string TexDir = "Assets/_ThirdParty/Textures/";
        const string WaterMeshPath = "Assets/_ThirdParty/WaterSystem/Meshes/Showcase/SM_WaterGrid.asset";
        const string WaterMaterialPath = "Assets/_ThirdParty/WaterSystem/Materials/Water/M_Water_LightlyStylized_Plane.mat";
        const string OutDir = "Assets/_Project/Art/Environment";

        const float Size = 512f;
        const float Height = 120f;
        const int HeightRes = 513;
        const int MapRes = 512;
        const float WaterLevel = 14f;
        const int Seed = 7;
        const float UvTile = 4f;

        static readonly Vector2 IslandCenter = new Vector2(0.47f, 0.50f);
        static readonly Vector2 Start = new Vector2(0.47f, 0.40f);
        static readonly Vector2 Crater = new Vector2(0.24f, 0.74f);
        static readonly Vector2 CraterApproach = new Vector2(0.33f, 0.62f);
        static readonly Vector2 Lake = new Vector2(0.52f, 0.70f);
        static readonly Vector2 Ridge = new Vector2(0.46f, 0.17f);
        static readonly Vector2 Canyon = new Vector2(0.79f, 0.40f);
        static readonly Vector2 CausewayA = new Vector2(0.52f, 0.585f);
        static readonly Vector2 CausewayB = new Vector2(0.52f, 0.675f);
        static Vector2 GateDir => (CraterApproach - Crater).normalized;
        static Vector2 Gate => Crater + GateDir * 0.115f;

        static Vector2[][] roads;
        static Vector2[] river;
        static System.Random rng;
        static Terrain terrain;
        static Material ruinMat, pipeMat;
        static bool? zUpFix;
        static readonly Dictionary<Vector3, Mesh> boxCache = new Dictionary<Vector3, Mesh>();

        [MenuItem("Tools/SoulsLike/Build Landscape")]
        public static void Build()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                EditorUtility.DisplayDialog("Build Landscape", "Сначала сохраните сцену — ландшафт строится в открытую сцену.", "OK");
                return;
            }

            rng = new System.Random(Seed);
            zUpFix = null;
            boxCache.Clear();
            roads = new[]
            {
                new[] { Start, new Vector2(0.40f, 0.52f), CraterApproach, Gate, Crater + GateDir * 0.05f },
                new[] { Start, new Vector2(0.50f, 0.52f), CausewayA, CausewayB },
                new[] { Start, new Vector2(0.60f, 0.39f), new Vector2(0.72f, 0.42f) },
            };
            river = new[] { new Vector2(0.59f, 0.69f), new Vector2(0.68f, 0.645f), new Vector2(0.79f, 0.665f), new Vector2(0.90f, 0.72f), new Vector2(1.02f, 0.76f) };

            try
            {
                Progress("Материалы и растения", 0.05f);
                foreach (string d in new[] { "Materials", "Meshes", "Prefabs", "Terrain" })
                    EnsureFolder($"{OutDir}/{d}");
                EnsureUrpTextures();
                var lib = BuildLibrary();

                GameObject old = GameObject.Find("Landscape");
                if (old != null)
                    Object.DestroyImmediate(old);
                var root = new GameObject("Landscape");

                Progress("Рельеф", 0.15f);
                terrain = BuildTerrain(root.transform);
                Progress("Текстуры земли", 0.3f);
                float[,,] alpha = PaintTerrain(terrain.terrainData);
                Progress("Деревья", 0.45f);
                PlaceTrees(terrain.terrainData, lib, alpha);
                Progress("Трава и цветы", 0.55f);
                PlaceDetails(terrain.terrainData, lib, alpha);
                Progress("Камни и руины", 0.65f);
                PlaceRocks(Child(root.transform, "Rocks"), lib);
                BuildRuins(Child(root.transform, "Ruins"));
                BuildWater(Child(root.transform, "Water"));
                BuildBounds(Child(root.transform, "Bounds"));
                BuildMarkers(Child(root.transform, "Markers"), scene);
                BuildAtmosphere(root.transform);

                Progress("NavMesh", 0.8f);
                BakeNavMesh(root, scene);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LandscapeBuilder] Ландшафт построен.");
        }

        // ---------- Материалы, меши, префабы ----------

        class Library
        {
            public GameObject[] trees;     // сосна 1, сосна 2, пень
            public GameObject[] rocks;
            public GameObject[] details;   // пучки травы, высокая трава, цветы, ветка
        }

        static Library BuildLibrary()
        {
            Material bark = Mat("M_Bark", "Tiling/T_TILE_Bark_01_A_BaseColour", "Tiling/T_TILE_Bark_01_A_Normal", false, Color.white);
            Material branches = Mat("M_PineBranches", "Atlas/T_ATLAS_Pine_Branches_01_A_BaseColour", null, true, new Color(0.86f, 0.9f, 0.84f));
            Material grass = Mat("M_Grass", "Atlas/T_ATLAS_Grass_01_A_BaseColour", "Atlas/T_ATLAS_Grass_01_A_Normal", true, new Color(0.9f, 0.92f, 0.85f));
            Material flowers = Mat("M_Flowers", "Atlas/T_ATLAS_Flowers_01_A_BaseColour", null, true, Color.white);
            Material stump = Mat("M_TreeStump", "FOL/T_FOL_TreeStump_01_A_BaseColor", "FOL/T_FOL_TreeStump_01_A_Normal", false, Color.white);
            ruinMat = Mat("M_Ruins", "Tiling/T_TILE_Rock_Cliff_01_A_BaseColour", "Tiling/T_TILE_Rock_Cliff_01_A_Normal", false, new Color(0.86f, 0.85f, 0.8f));
            pipeMat = Mat("M_RustPipe", "Tiling/T_TILE_Rock_Cliff_01_A_BaseColour", "Tiling/T_TILE_Rock_Cliff_01_A_Normal", false, new Color(0.6f, 0.44f, 0.33f));
            pipeMat.SetFloat("_Metallic", 0.35f);

            var lib = new Library();
            // Первой — сосна: по ней определяется, нужен ли поворот осей Z-up → Y-up
            Mesh pine1 = NormalizedMesh("SM_FOL_Pine_Tree_01_A");
            Mesh pine2 = NormalizedMesh("SM_FOL_Pine_Tree_02_A");
            Mesh stumpMesh = NormalizedMesh("SM_FOL_TreeStump_01_A");
            lib.trees = new[]
            {
                Prefab("PF_Pine_01", pine1, PineMaterials(pine1, bark, branches), go => Capsule(go, 0.35f, 6f)),
                Prefab("PF_Pine_02", pine2, PineMaterials(pine2, bark, branches), go => Capsule(go, 0.35f, 6f)),
                Prefab("PF_TreeStump", stumpMesh, new[] { stump }, go => Capsule(go, 0.7f, 0.8f)),
            };

            var rocks = new List<GameObject>();
            for (int i = 1; i <= 4; i++)
            {
                Material rockMat = Mat($"M_Rock_0{i}", $"GLG/T_GLG_Rock_0{i}_A_BaseColour", $"GLG/T_GLG_Rock_0{i}_A_Normal", false, new Color(0.9f, 0.89f, 0.85f));
                Mesh rock = NormalizedMesh($"SM_GLG_Rock_0{i}_A");
                rocks.Add(Prefab($"PF_Rock_0{i}", rock, new[] { rockMat }, go => go.AddComponent<MeshCollider>().sharedMesh = rock));
            }
            lib.rocks = rocks.ToArray();

            lib.details = new[]
            {
                Prefab("PF_Grass_Clump_01", NormalizedMesh("SM_FOL_Grass_Clump_01_A"), new[] { grass }, null),
                Prefab("PF_Grass_Clump_03", NormalizedMesh("SM_FOL_Grass_Clump_03_A"), new[] { grass }, null),
                Prefab("PF_Grass_Tall_01", NormalizedMesh("SM_FOL_Grass_Tall_01_A"), new[] { grass }, null),
                Prefab("PF_Flower_Medium_01", NormalizedMesh("SM_FOL_Flower_Medium_01_A"), new[] { flowers }, null),
                Prefab("PF_Flower_Tall_01", NormalizedMesh("SM_FOL_Flower_Tall_01_A"), new[] { flowers }, null),
                Prefab("PF_Stick_01", NormalizedMesh("SM_FOL_Stick_01_A"), new[] { bark }, null),
            };
            return lib;
        }

        static Texture2D Tex(string name, bool normal, bool cutout)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            string path = TexDir + name + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (cutout && !ti.mipMapsPreserveCoverage)
                {
                    // Листва не «тает» на расстоянии
                    ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true;
                    ti.alphaTestReferenceValue = 0.45f;
                    dirty = true;
                }
                if (dirty)
                    ti.SaveAndReimport();
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
                Debug.LogWarning($"[LandscapeBuilder] Нет текстуры {path}");
            return tex;
        }

        static Material Mat(string name, string baseTex, string normalTex, bool cutout, Color tint)
        {
            string path = $"{OutDir}/Materials/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", Tex(baseTex, false, cutout));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", 0.08f);
            Texture2D normal = Tex(normalTex, true, false);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (cutout)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.45f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
                mat.SetFloat("_Cull", (float)CullMode.Off);
                mat.doubleSidedGI = true;
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Меш из FBX в метрах, Y вверх, основание на нуле
        static Mesh NormalizedMesh(string name)
        {
            string path = MeshDir + name + ".fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter mi && !mi.isReadable)
            {
                mi.isReadable = true;
                mi.SaveAndReimport();
            }
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MeshFilter mf = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogWarning($"[LandscapeBuilder] Нет меша {path}");
                return null;
            }

            Mesh src = mf.sharedMesh;
            Vector3[] verts = src.vertices;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            Bounds b = BoundsOf(verts, m);
            if (zUpFix == null)
                zUpFix = b.size.z > b.size.y * 1.2f;
            if (zUpFix.Value)
                m = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f)) * m;
            b = BoundsOf(verts, m);
            float k = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) > 30f ? 0.01f : 1f;
            m = Matrix4x4.Translate(new Vector3(0f, -b.min.y * k, 0f)) * Matrix4x4.Scale(Vector3.one * k) * m;

            Mesh mesh = Object.Instantiate(src);
            mesh.name = name;
            var nv = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                nv[i] = m.MultiplyPoint3x4(verts[i]);
            mesh.vertices = nv;
            Vector3[] normals = src.normals;
            if (normals.Length == verts.Length)
            {
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = m.MultiplyVector(normals[i]).normalized;
                mesh.normals = normals;
            }
            Vector4[] tangents = src.tangents;
            if (tangents.Length == verts.Length)
            {
                for (int i = 0; i < tangents.Length; i++)
                {
                    Vector3 t = m.MultiplyVector(tangents[i]).normalized;
                    tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
                mesh.tangents = tangents;
            }
            mesh.RecalculateBounds();

            string outPath = $"{OutDir}/Meshes/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, outPath);
            return mesh;
        }

        static Bounds BoundsOf(Vector3[] verts, Matrix4x4 m)
        {
            var b = new Bounds(m.MultiplyPoint3x4(verts[0]), Vector3.zero);
            for (int i = 1; i < verts.Length; i++)
                b.Encapsulate(m.MultiplyPoint3x4(verts[i]));
            return b;
        }

        // У сосны два подмеша: широкий — ветви, узкий — ствол
        static Material[] PineMaterials(Mesh mesh, Material bark, Material branches)
        {
            if (mesh == null)
                return new[] { bark };
            var mats = new Material[mesh.subMeshCount];
            Vector3[] v = mesh.vertices;
            int branchIndex = 0;
            float widest = -1f;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] idx = mesh.GetIndices(s);
                if (idx.Length == 0)
                    continue;
                var b = new Bounds(v[idx[0]], Vector3.zero);
                foreach (int i in idx)
                    b.Encapsulate(v[i]);
                float width = Mathf.Max(b.size.x, b.size.z);
                if (width > widest)
                {
                    widest = width;
                    branchIndex = s;
                }
            }
            for (int s = 0; s < mats.Length; s++)
                mats[s] = s == branchIndex && mats.Length > 1 ? branches : bark;
            return mats;
        }

        static GameObject Prefab(string name, Mesh mesh, Material[] mats, System.Action<GameObject> extra)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            extra?.Invoke(go);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{OutDir}/Prefabs/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static void Capsule(GameObject go, float radius, float height)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = Mathf.Max(height, radius * 2f);
            c.center = new Vector3(0f, c.height * 0.5f, 0f);
        }

        // ---------- Рельеф ----------

        static Terrain BuildTerrain(Transform parent)
        {
            string tdPath = $"{OutDir}/Terrain/TD_Landscape.asset";
            AssetDatabase.DeleteAsset(tdPath);
            var td = new TerrainData();
            td.heightmapResolution = HeightRes;
            td.size = new Vector3(Size, Height, Size);
            td.alphamapResolution = MapRes;
            td.baseMapResolution = 1024;
            td.SetDetailResolution(MapRes, 32);
            AssetDatabase.CreateAsset(td, tdPath);

            var h = new float[HeightRes, HeightRes];
            for (int y = 0; y < HeightRes; y++)
                for (int x = 0; x < HeightRes; x++)
                    h[y, x] = Mathf.Clamp01(HeightAt(x / (float)(HeightRes - 1), y / (float)(HeightRes - 1)) / Height);
            td.SetHeights(0, 0, h);

            GameObject go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-Size * 0.5f, 0f, -Size * 0.5f);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            Terrain t = go.GetComponent<Terrain>();
            t.drawInstanced = true;
            t.heightmapPixelError = 4f;
            t.basemapDistance = 400f;
            t.treeDistance = 600f;
            t.treeBillboardDistance = 600f;
            t.detailObjectDistance = 110f;
            t.detailObjectDensity = 1f;
            return t;
        }

        static float HeightAt(float u, float v)
        {
            var p = new Vector2(u, v);
            float roadDist = RoadDist(p);
            float ridgeN = Ridged(u * 7f, v * 7f, 4, 4);

            // Холмистая основа и побережье
            float land = 17f + 9f * Fbm(u * 4f, v * 4f, 4, 0) + 5f * Fbm(u * 13f, v * 13f, 3, 1);
            float edge = CoastEdge(p);
            float landMask = Smooth(-0.01f, 0.05f, edge);
            float h = Mathf.Lerp(WaterLevel - 7f + 5f * Smooth(-0.08f, 0f, edge), land, landMask);
            float cliffMask = Smooth(-0.12f, 0f, edge);

            // Южный хребет
            h += 80f * Smooth(0.19f, 0.03f, Vector2.Distance(p, Ridge)) * (0.45f + 0.55f * ridgeN) * cliffMask;

            // Каньон: песчаное дно и ступенчатые столбы-скалы
            float canyon = CanyonMask(p) * landMask;
            h = Mathf.Lerp(h, 18f, canyon * 0.8f);
            float m = Ridged(u * 11f, v * 11f, 2, 5);
            h += canyon * Smooth(0.62f, 0.7f, m) * (18f + 32f * Mathf.Floor(m * 4f) / 4f) * Smooth(0.01f, 0.03f, roadDist);

            // Кратер «короны»: кольцо скал с проходом, плоская арена внутри
            float rk = Vector2.Distance(p, Crater);
            float ang = Vector2.Angle(p - Crater, GateDir) * Mathf.Deg2Rad;
            float gate = Mathf.Exp(-(ang * ang) / 0.04f);
            float rim = Mathf.Exp(-Sq((rk - 0.115f) / 0.035f)) * (65f + 25f * ridgeN) * (1f - 0.97f * gate);
            h += rim * cliffMask;
            h = Mathf.Lerp(h, 24f, Smooth(0.085f, 0.065f, rk));

            // Озеро, остров и гать к нему
            float rl = Vector2.Distance(p, Lake) + 0.02f * (Fbm(u * 9f, v * 9f, 2, 6) - 0.5f);
            h = Mathf.Lerp(h, WaterLevel - 5f, Smooth(0.10f, 0.075f, rl));
            h = Mathf.Lerp(h, WaterLevel + 3f, Smooth(0.036f, 0.022f, Vector2.Distance(p, Lake)));
            h = Mathf.Max(h, Mathf.Lerp(h, WaterLevel + 0.8f, Smooth(0.009f, 0.005f, DistToSegment(p, CausewayA, CausewayB))));

            // Река от озера к морю
            h = Mathf.Lerp(h, WaterLevel - 2.5f, Smooth(0.02f, 0.009f, PathDist(p, river)) * landMask);

            // Стартовая поляна
            h = Mathf.Lerp(h, 20f, Smooth(0.04f, 0.02f, Vector2.Distance(p, Start)));
            return h;
        }

        static float[,,] PaintTerrain(TerrainData td)
        {
            td.terrainLayers = new[]
            {
                Layer("TL_Grass", "Tiling/T_TILE_Grass_Fresh_01_A_BaseColour", "Tiling/T_TILE_Grass_Fresh_01_A_Normal", 6f),
                Layer("TL_Dirt", "Tiling/T_TILE_Dirt_01_A_BaseColour", "Tiling/T_TILE_Dirt_01_A_Normal", 5f),
                Layer("TL_Rock", "Tiling/T_TILE_Rock_Cliff_01_A_BaseColour", "Tiling/T_TILE_Rock_Cliff_01_A_Normal", 9f),
            };

            var a = new float[MapRes, MapRes, 3];
            for (int y = 0; y < MapRes; y++)
            {
                for (int x = 0; x < MapRes; x++)
                {
                    float u = x / (float)(MapRes - 1), v = y / (float)(MapRes - 1);
                    var p = new Vector2(u, v);
                    float hgt = td.GetInterpolatedHeight(u, v);
                    float steep = td.GetSteepness(u, v);

                    float rock = Mathf.Max(Smooth(26f, 38f, steep), Smooth(55f, 75f, hgt) * 0.8f);
                    float dirt = Smooth(WaterLevel + 2f, WaterLevel + 0.5f, hgt);
                    dirt = Mathf.Max(dirt, Smooth(0.007f, 0.003f, RoadDist(p)));
                    dirt = Mathf.Max(dirt, CanyonMask(p) * 0.9f);
                    dirt = Mathf.Max(dirt, Smooth(0.6f, 0.75f, Fbm(u * 20f, v * 20f, 2, 7)) * 0.6f);

                    a[y, x, 2] = rock;
                    a[y, x, 1] = dirt * (1f - rock);
                    a[y, x, 0] = (1f - rock) * (1f - dirt);
                }
            }
            td.SetAlphamaps(0, 0, a);
            return a;
        }

        static TerrainLayer Layer(string name, string baseTex, string normalTex, float tile)
        {
            string path = $"{OutDir}/Terrain/{name}.terrainlayer";
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = Tex(baseTex, false, false);
            layer.normalMapTexture = Tex(normalTex, true, false);
            layer.tileSize = new Vector2(tile, tile);
            layer.smoothness = 0f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        // ---------- Растительность ----------

        static bool Clear(Vector2 p, float roadMargin)
        {
            return RoadDist(p) > roadMargin
                && Vector2.Distance(p, Start) > 0.04f
                && Vector2.Distance(p, Crater) > 0.07f
                && Vector2.Distance(p, Lake) > 0.04f;
        }

        static float Grass(float[,,] alpha, float u, float v)
        {
            return alpha[Mathf.Clamp(Mathf.RoundToInt(v * (MapRes - 1)), 0, MapRes - 1), Mathf.Clamp(Mathf.RoundToInt(u * (MapRes - 1)), 0, MapRes - 1), 0];
        }

        static void PlaceTrees(TerrainData td, Library lib, float[,,] alpha)
        {
            var protos = new List<TreePrototype>();
            foreach (GameObject tree in lib.trees)
                protos.Add(new TreePrototype { prefab = tree, bendFactor = 0f });
            td.treePrototypes = protos.ToArray();

            var trees = new List<TreeInstance>();
            for (int i = 0; i < 22000 && trees.Count < 1800; i++)
            {
                float u = R(), v = R();
                var p = new Vector2(u, v);
                float hgt = td.GetInterpolatedHeight(u, v);
                if (hgt < WaterLevel + 2f || td.GetSteepness(u, v) > 24f || CanyonMask(p) > 0.3f || !Clear(p, 0.012f))
                    continue;
                float forest = Smooth(0.5f, 0.64f, Fbm(u * 5f, v * 5f, 3, 9));
                if (R() > Mathf.Max(forest, 0.03f) * Grass(alpha, u, v))
                    continue;

                float scale = Range(0.8f, 1.3f);
                trees.Add(new TreeInstance
                {
                    position = new Vector3(u, hgt / Height, v),
                    prototypeIndex = R() < 0.08f ? 2 : (R() < 0.5f ? 0 : 1),
                    heightScale = scale,
                    widthScale = scale * Range(0.9f, 1.1f),
                    rotation = R() * Mathf.PI * 2f,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
            td.SetTreeInstances(trees.ToArray(), true);
        }

        static void PlaceDetails(TerrainData td, Library lib, float[,,] alpha)
        {
            float[] widths = { 1f, 1f, 0.9f, 1f, 1f, 1f };
            var protos = new DetailPrototype[lib.details.Length];
            for (int i = 0; i < protos.Length; i++)
            {
                protos[i] = new DetailPrototype
                {
                    prototype = lib.details[i],
                    usePrototypeMesh = true,
                    useInstancing = true,
                    renderMode = DetailRenderMode.VertexLit,
                    minWidth = 0.8f * widths[i],
                    maxWidth = 1.25f * widths[i],
                    minHeight = 0.8f,
                    maxHeight = 1.3f,
                    noiseSpread = 0.3f,
                    alignToGround = i < 2 ? 0.6f : 0.2f,
                    useDensityScaling = true,
                    healthyColor = Color.white,
                    dryColor = Color.white,
                };
            }
            td.detailPrototypes = protos;
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);

            var layers = new int[protos.Length][,];
            for (int i = 0; i < layers.Length; i++)
                layers[i] = new int[MapRes, MapRes];

            for (int y = 0; y < MapRes; y++)
            {
                for (int x = 0; x < MapRes; x++)
                {
                    float g = alpha[y, x, 0];
                    if (g < 0.3f)
                        continue;
                    float u = (x + 0.5f) / MapRes, v = (y + 0.5f) / MapRes;
                    var p = new Vector2(u, v);
                    if (td.GetInterpolatedHeight(u, v) < WaterLevel + 0.4f || RoadDist(p) < 0.006f || Vector2.Distance(p, Crater) < 0.05f)
                        continue;
                    float flower = Smooth(0.6f, 0.7f, Fbm(u * 14f, v * 14f, 2, 8));
                    float tall = Smooth(0.5f, 0.65f, Fbm(u * 9f, v * 9f, 2, 10));
                    if (R() < 0.30f * g) layers[0][y, x] = 1;
                    if (R() < 0.18f * g) layers[1][y, x] = 1;
                    if (R() < 0.14f * g * tall) layers[2][y, x] = 1;
                    if (R() < 0.22f * g * flower) layers[3][y, x] = 1;
                    if (R() < 0.10f * g * flower) layers[4][y, x] = 1;
                    if (R() < 0.008f * g) layers[5][y, x] = 1;
                }
            }
            for (int i = 0; i < layers.Length; i++)
                td.SetDetailLayer(0, 0, i, layers[i]);
        }

        static void PlaceRocks(Transform parent, Library lib)
        {
            int placed = 0;
            for (int i = 0; i < 8000 && placed < 320; i++)
            {
                float u = R(), v = R();
                var p = new Vector2(u, v);
                TerrainData td = terrain.terrainData;
                float hgt = td.GetInterpolatedHeight(u, v);
                float steep = td.GetSteepness(u, v);
                if (CoastEdge(p) < -0.02f || !Clear(p, 0.01f))
                    continue;

                float chance = 0.03f;
                if (steep > 12f && steep < 45f) chance = 0.5f;
                if (CanyonMask(p) > 0.3f) chance = Mathf.Max(chance, 0.4f);
                if (hgt > WaterLevel - 1f && hgt < WaterLevel + 2f) chance = Mathf.Max(chance, 0.25f);
                if (R() > chance)
                    continue;

                bool big = steep > 25f || hgt > 50f;
                float scale = big ? Range(2f, 5f) : Range(0.5f, 2f);
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(lib.rocks[rng.Next(lib.rocks.Length)], parent);
                Vector3 pos = W(p) + Vector3.down * 0.25f * scale;
                rock.transform.SetPositionAndRotation(pos, Quaternion.Euler(Range(-12f, 12f), R() * 360f, Range(-12f, 12f)));
                rock.transform.localScale = Vector3.one * scale;
                GameObjectUtility.SetStaticEditorFlags(rock, StaticEditorFlags.BatchingStatic);
                placed++;
            }
        }

        // ---------- Руины ----------

        static void BuildRuins(Transform parent)
        {
            BuildCastle(Child(parent, "Lake Castle"));
            BuildArena(Child(parent, "Crown Arena"));

            // Колонны вдоль дороги к кратеру
            Transform road = Child(parent, "Road Pillars");
            Vector2[] r = roads[0];
            foreach (Vector2 uv in new[] { Vector2.Lerp(r[0], r[1], 0.5f), Vector2.Lerp(r[1], r[2], 0.5f) })
            {
                Vector2 d = (r[2] - r[0]).normalized;
                Vector3 side = new Vector3(-d.y, 0f, d.x);
                Vector3 c = W(uv);
                Block(road, "Pillar", Ground(c + side * 4.5f) + Vector3.down * 0.5f, new Vector3(1.8f, Range(6f, 9f), 1.8f), R() * 360f, ruinMat, Range(-4f, 4f), 0f);
                Block(road, "Pillar", Ground(c - side * 4.5f) + Vector3.down * 0.5f, new Vector3(1.8f, Range(3f, 5f), 1.8f), R() * 360f, ruinMat, 0f, Range(-6f, 6f));
            }

            // Каньон: полузасыпанное здание и ржавая труба
            Transform canyon = Child(parent, "Canyon");
            Block(canyon, "Collapsed Building", W(new Vector2(0.81f, 0.35f)) + Vector3.down * 2f, new Vector3(10f, 9f, 26f), 25f, ruinMat, 3f, 5f);
            BuildPipe(canyon, new Vector2(0.49f, 0.375f), new Vector2(0.74f, 0.385f));
        }

        static void BuildCastle(Transform parent)
        {
            Vector3 c = W(Lake) + Vector3.down * 0.5f;
            float[] heights = { 24f, 34f, 11f, 19f };
            var towers = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + 90f * i;
                towers[i] = Ground(c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 8f) + Vector3.down * 0.5f;
                Block(parent, "Tower", towers[i], new Vector3(4f, heights[i], 4f), a, ruinMat);
                if (heights[i] > 15f)
                    Block(parent, "Tower Crown", towers[i] + Vector3.up * heights[i], new Vector3(5f, 1.2f, 5f), a, ruinMat);
            }
            Wall(parent, towers[0], towers[1], 7f, false);
            Wall(parent, towers[2], towers[3], 6f, true);
            Wall(parent, towers[3], towers[0], 8f, true);

            // Ворота к гати (юг)
            Vector3 mid = (towers[1] + towers[2]) * 0.5f;
            Vector3 dir = (towers[2] - towers[1]).normalized;
            float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Block(parent, "Gate Pillar", mid - dir * 2.6f, new Vector3(1.6f, 8f, 1.6f), rot, ruinMat);
            Block(parent, "Gate Pillar", mid + dir * 2.6f, new Vector3(1.6f, 8f, 1.6f), rot, ruinMat);
            Block(parent, "Gate Lintel", mid + Vector3.up * 8f, new Vector3(1.6f, 1.4f, 6.8f), rot, ruinMat);

            // Центральный собор со шпилем
            Block(parent, "Keep", c, new Vector3(7f, 28f, 7f), 0f, ruinMat);
            Block(parent, "Keep Top", c + Vector3.up * 28f, new Vector3(5f, 10f, 5f), 0f, ruinMat);
            Block(parent, "Spire", c + Vector3.up * 38f, new Vector3(2.4f, 9f, 2.4f), 0f, ruinMat, 4f, 0f);

            for (int i = 0; i < 5; i++)
            {
                Vector3 pos = Ground(c + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * Range(4f, 11f)) + Vector3.down * 0.4f;
                float s = Range(1.2f, 2.6f);
                Block(parent, "Rubble", pos, new Vector3(s, s, s * 1.4f), R() * 360f, ruinMat, Range(-30f, 30f), Range(-30f, 30f));
            }
        }

        static void Wall(Transform parent, Vector3 a, Vector3 b, float height, bool broken)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            dir.y = 0f;
            float length = dir.magnitude - 4f;
            dir.Normalize();
            float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (!broken)
            {
                Block(parent, "Wall", mid, new Vector3(1.2f, height, length), rot, ruinMat);
                return;
            }
            float piece = length * 0.38f;
            Block(parent, "Wall", mid - dir * (length - piece) * 0.5f, new Vector3(1.2f, height, piece), rot, ruinMat);
            Block(parent, "Wall Broken", mid + dir * (length - piece) * 0.5f, new Vector3(1.2f, height * 0.55f, piece), rot, ruinMat);
        }

        static void BuildArena(Transform parent)
        {
            Vector3 c = W(Crater);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + Range(-6f, 6f);
                Vector3 pos = Ground(c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 22f) + Vector3.down * 0.5f;
                Block(parent, "Pillar", pos, new Vector3(2f, Range(3f, 13f), 2f), a, ruinMat, Range(-6f, 6f), Range(-6f, 6f));
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = Ground(c + Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward * Range(14f, 26f));
                Block(parent, "Fallen Pillar", pos, new Vector3(2f, Range(4f, 8f), 2f), R() * 360f, ruinMat, 85f, 0f);
            }

            // Арка в проходе кольца скал
            Vector3 g = W(Gate);
            Vector3 side = new Vector3(-GateDir.y, 0f, GateDir.x);
            float rot = Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg;
            Block(parent, "Gate Pillar", Ground(g + side * 5f) + Vector3.down * 0.5f, new Vector3(2.5f, 16f, 2.5f), rot, ruinMat);
            Block(parent, "Gate Pillar", Ground(g - side * 5f) + Vector3.down * 0.5f, new Vector3(2.5f, 16f, 2.5f), rot, ruinMat);
            Block(parent, "Gate Lintel", g + Vector3.up * 15.5f, new Vector3(2.5f, 2f, 13f), rot, ruinMat);
        }

        static void BuildPipe(Transform parent, Vector2 from, Vector2 to)
        {
            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = W(Vector2.Lerp(from, to, i / (float)segments)) + Vector3.up * 1.4f;
                Vector3 b = W(Vector2.Lerp(from, to, (i + 1) / (float)segments)) + Vector3.up * 1.4f;
                GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipe.name = "Pipe";
                pipe.transform.SetParent(parent, false);
                pipe.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a));
                pipe.transform.localScale = new Vector3(1.1f, Vector3.Distance(a, b) * 0.5f, 1.1f);
                pipe.GetComponent<MeshRenderer>().sharedMaterial = pipeMat;
                GameObjectUtility.SetStaticEditorFlags(pipe, StaticEditorFlags.BatchingStatic);
                Block(parent, "Pipe Support", a + Vector3.down * 1.9f, new Vector3(0.5f, 1.5f, 0.5f), 0f, pipeMat);
            }
        }

        static GameObject Block(Transform parent, string name, Vector3 basePos, Vector3 size, float rotY, Material mat, float tiltX = 0f, float tiltZ = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Quaternion rot = Quaternion.Euler(tiltX, rotY, tiltZ);
            go.transform.SetPositionAndRotation(basePos + rot * new Vector3(0f, size.y * 0.5f, 0f), rot);
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // Куб с UV в метрах — текстура не растягивается на высоких башнях
        static Mesh BoxMesh(Vector3 size)
        {
            if (boxCache.TryGetValue(size, out Mesh cached))
                return cached;
            Vector3 half = size * 0.5f;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Face(Vector3 n, Vector3 up)
            {
                Vector3 right = Vector3.Cross(n, up);
                float hn = Mathf.Abs(Vector3.Dot(half, n));
                float hr = Mathf.Abs(Vector3.Dot(half, right));
                float hu = Mathf.Abs(Vector3.Dot(half, up));
                Vector3 c = n * hn;
                int start = verts.Count;
                verts.Add(c - right * hr - up * hu);
                verts.Add(c - right * hr + up * hu);
                verts.Add(c + right * hr + up * hu);
                verts.Add(c + right * hr - up * hu);
                uvs.Add(new Vector2(-hr, -hu) / UvTile);
                uvs.Add(new Vector2(-hr, hu) / UvTile);
                uvs.Add(new Vector2(hr, hu) / UvTile);
                uvs.Add(new Vector2(hr, -hu) / UvTile);
                for (int i = 0; i < 4; i++)
                    norms.Add(n);
                tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            Face(Vector3.forward, Vector3.up);
            Face(Vector3.back, Vector3.up);
            Face(Vector3.right, Vector3.up);
            Face(Vector3.left, Vector3.up);
            Face(Vector3.up, Vector3.forward);
            Face(Vector3.down, Vector3.forward);

            var mesh = new Mesh { name = "Ruin Block" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            boxCache[size] = mesh;
            return mesh;
        }

        // ---------- Вода, границы, точки, атмосфера ----------

        static void BuildWater(Transform parent)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WaterMeshPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
            if (mesh == null || mat == null)
            {
                Debug.LogWarning("[LandscapeBuilder] Не найдена вода WaterSystem (SM_WaterGrid / M_Water_LightlyStylized_Plane).");
                return;
            }
            const float tile = 140f; // сетка 14 м × 10
            for (int x = -2; x <= 2; x++)
            {
                for (int z = -2; z <= 2; z++)
                {
                    var go = new GameObject($"Water {x} {z}");
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(x * tile, WaterLevel, z * tile);
                    go.transform.localScale = new Vector3(10f, 1f, 10f);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // Невидимое кольцо стен в море — игрок не уходит за край карты
        static void BuildBounds(Transform parent)
        {
            Vector3 center = W(IslandCenter);
            center.y = 0f;
            const int count = 72;
            float radius = 0.465f * Size;
            float length = 2f * Mathf.PI * radius / count + 1.5f;
            for (int i = 0; i < count; i++)
            {
                float a = i * 360f / count;
                var go = new GameObject("Bound");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(center + Quaternion.Euler(0f, a, 0f) * Vector3.forward * radius + Vector3.up * 40f, Quaternion.Euler(0f, a, 0f));
                go.AddComponent<BoxCollider>().size = new Vector3(length, 80f, 1f);
            }
        }

        static void BuildMarkers(Transform parent, Scene scene)
        {
            Marker(parent, "PlayerSpawn", W(Start));
            Marker(parent, "AccessPoint", W(Start + new Vector2(0.015f, 0.012f)));
            Marker(parent, "BossArena", W(Crater));
            Marker(parent, "LakeRuins", W(Lake));
            Marker(parent, "Canyon", W(Canyon));

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && player.scene == scene)
                player.transform.position = W(Start) + Vector3.up * 0.1f;
        }

        static void Marker(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
        }

        static void BuildAtmosphere(Transform root)
        {
            // Белёсая дымка NieR
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.78f, 0.79f, 0.74f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.74f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.6f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.33f, 0.3f);

            string skyPath = $"{OutDir}/Materials/M_Sky_Haze.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.02f);
            sky.SetFloat("_AtmosphereThickness", 1.8f);
            sky.SetColor("_SkyTint", new Color(0.6f, 0.62f, 0.6f));
            sky.SetColor("_GroundColor", new Color(0.5f, 0.5f, 0.47f));
            sky.SetFloat("_Exposure", 1.1f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            // Выцветшая палитра
            string vpPath = $"{OutDir}/VP_Landscape.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vpPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, vpPath);
            }
            T Get<T>() where T : VolumeComponent
            {
                if (!profile.TryGet(out T c))
                {
                    c = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(c, profile);
                }
                return c;
            }
            var color = Get<ColorAdjustments>();
            color.postExposure.Override(0.15f);
            color.contrast.Override(-10f);
            color.saturation.Override(-25f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.9f));
            Get<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = Get<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.7f);
            Get<Vignette>().intensity.Override(0.22f);
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("PostFX").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        // Воде нужны текстуры глубины и непрозрачного кадра
        static void EnsureUrpTextures()
        {
            void Fix(RenderPipelineAsset asset)
            {
                if (asset is UniversalRenderPipelineAsset urp && (!urp.supportsCameraDepthTexture || !urp.supportsCameraOpaqueTexture))
                {
                    urp.supportsCameraDepthTexture = true;
                    urp.supportsCameraOpaqueTexture = true;
                    EditorUtility.SetDirty(urp);
                }
            }
            Fix(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.count; i++)
                Fix(QualitySettings.GetRenderPipelineAssetAt(i));
        }

        static void BakeNavMesh(GameObject root, Scene scene)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.25f;
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                return;
            string dir = Path.Combine(Path.GetDirectoryName(scene.path), scene.name).Replace('\\', '/');
            EnsureFolder(dir);
            string path = dir + "/NavMesh-Landscape.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        // ---------- Помощники ----------

        static Vector3 W(Vector2 uv)
        {
            Vector3 origin = terrain.transform.position;
            return Ground(origin + new Vector3(uv.x * Size, 0f, uv.y * Size));
        }

        static Vector3 Ground(Vector3 world)
        {
            world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
            return world;
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static float CoastEdge(Vector2 p) => 0.40f + 0.2f * (Fbm(p.x * 3f, p.y * 3f, 3, 3) - 0.5f) - Vector2.Distance(p, IslandCenter);
        static float CanyonMask(Vector2 p) => Smooth(0.15f, 0.08f, Vector2.Distance(p, Canyon));

        static float RoadDist(Vector2 p)
        {
            float d = float.MaxValue;
            foreach (Vector2[] road in roads)
                d = Mathf.Min(d, PathDist(p, road));
            return d;
        }

        static float PathDist(Vector2 p, Vector2[] pts)
        {
            float d = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
                d = Mathf.Min(d, DistToSegment(p, pts[i], pts[i + 1]));
            return d;
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        static float Fbm(float x, float y, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f, o = seed * 37.13f + 11.7f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.PerlinNoise(x * f + o, y * f + o * 0.71f);
                norm += amp;
                amp *= 0.5f;
                f *= 2f;
            }
            return sum / norm;
        }

        static float Ridged(float x, float y, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f, o = seed * 37.13f + 11.7f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * (1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * f + o, y * f + o * 0.71f) - 1f));
                norm += amp;
                amp *= 0.5f;
                f *= 2f;
            }
            return sum / norm;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Sq(float x) => x * x;
        static float R() => (float)rng.NextDouble();
        static float Range(float a, float b) => a + (b - a) * R();

        static void Progress(string info, float t) => EditorUtility.DisplayProgressBar("Build Landscape", info, t);

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
