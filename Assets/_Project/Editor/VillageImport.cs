using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace SG {
    // Tools/SoulsLike/Bring Village Into Open Scene — переносит деревню из Village.unity в открытую сцену (LocalOne):
    //  - постройки (дома, рынок, большой зал, ферма, тренировочный двор, ворота, фонари), без земли, гор, скал и леса
    //    из Village — у карты свои;
    //  - жители с разговорами (Village.yarn) и репликами на ходу, снегопад;
    //  - окно разговора — NPCDialoguePresenter (с выбором ответа), как у Гарета.
    // Деревня ставится на ровное открытое место карты рядом с игроком, жители и отдельные постройки — на землю.
    // Village.unity не меняется. Повторный запуск заменяет перенесённую деревню.
    public static class VillageImport
    {
        const string SourcePath = "Assets/_Project/Scenes/Village.unity";
        const string FontsRoot = "Assets/_ThirdParty/Fonts/";
        const string GameArt = "Assets/_Project/Art/UI/Game/";
        static readonly HashSet<string> DropEnvironment = new HashSet<string>
            { "Ground (Snow)", "Hills", "Mountains", "Cliffs", "Snow Drifts", "Pine Forest", "Trodden Paths", "Frozen Pond" };
        // Группы, у которых каждый дочерний объект — отдельная постройка: ставим каждую на землю
        static readonly HashSet<string> SnapChildren = new HashSet<string> { "Houses", "Lanterns", "Market Square" };

        [MenuItem("Tools/SoulsLike/Bring Village Into Open Scene")]
        public static void Bring()
        {
            var log = new StringBuilder();
            Scene target = SceneManager.GetActiveScene();
            if (target.path == SourcePath) { Debug.LogError("Откройте сцену, в которую переносить деревню."); return; }

            foreach (string n in new[] { "Village", "Villagers", "Village Systems" })
            {
                GameObject old = target.GetRootGameObjects().FirstOrDefault(g => g.name == n);
                if (old != null) { Undo.DestroyObjectImmediate(old); log.AppendLine("Заменено: " + n); }
            }

            PlayerManager player = Object.FindAnyObjectByType<PlayerManager>();
            Vector3 near = player != null ? player.transform.position : Vector3.zero;

            Scene source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
            GameObject[] copies;
            try
            {
                GameObject[] roots = source.GetRootGameObjects()
                    .Where(g => g.name == "Environment" || g.name == "Villagers" || g.name == "Village Systems").ToArray();
                Selection.objects = roots;
                Unsupported.DuplicateGameObjectsUsingPasteboard();
                copies = Selection.gameObjects.Where(g => g.scene == source && !roots.Contains(g)).ToArray();
                foreach (GameObject c in copies)
                {
                    c.name = System.Text.RegularExpressions.Regex.Replace(c.name, @" \(\d+\)$", "");
                    if (c.name == "Environment")
                    {
                        c.name = "Village";
                        foreach (Transform ch in c.transform.Cast<Transform>().ToArray())
                            if (DropEnvironment.Contains(ch.name)) Object.DestroyImmediate(ch.gameObject);
                    }
                    SceneManager.MoveGameObjectToScene(c, target);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(source, true);
            }
            SceneManager.SetActiveScene(target);

            GameObject village = copies.First(c => c.name == "Village");
            GameObject villagers = copies.First(c => c.name == "Villagers");
            GameObject systems = copies.First(c => c.name == "Village Systems");

            // Ровное место под всю деревню
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            foreach (Renderer r in village.GetComponentsInChildren<Renderer>(true).Concat(villagers.GetComponentsInChildren<Renderer>(true)))
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Vector3 hub = FindFlat(near, b, log);
            log.AppendLine($"Деревня: {hub} (размер {b.size.x:0}×{b.size.z:0} м)");

            // Исходные позиции до переноса
            // Точка, под которой ищется земля: центр рендереров объекта (у групп пивот бывает в начале координат)
            var snaps = new List<(Transform t, Vector3 src, Vector3 probe)>();
            void AddSnap(Transform t) => snaps.Add((t, t.position, CenterOf(t)));
            foreach (Transform group in village.transform)
            {
                if (SnapChildren.Contains(group.name))
                    foreach (Transform ch in group) AddSnap(ch);
                else AddSnap(group);
            }
            foreach (Transform v in villagers.transform) AddSnap(v);

            foreach (GameObject root in copies)
                root.transform.position = new Vector3(hub.x, hub.y, hub.z) + root.transform.position;
            foreach (var (t, src, probe) in snaps.OrderBy(s => Depth(s.t)))
            {
                float ground = GroundY(new Vector3(hub.x + probe.x, 0f, hub.z + probe.z), hub.y);
                t.position = new Vector3(hub.x + src.x, ground + src.y, hub.z + src.z);
            }

            // Окно разговора с выбором ответов — как у Гарета
            foreach (DialogueRunner runner in systems.GetComponentsInChildren<DialogueRunner>(true))
            {
                foreach (var old in runner.GetComponents<SeraphimaDialoguePresenter>()) Object.DestroyImmediate(old);
                NPCDialoguePresenter presenter = runner.GetComponent<NPCDialoguePresenter>();
                if (presenter == null) presenter = runner.gameObject.AddComponent<NPCDialoguePresenter>();
                presenter.nameFont = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + "EBGaramond/EBGaramond-Bold.ttf");
                presenter.textFont = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + "EBGaramond/EBGaramond-SemiBold.ttf");
                presenter.nameTagSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GameArt + "HUD_Name_Tag.png");
                presenter.nameLineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GameArt + "HUD_Name_Line.png");
                runner.DialoguePresenters = new DialoguePresenterBase[] { presenter };
                EditorUtility.SetDirty(runner);
                log.AppendLine("Окно разговоров жителей: NPCDialoguePresenter");
            }

            // Пропавшие ссылки (ассеты, которых нет в проекте)
            int missing = 0;
            foreach (GameObject root in copies)
                foreach (Component c in root.GetComponentsInChildren<Component>(true))
                {
                    if (c == null) { missing++; continue; }
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                        {
                            missing++;
                            if (missing <= 20) log.AppendLine($"  нет ссылки: {c.name} [{c.GetType().Name}].{it.propertyPath}");
                        }
                }
            log.AppendLine("Пропавших ссылок: " + missing);

            foreach (GameObject c in copies) Undo.RegisterCreatedObjectUndo(c, "Bring Village");
            EditorSceneManager.MarkSceneDirty(target);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/village.txt"), log.ToString());
            Debug.Log("[Village]\n" + log);
        }

        static Vector3 FindFlat(Vector3 near, Bounds layout, StringBuilder log)
        {
            Vector3 best = near; float bestScore = float.MaxValue;
            for (float r = 40f; r <= 260f; r += 10f)
            {
                for (float a = 0f; a < 360f; a += 12f)
                {
                    Vector3 c = near + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    float lo = float.MaxValue, hi = float.MinValue; int blocked = 0;
                    for (int ix = 0; ix <= 8; ix++)
                        for (int iz = 0; iz <= 8; iz++)
                        {
                            Vector3 p = c + new Vector3(Mathf.Lerp(layout.min.x, layout.max.x, ix / 8f), 0f, Mathf.Lerp(layout.min.z, layout.max.z, iz / 8f));
                            if (!Physics.Raycast(new Vector3(p.x, 500f, p.z), Vector3.down, out RaycastHit h, 1000f, ~0, QueryTriggerInteraction.Ignore)
                                || !(h.collider is MeshCollider || h.collider is TerrainCollider) || !(h.collider.name.Contains("Landscape") || h.collider is TerrainCollider))
                            { blocked++; continue; }
                            lo = Mathf.Min(lo, h.point.y); hi = Mathf.Max(hi, h.point.y);
                        }
                    if (blocked > 6) continue;
                    float score = r * 0.2f + (hi - lo) * 10f + blocked * 5f;
                    if (score < bestScore) { bestScore = score; best = new Vector3(c.x, (lo + hi) * 0.5f, c.z); }
                }
            }
            if (bestScore == float.MaxValue) log.AppendLine("Ровного места не нашлось — деревня у игрока");
            return best;
        }

        static float GroundY(Vector3 p, float fallback)
        {
            int mask = ~((1 << 2) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 14));
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, 500f, p.z), Vector3.down, 1000f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.name.Contains("Landscape") || h.collider is TerrainCollider)
                    return h.point.y;
            return fallback;
        }

        static Vector3 CenterOf(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return t.position;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        static int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }
    }
}
