using UnityEngine;

namespace SG {
    public class EnemyAnimatorManager : CharacterAnimatorManager
    {
        EnemyLocomotionManager enemyLocomotionManager;
        EnemyManager enemyManager;
        EnemyBossManager enemyBossManager;
        EnemyWeaponSlotManager enemyWeaponSlotManager;

        // Разворот на месте: откуда начали и какой клип поворота сейчас играет
        int overrideLayerIndex = -1;
        int currentTurnStateHash;
        float lastTurnProgress;
        Quaternion turnStartRotation;

        protected override void Awake()
        {
            base.Awake();
            enemyManager = GetComponentInParent<EnemyManager>();
            enemyBossManager = GetComponentInParent<EnemyBossManager>();
            enemyWeaponSlotManager = GetComponent<EnemyWeaponSlotManager>();
            overrideLayerIndex = anim.GetLayerIndex("Override");
        }

        // Коллайдер меча закрывается событием CloseDamageCollider в конце клипа атаки. Если атаку прервали
        // (урон, смерть), события не было, и меч ранил игрока при касании. У игрока так уже сделано.
        public override void PlayTargetAnimation(string targetAnim, bool isInteracting, bool canRotate = false, bool mirrorAnim = false)
        {
            if (enemyWeaponSlotManager != null)
            {
                enemyWeaponSlotManager.CloseDamageCollider();
                enemyWeaponSlotManager.ResetWeaponAttackingPoiseBonus();
            }

            base.PlayTargetAnimation(targetAnim, isInteracting, canRotate, mirrorAnim);
        }

        [Header("Boss FX")]
        [Tooltip("Размер эффекта второй фазы")]
        public float bossParticleFXScale = 0.5f;

        // Событие клипа Phase Shift: в момент «перерождения» босса появляется эффект второй фазы
        public void InstantiateBossParticleFX()
        {
            // В туториале без проверок: событие в общем клипе сработало бы и у обычного врага (NullReferenceException)
            if (enemyBossManager == null || enemyBossManager.particleFX == null)
                return;

            BossFXTransform bossFxTransform = GetComponentInChildren<BossFXTransform>();
            Transform fxParent = bossFxTransform != null ? bossFxTransform.transform : null;

            // Точки BossFXTransform нет — эффект вешается на оружие в правой руке (у автора огонь на мече)
            if (fxParent == null)
            {
                foreach (WeaponHolderSlot slot in GetComponentsInChildren<WeaponHolderSlot>())
                {
                    if (slot.isRightHandSlot && slot.currentWeaponModel != null)
                    {
                        fxParent = slot.currentWeaponModel.transform;
                        break;
                    }
                }
            }

            if (fxParent == null)
                fxParent = transform;

            SpellFX.Spawn(enemyBossManager.particleFX, fxParent.position, fxParent.rotation, fxParent, bossParticleFXScale);
        }

        // В оригинале — души. В стиле NieR враг отдаёт игроку опыт (уровень растёт сам) и деньги.
        // Погибший компаньон (команда игрока) ничего не даёт.
        // Компаньон выпускает заклинание в кадр события клипа
        public override void SuccessfullyCastSpell()
        {
            CompanionSpellCaster caster = GetComponentInParent<CompanionSpellCaster>();
            if (caster != null)
                caster.OnCastEvent();
        }

        public override void AwardSoulsOnDeath()
        {
            PlayerStatsManager playerStats = FindFirstObjectByType<PlayerStatsManager>();
            EnemyStatsManager enemyStats = GetComponentInParent<EnemyStatsManager>();

            if (playerStats == null || enemyStats == null || playerStats.teamIDNumber == enemyStats.teamIDNumber)
                return;

            playerStats.AddExperience(enemyStats.experienceAwardedOnDeath);
            playerStats.AddGold(enemyStats.goldAwardedOnDeath);
        }

