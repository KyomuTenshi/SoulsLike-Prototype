using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SG {
    // Tools/SoulsLike/Transfer TestLocation Into Open Scene
    // Копирует из TestLocation в открытую сцену всё, кроме тестовой геометрии (Environment) и света:
    // интерфейс, музыку, сохранения/костёр, сундук, лифт, подбираемые предметы, задания, системы Серафимы,
    // NPC и диалоги, врагов, манекен, меч. Копирование идёт одной группой (как Ctrl+D), поэтому ссылки
    // между объектами (игрок ↔ интерфейс, задания ↔ враги, Гарет ↔ его задание) сохраняются.
    //  - Игрок и камера берутся из TestLocation (там к ним подключён интерфейс и плащ) и ставятся на место
    //    прежнего игрока открытой сцены; прежние игрок и камера выключаются (не удаляются).
    //  - Серафима-компаньон — рядом с игроком.
    //  - Остальное переносится на ровную открытую площадку рядом с игроком, с той же раскладкой, что в TestLocation,
    //    и каждый объект ставится на землю.
    // TestLocation не меняется (открывается дополнительно и закрывается без сохранения).
    public static class SceneTransfer
    {
        const string SourcePath = "Assets/_Project/Scenes/Test/TestLocation.unity";
        static readonly HashSet<string> Skip = new HashSet<string> { "Environment", "Directional Light", "Main Camera" };
        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Tools/SoulsLike/Transfer TestLocation Into Open Scene")]
        public static void Transfer()
        {
            Log.Clear();
            Scene target = SceneManager.GetActiveScene();
            if (target.path == SourcePath) { Debug.LogError("Откройте сцену, в которую переносить (не TestLocation)."); return; }

            // Прежние игрок и камера целевой сцены — их место станет точкой появления
            GameObject oldPlayer = FindRoot(target, go => go.GetComponent<PlayerManager>() != null);
            GameObject oldCamera = FindRoot(target, go => go.GetComponent<CameraHandler>() != null);
            Vector3 spawnPos = oldPlayer != null ? oldPlayer.transform.position : Vector3.zero;
            Quaternion spawnRot = oldPlayer != null ? oldPlayer.transform.rotation : Quaternion.identity;

            Scene source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = source.GetRootGameObjects().Where(g => !Skip.Contains(g.name)).ToArray();
                // Исходные мировые позиции (в TestLocation пол на высоте 0, игрок в начале координат)
                var srcPlayer = roots.FirstOrDefault(g => g.GetComponent<PlayerManager>() != null);
                Vector3 srcOrigin = srcPlayer != null ? srcPlayer.transform.position : Vector3.zero;

                Selection.objects = roots;
                Unsupported.DuplicateGameObjectsUsingPasteboard();
                GameObject[] copies = Selection.gameObjects.Where(g => g.scene == source && !roots.Contains(g)).ToArray();
                if (copies.Length != roots.Length)
                    Log.AppendLine($"ВНИМАНИЕ: скопировано {copies.Length} из {roots.Length}");
                foreach (GameObject c in copies)
                {
                    c.name = StripCopySuffix(c.name);
                    SceneManager.MoveGameObjectToScene(c, target);
                }
                EditorSceneManager.CloseScene(source, true);
                source = default;
                SceneManager.SetActiveScene(target);

                copies = RemoveTestOnly(copies);
                Place(copies, srcOrigin, spawnPos, spawnRot, oldPlayer, oldCamera);
            }
            finally
            {
                if (source.IsValid() && source.isLoaded)
                    EditorSceneManager.CloseScene(source, true);
            }

            EditorSceneManager.MarkSceneDirty(target);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/transfer.txt"), Log.ToString());
            Debug.Log("[Transfer] Готово. Отчёт: Temp/transfer.txt\n" + Log);
        }

        // Тестовое, что без TestLocation не работает или не нужно в игре:
        //  - Training Dummy (скрипты из Gameplay/Testing),
        //  - Elevator (рассчитан на тестовую платформу Elevator Upper Landing).
        [MenuItem("Tools/SoulsLike/Remove Test-Only Objects From Open Scene")]
        public static void RemoveTestOnlyFromOpenScene()
        {
            Log.Clear();
            RemoveTestOnly(SceneManager.GetActiveScene().GetRootGameObjects());
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/transfer.txt"), Log.ToString());
            Debug.Log("[Transfer] " + Log);
        }

        static GameObject[] RemoveTestOnly(GameObject[] roots)
        {
            var keep = new List<GameObject>();
            foreach (GameObject r in roots)
            {
                if (r.GetComponent<TrainingDummyManager>() != null)
                {
                    Log.AppendLine("Убрано (тестовое): " + r.name);
                    Undo.DestroyObjectImmediate(r);
                    continue;
                }
                foreach (Component c in r.GetComponentsInChildren<ElevatorInteractable>(true).Cast<Component>().ToArray())
                {
                    if (c == null) continue;
                    Log.AppendLine("Убрано (тестовое): " + r.name + "/" + c.gameObject.name);
                    Undo.DestroyObjectImmediate(c.gameObject);
                }
                keep.Add(r);
            }
            return keep.ToArray();
        }

        // Арена босса из TestLocation (босс, туман, триггер начала боя) — в World открытой сцены,
        // с той же раскладкой относительно World, каждый объект на землю
        [MenuItem("Tools/SoulsLike/Transfer Boss Arena Into Open Scene")]
        public static void TransferBossArena()
        {
            Log.Clear();
            Scene target = SceneManager.GetActiveScene();
            GameObject world = FindRoot(target, g => g.name == "World");
            if (world == null) { Debug.LogError("[Transfer] В открытой сцене нет World"); return; }
            Scene source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
            try
            {
                GameObject srcWorld = source.GetRootGameObjects().First(g => g.name == "World");
                WorldEventManager arena = srcWorld.GetComponentInChildren<WorldEventManager>(true);
                var srcLocal = new Dictionary<string, Vector3>();
                foreach (Transform t in arena.transform)
                    srcLocal[t.name] = srcWorld.transform.InverseTransformPoint(t.position);
                Vector3 arenaLocal = srcWorld.transform.InverseTransformPoint(arena.transform.position);

                Selection.objects = new Object[] { arena.gameObject };
                Unsupported.DuplicateGameObjectsUsingPasteboard();
                GameObject copy = Selection.activeGameObject;
                copy.name = StripCopySuffix(copy.name);
                copy.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(copy, target);
                EditorSceneManager.CloseScene(source, true);
                source = default;

                copy.transform.SetParent(world.transform, false);
                copy.transform.localPosition = arenaLocal;
                foreach (Transform t in copy.transform)
                {
                    if (!srcLocal.TryGetValue(t.name, out Vector3 l)) continue;
                    Vector3 p = world.transform.TransformPoint(new Vector3(l.x, 0f, l.z));
                    p.y = GroundY(p, world.transform.position.y) + l.y;
                    t.position = p;
                    Log.AppendLine($"  {t.name} → {p}");
                }
                Undo.RegisterCreatedObjectUndo(copy, "Transfer Boss Arena");
                EditorSceneManager.MarkSceneDirty(target);
                Log.Insert(0, "Арена босса перенесена в World:\n");
            }
            finally
            {
                if (source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
            }
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/transfer.txt"), Log.ToString());
            Debug.Log("[Transfer] " + Log);
        }

        // Арену — к остальному перенесённому миру: точка отсчёта берётся от костра (Access Point),
        // который в TestLocation стоял в (-6, 0, -8) относительно World
        [MenuItem("Tools/SoulsLike/Move Boss Arena Next To Access Point")]
        public static void MoveArenaToHub()
        {
            Scene target = SceneManager.GetActiveScene();
            GameObject world = FindRoot(target, g => g.name == "World");
            WorldEventManager arena = world != null ? world.GetComponentInChildren<WorldEventManager>(true) : null;
            Transform ap = world != null ? world.transform.Find("Access Point") : null;
            if (arena == null || ap == null) { Debug.LogError("[Transfer] Нет арены или костра в World"); return; }
            Vector3 origin = ap.position - new Vector3(-6f, 0f, -8f);
            var sb = new StringBuilder("Арена босса у костра:\n");
            Undo.RecordObject(arena.transform, "Move arena");
            var kids = arena.transform.Cast<Transform>().Select(t => (t, rel: t.position - arena.transform.position, h: t.position.y - GroundY(t.position, t.position.y))).ToList();
            arena.transform.position = new Vector3(origin.x, GroundY(origin, origin.y), origin.z);
            foreach (var (t, rel, h) in kids)
            {
                Undo.RecordObject(t, "Move arena");
                Vector3 p = new Vector3(origin.x + rel.x, 0f, origin.z + rel.z);
                p.y = GroundY(p, origin.y) + h;
                t.position = p;
                sb.AppendLine($"  {t.name} → {p}");
            }
            EditorSceneManager.MarkSceneDirty(target);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/transfer.txt"), sb.ToString());
            Debug.Log("[Transfer] " + sb);
        }

        static void Place(GameObject[] copies, Vector3 srcOrigin, Vector3 spawnPos, Quaternion spawnRot, GameObject oldPlayer, GameObject oldCamera)
        {
            GameObject player = copies.FirstOrDefault(g => g.GetComponent<PlayerManager>() != null);
            GameObject camera = copies.FirstOrDefault(g => g.GetComponent<CameraHandler>() != null);
            GameObject companion = copies.FirstOrDefault(g => g.name.StartsWith("Seraphima") && g.GetComponent<CharacterManager>() != null);

            // Что будет стоять на земле: корни с позицией и прямые дети World (костёр, сундук, лифт, предметы…)
            var placed = new List<(Transform t, Vector3 src)>();
            foreach (GameObject root in copies)
            {
                if (root == player || root == camera || root == companion) continue;
                if (root.GetComponent<RectTransform>() != null) continue;
                placed.Add((root.transform, root.transform.position));
                if (root.name == "World" || root.name == "Seraphima Systems")
                    foreach (Transform child in root.transform)
                        if (!(child is RectTransform) && child.GetComponent<Canvas>() == null)
                            placed.Add((child, child.position));
                // Враги внутри групп (например, враги обучения Серафимы)
                foreach (CharacterManager cm in root.GetComponentsInChildren<CharacterManager>(true))
                    if (cm.transform != root.transform && !placed.Any(p => p.t == cm.transform))
                        placed.Add((cm.transform, cm.transform.position));
            }

            Vector3 hub = FindHub(spawnPos, placed.Select(p => p.src - srcOrigin).ToList());
            Log.AppendLine($"Точка появления игрока: {spawnPos}; площадка для врагов и мира: {hub}");

            // Родители раньше детей: позиции детей считаются от их исходных мировых координат
            foreach (var (t, src) in placed.OrderBy(p => Depth(p.t)))
            {
                Vector3 rel = src - srcOrigin;
                Vector3 p = new Vector3(hub.x + rel.x, 0f, hub.z + rel.z);
                p.y = GroundY(p, hub.y) + rel.y;
                t.position = p;
            }
            foreach (var (t, _) in placed.Where(p => p.t.parent == null))
                Log.AppendLine($"  {t.name} → {t.position}");

            if (player != null)
            {
                player.transform.SetPositionAndRotation(spawnPos, spawnRot);
                Log.AppendLine($"Игрок из TestLocation (с интерфейсом и плащом) → {spawnPos}");
            }
            if (camera != null)
            {
                camera.transform.position = oldCamera != null ? oldCamera.transform.position : spawnPos;
                camera.transform.rotation = oldCamera != null ? oldCamera.transform.rotation : spawnRot;
            }
            if (companion != null)
            {
                Vector3 p = spawnPos + spawnRot * new Vector3(1.4f, 0f, -1.4f);
                p.y = FloorBelow(p + Vector3.up * 1.5f, spawnPos.y);
                companion.transform.SetPositionAndRotation(p, spawnRot);
                Log.AppendLine($"Серафима-компаньон → {p}");
            }

            foreach (GameObject old in new[] { oldPlayer, oldCamera })
            {
                if (old == null) continue;
                Undo.RecordObject(old, "Disable old");
                old.SetActive(false);
                if (!old.name.EndsWith("(old)")) old.name += " (old)";
                Log.AppendLine($"Выключен прежний объект: {old.name}");
            }
            foreach (GameObject c in copies)
                Undo.RegisterCreatedObjectUndo(c, "Transfer TestLocation");
            Log.AppendLine("Перенесено: " + string.Join(", ", copies.Select(c => c.name)));
        }

        // Ровная открытая площадка рядом с точкой появления: под всей раскладкой — земля карты,
        // без зданий и стен, перепад высот небольшой
        static Vector3 FindHub(Vector3 near, List<Vector3> layout)
        {
            float minX = layout.Min(v => v.x) - 4f, maxX = layout.Max(v => v.x) + 4f;
            float minZ = layout.Min(v => v.z) - 4f, maxZ = layout.Max(v => v.z) + 4f;
            Vector3 best = near; float bestScore = float.MaxValue;
            for (float r = 25f; r <= 200f; r += 7.5f)
            {
                for (float a = 0f; a < 360f; a += 15f)
                {
                    Vector3 c = near + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    float lo = float.MaxValue, hi = float.MinValue; int blocked = 0;
                    for (int ix = 0; ix <= 8; ix++)
                        for (int iz = 0; iz <= 8; iz++)
                        {
                            Vector3 p = c + new Vector3(Mathf.Lerp(minX, maxX, ix / 8f), 0f, Mathf.Lerp(minZ, maxZ, iz / 8f));
                            if (!Physics.Raycast(new Vector3(p.x, 400f, p.z), Vector3.down, out RaycastHit h, 800f, ~0, QueryTriggerInteraction.Ignore)
                                || !IsTerrain(h.collider)) { blocked++; continue; }
                            lo = Mathf.Min(lo, h.point.y); hi = Mathf.Max(hi, h.point.y);
                        }
                    if (blocked > 3 || hi - lo > 5f) continue;
                    float score = r + (hi - lo) * 10f;
                    if (score < bestScore) { bestScore = score; best = new Vector3(c.x, (lo + hi) * 0.5f, c.z); }
                }
                if (bestScore < float.MaxValue) break;
            }
            if (bestScore == float.MaxValue) Log.AppendLine("Ровная площадка не нашлась — объекты поставлены у игрока");
            return best;
        }

        static bool IsTerrain(Collider c) => c is MeshCollider mc && (c.name.Contains("Landscape") || c.name.Contains("Terrain")) || c is TerrainCollider;

        static float GroundY(Vector3 p, float fallback)
        {
            if (Physics.Raycast(new Vector3(p.x, 400f, p.z), Vector3.down, out RaycastHit h, 800f, ~0, QueryTriggerInteraction.Ignore))
                return h.point.y;
            return fallback;
        }

        static float FloorBelow(Vector3 from, float fallback)
        {
            if (Physics.Raycast(from, Vector3.down, out RaycastHit h, 4f, ~0, QueryTriggerInteraction.Ignore))
                return h.point.y;
            return fallback;
        }

        static int Depth(Transform t) { int d = 0; while (t.parent != null) { t = t.parent; d++; } return d; }

        static GameObject FindRoot(Scene s, System.Func<GameObject, bool> pred) =>
            s.GetRootGameObjects().FirstOrDefault(g => g.activeSelf && pred(g));

        static string StripCopySuffix(string n)
        {
            var m = System.Text.RegularExpressions.Regex.Match(n, @"^(.*?)( \(\d+\)| \d+)$");
            return m.Success ? m.Groups[1].Value : n;
        }
    }
}
