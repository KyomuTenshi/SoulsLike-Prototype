using UnityEngine;

namespace SG {
    // EP118: ожидание фантома-союзника. Ищет врагов как гуманоид, но если хозяин ушёл далеко — бежит за ним.
    // В туториале состояния союзника — копии состояний гуманоида; здесь они наследуют их и добавляют только поводок.
    public class CompanionStateIdle : IdleStateHumanoid
    {
        public CompanionStateFollowHost followHostState;

        public override State Tick(EnemyManager aiCharacter, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            if (aiCharacter.companion != null && aiCharacter.distanceFromCompanion > aiCharacter.maxDistanceFromCompanion)
                return followHostState;

            return base.Tick(aiCharacter, enemyStats, enemyAnimatorManager);
        }
    }
}
