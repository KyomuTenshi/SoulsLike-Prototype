using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace SG {
    // Переходы между уровнями через входы на карте (LevelPortal → LevelSpawnPoint в другой сцене).
    // Экран загрузки переживает смену сцены; переменные Yarn каждой сцены запоминаются при уходе и
    // возвращаются при повторном входе — жители помнят разговоры, а пыточная остаётся открытой.
    public static class LevelTravel
    {
        static string pendingSpawn;
        static bool busy;
        static readonly Dictionary<string, (Dictionary<string, float>, Dictionary<string, string>, Dictionary<string, bool>)> savedVariables =
            new Dictionary<string, (Dictionary<string, float>, Dictionary<string, string>, Dictionary<string, bool>)>();

        public static bool Busy => busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            pendingSpawn = null;
            busy = false;
            savedVariables.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static void Go(string scene, string spawnId)
        {
            if (busy || string.IsNullOrEmpty(scene))
                return;
            busy = true;
            LevelFader.Instance.StartCoroutine(Travel(scene, spawnId));
        }

        static IEnumerator Travel(string scene, string spawnId)
        {
            PlayerManager player = Object.FindFirstObjectByType<PlayerManager>();
            InputHandler input = player != null ? player.GetComponent<InputHandler>() : null;
            if (input != null)
                input.enabled = false;

            // Экран загрузки игры (тот же, что в главном меню); переменные Yarn запоминаются перед сменой сцены
            string from = SceneManager.GetActiveScene().name;
            pendingSpawn = spawnId;
            yield return LevelFader.Instance.Load(scene, () => SaveVariables(from));
            busy = false;
        }

        static void SaveVariables(string sceneName)
        {
            DialogueRunner runner = Object.FindFirstObjectByType<DialogueRunner>();
            if (runner == null)
                return;
            var (floats, strings, bools) = runner.VariableStorage.GetAllVariables();
            savedVariables[sceneName] = (new Dictionary<string, float>(floats), new Dictionary<string, string>(strings), new Dictionary<string, bool>(bools));
        }

        // После Awake объектов новой сцены, но до их Start
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (savedVariables.TryGetValue(scene.name, out var vars))
                foreach (DialogueRunner runner in Object.FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None))
                    runner.VariableStorage.SetAllVariables(
                        new Dictionary<string, float>(vars.Item1), new Dictionary<string, string>(vars.Item2), new Dictionary<string, bool>(vars.Item3));

            if (string.IsNullOrEmpty(pendingSpawn))
                return;
            string id = pendingSpawn;
            pendingSpawn = null;
            foreach (LevelSpawnPoint spawn in Object.FindObjectsByType<LevelSpawnPoint>(FindObjectsSortMode.None))
            {
                if (spawn.id != id)
                    continue;
                PlayerManager player = Object.FindFirstObjectByType<PlayerManager>();
                if (player != null)
                {
                    Teleport(player.transform, spawn.transform.position, Quaternion.Euler(0f, spawn.transform.eulerAngles.y, 0f));
                    if (CameraHandler.singleton != null)
                        CameraHandler.singleton.SnapBehind(player.transform);
                }
                return;
            }
            Debug.LogWarning($"[LevelTravel] В сцене {scene.name} нет точки появления «{id}»");
        }

        static void Teleport(Transform t, Vector3 position, Quaternion rotation)
        {
            CharacterController controller = t.GetComponent<CharacterController>();
            bool was = controller != null && controller.enabled;
            if (controller != null)
                controller.enabled = false;
            t.SetPositionAndRotation(position, rotation);
            if (controller != null)
                controller.enabled = was;
        }
    }
}
