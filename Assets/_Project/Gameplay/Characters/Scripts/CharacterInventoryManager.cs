using UnityEngine;

namespace SG {
    // Общий инвентарь игрока и врага: что сейчас в руках
    public class CharacterInventoryManager : MonoBehaviour
    {
        // Предмет, которым выполняется текущее действие: по нему считаются стойкость удара и тип атаки
        [Header("Current Item Being Used")]
        public Item currentItemBeingUsed;

        [Header("Quick Slot Items")]
        public WeaponItem rightWeapon;
        public WeaponItem leftWeapon;

        public WeaponItem[] weaponsInRightHandSlots = new WeaponItem[2];
        public WeaponItem[] weaponsInLeftHandSlots = new WeaponItem[2];

        public int currentRightWeaponIndex = -1;
        public int currentLeftWeaponIndex = -1;

        // Расходник в нижней ячейке креста (фляга, бомба, мох)
        [Header("Consumable")]
        public ConsumableItem currentConsumable;

        // EP128: кольца. В стиле NieR это чипы (Plug-in Chips): каждый даёт постоянный эффект, пока установлен
        [Header("Chips (Rings)")]
        public RingItem ringSlot01;
        public RingItem ringSlot02;
        public RingItem ringSlot03;
        public RingItem ringSlot04;

        public virtual void LoadRingEffects()
        {
            CharacterManager character = GetComponent<CharacterManager>();

            if (character == null)
                return;

            if (ringSlot01 != null)
                ringSlot01.EquipRing(character);

            if (ringSlot02 != null)
                ringSlot02.EquipRing(character);

            if (ringSlot03 != null)
                ringSlot03.EquipRing(character);

            if (ringSlot04 != null)
                ringSlot04.EquipRing(character);
        }
    }
}
