using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SG {
    // Tools/SoulsLike/Debug/Scene Reference Report — только чтение. Отчёт в Temp/scene_refs.txt:
    //  1) в TestLocation: какие объекты ссылаются на какие (между корнями сцены), особенно на тестовую геометрию;
    //  2) в открытой сцене: пропавшие ссылки (Missing) у компонентов.
    public static class SceneReferenceReport
    {
        const string SourcePath = "Assets/_Project/Scenes/Test/TestLocation.unity";

        [MenuItem("Tools/SoulsLike/Debug/Scene Reference Report")]
        public static void Report()
        {
            var sb = new StringBuilder();
            Scene active = SceneManager.GetActiveScene();

            sb.AppendLine("=== Пропавшие ссылки в открытой сцене " + active.name);
            foreach (GameObject root in active.GetRootGameObjects())
                foreach (Component c in root.GetComponentsInChildren<Component>(true))
                {
                    if (c == null) { sb.AppendLine($"  missing script on {root.name}"); continue; }
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                            sb.AppendLine($"  MISSING {Path(c.transform)} [{c.GetType().Name}].{it.propertyPath}");
                }

            bool wasLoaded = SceneManager.GetSceneByPath(SourcePath).isLoaded;
            Scene src = wasLoaded ? SceneManager.GetSceneByPath(SourcePath) : EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
            try
            {
                var rootOf = new Dictionary<Transform, string>();
                foreach (GameObject r in src.GetRootGameObjects())
                    foreach (Transform t in r.GetComponentsInChildren<Transform>(true)) rootOf[t] = r.name;

                sb.AppendLine("\n=== Ссылки между корнями TestLocation (кто → на что)");
                var lines = new SortedSet<string>();
                foreach (GameObject r in src.GetRootGameObjects())
                    foreach (Component c in r.GetComponentsInChildren<Component>(true))
                    {
                        if (c == null || c is Transform) continue;
                        var so = new SerializedObject(c);
                        var it = so.GetIterator();
                        while (it.NextVisible(true))
                        {
                            if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                            Transform tt = it.objectReferenceValue is GameObject g ? g.transform : (it.objectReferenceValue as Component)?.transform;
                            if (tt == null || !rootOf.TryGetValue(tt, out string targetRoot) || targetRoot == r.name) continue;
                            lines.Add($"  {r.name} :: {Path(c.transform)} [{c.GetType().Name}].{it.propertyPath} → {targetRoot} :: {Path(tt)}");
                        }
                    }
                foreach (string l in lines) sb.AppendLine(l);

                sb.AppendLine("\n=== Состав World и Environment (верхние уровни)");
                foreach (GameObject r in src.GetRootGameObjects().Where(g => g.name == "World" || g.name == "Environment"))
                    foreach (Transform ch in r.transform)
                        sb.AppendLine($"  {r.name}/{ch.name}  comps=[{string.Join(", ", ch.GetComponents<Component>().Where(x => x != null && !(x is Transform)).Select(x => x.GetType().Name))}]");
            }
            finally
            {
                if (!wasLoaded) EditorSceneManager.CloseScene(src, true);
            }
            File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/scene_refs.txt"), sb.ToString());
            Debug.Log("[Refs] Отчёт: Temp/scene_refs.txt");
        }

        static string Path(Transform t)
        {
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
