using UnityEngine;

namespace SG {
    // EP136: игрок двигается через CharacterController (гравитация — в CharacterLocomotionManager)
    public class PlayerLocomotionManager : CharacterLocomotionManager
    {
        PlayerManager playerManager;
        CameraHandler cameraHandler;
        Transform cameraObject;
        InputHandler inputHandler;

        [HideInInspector]
        public Transform myTransform;
        [HideInInspector]
        public PlayerAnimatorManager animatorHandler;

        [Header("Movement Stats")]
        [SerializeField]
        float movementSpeed = 5;
        // EP136: стик отклонён наполовину — шаг (в туториале 1 м/с; здесь 2 — под скорость клипа ходьбы)
        [SerializeField]
        float walkingSpeed = 2;
        [SerializeField]
        float sprintSpeed = 7;
        [SerializeField]
        float rotationSpeed = 10;

        // Скорость, с которой игрок шёл по земле: с ней он сходит с уступа
        Vector3 lastGroundVelocity;

        #region Action Settings
        // Параметры действий вынесены в Inspector: дистанция и длительность задаются явно
        // и не зависят от длины анимационных клипов и переходов в Animator.
        [Header("Manual Movement")]
        [Tooltip("Вкл — ролл, бэкстеп и торможение двигаются по параметрам ниже. Выкл — root motion анимаций.")]
        public bool useManualRollMovement = true;

        [Header("Roll")]
        [Tooltip("Дистанция ролла, м")]
        [SerializeField]
        float rollDistance = 4f;
        [Tooltip("Длительность перемещения, с. Подбирается под анимацию: персонаж должен двигаться, пока катится.")]
        [SerializeField]
        float rollDuration = 0.6f;
        [Tooltip("Доля длительности в конце, за которую скорость плавно падает до нуля. 0 — резкая остановка, 1 — торможение с самого начала.")]
        [SerializeField, Range(0, 1)]
        float rollSlowDown = 0.5f;

        [Header("Backstep")]
        [Tooltip("Дистанция бэкстепа, м")]
        [SerializeField]
        float backstepDistance = 1.5f;
        [Tooltip("Длительность перемещения, с")]
        [SerializeField]
        float backstepDuration = 0.5f;
        [Tooltip("Доля длительности в конце, за которую скорость плавно падает до нуля. 0 — резкая остановка, 1 — торможение с самого начала.")]
        [SerializeField, Range(0, 1)]
        float backstepSlowDown = 0.5f;

        [Header("Jump")]
        [Tooltip("Дистанция прыжка вперёд на ровном месте, м")]
        [SerializeField]
        float jumpDistance = 3f;
        [Tooltip("Высота прыжка, м. Время в воздухе зависит от высоты и гравитации (Gravity Force): чем выше прыжок, тем он дольше.")]
        [SerializeField]
        float jumpHeight = 1f;

        [HideInInspector]
        public bool isJumping; // От отрыва до приземления.

        [Header("Landing")]
        [Tooltip("Падение дольше этого времени — тяжёлое приземление: управление заблокировано до конца анимации Land, с. Считается только время движения вниз.")]
        [SerializeField]
        float hardLandingFallTime = 0.5f;
        [Tooltip("Мягкое приземление: через сколько секунд движение или ролл прерывают анимацию Land, с")]
        [SerializeField]
        float softLandingRecoveryTime = 0.15f;

        bool isSoftLanding;
        float softLandingTimer;
        int overrideLayer;

        [Header("Sprint Stop")]
        [Tooltip("Тормозной путь, м")]
        [SerializeField]
        float sprintStopDistance = 2f;
        [Tooltip("Время торможения до полной остановки, с")]
        [SerializeField]
        float sprintStopDuration = 0.6f;
        [Tooltip("Минимальная длительность спринта для анимации торможения, с")]
        [SerializeField]
        float minSprintTimeForStop = 0.3f;
        [Tooltip("Допустимый интервал между отпусканием спринта и отпусканием движения, с")]
        [SerializeField]
        float sprintReleaseGrace = 0.25f;
        #endregion

