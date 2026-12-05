using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace SG {
    // Tools/SoulsLike/Bake NavMesh For Open Scene — карта проходимости для врагов и компаньона.
    // Собирается по коллайдерам слоёв Default и Environment (земля карты, замок, мебель), без персонажей,
    // хитбоксов и триггеров. Данные сохраняются рядом со сценой: <папка сцены>/<имя сцены>/NavMesh.asset.
    public static class NavMeshBaker
    {
        [MenuItem("Tools/SoulsLike/Bake NavMesh For Open Scene")]
        public static void Bake()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogError("[NavMesh] Сначала сохраните сцену"); return; }

            NavMeshSurface surface = null;
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                surface = r.GetComponentInChildren<NavMeshSurface>(true);
                if (surface != null) break;
            }
            if (surface == null)
            {
                GameObject go = new GameObject("NavMesh");
                Undo.RegisterCreatedObjectUndo(go, "NavMesh");
                surface = go.AddComponent<NavMeshSurface>();
            }
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << 0) | (1 << 3);
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true;
            surface.minRegionArea = 2f;

            var t = System.Diagnostics.Stopwatch.StartNew();
            surface.BuildNavMesh();
            if (surface.navMeshData == null) { Debug.LogError("[NavMesh] Не удалось собрать"); return; }

            string dir = Path.Combine(Path.GetDirectoryName(scene.path), scene.name).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(scene.path).Replace('\\', '/'), scene.name);
            string path = dir + "/NavMesh.asset";
            NavMeshData data = surface.navMeshData;
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            surface.AddData();
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(scene);

            var tri = NavMesh.CalculateTriangulation();
            int ok = 0, total = 0;
            foreach (GameObject r in scene.GetRootGameObjects())
                foreach (NavMeshAgent a in r.GetComponentsInChildren<NavMeshAgent>(true))
                {
                    total++;
                    if (NavMesh.SamplePosition(a.transform.position, out _, 2f, NavMesh.AllAreas)) ok++;
                    else Debug.LogWarning($"[NavMesh] {a.transform.root.name}/{a.name} стоит не на NavMesh ({a.transform.position})");
                }
            string msg = $"[NavMesh] Готово за {t.Elapsed.TotalSeconds:0}s: треугольников {tri.indices.Length / 3}, агентов на NavMesh {ok}/{total}. {path}";
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/navmesh.txt"), msg);
            Debug.Log(msg);
        }
    }
}
