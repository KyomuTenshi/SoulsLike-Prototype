using UnityEngine;

namespace SG {
    public class PlayerAnimatorManager : CharacterAnimatorManager
    {
        PlayerManager playerManager;
        PlayerLocomotionManager playerLocomotion;
        PlayerEffectsManager playerEffectsManager;
        PlayerWeaponSlotManager weaponSlotManager;
        int vertical;
        int horizontal;
        int rightArmLayer;
        int leftArmLayer;

        // Слои рук проигрывают статичную позу Sword_Idle. С постоянным весом 0.8 руки замирали
        // при ходьбе и беге, поэтому вес снижается по мере ускорения и руки размахиваются в такт шагам.
        [Header("Arm Layers")]
        [Tooltip("Вес слоёв рук на месте: руки держат оружие в позе Idle")]
        [Range(0, 1)] public float armLayerIdleWeight = 0.8f;
        [Tooltip("Вес слоёв рук при ходьбе и беге трусцой")]
        [Range(0, 1)] public float armLayerMoveWeight = 0.35f;
        [Tooltip("Вес слоёв рук при спринте")]
        [Range(0, 1)] public float armLayerSprintWeight = 0.15f;

        // В туториале Initialize() убран, всё получение компонентов — в Awake
        protected override void Awake()
        {
            base.Awake();
            playerManager = GetComponentInParent<PlayerManager>();
            playerLocomotion = GetComponentInParent<PlayerLocomotionManager>();
            playerEffectsManager = GetComponentInParent<PlayerEffectsManager>();
            // PlayerWeaponSlotManager висит на том же объекте, что и Animator.
            weaponSlotManager = GetComponent<PlayerWeaponSlotManager>();
            vertical = Animator.StringToHash("Vertical");
            horizontal = Animator.StringToHash("Horizontal");
            rightArmLayer = anim.GetLayerIndex("Right Arm");
            leftArmLayer = anim.GetLayerIndex("Left Arm");
        }

        public void UpdateAnimatorValues(float verticalMovement, float horizontalMovement, bool isSprinting)
        {
            #region Vertical
            float v = 0;

            if (verticalMovement > 0 && verticalMovement < 0.55f)
            {
                v = 0.5f;
            }
            else if (verticalMovement > 0.55f)
            {
                v = 1;
            }
            else if (verticalMovement < 0 && verticalMovement > -0.55f)
            {
                v = -0.5f;
            }
            else if (verticalMovement < -0.55f)
            {
                v = -1;
            }
            else
            {
                v = 0;
            }
            #endregion

            #region Horizontal
            float h = 0;

            if (horizontalMovement > 0 && horizontalMovement < 0.55f)
            {
                h = 0.5f;
            }
            else if (horizontalMovement > 0.55f)
            {
                h = 1;
            }
            else if (horizontalMovement < 0 && horizontalMovement > -0.55f)
            {
                h = -0.5f;
            }
            else if (horizontalMovement < -0.55f)
            {
                h = -1;
            }
            else
            {
                h = 0;
            }
            #endregion

            if (isSprinting)
            {
                v = 2;
                h = horizontalMovement;
            }

            anim.SetFloat(vertical, v, 0.1f, Time.deltaTime);
            anim.SetFloat(horizontal, h, 0.1f, Time.deltaTime);

            UpdateArmLayerWeights();
        }

        private void UpdateArmLayerWeights()
        {
            // Берём уже сглаженные значения, чтобы вес менялся синхронно с blend tree локомоции.
            // В лок-оне персонаж ходит и вбок, поэтому скорость — наибольшая из двух осей,
            // иначе при стрейфе (Vertical = 0) руки застывали бы в позе Idle.
            float speed = Mathf.Max(Mathf.Abs(anim.GetFloat(vertical)), Mathf.Abs(anim.GetFloat(horizontal)));
            float weight = speed <= 1
                ? Mathf.Lerp(armLayerIdleWeight, armLayerMoveWeight, speed)
                : Mathf.Lerp(armLayerMoveWeight, armLayerSprintWeight, speed - 1);

            if (rightArmLayer >= 0)
                anim.SetLayerWeight(rightArmLayer, weight);

            if (leftArmLayer >= 0)
                anim.SetLayerWeight(leftArmLayer, weight);
        }

        public override void PlayTargetAnimation(string targetAnim, bool isInteracting, bool canRotate = false, bool mirrorAnim = false)
        {
            // Новая анимация отменяет то, что прошлое действие не успело выключить (в туториале этого нет).
            // Ручное движение: иначе при уроне посреди ролла персонаж докатывался в анимации Damage_01.
            // Ролл, бэкстеп и торможение включают движение заново сразу после этого вызова.
            playerLocomotion.isDoingManualAction = false;

            // Окно комбо и коллайдер оружия выключаются событиями в конце клипа атаки. Если атаку прервал
            // урон, события не срабатывали: меч оставался «включённым» и бил врага при касании,
            // а canDoCombo = true позволял атаковать посреди ролла.
            anim.SetBool(AnimatorParams.CanDoCombo, false);
            if (weaponSlotManager != null)
            {
                weaponSlotManager.CloseDamageCollider();
                weaponSlotManager.ResetWeaponAttackingPoiseBonus();
            }

            // Во время действий поворот запрещён (ролл, урон, каст). canRotate = true — для действий,
            // во время которых можно поворачиваться (блок), как в туториале.
            anim.SetBool(AnimatorParams.CanRotate, canRotate);
            if (characterManager != null)
                characterManager.canRotate = canRotate;

            base.PlayTargetAnimation(targetAnim, isInteracting, canRotate, mirrorAnim);
        }

        private void OnAnimatorMove()
        {
            if (playerManager.isInteracting == false)
                return;

            if (playerManager.isInAir)
                return;

            // Root motion отключается только на время ручного действия (ролл, бэкстеп, торможение).
            // Остальные анимации с isInteracting двигаются через root motion, как в туториале.
            if (playerLocomotion.isDoingManualAction)
                return;

            // EP136: смещение клипа — через CharacterController; вертикаль — за гравитацией
            Vector3 deltaPosition = anim.deltaPosition;
            deltaPosition.y = 0;
            playerLocomotion.characterController.Move(deltaPosition);
        }

        // Событие клипа Drink. Передаётся в PlayerEffectsManager: он висит на корне игрока,
        // а события анимации доходят только до скриптов на объекте с Animator (в туториале — на модели).
        public void HealPlayerFromEffect()
        {
            if (playerEffectsManager != null)
                playerEffectsManager.HealPlayerFromEffect();
        }

        // События клипов Sword_Exit / Sword_Enter (питьё с оружием в руке). Спины для оружия в проекте нет —
        // PlayerEffectsManager прячет меч и показывает его снова.
        public void MoveWeaponToBack()
        {
            if (playerEffectsManager != null)
                playerEffectsManager.MoveWeaponToBack();
        }

        public void MoveWeaponToHand()
        {
            if (playerEffectsManager != null)
                playerEffectsManager.MoveWeaponToHand();
        }
    }
}