        protected override void Awake()
        {
            base.Awake();
            playerManager = GetComponent<PlayerManager>();
            cameraHandler = FindFirstObjectByType<CameraHandler>();
            inputHandler = GetComponent<InputHandler>();
            animatorHandler = GetComponentInChildren<PlayerAnimatorManager>();
            myTransform = transform;
        }

        protected override void Start()
        {
            base.Start();
            cameraObject = Camera.main.transform;
            overrideLayer = animatorHandler.anim.GetLayerIndex("Override");
            playerManager.isGrounded = true;
        }

        // Действие закончилось раньше, чем персонаж приземлился (например, ролл с уступа), —
        // включаем анимацию падения, иначе он летел бы вниз в позе бега
        protected override void Update()
        {
            base.Update();

            if (playerManager.isInAir && !playerManager.isInteracting && !playerManager.characterStatsManager.isDead)
                animatorHandler.PlayTargetAnimation("Falling", true);
        }

        // Шагнул с уступа: падение начинается с половиной скорости шага
        [Header("Soft Lock")]
        [Tooltip("Без захвата цели удар доворачивает к ближайшему врагу в этом радиусе, м")]
        public float softLockRadius = 4.5f;
        [Tooltip("...и не дальше этого угла от направления ввода (или взгляда), градусы")]
        public float softLockAngle = 70;

        // Захваченная цель, иначе ближайший враг перед игроком (куда он жмёт стик или куда смотрит)
        protected override CharacterManager FindAttackTarget()
        {
            if (cameraHandler != null && inputHandler.lockOnFlag && cameraHandler.currentLockOnTarget != null)
            {
                CharacterManager lockedTarget = cameraHandler.currentLockOnTarget.GetComponentInParent<CharacterManager>();
                if (lockedTarget != null)
                    return lockedTarget;
            }

            Vector3 desiredDirection = myTransform.forward;
            if (inputHandler.moveAmount > 0 && cameraObject != null)
            {
                desiredDirection = cameraObject.forward * inputHandler.vertical + cameraObject.right * inputHandler.horizontal;
                desiredDirection.y = 0;
                desiredDirection.Normalize();
            }

            CharacterStatsManager ownStats = playerManager.characterStatsManager;
            CharacterManager best = null;
            float bestScore = float.MaxValue;

            int candidateCount = PhysicsBuffer.OverlapSphere(myTransform.position, softLockRadius, (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore);
            for (int c = 0; c < candidateCount; c++)
            {
                CharacterManager other = PhysicsBuffer.Colliders[c].GetComponent<CharacterManager>();

                if (other == null || other == playerManager || other.characterStatsManager == null || other.characterStatsManager.isDead)
                    continue;

                if (ownStats != null && other.characterStatsManager.teamIDNumber == ownStats.teamIDNumber)
                    continue;

                Vector3 toOther = other.transform.position - myTransform.position;
                toOther.y = 0;
                float angle = Vector3.Angle(desiredDirection, toOther);

                if (angle > softLockAngle)
                    continue;

                // Ближе и прямее — лучше
                float score = toOther.magnitude + angle * 0.03f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = other;
                }
            }

            return best;
        }

        protected override void OnBeginFalling()
        {
            if (isJumping)
                return;

            if (!playerManager.isInteracting)
                animatorHandler.PlayTargetAnimation("Falling", true);

            airVelocity = lastGroundVelocity.normalized * movementSpeed / 2;
        }

        // Land проигрывается при любом приземлении (в туториале после короткого падения — сразу Empty):
        // в состоянии Jump стоит только отталкивание, и без Land прыжок обрывался прямо в бег.
        // После короткого падения анимацию можно прервать движением — см. HandleSoftLanding.
        protected override void OnLanded()
        {
            animatorHandler.PlayTargetAnimation("Land", true);
            isSoftLanding = inAirTimer <= hardLandingFallTime;
            softLandingTimer = softLandingRecoveryTime;

            if (!isSoftLanding)
                Debug.Log("You were in the air for " + inAirTimer + " seconds.");

            isJumping = false;
        }

