using AshenMenu;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // В туториале класс переименован из HandEquipmentSlotUI: Hand теперь — слот перчаток.
    // Нет в оригинале: подпись с названием оружия рядом с иконкой (строка журнала, как в меню EIDOLON).
    public class WeaponEquipmentSlotUI : MonoBehaviour
    {
        UIManager uiManager;

        public Image icon;
        public Text itemNameText;
        [Tooltip("Подпись пустого слота")]
        public string emptySlotText = "—";
        WeaponItem weaponItem;

        public bool rightHandSlot01;
        public bool rightHandSlot02;
        public bool leftHandSlot01;
        public bool leftHandSlot02;

        public WeaponItem Item => weaponItem;

        private void Awake()
        {
            uiManager = GetComponentInParent<UIManager>(true);
        }

        public void AddItem(WeaponItem newItem)
        {
            weaponItem = newItem;

            if (weaponItem == null)
            {
                icon.sprite = null;
                icon.enabled = false;
                SetName(emptySlotText);
                return;
            }

            icon.sprite = weaponItem.itemIcon;
            icon.enabled = true;
            SetName(weaponItem.itemName);
            gameObject.SetActive(true);
        }

        public void ClearItem()
        {
            weaponItem = null;
            icon.sprite = null;
            icon.enabled = false;
            SetName(emptySlotText);
            gameObject.SetActive(false);
        }

        void SetName(string itemName)
        {
            if (itemNameText != null)
                itemNameText.text = Loc.T(itemName);
        }

        public void SelectThisSlot()
        {
            if (uiManager == null)
                uiManager = GetComponentInParent<UIManager>(true);

            // В туториале флаг только ставится. Если раньше был выбран другой слот, флагов true стало бы два,
            // и EquipThisItem положил бы оружие в первый по порядку проверок, а не в нажатый.
            uiManager.ResetAllSelectedSlots();

            if (rightHandSlot01)
            {
                uiManager.rightHandSlot01Selected = true;
            }
            else if (rightHandSlot02)
            {
                uiManager.rightHandSlot02Selected = true;
            }
            else if (leftHandSlot01)
            {
                uiManager.leftHandSlot01Selected = true;
            }
            else 
            {
                uiManager.leftHandSlot02Selected = true;
            }

            // EP99–100: характеристики выбранного оружия в окне предмета
            if (uiManager.itemStatsWindowUI != null)
                uiManager.itemStatsWindowUI.UpdateWeaponItemStats(weaponItem);
        }
    }
}
