using UnityEngine;

namespace SG {
    // EP109–115: боевая стойка гуманоида. Поведение зависит от стиля боя (EnemyManager.combatStyle):
    // мечник со щитом кружит, блокирует и уклоняется. Парирование, рипост и лучник в этом проекте не используются.
    public class CombatStanceStateHumanoid : State
    {
        public IdleStateHumanoid idleState;
        public AttackStateHumanoid attackState;
        public ItemBasedAttackAction[] enemyAttacks;
        public PursueTargetStateHumanoid pursueTargetState;

        [Header("Circling")]
        [Tooltip("На каком расстоянии от цели враг кружит, пока восстанавливается после удара")]
        public float circlingDistance = 2.5f;
        [Tooltip("Насколько можно отклониться от этого расстояния, прежде чем враг шагнёт вперёд или назад")]
        public float circlingDistanceTolerance = 0.4f;

        [Header("Reactions")]
        [Tooltip("Ближе этого расстояния ИИ реагирует на замах цели (парирование, уклонение)")]
        public float reactionDistance = 3.5f;

        protected bool randomDestinationSet = false;
        protected float verticalMovementValue = 0;
        protected float horizontalMovementValue = 0;

        [Header("State Flags")]
        public bool willPerformBlock = false;
        public bool willPerformDodge = false;

        bool hasPerformedDodge = false;
        bool hasRandomDodgeDirection = false;
        Quaternion targetDodgeDirection;

        public override State Tick(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            // Цель умерла — опускаем щит и возвращаемся к ожиданию (в туториале враг кружил бы вокруг трупа)
            if (enemy.currentTarget == null || enemy.currentTarget.isDead)
            {
                enemy.currentTarget = null;
                ResetStateFlags(enemy);
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);
                return idleState;
            }

            return ProcessSwordAndShieldCombatStyle(enemy, enemyStats, enemyAnimatorManager);
        }

