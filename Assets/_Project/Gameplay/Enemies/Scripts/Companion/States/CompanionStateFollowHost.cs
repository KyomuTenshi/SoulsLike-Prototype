using UnityEngine;

namespace SG {
    // EP118: союзник бежит к хозяину по NavMesh, пока не окажется рядом (returnDistanceFromCompanion)
    public class CompanionStateFollowHost : State
    {
        public CompanionStateIdle idleState;
        [Tooltip("Дальше этого расстояния от игрока спутник переносится к нему")]
        public float catchUpTeleportDistance = 30f;

        static void CatchUp(EnemyManager ai)
        {
            Transform host = ai.companion.transform;
            Vector3 p = host.position - host.forward * 2f + host.right * 1.2f;
            if (UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                p = hit.position;
            CharacterController cc = ai.GetComponent<CharacterController>();
            bool was = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            ai.transform.SetPositionAndRotation(p, host.rotation);
            if (cc != null) cc.enabled = was;
            if (ai.navMeshAgent != null && ai.navMeshAgent.isOnNavMesh) ai.navMeshAgent.Warp(p);
            ai.currentTarget = null;
        }

        public override State Tick(EnemyManager aiCharacter, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            Animator anim = enemyAnimatorManager.anim;

            // Хозяина нет (или он погиб) — стоим на месте
            CharacterStatsManager hostStats = aiCharacter.companion != null ? aiCharacter.companion.characterStatsManager : null;
            if (aiCharacter.companion == null || (hostStats != null && hostStats.isDead))
            {
                anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return idleState;
            }

            if (aiCharacter.isInteracting)
                return this;

            if (aiCharacter.isPreformingAction)
            {
                anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return this;
            }

            // Добежал — останавливается и снова ищет врагов
            if (aiCharacter.distanceFromCompanion <= aiCharacter.returnDistanceFromCompanion)
            {
                anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return idleState;
            }

            // Бросает бой: щит опущен, цель забыта (иначе сразу вернулся бы к ней)
            aiCharacter.isBlocking = false;
            aiCharacter.currentTarget = null;

            // Отстала совсем (застряла, упала, игрок ушёл через туман/по лестнице) — появляется рядом, за спиной
            if (aiCharacter.distanceFromCompanion > catchUpTeleportDistance)
            {
                CatchUp(aiCharacter);
                anim.SetFloat(AnimatorParams.Vertical, 0, 0.1f, Time.deltaTime);
                return idleState;
            }

            RotateAlongNavMeshPath(aiCharacter, aiCharacter.companion.transform.position);

            // Далеко — бежит, рядом — переходит на шаг, чтобы не проскакивать мимо игрока
            float speed = aiCharacter.distanceFromCompanion > aiCharacter.returnDistanceFromCompanion + 3f ? 1f : 0.5f;
            anim.SetFloat(AnimatorParams.Vertical, speed, 0.1f, Time.deltaTime);
            anim.SetFloat(AnimatorParams.Horizontal, 0, 0.1f, Time.deltaTime);
            return this;
        }
    }
}
