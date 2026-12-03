using UnityEngine;

namespace SG {
    // EP105: общая боевая логика персонажа — тип текущей атаки и имена состояний атак.
    public class CharacterCombatManager : MonoBehaviour
    {
        protected CharacterManager character;
        protected CharacterStatsManager characterStats;
        protected CharacterInventoryManager characterInventory;

        [Header("Attack Type")]
        public AttackType currentAttackType;

        // EP111: имена состояний атак переехали сюда из PlayerCombatManager — их используют действия оружия и ИИ.
        // В туториале состояния названы OH_Light_Attack_01 и т.д.; у нас они остались OH_Light_Attack_1 и т.д.
        [Header("Attack Animations")]
        public string oh_light_attack_01 = "OH_Light_Attack_1";
        public string oh_light_attack_02 = "OH_Light_Attack_2";
        public string oh_light_attack_03 = "OH_Light_Attack_3";
        public string oh_light_attack_04 = "OH_Light_Attack_4";
        public string oh_heavy_attack_01 = "OH_Heavy_Attack_1";
        public string oh_heavy_attack_02 = "OH_Heavy_Attack_2";
        public string oh_heavy_attack_03 = "OH_Heavy_Attack_3";
        public string oh_heavy_attack_04 = "OH_Heavy_Attack_4";
        public string oh_running_attack_01 = "OH_Running_Attack_01";
        public string oh_charge_attack_01 = "OH_Charging_Attack_Charge_01";
        public string oh_charge_attack_02 = "OH_Charging_Attack_Charge_02";
        public string oh_jumping_attack_01 = "OH_Jumping_Attack_01";

        public string lastAttack;

        protected virtual void Awake()
        {
            character = GetComponent<CharacterManager>();
            characterStats = GetComponent<CharacterStatsManager>();
            characterInventory = GetComponent<CharacterInventoryManager>();
        }

        // Оружие в руке, которой сейчас действует персонаж
        public WeaponItem WeaponInUse()
        {
            if (characterInventory == null)
                return null;

            return character != null && character.isUsingLeftHand ? characterInventory.leftWeapon : characterInventory.rightWeapon;
        }

        // Блок берёт поглощение и устойчивость у оружия в руке, которой блокируют
        public virtual void SetBlockingAbsorptionsFromBlockingWeapon()
        {
            WeaponItem blockingWeapon = WeaponInUse();

            if (blockingWeapon == null || characterStats == null)
                return;

            characterStats.blockingPhysicalDamageAbsorption = blockingWeapon.physicalBlockingDamageAbsorption;
            characterStats.blockingFireDamageAbsorption = blockingWeapon.fireBlockingDamageAbsorption;
            characterStats.blockingStabilityRating = blockingWeapon.stability;
        }

        // EP107: удар пришёлся в поднятый щит — звук удара о щит и реакция. В оригинале блок тратит стамину и
        // ломается, когда она кончилась; стамины в проекте нет, поэтому щит держит, пока кнопка зажата.
        public virtual void AttemptBlock(DamageCollider attackingWeapon, float physicalDamage, float fireDamage, string blockAnimation)
        {
            CharacterAnimatorManager animatorManager = GetComponentInChildren<CharacterAnimatorManager>();
            CharacterSoundFXManager soundFX = GetComponent<CharacterSoundFXManager>();

            if (soundFX != null)
                soundFX.PlayRandomBlockSoundFX();

            if (animatorManager != null)
                animatorManager.PlayTargetAnimation(blockAnimation, true);
        }
    }
}