        private void OnAnimatorMove()
        {
            float delta = Time.deltaTime;

            // При нулевом deltaTime (первый кадр, пауза) деление 0 / 0 даёт NaN, и Rigidbody отклоняет скорость.
            if (delta <= 0)
                return;

            Vector3 velocity;

            // В туториале условие — isPreformingAction, но он держится всё время восстановления после удара.
            // Теперь в это время враг кружит (стрейф), а клипы стрейфа «на месте» — он шагал бы на месте.
            // Поэтому root motion берётся, только пока играет сама анимация действия (isInteracting).
            if (anim.GetBool(AnimatorParams.IsInteracting))
            {
                // Действия (атаки и т.п.) двигаются через root motion, как в туториале.
                Vector3 deltaPosition = anim.deltaPosition;
                deltaPosition.y = 0;
                velocity = deltaPosition / delta;
            }
            else
            {
                // Анимации локомоции из UAL сделаны «на месте»: deltaPosition у них нулевой, и через root motion
                // враг бежал на месте (в туториале клипы Mixamo с root motion). Скорость задаём кодом по
                // параметрам аниматора: Vertical — вперёд/назад, Horizontal — вбок (кружение вокруг цели).
                velocity = (enemyManager.transform.forward * anim.GetFloat(AnimatorParams.Vertical)
                    + enemyManager.transform.right * anim.GetFloat(AnimatorParams.Horizontal)) * enemyManager.movementSpeed;
            }

            // EP136: перемещение через CharacterController (в туториале — общий OnAnimatorMove персонажа)
            if (enemyLocomotionManager == null)
                enemyLocomotionManager = enemyManager.GetComponent<EnemyLocomotionManager>();

            if (enemyLocomotionManager != null && enemyLocomotionManager.characterController != null && enemyLocomotionManager.characterController.enabled)
                enemyLocomotionManager.characterController.Move(velocity * delta);

            // Поворот берётся из клипа (Turn Left / Turn Right / Turn Behind)
            if (anim.GetBool(AnimatorParams.IsRotatingWithRootMotion))
            {
                enemyManager.transform.rotation *= anim.deltaRotation;

                // Клипы Turn90 / Turn180 из UAL поворачивают только ноги: корпус в конце клипа смотрит туда же,
                // куда в начале, и deltaRotation за клип даёт ноль. Поэтому сам разворот к цели — кодом,
                // растянутый на длину клипа: ноги переступают, а корпус плавно доворачивается вместе с ними.
                RotateWithTurnAnimation();
            }
        }

        private void RotateWithTurnAnimation()
        {
            if (enemyManager.currentTarget == null || overrideLayerIndex < 0)
                return;

            AnimatorStateInfo stateInfo = anim.IsInTransition(overrideLayerIndex)
                ? anim.GetNextAnimatorStateInfo(overrideLayerIndex)
                : anim.GetCurrentAnimatorStateInfo(overrideLayerIndex);

            // Поворот прервали (урон и т.п.): не трогаем, иначе враг повернулся бы обратно к началу поворота
            if (!stateInfo.IsName("Turn Left") && !stateInfo.IsName("Turn Right") && !stateInfo.IsName("Turn Behind"))
                return;

            // Клип уходит в Empty на 90% (Exit Time) — к этому моменту разворот должен закончиться
            float progress = Mathf.Clamp01(stateInfo.normalizedTime / 0.85f);

            // Начался новый поворот — запоминаем, откуда поворачиваемся
            if (stateInfo.fullPathHash != currentTurnStateHash || progress < lastTurnProgress)
            {
                currentTurnStateHash = stateInfo.fullPathHash;
                turnStartRotation = enemyManager.transform.rotation;
            }

            lastTurnProgress = progress;

            Vector3 direction = enemyManager.currentTarget.transform.position - enemyManager.transform.position;
            direction.y = 0;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            enemyManager.transform.rotation = Quaternion.Slerp(turnStartRotation, targetRotation, Mathf.SmoothStep(0, 1, progress));
        }
    }
}
