using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // EP122: всё, что сохраняется о персонаже. Обычный класс (не MonoBehaviour), чтобы JsonUtility мог записать его в файл.
    // Брони в проекте нет; вместо душ — уровень, опыт и деньги (NieR).
    [System.Serializable]
    public class CharacterSaveData
    {
        [Header("Progress")]
        public int characterLevel = 1;
        public int currentExperience;
        public int gold;
        public int healthLevel;
        public int currentHealth;

        // EP124: экипировка хранится по ID предметов (сам ScriptableObject в файл не запишешь). -1 — слот пуст
        [Header("Equipment")]
        public int currentRightHandWeaponID = -1;
        public int currentLeftHandWeaponID = -1;

        [Header("World Coordinates")]
        public float xPosition;
        public float yPosition;
        public float zPosition;
        public float yRotation;

        // Включённые точки доступа (по имени объекта на сцене)
        [Header("World")]
        public List<string> activatedAccessPoints = new List<string>();
        // Подобранные предметы и открытые сундуки (WorldState)
        public List<string> lootedItems = new List<string>();
        public List<string> openedChests = new List<string>();

        // Всё оружие в инвентаре (ID), не только то, что в руках
        [Header("Inventory")]
        public List<int> weaponInventoryIDs = new List<int>();
    }
}
