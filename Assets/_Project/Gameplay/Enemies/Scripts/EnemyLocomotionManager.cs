using UnityEngine;

namespace SG {
    // EP136: враг тоже двигается через CharacterController: горизонталь — root motion и параметры аниматора
    // (EnemyAnimatorManager.OnAnimatorMove), гравитация и падение — в CharacterLocomotionManager
    public class EnemyLocomotionManager : CharacterLocomotionManager
    {
        EnemyManager enemyManager;
        EnemyAnimatorManager enemyAnimatorManager;

        public LayerMask detectionLayer;

        protected override void Awake()
        {
            base.Awake();
            enemyManager = GetComponent<EnemyManager>();
            enemyAnimatorManager = GetComponentInChildren<EnemyAnimatorManager>();

            // У ИИ подшаг короче: он и так подходит на дистанцию удара
            attackLungeDistance = 1.2f;
            attackNoTargetStep = 0.2f;
        }

        protected override CharacterManager FindAttackTarget()
        {
            return enemyManager != null && enemyManager.currentTarget != null
                ? enemyManager.currentTarget.GetComponent<CharacterManager>()
                : null;
        }
    }
}