        private State ProcessSwordAndShieldCombatStyle(EnemyManager enemy, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            float distanceFromTarget = Vector3.Distance(enemy.currentTarget.transform.position, enemy.transform.position);
            CharacterManager targetCharacter = enemy.currentTarget.GetComponent<CharacterManager>();

            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, verticalMovementValue, 0.2f, Time.deltaTime);
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, horizontalMovementValue, 0.2f, Time.deltaTime);

            //If the A.I is performing some sort of action STOP all movement
            if (enemy.isInteracting)
            {
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Horizontal, 0);
                return this;
            }

            //If the A.I has gotten too far from it's target, return the A.I to it's pursue target state
            if (distanceFromTarget > enemy.maximumAggroRadius)
            {
                ResetStateFlags(enemy);
                return pursueTargetState;
            }

            //Randomizes the walking pattern of our A.I so they circle the player
            if (!randomDestinationSet)
            {
                randomDestinationSet = true;
                DecideCirclingAction();

                // Решения о защите принимаются раз за «раунд» — до следующей атаки самого ИИ
                if (enemy.allowAIToPerformBlock)
                    RollForBlockChance(enemy);

                if (enemy.allowAIToPerformDodge)
                    RollForDodgeChance(enemy);

            }


            // Цель замахнулась рядом с ИИ: уклонение
            if (targetCharacter != null && targetCharacter.isAttacking && distanceFromTarget <= reactionDistance)
            {
                //IF ENEMY IS ATTACKING THIS A.I
                if (willPerformDodge && !hasPerformedDodge)
                {
                    Dodge(enemy, enemyStats);
                    return this;
                }
            }

            if (willPerformBlock)
                BlockUsingOffHand(enemy);

            KeepCirclingDistance(enemy, distanceFromTarget);
            HandleRotateTowardsTarget(enemy);

            if (enemy.currentRecoveryTime <= 0 && attackState.currentAttack != null)
            {
                ResetStateFlags(enemy);
                return attackState;
            }
            else
            {
                GetNewAttack(enemy);
            }

            return this;
        }

        private void HandleRotateTowardsTarget(EnemyManager enemy)
        {
            //Rotate manually
            if (enemy.isPreformingAction)
                RotateTowardsTargetManually(enemy);
            //Rotate with pathfinding (navmesh)
            else
                RotateAlongNavMeshPath(enemy, enemy.currentTarget.transform.position);
        }

        private void RotateTowardsTargetManually(EnemyManager enemy)
        {
            Vector3 direction = enemy.currentTarget.transform.position - enemy.transform.position;
            direction.y = 0;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, targetRotation, enemy.rotationSpeed * Time.deltaTime);
        }

        private void DecideCirclingAction()
        {
            //Circle with only forward vertical movement
            //Circle with running
            //Circle with walking only
            WalkAroundTarget();
        }

        private void WalkAroundTarget()
        {
            verticalMovementValue = 0.5f;
            horizontalMovementValue = Random.Range(0, 2) == 0 ? -0.5f : 0.5f;
        }

        // Пока идёт восстановление — держит дистанцию кружения и обходит цель боком, а когда готов атаковать — подходит
        private void KeepCirclingDistance(EnemyManager enemy, float distanceFromTarget)
        {
            // Готов атаковать — подходит, но не ближе stoppingDistance (EP117: иначе упирается в цель)
            if (enemy.currentRecoveryTime <= 0)
            {
                verticalMovementValue = distanceFromTarget > enemy.stoppingDistance ? 0.5f : 0;
                return;
            }

            // Раньше гуманоид отступал, как только к нему подходили, и успевал уйти из-под удара.
            // Теперь вблизи он стоит лицом к цели: защищается блоком, уклонением и парированием
            if (distanceFromTarget < circlingDistance - circlingDistanceTolerance)
            {
                verticalMovementValue = 0;
                horizontalMovementValue = 0;
            }
            else if (distanceFromTarget > circlingDistance + circlingDistanceTolerance)
                verticalMovementValue = 0.5f;
            else
                verticalMovementValue = 0;
        }

        protected virtual void GetNewAttack(EnemyManager enemy)
        {
            if (attackState.currentAttack != null || enemyAttacks == null)
                return;

            Vector3 targetsDirection = enemy.currentTarget.transform.position - enemy.transform.position;
            float viewableAngle = Vector3.Angle(targetsDirection, enemy.transform.forward);
            float distanceFromTarget = Vector3.Distance(enemy.currentTarget.transform.position, enemy.transform.position);

            int maxScore = 0;

            foreach (ItemBasedAttackAction attack in enemyAttacks)
            {
                if (IsAttackPossible(attack, distanceFromTarget, viewableAngle))
                    maxScore += attack.attackScore;
            }

            int randomValue = Random.Range(0, maxScore);
            int temporaryScore = 0;

            foreach (ItemBasedAttackAction attack in enemyAttacks)
            {
                if (!IsAttackPossible(attack, distanceFromTarget, viewableAngle))
                    continue;

                temporaryScore += attack.attackScore;

                if (temporaryScore > randomValue)
                {
                    attackState.currentAttack = attack;
                    return;
                }
            }
        }

        static bool IsAttackPossible(ItemBasedAttackAction attack, float distanceFromTarget, float viewableAngle)
        {
            return attack != null
                && distanceFromTarget <= attack.maximumDistanceNeededToAttack
                && distanceFromTarget >= attack.minimumDistanceNeededToAttack
                && viewableAngle <= attack.maximumAttackAngle
                && viewableAngle >= attack.minimumAttackAngle;
        }

        //A.I ROLLS
        private void RollForBlockChance(EnemyManager enemy)
        {
            willPerformBlock = Random.Range(0, 100) < enemy.blockLikelyHood;
        }

        private void RollForDodgeChance(EnemyManager enemy)
        {
            willPerformDodge = Random.Range(0, 100) < enemy.dodgeLikelyHood;
        }

        //CALLED WHEN EVER WE EXIT THIS STATE, SO WHEN WE RETURN ALL FLAGS ARE RESET AND CAN BE RE-ROLLED
        protected void ResetStateFlags(EnemyManager enemy)
        {
            randomDestinationSet = false;
            willPerformBlock = false;
            willPerformDodge = false;
            hasPerformedDodge = false;
            hasRandomDodgeDirection = false;

            // Нет в туториале: щит опускается, когда ИИ уходит атаковать или в погоню
            enemy.isBlocking = false;
        }

        //A.I ACTIONS
        private void BlockUsingOffHand(EnemyManager enemy)
        {
            if (enemy.isBlocking || enemy.isInteracting)
                return;

            WeaponItem leftWeapon = enemy.characterInventoryManager.leftWeapon;

            if (leftWeapon == null || leftWeapon.oh_hold_LB_Action == null)
                return;

            enemy.UpdateWhichHandCharacterIsUsing(false);
            enemy.characterInventoryManager.currentItemBeingUsed = leftWeapon;
            leftWeapon.oh_hold_LB_Action.PerformAction(enemy);
        }

        private void Dodge(EnemyManager enemy, EnemyStatsManager enemyStats)
        {
            hasPerformedDodge = true;

            if (!hasRandomDodgeDirection)
            {
                hasRandomDodgeDirection = true;

                // В туториале направление полностью случайное (0–360°), и враг мог кувыркнуться прямо в цель.
                // Здесь — назад или вбок от цели (в пределах ±90° от направления «от цели»).
                Vector3 awayFromTarget = enemy.transform.position - enemy.currentTarget.transform.position;
                awayFromTarget.y = 0;
                float awayYaw = awayFromTarget.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(awayFromTarget.normalized).eulerAngles.y : enemy.transform.eulerAngles.y;
                targetDodgeDirection = Quaternion.Euler(0, awayYaw + Random.Range(-90f, 90f), 0);
            }

            enemy.isBlocking = false;
            enemy.transform.rotation = targetDodgeDirection;
            enemy.characterAnimatorManager.PlayTargetAnimation("Rolling", true);
        }
    }
}
