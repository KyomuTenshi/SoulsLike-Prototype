using UnityEngine;

namespace SG {
    // EP109: погоня гуманоида: бежит к цели по NavMesh, пока не окажется в радиусе боя (maximumAggroRadius).
    // У лучника радиус большой — он останавливается далеко и стреляет.
    public class PursueTargetStateHumanoid : State
    {
        public IdleStateHumanoid idleState;
        public CombatStanceStateHumanoid combatStanceState;
        public RotateTowardsTargetState rotateTowardsTargetState;

        public override State Tick(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            // Цель умерла или пропала — возвращаемся к ожиданию (в туториале враг продолжал бы бежать к трупу)
            if (enemy.currentTarget == null || enemy.currentTarget.isDead)
            {
                enemy.currentTarget = null;
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return idleState;
            }

            Vector3 targetDirection = enemy.currentTarget.transform.position - enemy.transform.position;
            float distanceFromTarget = Vector3.Distance(enemy.currentTarget.transform.position, enemy.transform.position);
            float viewableAngle = Vector3.SignedAngle(targetDirection, enemy.transform.forward, Vector3.up);

            HandleRotateTowardsTarget(enemy);

            // Цель сбоку или за спиной — сначала разворот на месте анимацией
            if (rotateTowardsTargetState != null && (viewableAngle > 65 || viewableAngle < -65))
                return rotateTowardsTargetState;

            if (enemy.isInteracting)
                return this;

            if (enemy.isPreformingAction)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return this;
            }

            if (distanceFromTarget > enemy.maximumAggroRadius)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 1, 0.1f, Time.deltaTime);
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0, 0.1f, Time.deltaTime);
                return this;
            }

            return combatStanceState;
        }

        private void HandleRotateTowardsTarget(EnemyManager enemy)
        {
            //Rotate manually
            if (enemy.isPreformingAction)
            {
                Vector3 direction = enemy.currentTarget.transform.position - enemy.transform.position;
                direction.y = 0;

                if (direction.sqrMagnitude < 0.0001f)
                    return;

                Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
                enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, targetRotation, enemy.rotationSpeed * Time.deltaTime);
            }
            //Rotate with pathfinding (navmesh)
            else
            {
                RotateAlongNavMeshPath(enemy, enemy.currentTarget.transform.position);
            }
        }
    }
}
