using UnityEngine;

namespace SG {
    // EP119: погоня союзника — как у гуманоида, но не дальше поводка от хозяина
    public class CompanionStatePursueTarget : PursueTargetStateHumanoid
    {
        public CompanionStateFollowHost followHostState;

        public override State Tick(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            if (enemy.companion != null && enemy.distanceFromCompanion > enemy.maxDistanceFromCompanion)
                return followHostState;

            return base.Tick(enemy, enemyStats, enemyAnimatorManager);
        }
    }
}