        #region Movement
        // Вызывается из PlayerManager.Update. Когда можно поворачиваться — решает canRotate из аниматора.
        public void HandleRotation(float delta)
        {
            if (playerManager.canRotate == false)
                return;

            // В воздухе поворот не нужен
            if (playerManager.isInAir)
                return;

            // Захват цели: персонаж смотрит на цель и ходит боком. Спринт и ролл — по направлению ввода.
            // Проверка цели на null — нет в оригинале: цель могла исчезнуть до того, как захват сняли.
            if (inputHandler.lockOnFlag && cameraHandler != null && cameraHandler.currentLockOnTarget != null)
            {
                if (inputHandler.sprintFlag || inputHandler.rollFlag)
                {
                    Vector3 targetDirection = Vector3.zero;
                    targetDirection = cameraHandler.cameraTransform.forward * inputHandler.vertical;
                    targetDirection += cameraHandler.cameraTransform.right * inputHandler.horizontal;
                    targetDirection.Normalize();
                    targetDirection.y = 0;

                    if (targetDirection == Vector3.zero)
                    {
                        targetDirection = myTransform.forward;
                    }

                    Quaternion tr = Quaternion.LookRotation(targetDirection);
                    Quaternion targetRotation = Quaternion.Slerp(myTransform.rotation, tr, rotationSpeed * delta);

                    myTransform.rotation = targetRotation;
                }
                else
                {
                    Vector3 rotationDirection = moveDirection;
                    rotationDirection = cameraHandler.currentLockOnTarget.transform.position - transform.position;
                    rotationDirection.y = 0;
                    rotationDirection.Normalize();

                    if (rotationDirection == Vector3.zero)
                        rotationDirection = myTransform.forward;

                    Quaternion tr = Quaternion.LookRotation(rotationDirection);
                    Quaternion targetRotation = Quaternion.Slerp(myTransform.rotation, tr, rotationSpeed * Time.deltaTime);
                    transform.rotation = targetRotation;
                }
            }
            else
            {
                Vector3 targetDir = Vector3.zero;

                targetDir = cameraObject.forward * inputHandler.vertical;
                targetDir += cameraObject.right * inputHandler.horizontal;

                targetDir.Normalize();
                targetDir.y = 0;

                if (targetDir == Vector3.zero)
                    targetDir = myTransform.forward;

                float rs = rotationSpeed;

                Quaternion tr = Quaternion.LookRotation(targetDir);
                Quaternion targetRotation = Quaternion.Slerp(myTransform.rotation, tr, rs * delta);

                myTransform.rotation = targetRotation;
            }
        }

        // EP136: в туториале HandleMovement переименован в HandleGroundedMovement
        public void HandleGroundedMovement(float delta)
        {
            // Вызов стоит выше ранних return, чтобы параметры Animator обновлялись и во время действий.
            // При захвате цели (без спринта) передаются оси ввода — для стрейфа и шага назад.
            if (inputHandler.lockOnFlag && inputHandler.sprintFlag == false)
            {
                animatorHandler.UpdateAnimatorValues(inputHandler.vertical, inputHandler.horizontal, playerManager.isSprinting);
            }
            else
            {
                animatorHandler.UpdateAnimatorValues(inputHandler.moveAmount, 0, playerManager.isSprinting);
            }

            // Во время действия скорость и поворот задаёт само действие, а не ввод игрока.
            if (animatorHandler.anim.GetBool(AnimatorParams.IsInteracting))
                return;

            if (inputHandler.rollFlag)
                return;

            if (playerManager.isInAir)
                return;

            // В воздухе ввод не двигает
            if (!playerManager.isGrounded)
                return;

            moveDirection = cameraObject.forward * inputHandler.vertical;
            moveDirection += cameraObject.right * inputHandler.horizontal;

            moveDirection.y = 0;
            moveDirection.Normalize();

            float speed;

            if (inputHandler.sprintFlag && inputHandler.moveAmount > 0.5)
            {
                speed = sprintSpeed;
                playerManager.isSprinting = true;
            }
            else
            {
                speed = inputHandler.moveAmount > 0.5f ? movementSpeed : walkingSpeed;
                playerManager.isSprinting = false;
            }

            lastGroundVelocity = moveDirection * speed;
            characterController.Move(lastGroundVelocity * delta);
        }

