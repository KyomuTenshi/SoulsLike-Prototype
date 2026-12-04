using UnityEngine;

namespace SG {
    public class EquipmentWindowUI : MonoBehaviour
    {
        public WeaponEquipmentSlotUI[] weaponEquipmentSlotsUI;

        // Слоты брони (EP97–98) придут вместе с бронёй

        public void LoadWeaponsOnEquipmentScreen(PlayerInventoryManager playerInventory)
        {
            // Игрока в сцене может не быть (пустая локация, главное меню): тогда показывать нечего
            if (playerInventory == null)
                return;

            // Слоты назначены в инспекторе. Если массив забыли заполнить, ищем их сами (в туториале — в Start).
            // Не в Start: окно выключено в сцене, и его Start не вызовется раньше UIManager.Start.
            if (weaponEquipmentSlotsUI == null || weaponEquipmentSlotsUI.Length == 0)
                weaponEquipmentSlotsUI = GetComponentsInChildren<WeaponEquipmentSlotUI>(true);

            for (int i = 0; i < weaponEquipmentSlotsUI.Length; i++)
            {
                if (weaponEquipmentSlotsUI[i].rightHandSlot01)
                {
                    weaponEquipmentSlotsUI[i].AddItem(playerInventory.weaponsInRightHandSlots[0]);
                }
                else if (weaponEquipmentSlotsUI[i].rightHandSlot02)
                {
                    weaponEquipmentSlotsUI[i].AddItem(playerInventory.weaponsInRightHandSlots[1]);
                }
                else if (weaponEquipmentSlotsUI[i].leftHandSlot01)
                {
                    weaponEquipmentSlotsUI[i].AddItem(playerInventory.weaponsInLeftHandSlots[0]);
                }
                else if (weaponEquipmentSlotsUI[i].leftHandSlot02)
                {
                    weaponEquipmentSlotsUI[i].AddItem(playerInventory.weaponsInLeftHandSlots[1]);
                }
            }
        }
    }
}
