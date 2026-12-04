using UnityEngine;

namespace SG {
    public class AttackState : State
    {
        public RotateTowardsTargetState rotateTowardsTargetState;
        public CombatStanceState combatStanceState;
        public PursueTargetState pursueTargetState;
        public EnemyAttackAction currentAttack;

        bool willDoComboOnNextAttack = false;
        public bool hasPerformedAttack = false;

        public override State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            float distanceFromTarget = Vector3.Distance(enemyManager.currentTarget.transform.position, enemyManager.transform.position);

            RotateTowardsTargetWhilstAttacking(enemyManager);

            if (distanceFromTarget > enemyManager.maximumAggroRadius)
            {
                // Серия обрывается: иначе при следующем входе сюда враг ждал бы окна комбо от старой атаки
                willDoComboOnNextAttack = false;
                return pursueTargetState;
            }

            if (willDoComboOnNextAttack && enemyManager.canDoCombo)
            {
                AttackTargetWithCombo(enemyAnimatorManager, enemyManager);
            }

            // В туториале без проверки: если атака не выбрана, здесь был бы NullReferenceException
            if (!hasPerformedAttack && currentAttack != null)
            {
                AttackTarget(enemyAnimatorManager, enemyManager);
                RollForComboChance(enemyManager);
            }

            if (willDoComboOnNextAttack && hasPerformedAttack)
            {
                // Атаку прервали (урон, парирование) и окно комбо так и не открылось: без этого враг
                // навсегда оставался бы в AttackState. isInteracting читаем из аниматора — поле в EnemyManager
                // обновится только в следующем Update, а анимацию мы могли запустить в этом же тике.
                if (!enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInteracting))
                {
                    willDoComboOnNextAttack = false;
                    currentAttack = null;
                    return rotateTowardsTargetState;
                }

                return this; //GOES BACK UP TO PREFORM THE COMBO
            }

            // В туториале атака после удара без комбо не сбрасывается, и враг бил одним и тем же ударом
            // каждый раз. Сбрасываем: в стойке будет выбрана новая атака.
            currentAttack = null;
            return rotateTowardsTargetState;
        }

        private void AttackTarget(EnemyAnimatorManager enemyAnimatorManager, EnemyManager enemyManager)
        {
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);
            // Какой рукой бьёт атака: OpenDamageCollider включит коллайдер этой руки
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingRightHand, currentAttack.isRightHandedAction);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingLeftHand, !currentAttack.isRightHandedAction);
            enemyAnimatorManager.PlayTargetAnimation(currentAttack.actionAnimation, true);
            enemyManager.currentRecoveryTime = currentAttack.recoveryTime;
            // Пока идёт восстановление, враг двигается root motion атаки (EnemyAnimatorManager.OnAnimatorMove)
            enemyManager.isPreformingAction = true;
            hasPerformedAttack = true;
        }

        private void AttackTargetWithCombo(EnemyAnimatorManager enemyAnimatorManager, EnemyManager enemyManager)
        {
            willDoComboOnNextAttack = false;
            // Какой рукой бьёт атака: OpenDamageCollider включит коллайдер этой руки
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingRightHand, currentAttack.isRightHandedAction);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingLeftHand, !currentAttack.isRightHandedAction);
            enemyAnimatorManager.PlayTargetAnimation(currentAttack.actionAnimation, true);
            // В туториале здесь только комментарий "SET COOL DOWN TIME": восстановление после второго удара
            enemyManager.currentRecoveryTime = currentAttack.recoveryTime;
            enemyManager.isPreformingAction = true;
            currentAttack = null;
        }

        private void RotateTowardsTargetWhilstAttacking(EnemyManager enemyManager)
        {
            //Rotate manually
            if (enemyManager.canRotate && enemyManager.isInteracting)
            {
                Vector3 direction = enemyManager.currentTarget.transform.position - transform.position;
                direction.y = 0;
                direction.Normalize();

                if (direction == Vector3.zero)
                {
                    direction = transform.forward;
                }

                // В туториале rotationSpeed / Time.deltaTime — множитель больше 1, и враг поворачивался рывком
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                enemyManager.transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, enemyManager.rotationSpeed * Time.deltaTime);
            }
        }

        private void RollForComboChance(EnemyManager enemyManager)
        {
            float comboChance = Random.Range(0, 100);
            willDoComboOnNextAttack = false;

            if (enemyManager.allowAIToPerformCombos && comboChance <= enemyManager.comboLikelyHood)
            {
                if (currentAttack.comboAction != null)
                {
                    willDoComboOnNextAttack = true;
                    currentAttack = currentAttack.comboAction;
                }
                else
                {
                    willDoComboOnNextAttack = false;
                    currentAttack = null;
                }
            }
        }
    }
}
