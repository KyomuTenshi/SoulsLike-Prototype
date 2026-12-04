using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SG {
    // Состояние мира, которое попадает в сохранение: подобранные предметы и открытые сундуки.
    // Объект узнаётся по сцене, имени и стартовой позиции — ID не нужно задавать вручную.
    // При каждой загрузке сцены список очищается; после загрузки сохранения его заполняет PlayerManager.
    public static class WorldState
    {
        static readonly HashSet<string> looted = new HashSet<string>();
        static readonly HashSet<string> opened = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            looted.Clear();
            opened.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;
            looted.Clear();
            opened.Clear();
        }

        public static string MakeId(Component component)
        {
            Vector3 p = component.transform.position;
            return $"{component.gameObject.scene.name}/{component.name}/{Mathf.RoundToInt(p.x * 10)}_{Mathf.RoundToInt(p.y * 10)}_{Mathf.RoundToInt(p.z * 10)}";
        }

        public static void MarkLooted(string id) { if (!string.IsNullOrEmpty(id)) looted.Add(id); }
        public static void MarkOpened(string id) { if (!string.IsNullOrEmpty(id)) opened.Add(id); }
        public static bool IsLooted(string id) => !string.IsNullOrEmpty(id) && looted.Contains(id);
        public static bool IsOpened(string id) => !string.IsNullOrEmpty(id) && opened.Contains(id);

        public static void WriteTo(CharacterSaveData data)
        {
            data.lootedItems = new List<string>(looted);
            data.openedChests = new List<string>(opened);
        }

        // После загрузки сохранения: подобранное исчезает, открытые сундуки остаются открытыми
        public static void ApplyFrom(CharacterSaveData data)
        {
            looted.Clear();
            opened.Clear();
            if (data.lootedItems != null) looted.UnionWith(data.lootedItems);
            if (data.openedChests != null) opened.UnionWith(data.openedChests);

            foreach (WeaponPickUp pickUp in Object.FindObjectsByType<WeaponPickUp>(FindObjectsSortMode.None))
                if (IsLooted(pickUp.WorldId))
                    Object.Destroy(pickUp.gameObject);

            foreach (OpenChest chest in Object.FindObjectsByType<OpenChest>(FindObjectsSortMode.None))
                if (IsOpened(chest.WorldId))
                    chest.RestoreOpened();
        }
    }
}
