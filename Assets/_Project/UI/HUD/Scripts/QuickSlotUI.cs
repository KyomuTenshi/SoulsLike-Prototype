using UnityEngine;
using UnityEngine.UI;

namespace SG {
    public class QuickSlotUI : MonoBehaviour
    {
        public Image leftWeaponIcon;
        public Image rightWeaponIcon;

        // Нижняя ячейка креста — расходник (фляга, бомба, мох) и сколько их осталось
        [Header("Consumable")]
        public Image currentConsumableIcon;
        public Text currentConsumableCount;

        // Нет в оригинале: подписи с названием оружия под ячейками и звук смены оружия (в стиле меню EIDOLON).
        // Верхняя ячейка остаётся пустой: магии у игрока нет.
        [Header("Labels")]
        public Text leftWeaponName;
        public Text rightWeaponName;

        [Header("Sound")]
        public AudioSource audioSource;
        public AudioClip switchSound;

        // Первая загрузка оружия в начале игры — без звука
        bool leftLoaded;
        bool rightLoaded;

        ConsumableItem shownConsumable;

        public void UpdateCurrentConsumableIcon(ConsumableItem consumable, bool playSound = false)
        {
            shownConsumable = consumable;

            if (currentConsumableIcon != null)
            {
                bool hasIcon = consumable != null && consumable.itemIcon != null;
                currentConsumableIcon.sprite = hasIcon ? consumable.itemIcon : null;
                currentConsumableIcon.enabled = hasIcon;
            }

            UpdateConsumableCount();

            if (playSound && audioSource != null && switchSound != null)
                audioSource.PlayOneShot(switchSound);
        }

        // Количество меняется, когда предмет тратится — сверяется каждый кадр
        void LateUpdate()
        {
            UpdateConsumableCount();
        }

        void UpdateConsumableCount()
        {
            if (currentConsumableCount == null)
                return;

            string count = shownConsumable != null ? shownConsumable.currentItemAmount.ToString() : "";
            if (currentConsumableCount.text != count)
                currentConsumableCount.text = count;
        }

        public void UpdateWeaponQuickSlotUI(bool isLeft, WeaponItem weapon)
        {
            if (isLeft == false)
            {
                if (weapon != null && weapon.itemIcon != null)
                {
                    rightWeaponIcon.sprite = weapon.itemIcon;
                    rightWeaponIcon.enabled = true;
                }
                else
                {
                    rightWeaponIcon.sprite = null;
                    rightWeaponIcon.enabled = false;
                }

                SetName(rightWeaponName, weapon);
                PlaySwitchSound(ref rightLoaded);
            }
            else
            {
                if (weapon != null && weapon.itemIcon != null)
                {
                    leftWeaponIcon.sprite = weapon.itemIcon;
                    leftWeaponIcon.enabled = true;
                }
                else
                {
                    leftWeaponIcon.sprite = null;
                    leftWeaponIcon.enabled = false;
                }

                SetName(leftWeaponName, weapon);
                PlaySwitchSound(ref leftLoaded);
            }
        }

        // У кулаков имени нет — подпись «Bare Hands»
        void SetName(Text label, WeaponItem weapon)
        {
            if (label == null)
                return;

            string itemName = weapon != null && !string.IsNullOrEmpty(weapon.itemName) ? weapon.itemName : "Bare Hands";
            label.text = itemName.ToUpperInvariant();
        }

        void PlaySwitchSound(ref bool loaded)
        {
            if (loaded && audioSource != null && switchSound != null)
                audioSource.PlayOneShot(switchSound);

            loaded = true;
        }
    }
}
