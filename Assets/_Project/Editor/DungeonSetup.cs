using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace SG {
    // Tools/SoulsLike/Setup Dungeon And Entrance — пыточная (Dungeon.unity) и вход в неё из подвала замка (LocalOne):
    //  - пропавшие материалы пыточной → камень/дерево замка, железо, кожа, огонь;
    //  - Dungeon Master говорит через систему NPC (как Гарет), диалог NPC_DungeonMaster.yarn, команды DungeonScene;
    //  - выходы пыточной ведут в LocalOne к точке from_dungeon; вход — дверь подвала у стены замка;
    //  - Dungeon в списке сборки.
    // Tools/SoulsLike/Build Windows — сборка в папку Builds/Windows (Temp/build_report.txt).
    public static class DungeonSetup
    {
        const string DungeonPath = "Assets/_Project/Scenes/Dungeon.unity";
        const string LocalOnePath = "Assets/_Project/Scenes/LocalOne.unity";
        const string NpcProject = "Assets/_Project/Gameplay/NPC/Dialogue/NPC.yarnproject";
        const string Mats = "Assets/_Project/Art/Materials/";
        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Tools/SoulsLike/Setup Dungeon And Entrance")]
        public static void Setup()
        {
            Log.Clear();
            Scene local = SceneManager.GetActiveScene();
            if (local.path != LocalOnePath) local = EditorSceneManager.OpenScene(LocalOnePath, OpenSceneMode.Single);

            Scene dungeon = EditorSceneManager.OpenScene(DungeonPath, OpenSceneMode.Additive);
            FixMaterials(dungeon);
            FixDungeonMaster(dungeon);
            FixPortals(dungeon);
            EditorSceneManager.SaveScene(dungeon);
            EditorSceneManager.CloseScene(dungeon, true);

            SceneManager.SetActiveScene(local);
            AddEntrance(local);
            EditorSceneManager.SaveScene(local);

            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == DungeonPath)) scenes.Add(new EditorBuildSettingsScene(DungeonPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();

            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/dungeon_setup.txt"), Log.ToString());
            Debug.Log("[Dungeon]\n" + Log);
        }

        // ---------------------------------------------------------------- materials
        static Material Mat(string name, Color color, float metal, float smooth, Color? emission = null)
        {
            string path = Mats + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void FixMaterials(Scene s)
        {
            Material stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Models/FirstFloor/Materials/M_FirstFloor_Stone.mat")
                             ?? Mat("M_Dungeon_Stone", new Color(0.42f, 0.4f, 0.38f), 0f, 0.15f);
            Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Models/FirstFloor/Materials/M_FirstFloor_Wood.mat")
                            ?? Mat("M_Dungeon_Wood", new Color(0.36f, 0.25f, 0.16f), 0f, 0.2f);
            Material iron = Mat("M_Dungeon_Iron", new Color(0.2f, 0.19f, 0.18f), 0.75f, 0.35f);
            Material rust = Mat("M_Dungeon_Rust", new Color(0.35f, 0.2f, 0.12f), 0.4f, 0.2f);
            Material leather = Mat("M_Dungeon_Leather", new Color(0.3f, 0.18f, 0.1f), 0f, 0.25f);
            Material fire = Mat("M_Dungeon_Fire", new Color(1f, 0.55f, 0.15f), 0f, 0f, new Color(4f, 1.6f, 0.3f));
            Material blood = Mat("M_Dungeon_Blood", new Color(0.25f, 0.03f, 0.03f), 0f, 0.6f);
            Material rope = Mat("M_Dungeon_Rope", new Color(0.55f, 0.45f, 0.3f), 0f, 0.1f);

            int fixedCount = 0;
            foreach (GameObject root in s.GetRootGameObjects())
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    Material[] ms = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] != null) continue;
                        string n = (r.name + " " + (r.transform.parent != null ? r.transform.parent.name : "")).ToLowerInvariant();
                        Material pick =
                            Has(n, "fire", "flame", "ember", "coal") ? fire :
                            Has(n, "blood", "stain") ? blood :
                            Has(n, "rope") ? rope :
                            Has(n, "rust", "shackle", "cuff", "pincer") ? rust :
                            Has(n, "bar", "grate", "gate", "chain", "link", "iron", "hinge", "lever", "ring", "hammer head", "spike", "cage", "brand", "blade", "nail", "bolt", "key") ? iron :
                            Has(n, "glove", "leather", "strap", "apron", "belt", "hood") ? leather :
                            Has(n, "wood", "barrel", "crate", "table", "stool", "rack", "door", "beam", "plank", "leg", "handle", "roller", "bench", "stick", "shelf", "bucket", "crank") ? wood :
                            stone;
                        ms[i] = pick; changed = true; fixedCount++;
                    }
                    if (changed) r.sharedMaterials = ms;
                }
            Log.AppendLine("Материалов подставлено: " + fixedCount);
        }

        static bool Has(string n, params string[] keys) => keys.Any(n.Contains);

        // ---------------------------------------------------------------- Dungeon Master
        static void FixDungeonMaster(Scene s)
        {
            GameObject dm = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).FirstOrDefault(g => g.name == "NPC Dungeon Master");
            if (dm == null) { Log.AppendLine("Нет NPC Dungeon Master"); return; }

            // Старые компоненты жителя деревни — убираем (разговор теперь через систему NPC)
            foreach (MonoBehaviour mb in dm.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && (mb.GetType().Name == "VillagerInteractable" || mb.GetType().Name == "VillageBarks"))
                    Object.DestroyImmediate(mb);
            GameObject oldSystems = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Dungeon Systems");
            if (oldSystems != null) Object.DestroyImmediate(oldSystems);

            // Система разговоров NPC в сцене пыточной
            YarnProject project = AssetDatabase.LoadAssetAtPath<YarnProject>(NpcProject);
            GameObject prevSys = s.GetRootGameObjects().FirstOrDefault(g => g.name == "NPC Dialogue System");
            if (prevSys != null) Object.DestroyImmediate(prevSys);
            GameObject sys = new GameObject("NPC Dialogue System");
            SceneManager.MoveGameObjectToScene(sys, s);
            NPCDialogueSystem system = sys.AddComponent<NPCDialogueSystem>();
            GameObject runnerGo = new GameObject("NPC Dialogue Runner");
            runnerGo.transform.SetParent(sys.transform, false);
            NPCDialoguePresenter presenter = runnerGo.AddComponent<NPCDialoguePresenter>();
            presenter.nameFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_ThirdParty/Fonts/EBGaramond/EBGaramond-Bold.ttf");
            presenter.textFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_ThirdParty/Fonts/EBGaramond/EBGaramond-SemiBold.ttf");
            presenter.nameTagSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Game/HUD_Name_Tag.png");
            presenter.nameLineSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Game/HUD_Name_Line.png");
            InMemoryVariableStorage storage = runnerGo.AddComponent<InMemoryVariableStorage>();
            DialogueRunner runner = runnerGo.AddComponent<DialogueRunner>();
            var so = new SerializedObject(runner);
            so.FindProperty("yarnProject").objectReferenceValue = project;
            SerializedProperty p = so.FindProperty("autoStart"); if (p != null) p.boolValue = false;
            p = so.FindProperty("variableStorage"); if (p != null) p.objectReferenceValue = storage;
            so.ApplyModifiedPropertiesWithoutUndo();
            runner.DialoguePresenters = new DialoguePresenterBase[] { presenter };
            system.runner = runner;

            // Зона разговора
            Transform oldZone = dm.transform.Find("Talk Zone");
            if (oldZone != null) Object.DestroyImmediate(oldZone.gameObject);
            GameObject zone = new GameObject("Talk Zone");
            zone.transform.SetParent(dm.transform, false);
            zone.layer = 2;
            zone.tag = "Interactable";
            SphereCollider sphere = zone.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = new Vector3(0f, 1f, 0f);
            sphere.radius = 1.8f;
            NPCInteractable talk = zone.AddComponent<NPCInteractable>();
            talk.interactableText = "Говорить";
            talk.npcName = "Мастер подземелья";
            talk.startNode = "DungeonMaster_Start";
            talk.body = dm.transform;
            talk.radius = 1.8f;

            DungeonScene logic = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DungeonScene>(true)).FirstOrDefault();
            if (logic != null) { logic.runner = runner; EditorUtility.SetDirty(logic); }
            Log.AppendLine("Dungeon Master: разговор через NPC-систему, DungeonScene → новый раннер: " + (logic != null));
        }

        static void FixPortals(Scene s)
        {
            foreach (GameObject r in s.GetRootGameObjects())
            {
                foreach (LevelPortal portal in r.GetComponentsInChildren<LevelPortal>(true))
                {
                    portal.targetScene = "LocalOne";
                    portal.targetSpawn = "from_dungeon";
                    portal.hint = portal.hint.Contains("Наверх") ? "Наверх, в замок" : "Вернуться в замок";
                    EditorUtility.SetDirty(portal);
                }
                foreach (LevelSpawnPoint sp in r.GetComponentsInChildren<LevelSpawnPoint>(true))
                {
                    sp.id = "from_castle";
                    sp.gameObject.name = "Spawn: from_castle";
                    EditorUtility.SetDirty(sp);
                }
            }
            Log.AppendLine("Выходы пыточной → LocalOne/from_dungeon, точка входа from_castle");
        }

        // ---------------------------------------------------------------- entrance in LocalOne
        static void AddEntrance(Scene s)
        {
            GameObject old = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Dungeon Entrance");
            if (old != null) Object.DestroyImmediate(old);
            GameObject castle = s.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("CastleHouse"));
            if (castle == null) { Log.AppendLine("Нет CastleHouse в LocalOne"); return; }

            Bounds b = castle.GetComponentsInChildren<Renderer>().Select(r => r.bounds)
                .Aggregate((a, c) => { a.Encapsulate(c); return a; });
            // Стена замка с южной стороны: луч снаружи к центру на высоте человека
            Vector3 outside = new Vector3(b.center.x + b.extents.x * 0.35f, 0f, b.min.z - 12f);
            float groundY = Ground(outside, b.min.y + 1f);
            outside.y = groundY + 1.2f;
            Vector3 wallPoint = outside + Vector3.forward * 12f;
            Vector3 normal = Vector3.back;
            if (Physics.Raycast(outside, Vector3.forward, out RaycastHit hit, 40f, ~((1 << 2) | (1 << 8) | (1 << 9) | (1 << 10)), QueryTriggerInteraction.Ignore))
            {
                wallPoint = hit.point; normal = hit.normal; normal.y = 0f; normal.Normalize();
            }
            Vector3 doorPos = new Vector3(wallPoint.x, Ground(wallPoint + normal * 0.8f, groundY + 1.5f), wallPoint.z) + normal * 0.08f;
            Quaternion facing = Quaternion.LookRotation(normal);

            GameObject root = new GameObject("Dungeon Entrance");
            SceneManager.MoveGameObjectToScene(root, s);
            root.transform.SetPositionAndRotation(doorPos, facing);
            root.layer = 3;

            Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Models/FirstFloor/Materials/M_FirstFloor_Wood.mat");
            Material iron = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_Dungeon_Iron.mat");
            Material stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Models/FirstFloor/Materials/M_FirstFloor_Stone.mat");
            Block(root.transform, "Oak Door", new Vector3(0f, 1.15f, 0.06f), new Vector3(1.5f, 2.3f, 0.12f), wood);
            Block(root.transform, "Frame Left", new Vector3(-0.88f, 1.25f, 0.1f), new Vector3(0.26f, 2.6f, 0.3f), stone);
            Block(root.transform, "Frame Right", new Vector3(0.88f, 1.25f, 0.1f), new Vector3(0.26f, 2.6f, 0.3f), stone);
            Block(root.transform, "Lintel", new Vector3(0f, 2.62f, 0.1f), new Vector3(2.02f, 0.3f, 0.32f), stone);
            Block(root.transform, "Band Top", new Vector3(0f, 1.85f, 0.13f), new Vector3(1.45f, 0.08f, 0.02f), iron);
            Block(root.transform, "Band Bottom", new Vector3(0f, 0.5f, 0.13f), new Vector3(1.45f, 0.08f, 0.02f), iron);

            GameObject portalGo = new GameObject("Portal: Dungeon");
            portalGo.transform.SetParent(root.transform, false);
            portalGo.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            LevelPortal portal = portalGo.AddComponent<LevelPortal>();
            portal.targetScene = "Dungeon";
            portal.targetSpawn = "from_castle";
            portal.hint = "Спуститься в подвал";
            portal.radius = 1.3f;

            GameObject spawn = new GameObject("Spawn: from_dungeon");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.localPosition = new Vector3(0f, 0.05f, 3.2f);
            spawn.transform.localRotation = Quaternion.identity; // лицом от двери
            spawn.AddComponent<LevelSpawnPoint>().id = "from_dungeon";

            Log.AppendLine($"Вход в пыточную: дверь подвала у стены замка {doorPos}");
        }

        static void Block(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.layer = 3;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
        }

        static float Ground(Vector3 p, float fallback)
        {
            int mask = ~((1 << 2) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 14));
            if (Physics.Raycast(new Vector3(p.x, fallback + 3f, p.z), Vector3.down, out RaycastHit h, 40f, mask, QueryTriggerInteraction.Ignore))
                return h.point.y;
            return fallback;
        }

        // ---------------------------------------------------------------- build
        [MenuItem("Tools/SoulsLike/Build Windows")]
        public static void BuildWindows()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
            Directory.CreateDirectory(dir);
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(dir, "SoulsLike.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            string msg = $"result={report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize / (1024 * 1024)}MB time={report.summary.totalTime} path={opts.locationPathName}\nscenes: {string.Join(", ", opts.scenes)}";
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/build_report.txt"), msg);
            Debug.Log("[Build] " + msg);
        }
    }
}
