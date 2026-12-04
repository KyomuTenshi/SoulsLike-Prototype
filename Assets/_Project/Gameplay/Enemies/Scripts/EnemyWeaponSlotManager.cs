using UnityEngine;

namespace SG {
    // Висит на модели врага рядом с Animator: принимает события из клипов атак (они общие с игроком).
    public class EnemyWeaponSlotManager : CharacterWeaponSlotManager
    {
        EnemyInventoryManager enemyInventoryManager;
        EnemyStatsManager enemyStats;

        private void Awake()
        {
            enemyStats = GetComponentInParent<EnemyStatsManager>();
            enemyInventoryManager = GetComponentInParent<EnemyInventoryManager>();

            WeaponHolderSlot[] weaponHolderSlots = GetComponentsInChildren<WeaponHolderSlot>();
            foreach (WeaponHolderSlot weaponSlot in weaponHolderSlots)
            {
                if (weaponSlot.isLeftHandSlot)
                {
                    leftHandSlot = weaponSlot;
                }
                else if (weaponSlot.isRightHandSlot)
                {
                    rightHandSlot = weaponSlot;
                }
            }
        }

        private void Start()
        {
            LoadWeaponsOnBothHands();
        }

        public void LoadWeaponOnSlot(WeaponItem weapon, bool isLeft)
        {
            if (isLeft)
            {
                // У врага пока только слот правой руки: без слота оружие в левую руку не грузится.
                if (leftHandSlot == null)
                    return;

                leftHandSlot.currentWeapon = weapon;
                leftHandSlot.LoadWeaponModel(weapon);
                LoadWeaponsDamageCollider(true);
            }
            else
            {
                if (rightHandSlot == null)
                    return;

                rightHandSlot.currentWeapon = weapon;
                rightHandSlot.LoadWeaponModel(weapon);
                LoadWeaponsDamageCollider(false);
            }
        }

        // В туториале оружие врага переехало в инвентарь (EnemyInventoryManager)
        public void LoadWeaponsOnBothHands()
        {
            if (enemyInventoryManager == null)
                return;

            if (enemyInventoryManager.rightWeapon != null)
            {
                LoadWeaponOnSlot(enemyInventoryManager.rightWeapon, false);
            }
            if (enemyInventoryManager.leftWeapon != null)
            {
                LoadWeaponOnSlot(enemyInventoryManager.leftWeapon, true);
            }
        }

        public void LoadWeaponsDamageCollider(bool isLeft)
        {
            if (isLeft)
            {
                leftHandDamageCollider = leftHandSlot.currentWeaponModel != null
                    ? leftHandSlot.currentWeaponModel.GetComponentInChildren<DamageCollider>()
                    : null;

                // В туториале стойкость задаётся только оружию игрока: враги не сбивали бы игрока стойкостью
                if (leftHandDamageCollider != null && leftHandSlot.currentWeapon != null)
                {
                    leftHandDamageCollider.physicalDamage = leftHandSlot.currentWeapon.physicalDamage;
                    leftHandDamageCollider.fireDamage = leftHandSlot.currentWeapon.fireDamage;

                    if (enemyStats != null)
                        leftHandDamageCollider.teamIDNumber = enemyStats.teamIDNumber;
                    leftHandDamageCollider.poiseBreak = leftHandSlot.currentWeapon.poiseBreak;
                }
            }
            else
            {
                rightHandDamageCollider = rightHandSlot.currentWeaponModel != null
                    ? rightHandSlot.currentWeaponModel.GetComponentInChildren<DamageCollider>()
                    : null;

                // В туториале стойкость задаётся только оружию игрока: враги не сбивали бы игрока стойкостью
                if (rightHandDamageCollider != null && rightHandSlot.currentWeapon != null)
                {
                    rightHandDamageCollider.physicalDamage = rightHandSlot.currentWeapon.physicalDamage;
                    rightHandDamageCollider.fireDamage = rightHandSlot.currentWeapon.fireDamage;

                    if (enemyStats != null)
                        rightHandDamageCollider.teamIDNumber = enemyStats.teamIDNumber;
                    rightHandDamageCollider.poiseBreak = rightHandSlot.currentWeapon.poiseBreak;
                }
            }
        }

        #region Animation Events

        public void OpenDamageCollider()
        {
            // Атака левой рукой (EnemyAction.isRightHandedAction = false) включает коллайдер левого оружия
            CharacterManager characterManager = GetComponentInParent<CharacterManager>();
            bool usingLeftHand = characterManager != null && characterManager.isUsingLeftHand;
            DamageCollider attackingCollider = usingLeftHand ? leftHandDamageCollider : rightHandDamageCollider;

            if (attackingCollider != null)
                attackingCollider.EnableDamageCollider();

            // EP103: звук взмаха оружием
            CharacterSoundFXManager soundFX = GetComponentInParent<CharacterSoundFXManager>();
            if (soundFX != null)
                soundFX.PlayRandomWeaponWhoosh();
        }

        public void CloseDamageCollider()
        {
            // EP115: удар нанесён (или прерван) — замаха больше нет
            Animator animator = GetComponent<Animator>();
            if (animator != null)
                animator.SetBool(AnimatorParams.IsAttacking, false);

            if (rightHandDamageCollider != null)
                rightHandDamageCollider.DisableDamageCollider();

            if (leftHandDamageCollider != null)
                leftHandDamageCollider.DisableDamageCollider();
        }

        #endregion

        #region Handle Weapon's Poise Bonus

        // Сколько стойкости сейчас добавлено атакой. В туториале сброс — totalPoiseDefence = armorPoiseBonus:
        // он стирал урон по стойкости, полученный во время замаха, а если атаку прерывали (урон, ролл),
        // события сброса не было, и бонус оставался навсегда. Здесь снимается ровно добавленный бонус.
        float appliedAttackingPoiseBonus;

        public void GrantWeaponAttackingPoiseBonus()
        {
            ResetWeaponAttackingPoiseBonus();

            WeaponItem rightHandWeapon = rightHandSlot != null ? rightHandSlot.currentWeapon : null;

            if (rightHandWeapon == null || enemyStats == null)
                return;

            appliedAttackingPoiseBonus = rightHandWeapon.offensivePoiseBonus;
            enemyStats.totalPoiseDefence = enemyStats.totalPoiseDefence + appliedAttackingPoiseBonus;
        }

        public void ResetWeaponAttackingPoiseBonus()
        {
            if (enemyStats == null)
                return;

            enemyStats.totalPoiseDefence = enemyStats.totalPoiseDefence - appliedAttackingPoiseBonus;
            appliedAttackingPoiseBonus = 0;
        }

        #endregion
    }
}
