using AshenMenu;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // EP99–101: окно характеристик выбранного предмета (название, иконка, урон и защита).
    // В оригинале текст — TMP_Text; здесь обычный Text: меню оформлено как журнал главного меню EIDOLON
    // (листок со скотчем внизу страницы) и его шрифтами.
    // Вместо магии — огонь: в проекте урон и защита делятся на физические и огненные.
    public class ItemStatsWindowUI : MonoBehaviour
    {
        public Text itemNameText;
        public Image itemIconImage;

        [Header("Equipment Stats Windows")]
        public GameObject weaponStats;
        // Окно брони (EP97–98) придёт вместе с бронёй

        [Header("Weapon Stats")]
        public Text physicalDamageText;
        public Text fireDamageText;
        public Text physicalAbsorptionText;
        public Text fireAbsorptionText;

        [Header("Empty")]
        [Tooltip("Подпись, когда предмет не выбран или в слоте ничего нет")]
        public Text emptyText;

        //UPDATE WEAPON ITEM STATS
        public void UpdateWeaponItemStats(WeaponItem weapon)
        {
            CloseAllStatWindows();

            // В туториале «пустые руки» (Unarmed) показываются как оружие; здесь окно пустое, как у пустого слота
            if (weapon != null && !weapon.isUnarmed)
            {
                SetNameAndIcon(weapon);

                physicalDamageText.text = weapon.physicalDamage.ToString();
                fireDamageText.text = weapon.fireDamage.ToString();
                physicalAbsorptionText.text = weapon.physicalBlockingDamageAbsorption + "%";
                fireAbsorptionText.text = weapon.fireBlockingDamageAbsorption + "%";

                weaponStats.SetActive(true);
            }
            else
            {
                ClearNameAndIcon();
            }
        }

        public void CloseAllStatWindows()
        {
            weaponStats.SetActive(false);
        }

        void SetNameAndIcon(Item item)
        {
            itemNameText.text = item.itemName != null ? Loc.T(item.itemName) : "";

            if (emptyText != null)
                emptyText.gameObject.SetActive(false);

            if (item.itemIcon != null)
            {
                itemIconImage.gameObject.SetActive(true);
                itemIconImage.enabled = true;
                itemIconImage.sprite = item.itemIcon;
            }
            else
            {
                itemIconImage.gameObject.SetActive(false);
                itemIconImage.enabled = false;
                itemIconImage.sprite = null;
            }
        }

        void ClearNameAndIcon()
        {
            itemNameText.text = "";
            itemIconImage.gameObject.SetActive(false);
            itemIconImage.sprite = null;

            if (emptyText != null)
                emptyText.gameObject.SetActive(true);
        }
    }
}
