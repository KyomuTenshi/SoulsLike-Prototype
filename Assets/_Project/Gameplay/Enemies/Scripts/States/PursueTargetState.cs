using UnityEngine;

namespace SG {
    public class PursueTargetState : State
    {
        public CombatStanceState combatStanceState;
        public RotateTowardsTargetState rotateTowardsTargetState;

        [Header("Lose Target")]
        // Если задан, враг теряет игрока дальше loseTargetDistance и возвращается в засаду (садится на место).
        public AmbushState ambushState;
        public float loseTargetDistance = 10;

        public override State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            Vector3 targetDirection = enemyManager.currentTarget.transform.position - enemyManager.transform.position;
            float distanceFromTarget = Vector3.Distance(enemyManager.currentTarget.transform.position, enemyManager.transform.position);
            float viewableAngle = Vector3.SignedAngle(targetDirection, enemyManager.transform.forward, Vector3.up);

            if (ambushState != null && distanceFromTarget > loseTargetDistance)
            {
                enemyManager.currentTarget = null;
                return ambushState;
            }

            HandleRotateTowardsTarget(enemyManager);
            enemyManager.navMeshAgent.transform.localPosition = Vector3.zero;
            enemyManager.navMeshAgent.transform.localRotation = Quaternion.identity;

            // Цель сбоку или за спиной — сначала разворот на месте анимацией
            if (viewableAngle > 65 || viewableAngle < -65)
                return rotateTowardsTargetState;

            if (enemyManager.isInteracting)
                return this;

            if (enemyManager.isPreformingAction)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return this;
            }

            if (distanceFromTarget > enemyManager.maximumAggroRadius)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 1, 0.1f, Time.deltaTime);
                // Кружение из боевой стойки не должно продолжаться в погоне
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0, 0.1f, Time.deltaTime);
            }

            if (distanceFromTarget <= enemyManager.maximumAggroRadius)
            {
                return combatStanceState;
            }
            else
            {
                return this;
            }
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
    }
}
