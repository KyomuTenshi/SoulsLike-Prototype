using UnityEngine;

namespace SG {
    // EP110–113: атака гуманоида. Ближний бой — через действие оружия (ItemBasedAttackAction), с комбо.
    // Дальний — выстрел натянутой стрелой в цель.
    public class AttackStateHumanoid : State
    {
        public CombatStanceStateHumanoid combatStanceState;
        public PursueTargetStateHumanoid pursueTargetState;
        public RotateTowardsTargetState rotateTowardsTargetState;
        public ItemBasedAttackAction currentAttack;

        bool willDoComboOnNextAttack = false;
        public bool hasPerformedAttack = false;

        public override State Tick(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            if (enemy.currentTarget == null || enemy.currentTarget.isDead)
            {
                ResetStateFlags();
                return combatStanceState;
            }

            float distanceFromTarget = Vector3.Distance(enemy.currentTarget.transform.position, enemy.transform.position);

            RotateTowardsTargetWhilstAttacking(enemy);

            if (currentAttack == null)
                return combatStanceState;

            if (distanceFromTarget > enemy.maximumAggroRadius)
            {
                // Серия обрывается: иначе при следующем входе сюда враг ждал бы окна комбо от старой атаки
                ResetStateFlags();
                return pursueTargetState;
            }

            if (willDoComboOnNextAttack && enemy.canDoCombo)
            {
                AttackTargetWithCombo(enemy);
            }

            if (!hasPerformedAttack && currentAttack != null)
            {
                AttackTarget(enemyAnimatorManager, enemy);
                RollForComboChance(enemy);
            }

            if (willDoComboOnNextAttack && hasPerformedAttack)
            {
                // Атаку прервали (урон, парирование) и окно комбо так и не открылось: без этого враг
                // навсегда оставался бы в этом состоянии
                if (!enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInteracting))
                {
                    ResetStateFlags();
                    return rotateTowardsTargetState;
                }

                return this; //GOES BACK UP TO PREFORM THE COMBO
            }

            ResetStateFlags();
            return rotateTowardsTargetState;
        }

        private void AttackTarget(EnemyAnimatorManager enemyAnimatorManager, EnemyManager enemy)
        {
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);
            currentAttack.PerformAttackAction(enemy);
            enemy.currentRecoveryTime = currentAttack.recoveryTime;
            // Пока идёт восстановление, враг двигается root motion атаки (EnemyAnimatorManager.OnAnimatorMove)
            enemy.isPreformingAction = true;
            hasPerformedAttack = true;
        }

        // Продолжение комбо: то же действие оружия, пока открыто окно комбо — оно само выберет следующий удар цепочки
        private void AttackTargetWithCombo(EnemyManager enemy)
        {
            willDoComboOnNextAttack = false;
            currentAttack.PerformAttackAction(enemy);
            enemy.currentRecoveryTime = currentAttack.recoveryTime;
            enemy.isPreformingAction = true;
            currentAttack = null;
        }

        private void RotateTowardsTargetWhilstAttacking(EnemyManager enemy)
        {
            //Rotate manually
            if (enemy.canRotate && enemy.isInteracting)
            {
                Vector3 direction = enemy.currentTarget.transform.position - enemy.transform.position;
                direction.y = 0;

                if (direction.sqrMagnitude < 0.0001f)
                    return;

                Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
                enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, targetRotation, enemy.rotationSpeed * Time.deltaTime);
            }
        }

        private void RollForComboChance(EnemyManager enemy)
        {
            float comboChance = Random.Range(0, 100);
            willDoComboOnNextAttack = enemy.allowAIToPerformCombos && currentAttack != null
                && currentAttack.actionCanCombo && comboChance <= enemy.comboLikelyHood;
        }

        private void ResetStateFlags()
        {
            willDoComboOnNextAttack = false;
            hasPerformedAttack = false;
            // В туториале атака после удара без комбо не сбрасывается, и враг бил одним и тем же ударом.
            // Сбрасываем: в стойке будет выбрана новая атака.
            currentAttack = null;
        }
    }
}
