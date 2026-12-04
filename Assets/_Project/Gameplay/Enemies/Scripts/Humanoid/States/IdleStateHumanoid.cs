using UnityEngine;

namespace SG {
    // EP109: ожидание гуманоида. Как IdleState, но цель должна быть видна: стена между врагом и целью
    // (слои layersThatBlockLineOfSight) скрывает её.
    public class IdleStateHumanoid : State
    {
        public PursueTargetStateHumanoid pursueTargetState;
        public LayerMask detectionLayer = (1 << 8) | (1 << 9);
        public LayerMask layersThatBlockLineOfSight = 1 << 3;

        public override State Tick(EnemyManager aiCharacter, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0, 0.1f, Time.deltaTime);

            //Searches for a potential target within the detection radius
            Collider[] colliders = PhysicsBuffer.Colliders;
            int count = PhysicsBuffer.OverlapSphere(aiCharacter.transform.position, aiCharacter.detectionRadius, detectionLayer);

            for (int i = 0; i < count; i++)
            {
                CharacterManager targetCharacter = colliders[i].transform.GetComponent<CharacterManager>();

                //If a potential target is found, that is not on the same team as the A.I we proceed to the next step
                if (targetCharacter == null || targetCharacter == aiCharacter || targetCharacter.characterStatsManager == null)
                    continue;

                CharacterStatsManager targetStats = targetCharacter.characterStatsManager;

                if (targetStats.teamIDNumber == enemyStats.teamIDNumber || targetStats.isDead)
                    continue;

                // Тренировочный манекен — для ударов игрока; компаньон не тратит на него заклинания
                if (targetCharacter is TrainingDummyManager)
                    continue;

                Vector3 targetDirection = targetCharacter.transform.position - aiCharacter.transform.position;
                float viewableAngle = Vector3.Angle(targetDirection, aiCharacter.transform.forward);

                //If a potential target is found, it has to be standing infront of the A.I's field of view
                if (viewableAngle > aiCharacter.minimumDetectionAngle && viewableAngle < aiCharacter.maximumDetectionAngle)
                {
                    //If the A.I's potential target has an obstruction in between the A.I and itself, we do not add it as our current target
                    if (Physics.Linecast(EyePosition(aiCharacter), EyePosition(targetCharacter), layersThatBlockLineOfSight, QueryTriggerInteraction.Ignore))
                        continue;

                    aiCharacter.currentTarget = targetStats;
                }
            }

            //Handle switching to next state
            if (aiCharacter.currentTarget != null)
                return pursueTargetState;

            return this;
        }

        // В туториале — lockOnTransform. Если он не задан, берём уровень глаз (1.5 м)
        static Vector3 EyePosition(CharacterManager character)
        {
            return character.lockOnTransform != null ? character.lockOnTransform.position : character.transform.position + Vector3.up * 1.5f;
        }
    }
}
