using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SG {
    // Обстановка замка: мебель, свет и декор из пропсов zamok.fbx, расставленные по комнатам обоих этажей.
    // Tools ▸ SoulsLike ▸ Build Castle Interior (вызывается и из Setup Castle Floors).
    //  - каждый предмет — пустой объект-«ножка» (низ по центру), внутри него копия пропса из zamok.fbx;
    //  - мебель получает BoxCollider, подсвечники / люстры / факелы / свечи — тёплый точечный свет;
    //  - результат: префаб CastleInterior.prefab, вложенный в CastleHouse.prefab (общая точка отсчёта с этажами).
    // Раскладка проверена: ничего не перекрывает двери, окна, лестницу и не налезает друг на друга.
    // Повторный запуск пересобирает обстановку целиком.
    public static class CastleInteriorBuilder
    {
        const string ZamokPath = "Assets/_Project/Art/Models/zamok.fbx";
        const string InteriorPrefabPath = "Assets/_Project/Art/Models/CastleInterior.prefab";
        const string HousePrefabPath = "Assets/_Project/Art/Models/CastleHouse.prefab";
        const int EnvironmentLayer = 3;
        static readonly Color Warm = new Color(1f, 0.7f, 0.42f);

        struct Item
        {
            public string prop, name; public Vector3 pos; public float yaw; public Vector3 scale; public bool hasBack;
            public Item(string prop, string name, float x, float y, float z, float yaw, float sx, float sy, float sz, bool hasBack)
            { this.prop = prop; this.name = name; pos = new Vector3(x, y, z); this.yaw = yaw; scale = new Vector3(sx, sy, sz); this.hasBack = hasBack; }
        }
        struct LightSpec
        {
            public float dy, range, intensity;
            public LightSpec(float dy, float range, float intensity) { this.dy = dy; this.range = range; this.intensity = intensity; }
        }

        static readonly Dictionary<string, LightSpec> Lights = new Dictionary<string, LightSpec>
        {
            { "lamp", new LightSpec(1.95f, 6.0f, 1.4f) },
            { "light", new LightSpec(0.12f, 11.0f, 2.4f) },
            { "torch", new LightSpec(0.25f, 6.0f, 1.3f) },
            { "candle", new LightSpec(0.14f, 3.5f, 0.7f) },
        };
        static readonly HashSet<string> Furniture = new HashSet<string> { "bed", "chair", "table", "shkaf", "tumba", "lamp", "pillar1", "tableTorture", "chairTorture" };

        static readonly Item[] Items =
        {
            new Item("light", "Hall - light", 3.640f, 3.956f, -9.520f, 0f, 2.600f, 2.600f, 2.600f, false),
            new Item("lamp", "Hall - lamp", 3.080f, 0.000f, -3.780f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Hall - lamp", 0.840f, 0.000f, -14.000f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("banner1", "Hall - banner1", 0.387f, 1.885f, -5.460f, 180f, 2.000f, 2.000f, 2.000f, true),
            new Item("banner2", "Hall - banner2", 0.387f, 1.884f, -12.880f, 180f, 2.000f, 2.000f, 2.000f, true),
            new Item("banner1", "Hall - banner1", 6.893f, 1.885f, -12.320f, 0f, 2.000f, 2.000f, 2.000f, true),
            new Item("painting", "Hall - painting", 0.350f, 2.087f, 2.380f, 180f, 1.700f, 1.700f, 1.700f, true),
            new Item("torch", "Porch - torch", 0.700f, 2.106f, -15.928f, 270f, 2.200f, 2.200f, 2.200f, true),
            new Item("torch", "Porch - torch", 6.300f, 2.106f, -15.928f, 270f, 2.200f, 2.200f, 2.200f, true),
            new Item("table", "Parlour - table", 11.900f, 0.000f, -0.770f, 90f, 1.000f, 1.000f, 1.000f, false),
            new Item("table", "Parlour - table", 11.900f, 0.000f, -3.150f, 90f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Parlour - chair", 10.836f, 0.000f, 0.070f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 12.964f, 0.000f, 0.070f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 10.836f, 0.000f, -1.120f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 12.964f, 0.000f, -1.120f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 10.836f, 0.000f, -2.310f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 12.964f, 0.000f, -2.310f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 10.836f, 0.000f, -3.500f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 12.964f, 0.000f, -3.500f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 11.900f, 0.000f, 1.176f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Parlour - chair", 11.900f, 0.000f, -5.096f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("light", "Parlour - light", 11.900f, 3.956f, -0.140f, 0f, 2.600f, 2.600f, 2.600f, false),
            new Item("light", "Parlour - light", 11.900f, 3.956f, -3.920f, 0f, 2.600f, 2.600f, 2.600f, false),
            new Item("lamp", "Parlour - lamp", 7.630f, 0.000f, 6.356f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Parlour - lamp", 16.156f, 0.000f, 6.356f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Parlour - lamp", 8.050f, 0.000f, -15.890f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Parlour - lamp", 16.156f, 0.000f, -16.156f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("tumba", "Parlour - tumba", 7.736f, 0.000f, 3.080f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Parlour - tumba", 7.736f, 0.000f, -12.880f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("painting", "Parlour - painting", 7.352f, 2.157f, 0.000f, 180f, 1.800f, 1.800f, 1.800f, true),
            new Item("painting", "Parlour - painting", 7.352f, 2.157f, -9.520f, 180f, 1.800f, 1.800f, 1.800f, true),
            new Item("banner2", "Parlour - banner2", 8.400f, 1.984f, 6.603f, 270f, 2.000f, 2.000f, 2.000f, true),
            new Item("banner1", "Parlour - banner1", 15.400f, 1.985f, 6.603f, 270f, 2.000f, 2.000f, 2.000f, true),
            new Item("shtory1", "Parlour - shtory1", 11.900f, 0.750f, 6.587f, 270f, 1.000f, 3.111f, 5.006f, true),
            new Item("shtory1", "Parlour - shtory1", 16.386f, 0.750f, 4.200f, 0f, 1.000f, 3.111f, 4.661f, true),
            new Item("shtory1", "Parlour - shtory1", 16.386f, 0.750f, -13.440f, 0f, 1.000f, 3.111f, 4.316f, true),
            new Item("shkaf", "Library - shkaf", -3.080f, 0.000f, -6.976f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Library - shkaf", -1.260f, 0.000f, -6.976f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Library - shkaf", -8.415f, 0.000f, -7.700f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Library - shkaf", -10.235f, 0.000f, -15.260f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("table", "Library - table", -6.160f, 0.000f, -12.040f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Library - chair", -6.720f, 0.000f, -10.556f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Library - chair", -5.600f, 0.000f, -13.524f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Library - lamp", -1.120f, 0.000f, -14.560f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("light", "Library - light", -5.600f, 4.071f, -11.480f, 0f, 2.200f, 2.200f, 2.200f, false),
            new Item("painting", "Library - painting", -0.068f, 2.118f, -12.880f, 0f, 1.600f, 1.600f, 1.600f, true),
            new Item("table", "Dining - table", -5.600f, 0.000f, -1.960f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Dining - chair", -6.370f, 0.000f, -0.504f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Dining - chair", -6.370f, 0.000f, -3.416f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Dining - chair", -4.830f, 0.000f, -0.504f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Dining - chair", -4.830f, 0.000f, -3.416f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Dining - chair", -7.448f, 0.000f, -1.960f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Dining - chair", -3.752f, 0.000f, -1.960f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Dining - tumba", -0.456f, 0.000f, 1.120f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Dining - shkaf", -0.396f, 0.000f, -5.040f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Dining - lamp", -9.100f, 0.000f, 1.820f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Dining - lamp", -9.100f, 0.000f, -5.740f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("light", "Dining - light", -5.600f, 4.071f, -1.960f, 0f, 2.200f, 2.200f, 2.200f, false),
            new Item("painting", "Dining - painting", -6.720f, 2.118f, 2.312f, 270f, 1.600f, 1.600f, 1.600f, true),
            new Item("table", "Chapel - table", -12.880f, 0.000f, 10.080f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Chapel - lamp", -14.490f, 0.000f, 10.500f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("lamp", "Chapel - lamp", -11.270f, 0.000f, 10.500f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("pillar1", "Chapel - pillar1", -14.980f, 0.000f, 8.260f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("pillar1", "Chapel - pillar1", -10.780f, 0.000f, 8.260f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Chapel - chair", -14.140f, 0.000f, 6.720f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Chapel - chair", -11.620f, 0.000f, 6.720f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Chapel - chair", -14.140f, 0.000f, 5.320f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Chapel - chair", -11.620f, 0.000f, 5.320f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("banner1", "Chapel - banner1", -15.703f, 1.885f, 6.720f, 180f, 2.000f, 2.000f, 2.000f, true),
            new Item("banner2", "Chapel - banner2", -9.917f, 1.884f, 6.720f, 0f, 2.000f, 2.000f, 2.000f, true),
            new Item("table", "Kitchen - table", -2.800f, 0.000f, 14.000f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Kitchen - chair", -2.800f, 0.000f, 15.176f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Kitchen - chair", -2.800f, 0.000f, 12.824f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Kitchen - shkaf", -5.755f, 0.000f, 16.800f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Kitchen - shkaf", -5.755f, 0.000f, 10.920f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Kitchen - tumba", -5.040f, 0.000f, 18.304f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("torch", "Kitchen - torch", 1.572f, 2.006f, 15.120f, 0f, 2.200f, 2.200f, 2.200f, true),
            new Item("torch", "Kitchen - torch", -5.912f, 2.006f, 15.540f, 180f, 2.200f, 2.200f, 2.200f, true),
            new Item("shkaf", "Store - shkaf", 1.415f, 0.000f, 20.020f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Store - tumba", -5.694f, 0.000f, 23.380f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("candle", "Store - candle", -6.008f, 1.820f, 22.400f, 180f, 2.500f, 2.500f, 2.500f, true),
            new Item("shkaf", "Closet K - shkaf", -8.835f, 0.000f, 7.700f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Closet L - tumba", -8.774f, 0.000f, 4.200f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("candle", "Passage J - candle", -0.143f, 1.820f, 4.760f, 0f, 2.500f, 2.500f, 2.500f, true),
            new Item("tableTorture", "Interrogation - tableTorture", 11.760f, 0.000f, 8.960f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("chairTorture", "Interrogation - chairTorture", 10.710f, 0.000f, 8.960f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("torch", "Interrogation - torch", 15.852f, 2.006f, 9.380f, 0f, 2.200f, 2.200f, 2.200f, true),
            new Item("candle", "Interrogation - candle", 14.280f, 1.820f, 11.338f, 270f, 2.500f, 2.500f, 2.500f, true),
            new Item("bed", "Bed N - bed", -4.816f, 5.050f, 16.592f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Bed N - tumba", -5.694f, 5.050f, 11.060f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Bed N - shkaf", 1.415f, 5.050f, 16.520f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Bed N - lamp", 1.484f, 5.050f, 10.080f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("painting", "Bed N - painting", -4.816f, 7.468f, 18.122f, 270f, 1.600f, 1.600f, 1.600f, true),
            new Item("candle", "Bed N - candle", -6.008f, 6.770f, 15.540f, 180f, 2.500f, 2.500f, 2.500f, true),
            new Item("shtory1", "Bed N - shtory1", 1.687f, 5.850f, 13.930f, 0f, 1.000f, 3.333f, 2.831f, true),
            new Item("shtory1", "Bed N - shtory1", -6.027f, 5.850f, 13.930f, 180f, 1.000f, 3.333f, 2.831f, true),
            new Item("bed", "Bed W - bed", -4.060f, 5.050f, 0.782f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Bed W - shkaf", -11.215f, 5.050f, 1.400f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Bed W - tumba", -1.960f, 5.050f, -5.844f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Bed W - lamp", -0.420f, 5.050f, 1.932f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("shtory1", "Bed W - shtory1", -11.487f, 5.850f, -1.960f, 180f, 1.000f, 3.333f, 2.831f, true),
            new Item("bed", "Bed SW - bed", -1.598f, 5.050f, -13.300f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Bed SW - shkaf", -2.240f, 5.050f, -6.976f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Bed SW - tumba", -10.174f, 5.050f, -15.400f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Bed SW - lamp", -8.456f, 5.050f, -7.000f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("shtory1", "Bed SW - shtory1", -10.507f, 5.850f, -12.950f, 180f, 1.000f, 3.333f, 2.831f, true),
            new Item("bed", "Master - bed", 9.520f, 5.050f, 5.112f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("tumba", "Master - tumba", 14.840f, 5.050f, 6.254f, 90f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Master - shkaf", 7.676f, 5.050f, 4.060f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Master - shkaf", 7.676f, 5.050f, 2.100f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("painting", "Master - painting", 7.350f, 7.237f, -0.840f, 180f, 1.700f, 1.700f, 1.700f, true),
            new Item("lamp", "Master - lamp", 16.156f, 5.050f, 1.400f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("light", "Master - light", 11.900f, 9.126f, 0.000f, 0f, 2.600f, 2.600f, 2.600f, false),
            new Item("shtory1", "Master - shtory1", 11.970f, 5.850f, 6.587f, 270f, 1.000f, 3.333f, 2.831f, true),
            new Item("shtory1", "Master - shtory1", 16.386f, 5.850f, 4.620f, 0f, 1.000f, 3.333f, 2.831f, true),
            new Item("table", "Study - table", 12.600f, 5.050f, -11.900f, 90f, 1.000f, 1.000f, 1.000f, false),
            new Item("chair", "Study - chair", 11.424f, 5.050f, -11.900f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("chair", "Study - chair", 13.776f, 5.050f, -11.900f, 180f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Study - shkaf", 9.240f, 5.050f, -16.114f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Study - shkaf", 14.980f, 5.050f, -16.114f, 270f, 1.000f, 1.000f, 1.000f, true),
            new Item("lamp", "Study - lamp", 8.050f, 5.050f, -15.890f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("painting", "Study - painting", 16.442f, 7.168f, -9.520f, 0f, 1.600f, 1.600f, 1.600f, true),
            new Item("shkaf", "Wardrobe P - shkaf", -8.835f, 5.050f, 8.260f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("shkaf", "Wardrobe P - shkaf", -8.835f, 5.050f, 3.640f, 0f, 1.000f, 1.000f, 1.000f, true),
            new Item("light", "Hall 2 - light", 5.390f, 9.012f, 1.820f, 0f, 3.000f, 3.000f, 3.000f, false),
            new Item("lamp", "Hall 2 - lamp", 0.644f, 5.050f, 8.820f, 0f, 1.000f, 1.000f, 1.000f, false),
            new Item("banner1", "Hall 2 - banner1", 0.387f, 6.935f, -5.600f, 180f, 2.000f, 2.000f, 2.000f, true),
            new Item("banner2", "Hall 2 - banner2", 0.387f, 6.934f, -12.880f, 180f, 2.000f, 2.000f, 2.000f, true),
            new Item("painting", "Hall 2 - painting", 6.932f, 7.168f, -13.440f, 0f, 1.600f, 1.600f, 1.600f, true),
        };

        [MenuItem("Tools/SoulsLike/Build Castle Interior")]
        public static void Build()
        {
            GameObject zamok = AssetDatabase.LoadAssetAtPath<GameObject>(ZamokPath);
            if (zamok == null) { Debug.LogError("[CastleInterior] Нет модели " + ZamokPath); return; }

            GameObject temp = (GameObject)Object.Instantiate(zamok);
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Раскладка считалась по осям, в которых кровать лежит изголовьем к -X. Если в этом проекте zamok
            // импортирован зеркально, всё «со спинкой» разворачивается на 180°.
            bool flip = false;
            Transform bedSrc = FindDeep(temp.transform, "bed");
            if (bedSrc != null)
            {
                GameObject probe = MakePivot(bedSrc, "probe", out _);
                flip = HeadIsAtPlusX(probe);
                Object.DestroyImmediate(probe);
            }

            GameObject interior = new GameObject("Castle Interior");
            int placed = 0, missing = 0;
            foreach (Item it in Items)
            {
                Transform src = FindDeep(temp.transform, it.prop);
                if (src == null) { missing++; continue; }
                GameObject pivot = MakePivot(src, it.name, out Bounds b);
                pivot.transform.SetParent(interior.transform, false);
                pivot.transform.localPosition = it.pos;
                pivot.transform.localRotation = Quaternion.Euler(0f, it.yaw + (flip && it.hasBack ? 180f : 0f), 0f);
                pivot.transform.localScale = it.scale;

                if (Furniture.Contains(it.prop))
                {
                    BoxCollider box = pivot.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, b.size.y / 2f, 0f);
                    box.size = b.size;
                    pivot.layer = EnvironmentLayer;
                    GameObjectUtility.SetStaticEditorFlags(pivot, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                                                                   StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                }
                foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true))
                    if (t != pivot.transform) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

                if (Lights.TryGetValue(it.prop, out LightSpec ls))
                {
                    GameObject lo = new GameObject("Light");
                    lo.transform.SetParent(pivot.transform, false);
                    lo.transform.localPosition = new Vector3(0f, ls.dy, 0f);
                    Light l = lo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = Warm;
                    l.range = ls.range;
                    l.intensity = ls.intensity;
                    l.shadows = LightShadows.None;
                }
                placed++;
            }
            Object.DestroyImmediate(temp);

            PrefabUtility.SaveAsPrefabAsset(interior, InteriorPrefabPath);
            Object.DestroyImmediate(interior);
            AttachToHouse();
            AssetDatabase.SaveAssets();
            Debug.Log($"[CastleInterior] Расставлено {placed} предметов" + (missing > 0 ? $", не найдено в zamok.fbx: {missing}" : "") +
                      (flip ? " (zamok импортирован зеркально — развернул)" : "") + ". Префаб: " + InteriorPrefabPath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorPrefabPath);
        }

        // Вкладывает CastleInterior в CastleHouse (если дом уже собран), заменяя прежнюю обстановку.
        static void AttachToHouse()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HousePrefabPath) == null) return;
            GameObject house = PrefabUtility.LoadPrefabContents(HousePrefabPath);
            Transform old = house.transform.Find("Castle Interior");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject interiorAsset = AssetDatabase.LoadAssetAtPath<GameObject>(InteriorPrefabPath);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(interiorAsset, house.transform);
            inst.name = "Castle Interior";
            PrefabUtility.SaveAsPrefabAsset(house, HousePrefabPath);
            PrefabUtility.UnloadPrefabContents(house);
        }

        // Копия пропса в мировых координатах внутри пустого объекта, стоящего в центре его низа.
        static GameObject MakePivot(Transform src, string name, out Bounds bounds)
        {
            GameObject clone = (GameObject)Object.Instantiate(src.gameObject, src.position, src.rotation);
            clone.transform.localScale = src.lossyScale;
            clone.name = src.name;
            bounds = new Bounds(clone.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in clone.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            GameObject pivot = new GameObject(name);
            pivot.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            clone.transform.SetParent(pivot.transform, true);
            return pivot;
        }

        static bool HeadIsAtPlusX(GameObject pivot)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            var pts = new List<Vector3>();
            foreach (MeshFilter mf in pivot.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 p = pivot.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                    pts.Add(p); minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                }
            }
            float band = (maxX - minX) * 0.2f, hiMinus = 0f, hiPlus = 0f;
            foreach (Vector3 p in pts)
            {
                if (p.x < minX + band) hiMinus = Mathf.Max(hiMinus, p.y);
                if (p.x > maxX - band) hiPlus = Mathf.Max(hiPlus, p.y);
            }
            return hiPlus > hiMinus + 0.05f;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                Transform r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
