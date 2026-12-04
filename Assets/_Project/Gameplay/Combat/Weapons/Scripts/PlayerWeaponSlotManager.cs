using UnityEngine;

namespace SG {
    public class PlayerWeaponSlotManager : CharacterWeaponSlotManager
    {
        PlayerManager playerManager;
        CharacterSoundFXManager characterSoundFXManager;

        Animator animator;
        QuickSlotUI quickSlotUI;
        PlayerStatsManager playerStats;

        PlayerInventoryManager playerInventoryManager;
        PlayerEffectsManager playerEffectsManager;

        private void Awake()
        {
            playerManager = GetComponentInParent<PlayerManager>();
            playerInventoryManager = GetComponentInParent<PlayerInventoryManager>();
            animator = GetComponent<Animator>();
            quickSlotUI = FindFirstObjectByType<QuickSlotUI>();
            playerStats = GetComponentInParent<PlayerStatsManager>();
            playerEffectsManager = GetComponentInParent<PlayerEffectsManager>();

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

        public void LoadWeaponOnSlot(WeaponItem weaponItem, bool isLeft)
        {
            // Пустой слот — в руке кулаки (в туториале unarmedWeapon переехал сюда из инвентаря)
            if (weaponItem == null)
                weaponItem = unarmedWeapon;

            if (isLeft)
            {
                leftHandSlot.currentWeapon = weaponItem;
                leftHandSlot.LoadWeaponModel(weaponItem);
                LoadLeftWeaponDamageCollider(weaponItem);

                if (quickSlotUI != null)
                    quickSlotUI.UpdateWeaponQuickSlotUI(true, weaponItem);

                // В туториале — PlayTargetAnimation(offHandIdleAnimation, false, true). Он сбросил бы isInteracting,
                // а оружие меняется и посреди действия. Поза на слое руки ставится напрямую.
                animator.CrossFade(weaponItem != null ? weaponItem.offHandIdleAnimation : "Left Arm Empty", 0.2f);
            }
            else
            {
                // Модель и коллайдер грузятся всегда: иначе при смене оружия в руке оставалась бы
                // старая модель со старым коллайдером.
                rightHandSlot.currentWeapon = weaponItem;
                rightHandSlot.LoadWeaponModel(weaponItem);
                LoadRightWeaponDamageCollider(weaponItem);

                ApplyWeaponAnimatorController(weaponItem);

                if (quickSlotUI != null)
                    quickSlotUI.UpdateWeaponQuickSlotUI(false, weaponItem);

                // Слой Both Arms (двуручный хват) придёт на этапе двуручного хвата
                #region Handle Right Weapon Idle Animations
                animator.CrossFade(weaponItem != null ? weaponItem.mainHandIdleAnimation : "Right Arm Empty", 0.2f);
                #endregion
            }
        }

        // Контроллер-заменитель оружия правой руки. В туториале он присваивается всегда:
        // у оружия без контроллера (кулаки) Animator остался бы вовсе без контроллера.
        // Смена контроллера сбрасывает все состояния и параметры аниматора, поэтому меняем его только
        // при другом контроллере.
        private void ApplyWeaponAnimatorController(WeaponItem weaponItem)
        {
            if (weaponItem == null || weaponItem.weaponController == null)
                return;

            if (animator.runtimeAnimatorController == weaponItem.weaponController)
                return;

            animator.runtimeAnimatorController = weaponItem.weaponController;

            // Смена контроллера сбросила позу левой руки — возвращаем её
            if (leftHandSlot.currentWeapon != null)
                animator.CrossFade(leftHandSlot.currentWeapon.offHandIdleAnimation, 0f);
        }

        #region Handle Weapon's Damage Collider

        // Урон берётся из оружия, которое грузится в слот (в туториале — из playerInventory, причём для правой руки
        // по ошибке из leftWeapon). Инвентарь на этот момент мог ещё не обновить rightWeapon/leftWeapon.
        private void LoadLeftWeaponDamageCollider(WeaponItem weaponItem)
        {
            if (leftHandSlot.currentWeaponModel != null)
                leftHandDamageCollider = leftHandSlot.currentWeaponModel.GetComponentInChildren<DamageCollider>();
            else
                leftHandDamageCollider = null;

            if (leftHandDamageCollider != null && weaponItem != null)
            {
                leftHandDamageCollider.physicalDamage = weaponItem.physicalDamage;
                leftHandDamageCollider.fireDamage = weaponItem.fireDamage;
                leftHandDamageCollider.teamIDNumber = playerStats.teamIDNumber;
                leftHandDamageCollider.poiseBreak = weaponItem.poiseBreak;
            }
        }

        private void LoadRightWeaponDamageCollider(WeaponItem weaponItem)
        {
            if (rightHandSlot.currentWeaponModel != null)
                rightHandDamageCollider = rightHandSlot.currentWeaponModel.GetComponentInChildren<DamageCollider>();
            else
                rightHandDamageCollider = null;

            if (rightHandDamageCollider != null && weaponItem != null)
            {
                rightHandDamageCollider.physicalDamage = weaponItem.physicalDamage;
                rightHandDamageCollider.fireDamage = weaponItem.fireDamage;
                rightHandDamageCollider.teamIDNumber = playerStats.teamIDNumber;
                rightHandDamageCollider.poiseBreak = weaponItem.poiseBreak;
            }
        }

        // Одно событие на все клипы атак: какой коллайдер включить, решают флаги isUsingRightHand / isUsingLeftHand.
        public void OpenDamageCollider()
        {
            // EP103: звук взмаха оружием
            if (characterSoundFXManager == null)
                characterSoundFXManager = GetComponentInParent<CharacterSoundFXManager>();
            if (characterSoundFXManager != null)
                characterSoundFXManager.PlayRandomWeaponWhoosh();

            if (playerManager.isUsingRightHand)
            {
                if (rightHandDamageCollider != null)
                    rightHandDamageCollider.EnableDamageCollider();
            }
            else if (playerManager.isUsingLeftHand)
            {
                if (leftHandDamageCollider != null)
                    leftHandDamageCollider.EnableDamageCollider();
            }
        }

        public void CloseDamageCollider()
        {
            // EP115: удар нанесён (или прерван) — замаха больше нет
            if (animator != null)
                animator.SetBool(AnimatorParams.IsAttacking, false);

            // EP139: после удара атаку можно прервать кувырком. В туториале — отдельное событие EnableCanRoll
            // в каждом клипе атаки; здесь окно открывается вместе с закрытием коллайдера удара (событие уже есть во всех атаках)
            if (playerManager != null)
                playerManager.canRoll = true;

            if (rightHandDamageCollider != null)
                rightHandDamageCollider.DisableDamageCollider();

            if (leftHandDamageCollider != null)
                leftHandDamageCollider.DisableDamageCollider();
        }

        #endregion

        #region Handle Weapon's Poise Bonus
        // В туториале attackingWeapon заменён на currentItemBeingUsed: оружие, которым сейчас бьют (правое или левое)
        WeaponItem attackingWeapon => playerInventoryManager.currentItemBeingUsed as WeaponItem;

        // Сколько стойкости сейчас добавлено атакой. В туториале сброс — totalPoiseDefence = armorPoiseBonus:
        // он стирал урон по стойкости, полученный во время замаха, а если атаку прерывали (урон, ролл),
        // события сброса не было, и бонус оставался навсегда. Здесь снимается ровно добавленный бонус.
        float appliedAttackingPoiseBonus;

        // События клипов атак: в начале замаха игрок получает бонус стойкости оружия, после удара — теряет
        public void GrantWeaponAttackingPoiseBonus()
        {
            ResetWeaponAttackingPoiseBonus();

            if (attackingWeapon == null)
                return;

            appliedAttackingPoiseBonus = attackingWeapon.offensivePoiseBonus;
            playerStats.totalPoiseDefence = playerStats.totalPoiseDefence + appliedAttackingPoiseBonus;
        }

        public void ResetWeaponAttackingPoiseBonus()
        {
            playerStats.totalPoiseDefence = playerStats.totalPoiseDefence - appliedAttackingPoiseBonus;
            appliedAttackingPoiseBonus = 0;
        }

        #endregion

        // Событие клипа броска (OverhandThrow, состояние Bomb Throw): бомба вылетает из руки.
        // В туториале метод называется SucessfullyThrowFireBomb (с опечаткой).
        public void SuccessfullyThrowFireBomb()
        {
            BombConsumableItem fireBombItem = playerInventoryManager != null
                ? playerInventoryManager.currentConsumable as BombConsumableItem
                : null;

            // Бросок уже прерван или в руке не бомба
            if (fireBombItem == null || playerEffectsManager == null || !playerEffectsManager.ReleaseHeldBomb())
                return;

            if (fireBombItem.liveBombModel == null || fireBombItem.currentItemAmount <= 0)
                return;

            // В туториале бомба не тратится; здесь — в момент броска (если замах прервали, бомба остаётся)
            fireBombItem.currentItemAmount = fireBombItem.currentItemAmount - 1;

            CameraHandler cameraHandler = CameraHandler.singleton;
            Transform hand = rightHandSlot.parentOverride != null ? rightHandSlot.parentOverride : rightHandSlot.transform;

            // Вверх-вниз — по наклону камеры, по сторонам — куда смотрит персонаж
            float pitch = cameraHandler != null ? cameraHandler.cameraPivotTransform.eulerAngles.x : 0;
            float yaw = playerManager.lockOnTransform != null ? playerManager.lockOnTransform.eulerAngles.y : playerManager.transform.eulerAngles.y;

            GameObject activeModelBomb = Instantiate(fireBombItem.liveBombModel, hand.position, Quaternion.Euler(pitch, yaw, 0));
            BombDamageCollider damageCollider = activeModelBomb.GetComponentInChildren<BombDamageCollider>();

            if (damageCollider == null)
                return;

            damageCollider.explosionDamage = fireBombItem.baseDamage;
            damageCollider.explosionSplashDamage = fireBombItem.explosiveDamage;
            damageCollider.characterManager = playerManager;
            damageCollider.teamIDNumber = playerStats.teamIDNumber;

            // Бомба появляется в руке, внутри коллайдера игрока: без этого она взорвалась бы сразу
            Collider bombCollider = damageCollider.GetComponent<Collider>();
            foreach (Collider ownCollider in playerManager.GetComponentsInChildren<Collider>())
            {
                if (bombCollider != null)
                    Physics.IgnoreCollision(bombCollider, ownCollider);
            }

            if (damageCollider.bombRigidBody != null)
            {
                damageCollider.bombRigidBody.mass = fireBombItem.bombMass;
                damageCollider.bombRigidBody.AddForce(activeModelBomb.transform.forward * fireBombItem.forwardVelocity, ForceMode.VelocityChange);
                damageCollider.bombRigidBody.AddForce(activeModelBomb.transform.up * fireBombItem.upwardVelocity, ForceMode.VelocityChange);
            }
        }
    }
}
