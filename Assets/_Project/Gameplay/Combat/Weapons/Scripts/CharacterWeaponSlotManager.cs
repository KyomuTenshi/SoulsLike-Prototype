using UnityEngine;

namespace SG {
    // Общее для оружия игрока и врага: слоты в руках, коллайдеры урона, оружие «без оружия».
    public class CharacterWeaponSlotManager : MonoBehaviour
    {
        [Header("Unarmed Weapon")]
        public WeaponItem unarmedWeapon;

        [Header("Weapon Slots")]
        public WeaponHolderSlot leftHandSlot;
        public WeaponHolderSlot rightHandSlot;

        [Header("Damage Colliders")]
        public DamageCollider leftHandDamageCollider;
        public DamageCollider rightHandDamageCollider;
    }
}
