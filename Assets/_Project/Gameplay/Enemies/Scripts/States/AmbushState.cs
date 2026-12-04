using UnityEngine;

namespace SG {
    public class AmbushState : State
    {
        public bool isSleeping;
        public float detectionRadius = 2;
        // Враг уже сидит (цикл). Играет в начале игры, если isSleeping включён.
        public string sleepAnimation = "Sit";
        // Враг садится. В аниматоре сам переходит в Sit.
        public string sitDownAnimation = "Sit_Enter";
        // Враг встаёт. В аниматоре сам переходит в Empty, который сбрасывает isInteracting.
        public string wakeAnimation = "Sit_Exit";

        public LayerMask detectionLayer;

        public PursueTargetState pursueTargetState;

        [Header("Return To Post")]
        public float arriveDistance = 0.5f;
        public float arriveAngle = 5;

        bool hasPost;
        Vector3 postPosition;
        Quaternion postRotation;

        public override State Tick(EnemyManager enemyManager, EnemyStatsManager enemyStats, EnemyAnimatorManager enemyAnimatorManager)
        {
            // Запоминаем, где враг стоит в начале игры: сюда он вернётся и снова сядет, когда потеряет игрока.
            if (hasPost == false)
            {
                postPosition = enemyManager.transform.position;
                postRotation = enemyManager.transform.rotation;
                hasPost = true;
            }

            bool isInteracting = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInteracting);

            #region Handle Target Detection

            // Ищем цель, только пока её нет, иначе Sit_Exit перезапускался бы каждый тик, пока враг встаёт.
            if (enemyManager.currentTarget == null)
            {
                Collider[] colliders = PhysicsBuffer.Colliders;
                int count = PhysicsBuffer.OverlapSphere(enemyManager.transform.position, detectionRadius, detectionLayer);

                for (int i = 0; i < count; i++)
                {
                    CharacterStatsManager characterStats = colliders[i].transform.GetComponent<CharacterStatsManager>();

                    // Своих не трогает (в туториале до этого — проверка "не враг"; теперь по команде)
                    if (characterStats != null && characterStats.teamIDNumber != enemyStats.teamIDNumber)
                    {
                        Vector3 targetsDirection = characterStats.transform.position - enemyManager.transform.position;
                        float viewableAngle = Vector3.Angle(targetsDirection, enemyManager.transform.forward);

                        if (viewableAngle > enemyManager.minimumDetectionAngle
                            && viewableAngle < enemyManager.maximumDetectionAngle)
                        {
                            enemyManager.currentTarget = characterStats;

                            // Если сидит (или садится) — встаёт. Если шёл на место — сразу погонится.
                            if (isSleeping)
                            {
                                isSleeping = false;
                                enemyAnimatorManager.PlayTargetAnimation(wakeAnimation, true);
                                isInteracting = true;
                            }

                            break;
                        }
                    }
                }
            }

            #endregion

            #region Handle State Change

            if (enemyManager.currentTarget != null)
            {
                // Цель могла появиться от удара (EnemyManager.NoticeAttacker), а не от взгляда. Обычного врага
                // поднимает анимация урона, а босс от ударов не вздрагивает и оставался сидеть до смены фазы.
                // Поэтому если враг всё ещё сидит — встаёт сам.
                if (isSleeping && IsSitting(enemyAnimatorManager))
                {
                    enemyAnimatorManager.PlayTargetAnimation(wakeAnimation, true);
                    isSleeping = false;
                    return this;
                }

                // Иначе, вернувшись на пост, он сел бы сразу, не дойдя до места.
                isSleeping = false;

                // Пока враг встаёт (isInteracting = true), остаёмся здесь, чтобы он не побежал сидя.
                if (isInteracting)
                    return this;

                return pursueTargetState;
            }

            #endregion

            #region Handle Sitting

            if (isSleeping)
            {
                // isInteracting остаётся true, пока враг садится и сидит, поэтому анимация запускается один раз.
                if (isInteracting == false)
                {
                    enemyAnimatorManager.PlayTargetAnimation(sleepAnimation, true);
                }

                return this;
            }

            #endregion

            #region Handle Return To Post

            Vector3 toPost = postPosition - enemyManager.transform.position;
            toPost.y = 0;

            if (toPost.magnitude > arriveDistance)
            {
                // Идём на место так же, как PursueTargetState идёт к игроку: через NavMeshAgent.
                enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 1, 0.1f, Time.deltaTime);

                RotateAlongNavMeshPath(enemyManager, postPosition);

                enemyManager.navMeshAgent.transform.localPosition = Vector3.zero;
                enemyManager.navMeshAgent.transform.localRotation = Quaternion.identity;

                return this;
            }

            // Пришли: останавливаемся и разворачиваемся так, как стояли в начале.
            enemyAnimatorManager.anim.SetFloat(AnimatorParams.Vertical, 0);
            enemyManager.navMeshAgent.enabled = false;

            if (Quaternion.Angle(enemyManager.transform.rotation, postRotation) > arriveAngle)
            {
                enemyManager.transform.rotation = Quaternion.Slerp(enemyManager.transform.rotation, postRotation, enemyManager.rotationSpeed * Time.deltaTime);
                return this;
            }

            enemyManager.transform.rotation = postRotation;

            if (isInteracting == false)
            {
                enemyAnimatorManager.PlayTargetAnimation(sitDownAnimation, true);
                isSleeping = true;
            }

            return this;

            #endregion
        }

        // Враг садится или сидит (анимации Sit_Enter / Sit в слое Override)
        private bool IsSitting(EnemyAnimatorManager enemyAnimatorManager)
        {
            Animator anim = enemyAnimatorManager.anim;
            int layer = anim.GetLayerIndex("Override");

            if (layer < 0)
                return false;

            AnimatorStateInfo state = anim.IsInTransition(layer) ? anim.GetNextAnimatorStateInfo(layer) : anim.GetCurrentAnimatorStateInfo(layer);
            return state.IsName(sleepAnimation) || state.IsName(sitDownAnimation);
        }
    }
}
