using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // Поля «что в руках» переехали в CharacterInventoryManager (общий с врагом)
    public class PlayerInventoryManager : CharacterInventoryManager
    {
        PlayerWeaponSlotManager weaponSlotManager;

        public List<WeaponItem> weaponInventory;
        // Нет в оригинале (там один расходник): все расходники игрока, ↓ переключает между ними
        public List<ConsumableItem> consumableInventory;

        QuickSlotUI quickSlotUI;

        private void Awake()
        {
            weaponSlotManager = GetComponentInChildren<PlayerWeaponSlotManager>();
            weaponInventory ??= new List<WeaponItem>();
            consumableInventory ??= new List<ConsumableItem>();
        }

        private void Start()
        {
            // В туториале просто берётся слот [0]. Здесь индекс тоже ставится в 0 — иначе при -1 первое
            // нажатие смены оружия снова выберет слот [0] и ничего не поменяет. Пустой слот → без оружия.
            currentRightWeaponIndex = weaponsInRightHandSlots[0] != null ? 0 : -1;
            currentLeftWeaponIndex = weaponsInLeftHandSlots[0] != null ? 0 : -1;
            rightWeapon = weaponsInRightHandSlots[0] != null ? weaponsInRightHandSlots[0] : weaponSlotManager.unarmedWeapon;
            leftWeapon = weaponsInLeftHandSlots[0] != null ? weaponsInLeftHandSlots[0] : weaponSlotManager.unarmedWeapon;
            weaponSlotManager.LoadWeaponOnSlot(rightWeapon, false);
            weaponSlotManager.LoadWeaponOnSlot(leftWeapon, true);

            // В туториале фляга полна при старте (позже — у костра)
            foreach (ConsumableItem consumable in consumableInventory)
            {
                if (consumable != null)
                    consumable.currentItemAmount = consumable.maxItemAmount;
            }

            if (currentConsumable == null && consumableInventory.Count > 0)
                currentConsumable = consumableInventory[0];

            if (currentConsumable != null && !consumableInventory.Contains(currentConsumable))
                consumableInventory.Insert(0, currentConsumable);

            UpdateConsumableUI();

            // EP128: чипы (кольца) включают свои эффекты при старте
            LoadRingEffects();
        }

        // ↓: следующий расходник из инвентаря
        public void ChangeConsumable()
        {
            consumableInventory.RemoveAll(item => item == null);

            if (consumableInventory.Count == 0)
                return;

            int index = consumableInventory.IndexOf(currentConsumable);
            currentConsumable = consumableInventory[(index + 1) % consumableInventory.Count];
            UpdateConsumableUI(true);
        }

        // Подобранный расходник попадает в инвентарь и сразу в ячейку
        public void AddConsumable(ConsumableItem consumable)
        {
            if (consumable == null)
                return;

            if (!consumableInventory.Contains(consumable))
                consumableInventory.Add(consumable);

            currentConsumable = consumable;
            UpdateConsumableUI();
        }

        public void UpdateConsumableUI(bool playSound = false)
        {
            if (quickSlotUI == null)
                quickSlotUI = FindFirstObjectByType<QuickSlotUI>(FindObjectsInactive.Include);

            if (quickSlotUI != null)
                quickSlotUI.UpdateCurrentConsumableIcon(currentConsumable, playSound);
        }

        public void ChangeRightWeapon()
        {
            currentRightWeaponIndex = currentRightWeaponIndex + 1;

            if (currentRightWeaponIndex == 0 && weaponsInRightHandSlots[0] != null)
            {
                rightWeapon = weaponsInRightHandSlots[currentRightWeaponIndex];
                weaponSlotManager.LoadWeaponOnSlot(weaponsInRightHandSlots[currentRightWeaponIndex], false);
            }
            else if (currentRightWeaponIndex == 0 && weaponsInRightHandSlots[0] == null)
            {
                currentRightWeaponIndex = currentRightWeaponIndex + 1;
            }
            else if (currentRightWeaponIndex == 1 && weaponsInRightHandSlots[1] != null)
            {
                rightWeapon = weaponsInRightHandSlots[currentRightWeaponIndex];
                weaponSlotManager.LoadWeaponOnSlot(weaponsInRightHandSlots[currentRightWeaponIndex], false);
            }
            else
            {
                currentRightWeaponIndex = currentRightWeaponIndex + 1;
            }

            if (currentRightWeaponIndex > weaponsInRightHandSlots.Length - 1)
            {
                currentRightWeaponIndex = -1;
                rightWeapon = weaponSlotManager.unarmedWeapon;
                weaponSlotManager.LoadWeaponOnSlot(weaponSlotManager.unarmedWeapon, false);
            }
        }

        public void ChangeLeftWeapon()
        {
            currentLeftWeaponIndex = currentLeftWeaponIndex + 1;

            if (currentLeftWeaponIndex == 0 && weaponsInLeftHandSlots[0] != null)
            {
                leftWeapon = weaponsInLeftHandSlots[currentLeftWeaponIndex];
                weaponSlotManager.LoadWeaponOnSlot(weaponsInLeftHandSlots[currentLeftWeaponIndex], true);
            }
            else if (currentLeftWeaponIndex == 0 && weaponsInLeftHandSlots[0] == null)
            {
                currentLeftWeaponIndex = currentLeftWeaponIndex + 1;
            }
            else if (currentLeftWeaponIndex == 1 && weaponsInLeftHandSlots[1] != null)
            {
                leftWeapon = weaponsInLeftHandSlots[currentLeftWeaponIndex];
                weaponSlotManager.LoadWeaponOnSlot(weaponsInLeftHandSlots[currentLeftWeaponIndex], true);
            }
            else
            {
                currentLeftWeaponIndex = currentLeftWeaponIndex + 1;
            }

            if (currentLeftWeaponIndex > weaponsInLeftHandSlots.Length - 1)
            {
                currentLeftWeaponIndex = -1;
                leftWeapon = weaponSlotManager.unarmedWeapon;
                weaponSlotManager.LoadWeaponOnSlot(weaponSlotManager.unarmedWeapon, true);
            }
        }
    }
}
