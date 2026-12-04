using UnityEngine;

namespace SG {
    // EP118: союзник бежит к хозяину по NavMesh, пока не окажется рядом (returnDistanceFromCompanion)
    public class CompanionStateFollowHost : State
    {
        public CompanionStateIdle idleState;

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

            RotateAlongNavMeshPath(aiCharacter, aiCharacter.companion.transform.position);

            // В туториале бежит, только пока дальше maxDistanceFromCompanion; здесь — до самого хозяина
            anim.SetFloat(AnimatorParams.Vertical, 1, 0.1f, Time.deltaTime);
            anim.SetFloat(AnimatorParams.Horizontal, 0, 0.1f, Time.deltaTime);
            return this;
        }
    }
}