        public void HandleJumping()
        {
            if (playerManager.isInteracting || playerManager.isInAir)
                return;

            if (!inputHandler.jump_Input)
                return;

            // Без ввода — прыжок на месте (расширение сверх туториала).
            moveDirection = Vector3.zero;

            if (inputHandler.moveAmount > 0)
            {
                moveDirection = cameraObject.forward * inputHandler.vertical;
                moveDirection += cameraObject.right * inputHandler.horizontal;
                moveDirection.y = 0;
                moveDirection.Normalize();
                myTransform.rotation = Quaternion.LookRotation(moveDirection);
            }

            animatorHandler.PlayTargetAnimation("Jump", true);

            // Прыжок задаёт только начальную скорость, дальше персонажа ведёт та же гравитация, что и при падении
            float airGravity = Mathf.Abs(gravityForce);
            float jumpSpeed = Mathf.Sqrt(2f * airGravity * jumpHeight); // v = √(2gh): с такой скоростью тело поднимется на высоту h.
            float airTime = 2f * jumpSpeed / airGravity;                  // Подъём и спуск обратно на высоту отрыва.

            yVelocity.y = jumpSpeed;
            fallingVelocitySet = true;
            airVelocity = moveDirection * (jumpDistance / airTime);
            playerManager.isInAir = true;
            isJumping = true;
        }

        // Мягкое приземление: первые softLandingRecoveryTime секунд персонаж приседает, затем движение
        // или ролл прерывают Land. Без ввода анимация доигрывает до конца сама.
        // Вызывается до HandleRollingAndSprinting, чтобы ролл сработал в том же кадре, что и прерывание.
        public void HandleSoftLanding(float delta)
        {
            if (!isSoftLanding)
                return;

            if (softLandingTimer > 0)
            {
                softLandingTimer -= delta;
                return;
            }

            // Во время перехода смотрим, куда он ведёт: Land уже могла смениться другим состоянием или Empty.
            Animator anim = animatorHandler.anim;
            AnimatorStateInfo state = anim.IsInTransition(overrideLayer)
                ? anim.GetNextAnimatorStateInfo(overrideLayer)
                : anim.GetCurrentAnimatorStateInfo(overrideLayer);

            if (!state.IsName("Land"))
            {
                isSoftLanding = false;
                return;
            }

            if (inputHandler.moveAmount > 0 || inputHandler.rollFlag)
            {
                animatorHandler.PlayTargetAnimation("Empty", false);
                isSoftLanding = false;
            }
        }

