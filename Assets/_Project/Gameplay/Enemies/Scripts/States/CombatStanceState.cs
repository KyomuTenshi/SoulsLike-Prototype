using UnityEngine;

namespace SG {
    // Боевая стойка: враг кружит вокруг цели (стрейф), выбирает атаку и, когда восстановился, атакует.
    public class CombatStanceState : State
    {
        public AttackState attackState;
        public EnemyAttackAction[] enemyAttacks;
        public PursueTargetState pursueTargetState;

        [Header("Circling")]
        [Tooltip("На каком расстоянии от цели враг кружит, пока восстанавливается после удара")]
        public float circlingDistance = 2.5f;
        [Tooltip("Насколько можно отклониться от этого расстояния, прежде чем враг шагнёт вперёд или назад")]
        public float circlingDistanceTolerance = 0.4f;

        protected bool randomDestinationSet = false;
        protected float verticalMovementValue = 0;
        protected float horizontalMovementValue = 0;

        public override State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            float distanceFromTarget = Vector3.Distance(enemyManager.currentTarget.transform.position, enemyManager.transform.position);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, verticalMovementValue, 0.2f, Time.deltaTime);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, horizontalMovementValue, 0.2f, Time.deltaTime);
            attackState.hasPerformedAttack = false;

            // Пока враг в анимации (урон, Parried, Riposted), стойка ничего не решает
            if (enemyManager.isInteracting)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);
                return this;
            }

            if (distanceFromTarget > enemyManager.maximumAggroRadius)
            {
                // В туториале направление кружения не сбрасывается: вернувшись в стойку,
                // враг продолжал бы идти в старую сторону. Сбрасываем, чтобы он выбрал заново.
                randomDestinationSet = false;
                return pursueTargetState;
            }

            if (!randomDestinationSet)
            {
                randomDestinationSet = true;
                DecideCirclingAction(enemyAnimatorManager);
            }

            KeepCirclingDistance(enemyManager, distanceFromTarget);

            HandleRotateTowardsTarget(enemyManager);
            enemyManager.navMeshAgent.transform.localPosition = Vector3.zero;
            enemyManager.navMeshAgent.transform.localRotation = Quaternion.identity;

            // Удар выбирается заранее, пока враг восстанавливается. Если цель за это время отошла или ушла вбок,
            // удар пришёлся бы по воздуху — выбираем заново, когда цель снова окажется в досягаемости
            if (attackState.currentAttack != null && !IsInReach(enemyManager, attackState.currentAttack))
                attackState.currentAttack = null;

            if (enemyManager.currentRecoveryTime <= 0 && attackState.currentAttack != null)
            {
                randomDestinationSet = false;
                return attackState;
            }
            else
            {
                GetNewAttack(enemyManager);
            }

            return this;
        }

        protected bool IsInReach(EnemyManager enemyManager, EnemyAttackAction attack)
        {
            Vector3 toTarget = enemyManager.currentTarget.transform.position - enemyManager.transform.position;
            float distance = toTarget.magnitude;
            toTarget.y = 0;
            float angle = Vector3.Angle(toTarget, enemyManager.transform.forward);
            return distance <= attack.maximumDistanceNeededToAttack
                && distance >= attack.minimumDistanceNeededToAttack
                && angle <= attack.maximumAttackAngle;
        }

        private void HandleRotateTowardsTarget(EnemyManager enemyManager)
        {
            //Rotate manually
            if (enemyManager.isPreformingAction)
            {
                Vector3 direction = enemyManager.currentTarget.transform.position - transform.position;
                direction.y = 0;
                direction.Normalize();

                if (direction == Vector3.zero)
                {
                    direction = transform.forward;
                }

                Quaternion targetRotation = Quaternion.LookRotation(direction);
                enemyManager.transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, enemyManager.rotationSpeed * Time.deltaTime);
            }
            //Rotate with pathfinding (navmesh)
            else
            {
                RotateAlongNavMeshPath(enemyManager, enemyManager.currentTarget.transform.position);
            }
        }

        private void DecideCirclingAction(EnemyAnimatorManager enemyAnimatorManager)
        {
            //Circle with only forward vertical movement
            //Circle with running
            //Circle with walking only
            WalkAroundTarget(enemyAnimatorManager);
        }

        // В туториале Vertical всегда 0.5: враг кружил, всё время идя вперёд, и быстро упирался в игрока.
        // Здесь вперёд-назад зависит от расстояния: пока идёт восстановление — держит дистанцию кружения
        // и обходит цель боком, а когда готов атаковать — подходит на расстояние удара.
        private void KeepCirclingDistance(EnemyManager enemyManager, float distanceFromTarget)
        {
            if (enemyManager.currentRecoveryTime <= 0)
            {
                verticalMovementValue = 0.5f;
                return;
            }

            // Раньше враг отступал, как только к нему подходили, и успевал уйти из-под удара.
            // Теперь вблизи он стоит на месте лицом к цели (кружить боком тоже перестаёт)
            if (distanceFromTarget < circlingDistance - circlingDistanceTolerance)
            {
                verticalMovementValue = 0;
                horizontalMovementValue = 0;
            }
            else if (distanceFromTarget > circlingDistance + circlingDistanceTolerance)
            {
                verticalMovementValue = 0.5f;
            }
            else
            {
                verticalMovementValue = 0;
            }
        }

        private void WalkAroundTarget(EnemyAnimatorManager enemyAnimatorManager)
        {
            verticalMovementValue = 0.5f;

            horizontalMovementValue = Random.Range(-1, 1);

            if (horizontalMovementValue <= 1 && horizontalMovementValue >= 0)
            {
                horizontalMovementValue = 0.5f;
            }
            else if (horizontalMovementValue >= -1 && horizontalMovementValue < 0)
            {
                horizontalMovementValue = -0.5f;
            }
        }

        protected virtual void GetNewAttack(EnemyManager enemyManager)
        {
            Vector3 targetsDirection = enemyManager.currentTarget.transform.position - transform.position;
            float viewableAngle = Vector3.Angle(targetsDirection, transform.forward);
            float distanceFromTarget = Vector3.Distance(enemyManager.currentTarget.transform.position, transform.position);

            int maxScore = 0;

            for (int i = 0; i < enemyAttacks.Length; i++)
            {
                EnemyAttackAction enemyAttackAction = enemyAttacks[i];

                if (distanceFromTarget <= enemyAttackAction.maximumDistanceNeededToAttack
                    && distanceFromTarget >= enemyAttackAction.minimumDistanceNeededToAttack)
                {
                    if (viewableAngle <= enemyAttackAction.maximumAttackAngle
                        && viewableAngle >= enemyAttackAction.minimumAttackAngle)
                    {
                        maxScore += enemyAttackAction.attackScore;
                    }
                }
            }

            int randomValue = Random.Range(0, maxScore);
            int temporaryScore = 0;

            for (int i = 0; i < enemyAttacks.Length; i++)
            {
                EnemyAttackAction enemyAttackAction = enemyAttacks[i];

                if (distanceFromTarget <= enemyAttackAction.maximumDistanceNeededToAttack
                    && distanceFromTarget >= enemyAttackAction.minimumDistanceNeededToAttack)
                {
                    if (viewableAngle <= enemyAttackAction.maximumAttackAngle
                        && viewableAngle >= enemyAttackAction.minimumAttackAngle)
                    {
                        if (attackState.currentAttack != null)
                            return;

                        temporaryScore += enemyAttackAction.attackScore;

                        if (temporaryScore > randomValue)
                        {
                            attackState.currentAttack = enemyAttackAction;
                        }
                    }
                }
            }
        }
    }
}
