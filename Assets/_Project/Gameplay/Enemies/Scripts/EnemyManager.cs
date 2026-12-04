using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

namespace SG {
    public class EnemyManager : CharacterManager
    {
        EnemyLocomotionManager enemyLocomotionManager;
        EnemyAnimatorManager enemyAnimatorManager;
        EnemyStatsManager enemyStats;

        public State currentState;
        public CharacterStatsManager currentTarget;
        public NavMeshAgent navMeshAgent;
        public Rigidbody enemyRigidbody;

        public bool isPreformingAction;
        public bool isPhaseShifting;
        public float movementSpeed = 5;
        public float rotationSpeed = 15;
        [FormerlySerializedAs("maximumAttackRange")]
        // Ближе этого расстояния враг перестаёт бежать к цели и переходит в боевую стойку (кружит и атакует)
        public float maximumAggroRadius = 1.5f;

        [Header("A.I Settings")]
        public float detectionRadius = 20;
        public float minimumDetectionAngle = -50;
        public float maximumDetectionAngle = 50;

        public float currentRecoveryTime = 0;

        [Header("A.I Combat Settings")]
        public bool allowAIToPerformCombos = true;
        [Tooltip("Шанс продолжить атаку комбо, %")]
        [Range(0, 100)] public float comboLikelyHood = 50;

        // Ближе этого гуманоид не подходит к цели при погоне
        public float stoppingDistance = 1.2f;

        // EP109–115: гуманоид (мечник со щитом) блокирует и уклоняется. Парирования и лучников в проекте нет
        [Header("A.I Humanoid Settings")]
        public bool allowAIToPerformBlock;
        [Range(0, 100)] public int blockLikelyHood = 50;
        public bool allowAIToPerformDodge;
        [Range(0, 100)] public int dodgeLikelyHood = 50;

        // EP118–119: компаньон следует за своим «хозяином» и не отходит от него дальше maxDistanceFromCompanion
        [Header("A.I Companion Settings")]
        public CharacterManager companion;
        [Tooltip("Дальше этого от хозяина компаньон бросает бой и бежит к нему")]
        public float maxDistanceFromCompanion = 10;
        [Tooltip("Догнав хозяина, компаньон останавливается на этом расстоянии")]
        public float returnDistanceFromCompanion = 3;
        public float distanceFromCompanion;

        private void Awake()
        {
            enemyLocomotionManager = GetComponent<EnemyLocomotionManager>();
            enemyAnimatorManager = GetComponentInChildren<EnemyAnimatorManager>();
            enemyStats = GetComponent<EnemyStatsManager>();
            enemyRigidbody = GetComponent<Rigidbody>();
            navMeshAgent = GetComponentInChildren<NavMeshAgent>();
            navMeshAgent.enabled = false;
        }

        private void Start()
        {
            // EP136: двигает CharacterController; Rigidbody остаётся kinematic только ради касаний оружия и хитбоксов
            enemyRigidbody.isKinematic = true;
            // Блокер персонажа (IgnoreOwnCollisionBlocker) придёт на этапе 14
        }

        private void Update()
        {
            HandleRecoveryTimer();

            if (companion != null)
                distanceFromCompanion = Vector3.Distance(companion.transform.position, transform.position);

            isRotatingWithRootMotion = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsRotatingWithRootMotion);
            isPhaseShifting = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsPhaseShifting);
            canRotate = enemyAnimatorManager.anim.GetBool(AnimatorParams.CanRotate);
            isInteracting = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInteracting);
            isInvulnerable = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsInvulnerable);
            canDoCombo = enemyAnimatorManager.anim.GetBool(AnimatorParams.CanDoCombo);
            isUsingRightHand = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsUsingRightHand);
            isUsingLeftHand = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsUsingLeftHand);
            isAttacking = enemyAnimatorManager.anim.GetBool(AnimatorParams.IsAttacking);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsBlocking, isBlocking);
        }

        // У врага флаги рук читаются из аниматора каждый кадр, поэтому новое значение пишется и туда (как у игрока)
        public override void UpdateWhichHandCharacterIsUsing(bool usingRightHand)
        {
            base.UpdateWhichHandCharacterIsUsing(usingRightHand);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingRightHand, isUsingRightHand);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsUsingLeftHand, isUsingLeftHand);
        }

        // NavMeshAgent — дочерний объект врага и сдвигается сам при SetDestination. Сброс в конце кадра
        // убирает «случайные повороты»: раньше его сбрасывали только отдельные состояния ИИ.
        private void LateUpdate()
        {
            navMeshAgent.transform.localPosition = Vector3.zero;
            navMeshAgent.transform.localRotation = Quaternion.identity;
        }

        private void FixedUpdate()
        {
            // EP132: яд и другие эффекты во времени (снимаются со смертью)
            characterEffectsManager.HandleAllBuildUpEffects();

            // Нет в оригинале: мёртвый враг больше не думает (иначе тело доворачивалось к цели)
            if (enemyStats.isDead)
                return;

            HandleStateMachine();
        }

        private void HandleStateMachine()
        {
            if (currentState != null)
            {
                State nextState = currentState.Tick(this, enemyStats, enemyAnimatorManager);

                if (nextState != null)
                {
                    SwitchToNextState(nextState);
                }
            }
        }

        // Врага ударили: он замечает того, кто бил, даже если тот был вне поля зрения (сзади, сбоку).
        // В туториале цель находится только взглядом, и удар в спину оставался без ответа.
        public void NoticeAttacker(CharacterStatsManager attacker)
        {
            // EP119: ИИ переключается на того, кто его ударил (раньше — только если цели не было)
            if (attacker == null || attacker.isDead || attacker.teamIDNumber == enemyStats.teamIDNumber)
                return;

            currentTarget = attacker;
        }

        private void SwitchToNextState(State state)
        {
            currentState = state;
        }

        private void HandleRecoveryTimer()
        {
            if (currentRecoveryTime > 0)
            {
                currentRecoveryTime -= Time.deltaTime;
            }
            if (isPreformingAction)
            {
                if (currentRecoveryTime <= 0)
                {
                    isPreformingAction = false;
                }
            }
        }
    }
}
