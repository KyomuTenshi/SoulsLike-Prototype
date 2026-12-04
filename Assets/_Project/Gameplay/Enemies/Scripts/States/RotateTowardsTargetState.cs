using UnityEngine;

namespace SG {
    // Разворот на месте анимацией: цель сбоку — поворот на 90°, за спиной — на 180°.
    public class RotateTowardsTargetState : State
    {
        // EP109: тип State, чтобы состояние работало и со стойкой гуманоида (CombatStanceStateHumanoid)
        public State combatStanceState;

        public override State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);

            // В туториале без проверки: без цели здесь NullReferenceException (видно в консоли у автора)
            if (enemyManager.currentTarget == null)
                return this;

            Vector3 targetDirection = enemyManager.currentTarget.transform.position - enemyManager.transform.position;
            // Положительный угол — цель слева, отрицательный — справа
            float viewableAngle = Vector3.SignedAngle(targetDirection, enemyManager.transform.forward, Vector3.up);

            // isInteracting читаем прямо из аниматора: поле в EnemyManager обновляется в Update, а состояния
            // тикают в FixedUpdate — без этого поворот мог запуститься дважды подряд и начаться заново.
            if (enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInteracting))
                return this; //When we enter the state we will still be interacting from the attack animation so we pause here until it has finished

            // В туториале границы -101 и -100 оставляли щель (угол -100.5 не попадал ни в одно условие)
            if (viewableAngle >= 100 && viewableAngle <= 180)
            {
                enemyAnimatorManager.PlayTargetAnimationWithRootRotation("Turn Behind", true);
                return this;
            }
            else if (viewableAngle <= -100 && viewableAngle >= -180)
            {
                enemyAnimatorManager.PlayTargetAnimationWithRootRotation("Turn Behind", true);
                return this;
            }
            else if (viewableAngle <= -45 && viewableAngle > -100)
            {
                enemyAnimatorManager.PlayTargetAnimationWithRootRotation("Turn Right", true);
                return this;
            }
            else if (viewableAngle >= 45 && viewableAngle < 100)
            {
                enemyAnimatorManager.PlayTargetAnimationWithRootRotation("Turn Left", true);
                return this;
            }

            return combatStanceState;
        }
    }
}