        public void HandleRollingAndSprinting(float delta)
        {
            // Перемещение во время активного действия; вызывается до проверки isInteracting.
            HandleManualActionMovement(delta);

            // EP139: во время атаки кувырок разрешён, когда удар уже нанесён (canRoll)
            bool isInteracting = animatorHandler.anim.GetBool(AnimatorParams.IsInteracting);

            if (isInteracting && !(inputHandler.rollFlag && playerManager.canRoll && !isDoingManualAction))
                return;

            if (inputHandler.rollFlag)
            {
                moveDirection = cameraObject.forward * inputHandler.vertical;
                moveDirection += cameraObject.right * inputHandler.horizontal;
                moveDirection.y = 0;

                if (inputHandler.moveAmount > 0)
                {
                    animatorHandler.PlayTargetAnimation("Rolling", true);
                    Quaternion rollRotation = Quaternion.LookRotation(moveDirection);
                    myTransform.rotation = rollRotation;
                    StartManualActionMovement(moveDirection, rollDistance, rollDuration, rollSlowDown);
                }
                else
                {
                    animatorHandler.PlayTargetAnimation("Backstep", true);
                    StartManualActionMovement(-myTransform.forward, backstepDistance, backstepDuration, backstepSlowDown);
                }

                // Точное уклонение (NieR): отсчёт окна идёт от начала переката или шага назад
                if (playerManager.characterCombatManager is PlayerCombatManager playerCombat)
                    playerCombat.OnDodgeStarted();

                // Ролл сбрасывает счётчик спринта: после него торможение не проигрывается
                sprintTime = 0;
                return;
            }

            // Анимация торможения после спринта — расширение сверх туториала.
            HandleSprintStop(delta);
        }

        [HideInInspector]
        public bool isDoingManualAction; // Используется в PlayerAnimatorManager.OnAnimatorMove для отключения root motion.

        Vector3 actionDirection;
        float actionStartSpeed;
        float actionDuration;
        float actionTimer;
        float actionSlowDownPortion;

        // slowDownPortion — доля длительности в конце, за которую скорость линейно падает до нуля.
        private void StartManualActionMovement(Vector3 direction, float distance, float duration, float slowDownPortion)
        {
            isDoingManualAction = useManualRollMovement;

            if (!isDoingManualAction)
                return;

            direction.y = 0;
            actionDirection = direction.normalized;
            actionDuration = Mathf.Max(duration, 0.01f);
            actionTimer = 0;
            actionSlowDownPortion = Mathf.Clamp01(slowDownPortion);

            // Путь = площадь под графиком скорости: v0 * T * (1 - k / 2), где k — доля торможения.
            // Отсюда v0 = d / (T * (1 - k / 2)). k = 0 — равномерно (v0 = d / T), k = 1 — тормозим с начала (v0 = 2d / T).
            actionStartSpeed = distance / (actionDuration * (1f - actionSlowDownPortion / 2f));
        }

        private void HandleManualActionMovement(float delta)
        {
            if (!animatorHandler.anim.GetBool(AnimatorParams.IsInteracting))
            {
                isDoingManualAction = false;
                return;
            }

            if (!isDoingManualAction)
                return;

            actionTimer += delta;

            // Дистанция пройдена: персонаж стоит на месте до завершения анимации
            if (actionTimer >= actionDuration)
                return;

            float speed = actionStartSpeed;
            float slowDownStart = actionDuration * (1f - actionSlowDownPortion);

            if (actionTimer > slowDownStart)
                speed *= (actionDuration - actionTimer) / (actionDuration - slowDownStart);

            characterController.Move(actionDirection * speed * delta);
        }
        #endregion

        #region Sprint Stop
        // Проигрывает Sprint_Exit, если игрок резко остановился после достаточно долгого спринта.

        float sprintTime;
        float timeSinceSprint;
        bool wasMoving;

        private void HandleSprintStop(float delta)
        {
            bool moving = inputHandler.moveAmount > 0;
            bool sprinting = inputHandler.b_input && moving;

            if (sprinting)
            {
                sprintTime += delta;
                timeSinceSprint = 0;
            }
            else
            {
                timeSinceSprint += delta;
            }

            bool justStopped = wasMoving && !moving;
            wasMoving = moving;

            if (justStopped && timeSinceSprint <= sprintReleaseGrace && sprintTime >= minSprintTimeForStop)
            {
                sprintTime = 0;
                animatorHandler.PlayTargetAnimation("Sprint_Exit", true);
                StartManualActionMovement(myTransform.forward, sprintStopDistance, sprintStopDuration, 1f);
                return;
            }

            if (timeSinceSprint > sprintReleaseGrace)
            {
                sprintTime = 0;
            }
        }
        #endregion
    }
}
