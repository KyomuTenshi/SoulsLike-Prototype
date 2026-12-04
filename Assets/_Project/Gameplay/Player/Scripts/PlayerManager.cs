using UnityEngine;

namespace SG {
    public class PlayerManager : CharacterManager
    {
        Animator anim;

        // Открыты для действий предметов (ItemAction): они получают игрока и работают через его компоненты
        public CameraHandler cameraHandler;
        public InputHandler inputHandler;
        public PlayerLocomotionManager playerLocomotion;
        public PlayerAnimatorManager playerAnimatorManager;
        public PlayerStatsManager playerStatsManager;
        public PlayerWeaponSlotManager playerWeaponSlotManager;
        public PlayerInventoryManager playerInventoryManager;
        public PlayerEffectsManager playerEffectsManager;
        public PlayerCombatManager playerCombatManager;

        // Окно подсказки и окно подобранного предмета (в оригинале InteractableUI — private;
        // здесь public: подобранный предмет пишет в него своё имя и иконку)
        [HideInInspector] public InteractableUI interactableUI;
        public GameObject interactableUIGameObject;
        public GameObject itemInteractableGameObject;

        [Header("Interaction")]
        [Tooltip("Радиус зоны поиска предметов перед персонажем, м")]
        public float interactCheckRadius = 0.6f;
        [Tooltip("Смещение зоны поиска вперёд от персонажа, м")]
        public float interactCheckForward = 0.5f;
        [Tooltip("Высота центра зоны поиска над точкой персонажа, м")]
        public float interactCheckHeight = 0.5f;

        private void Awake()
        {
            cameraHandler = FindFirstObjectByType<CameraHandler>();
        }

        void Start()
        {
            // Синглтон берётся в Start: в Awake CameraHandler мог ещё не инициализироваться.
            cameraHandler = CameraHandler.singleton != null ? CameraHandler.singleton : cameraHandler;
            inputHandler = GetComponent<InputHandler>();
            anim = GetComponentInChildren<Animator>();
            playerAnimatorManager = GetComponentInChildren<PlayerAnimatorManager>();
            playerLocomotion = GetComponent<PlayerLocomotionManager>();
            playerStatsManager = GetComponent<PlayerStatsManager>();
            // PlayerWeaponSlotManager висит на модели (рядом с Animator), а не на корне игрока
            playerWeaponSlotManager = GetComponentInChildren<PlayerWeaponSlotManager>();
            playerInventoryManager = GetComponent<PlayerInventoryManager>();
            playerEffectsManager = GetComponent<PlayerEffectsManager>();
            playerCombatManager = GetComponent<PlayerCombatManager>();
            interactableUI = FindFirstObjectByType<InteractableUI>();

            if (interactableUI != null)
            {
                // Подсказка — дочерний «Interaction Pop Up», а не весь «Interact Alert»: раньше скрывался родитель
                // вместе с окном подобранного предмета, и при первом подборе окно предмета пропадало в тот же кадр,
                // а всплывало позже, у следующего сундука или двери.
                if (interactableUIGameObject == null)
                {
                    Transform interactionPopUp = interactableUI.transform.Find("Interaction Pop Up");
                    interactableUIGameObject = interactionPopUp != null ? interactionPopUp.gameObject : interactableUI.gameObject;
                }

                interactableUI.gameObject.SetActive(true);

                if (itemInteractableGameObject == null)
                    itemInteractableGameObject = interactableUI.transform.Find("Item Pop Up ")?.gameObject;
            }
        }

        void Update()
        {
            float delta = Time.deltaTime;

            HandleFogWallPassing();

            isInteracting = anim.GetBool(AnimatorParams.IsInteracting);
            canDoCombo = anim.GetBool(AnimatorParams.CanDoCombo);
            // EP96: canRotate читается из аниматора вместе с остальными флагами, до обработки ввода
            canRotate = anim.GetBool(AnimatorParams.CanRotate);
            // EP115: замах атаки (ставят действия атак, снимают закрытие коллайдера оружия и состояние Empty)
            isAttacking = anim.GetBool(AnimatorParams.IsAttacking);
            isPerformingFullyChargedAttack = anim.GetBool(AnimatorParams.IsPerformingFullyChargedAttack);
            // Флаги рук ставит ввод (UpdateWhichHandCharacterIsUsing), а сбрасывает состояние Empty (ResetAnimatorBool)
            isUsingRightHand = anim.GetBool(AnimatorParams.IsUsingRightHand);
            isUsingLeftHand = anim.GetBool(AnimatorParams.IsUsingLeftHand);
            isInvulnerable = anim.GetBool(AnimatorParams.IsInvulnerable);
            anim.SetBool(AnimatorParams.IsInAir, isInAir);
            anim.SetBool(AnimatorParams.IsBlocking, isBlocking);

            // Спринт учитывается только при движении: удержание кнопки на месте не должно включать анимацию спринта.
            isSprinting = inputHandler.b_input && inputHandler.moveAmount > 0;

            // После смерти ввод не обрабатывается: иначе мёртвый игрок продолжал бы атаковать и кататься
            // (клип смерти держит isInteracting, но не всё проверяет этот флаг)
            if (playerStatsManager.isDead)
            {
                isSprinting = false;
                return;
            }

            inputHandler.TickInput(delta);
            // EP136: движение через CharacterController — в Update, вместе с камерой без рывков
            playerLocomotion.HandleGroundedMovement(delta);
            // Ролл остаётся в Update (в туториале — FixedUpdate): rollFlag живёт один кадр и сбрасывается
            // в LateUpdate, а FixedUpdate вызывается до Update и его бы не увидел.
            playerLocomotion.HandleSoftLanding(delta);
            playerLocomotion.HandleRollingAndSprinting(delta);
            playerLocomotion.HandleJumping();
            playerLocomotion.HandleRotation(delta);
            // Во время разговора с NPC подсказку «Говорить» не показываем и взаимодействия не проверяем
            if (InputHandler.DialogueLock)
            {
                if (interactableUIGameObject != null)
                    interactableUIGameObject.SetActive(false);
            }
            else
            {
                CheckForInteractableObject();
            }
        }

        // В туториале флаги рук перестают читаться из аниматора. Здесь аниматор по-прежнему их хранит:
        // состояние Empty сбрасывает их (ResetAnimatorBool), поэтому новое значение пишется и туда.
        public override void UpdateWhichHandCharacterIsUsing(bool usingRightHand)
        {
            base.UpdateWhichHandCharacterIsUsing(usingRightHand);
            anim.SetBool(AnimatorParams.IsUsingRightHand, isUsingRightHand);
            anim.SetBool(AnimatorParams.IsUsingLeftHand, isUsingLeftHand);
        }

        // Камера обновляется в LateUpdate (в туториале — FixedUpdate): каждый кадр и после перемещения персонажа.
        // В FixedUpdate часть движения мыши терялась, и камера ощущалась тугой.
        // EP132: яд и другие эффекты во времени
        private void FixedUpdate()
        {
            if (characterEffectsManager != null)
                characterEffectsManager.HandleAllBuildUpEffects();
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;

            if (cameraHandler != null)
            {
                cameraHandler.FollowTarget(delta);
                cameraHandler.HandleCameraRotation();
            }

            // sprintFlag сбрасывается в InputHandler при отпускании кнопки (в туториале — здесь каждый кадр)
            inputHandler.rollFlag = false;
            inputHandler.tap_rb_Input = false;
            inputHandler.d_Pad_Left = false;
            inputHandler.d_Pad_Down = false;
            inputHandler.d_Pad_Right = false;
            inputHandler.a_Input = false;
            inputHandler.jump_Input = false;
            inputHandler.inventory_Input = false;
            inputHandler.right_Stick_Right_Input = false;
            inputHandler.right_Stick_Left_Input = false;
        }

        // Проверка через OverlapSphere (в туториале — SphereCast): SphereCast не находит коллайдеры,
        // внутри которых начинается, поэтому предмет терялся, если подойти к нему вплотную.
        public void CheckForInteractableObject()
        {
            Vector3 checkPosition = transform.position + Vector3.up * interactCheckHeight + transform.forward * interactCheckForward;
            Collider[] colliders = PhysicsBuffer.Colliders;
            int count = PhysicsBuffer.OverlapSphere(checkPosition, interactCheckRadius, cameraHandler.ignoreLayers, QueryTriggerInteraction.Collide);

            for (int c = 0; c < count; c++)
            {
                Collider collider = colliders[c];
                if (!collider.CompareTag("Interactable"))
                    continue;

                Interactable interactableObject = collider.GetComponent<Interactable>();

                if (interactableObject != null)
                {
                    // Пока на экране окно подобранного предмета, подсказку не показываем — они бы наложились
                    if (itemInteractableGameObject != null && itemInteractableGameObject.activeSelf)
                    {
                        if (inputHandler.a_Input)
                            itemInteractableGameObject.SetActive(false);

                        interactableUIGameObject.SetActive(false);
                        return;
                    }

                    string interactableText = interactableObject.interactableText;
                    interactableUI.interactableText.text = AshenMenu.Loc.T(interactableText);
                    interactableUIGameObject.SetActive(true);

                    if (inputHandler.a_Input && !isInteracting)
                    {
                        interactableObject.Interact(this);
                    }

                    return;
                }
            }

            if (interactableUIGameObject != null)
            {
                interactableUIGameObject.SetActive(false);
            }

            if (itemInteractableGameObject != null && inputHandler.a_Input)
            {
                itemInteractableGameObject.SetActive(false);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * interactCheckHeight + transform.forward * interactCheckForward, interactCheckRadius);
        }

        #region Player Interactions
        // Сундук: игрок встаёт в точку перед сундуком и открывает его (OpenChest)
        public void OpenChestInteraction(Transform playerStandsHereWhenOpeningChest)
        {
            CharacterController controller = playerLocomotion.characterController;
            bool wasEnabled = controller != null && controller.enabled;
            if (controller != null)
                controller.enabled = false;

            transform.position = playerStandsHereWhenOpeningChest.position;

            if (controller != null)
                controller.enabled = wasEnabled;

            playerAnimatorManager.PlayTargetAnimation("Open Chest", true);
        }

        // Туманная стена босса: игрок поворачивается и медленно проходит сквозь неё
        [Header("Fog Wall")]
        [Tooltip("Скорость шага сквозь туманную стену, м/с")]
        public float passThroughFogSpeed = 1.2f;
        [Tooltip("На сколько метров за плоскостью тумана игрок выходит, прежде чем стена снова станет твёрдой")]
        public float fogWallExitDistance = 1.2f;
        [Tooltip("Страховка: дольше этого проход не длится, даже если игрок во что-то упёрся")]
        public float fogWallMaxPassTime = 5f;
        Collider[] passingFogWallColliders;
        Vector3 fogWallPassDirection;
        Vector3 fogWallPlanePoint;
        float fogWallPassTimer;

        public void PassThroughFogWallInteraction(Vector3 passDirection, Collider[] fogWallColliders)
        {
            PassThroughFogWallInteraction(passDirection, fogWallColliders, transform.position + passDirection.normalized * 0.5f);
        }

        // wallPosition — точка на плоскости тумана: игрок идёт, пока не окажется на fogWallExitDistance за ней.
        // Раньше проход длился, пока играет клип: если игрок стоял дальше от тумана, чем успевал пройти за клип,
        // стена снова становилась твёрдой перед ним и пройти было нельзя.
        public void PassThroughFogWallInteraction(Vector3 passDirection, Collider[] fogWallColliders, Vector3 wallPosition)
        {
            Vector3 rotationDirection = passDirection;
            rotationDirection.y = 0;
            transform.rotation = Quaternion.LookRotation(rotationDirection);

            // В туториале коллайдеры игрока выключаются событиями клипа. Без контроллера игрок провалился бы
            // сквозь пол, поэтому он не сталкивается только с туманом.
            passingFogWallColliders = fogWallColliders;
            fogWallPassDirection = rotationDirection.normalized;
            fogWallPlanePoint = wallPosition;
            fogWallPassTimer = 0f;
            SetFogWallCollision(false);

            playerAnimatorManager.PlayTargetAnimation("Pass Through Fog", true);
        }

        // Пока идёт анимация и пока игрок внутри тумана, он шагает вперёд. Вышел — столкновение возвращается,
        // и вернуться через вход уже нельзя.
        void HandleFogWallPassing()
        {
            if (passingFogWallColliders == null)
                return;

            CharacterController controller = playerLocomotion.characterController;
            fogWallPassTimer += Time.deltaTime;

            float distanceBeyondWall = Vector3.Dot(transform.position - fogWallPlanePoint, fogWallPassDirection);
            bool stillPassing = distanceBeyondWall < fogWallExitDistance || IsInsideFogWall();

            if (stillPassing && fogWallPassTimer < fogWallMaxPassTime)
            {
                if (controller != null && controller.enabled)
                    controller.Move(fogWallPassDirection * passThroughFogSpeed * Time.deltaTime);
                return;
            }

            SetFogWallCollision(true);
            passingFogWallColliders = null;
        }

        bool IsInsideFogWall()
        {
            CharacterController controller = playerLocomotion.characterController;

            if (controller == null)
                return false;

            foreach (Collider fogWallCollider in passingFogWallColliders)
            {
                if (fogWallCollider == null || !fogWallCollider.enabled || !fogWallCollider.gameObject.activeInHierarchy || fogWallCollider.isTrigger)
                    continue;

                if (controller.bounds.Intersects(fogWallCollider.bounds))
                    return true;
            }

            return false;
        }

        void SetFogWallCollision(bool enabled)
        {
            if (passingFogWallColliders == null)
                return;

            Collider[] playerColliders = GetComponentsInChildren<Collider>();

            foreach (Collider fogWallCollider in passingFogWallColliders)
            {
                if (fogWallCollider == null)
                    continue;

                foreach (Collider playerCollider in playerColliders)
                    Physics.IgnoreCollision(playerCollider, fogWallCollider, !enabled);
            }
        }
        #endregion

        #region Save / Load
        // EP122–124: данные игрока ↔ файл сохранения. Брони нет; вместо душ — уровень, опыт и деньги
        public void SaveCharacterDataToCurrentSaveData(ref CharacterSaveData currentCharacterSaveData)
        {
            PlayerStatsManager stats = playerStatsManager != null ? playerStatsManager : GetComponent<PlayerStatsManager>();
            PlayerInventoryManager inventory = playerInventoryManager != null ? playerInventoryManager : GetComponent<PlayerInventoryManager>();
            PlayerWeaponSlotManager weaponSlots = playerWeaponSlotManager != null ? playerWeaponSlotManager : GetComponentInChildren<PlayerWeaponSlotManager>();

            currentCharacterSaveData.characterLevel = stats.playerLevel;
            currentCharacterSaveData.currentExperience = stats.currentExperience;
            currentCharacterSaveData.gold = stats.gold;
            currentCharacterSaveData.healthLevel = stats.healthLevel;
            currentCharacterSaveData.currentHealth = stats.currentHealth;

            currentCharacterSaveData.xPosition = transform.position.x;
            currentCharacterSaveData.yPosition = transform.position.y;
            currentCharacterSaveData.zPosition = transform.position.z;
            currentCharacterSaveData.yRotation = transform.eulerAngles.y;

            // Кулаки (unarmed) записываются как пустая рука (-1)
            WeaponItem unarmed = weaponSlots != null ? weaponSlots.unarmedWeapon : null;
            currentCharacterSaveData.currentRightHandWeaponID = ItemIDOrEmpty(inventory.rightWeapon == unarmed ? null : inventory.rightWeapon);
            currentCharacterSaveData.currentLeftHandWeaponID = ItemIDOrEmpty(inventory.leftWeapon == unarmed ? null : inventory.leftWeapon);

            currentCharacterSaveData.activatedAccessPoints.Clear();
            foreach (BonfireInteractable accessPoint in FindObjectsByType<BonfireInteractable>(FindObjectsSortMode.None))
            {
                if (accessPoint.hasBeenActivated)
                    currentCharacterSaveData.activatedAccessPoints.Add(accessPoint.name);
            }

            WorldState.WriteTo(currentCharacterSaveData);

            currentCharacterSaveData.weaponInventoryIDs = new System.Collections.Generic.List<int>();
            foreach (WeaponItem weapon in inventory.weaponInventory)
                if (weapon != null)
                    currentCharacterSaveData.weaponInventoryIDs.Add(weapon.itemID);
        }

        public void LoadCharacterDataFromCurrentCharacterSaveData(ref CharacterSaveData currentCharacterSaveData)
        {
            PlayerStatsManager stats = playerStatsManager != null ? playerStatsManager : GetComponent<PlayerStatsManager>();
            PlayerInventoryManager inventory = playerInventoryManager != null ? playerInventoryManager : GetComponent<PlayerInventoryManager>();
            PlayerWeaponSlotManager weaponSlots = playerWeaponSlotManager != null ? playerWeaponSlotManager : GetComponentInChildren<PlayerWeaponSlotManager>();

            stats.playerLevel = Mathf.Max(1, currentCharacterSaveData.characterLevel);
            stats.currentExperience = currentCharacterSaveData.currentExperience;
            stats.gold = currentCharacterSaveData.gold;
            if (currentCharacterSaveData.healthLevel > 0)
                stats.healthLevel = currentCharacterSaveData.healthLevel;
            stats.maxHealth = stats.SetMaxHealthFromHealthLevel();
            stats.currentHealth = currentCharacterSaveData.currentHealth > 0
                ? Mathf.Min(currentCharacterSaveData.currentHealth, stats.maxHealth)
                : stats.maxHealth;
            stats.RefreshHUD();

            // CharacterController перезаписал бы позицию — на время переноса он выключается
            Vector3 savedPosition = new Vector3(currentCharacterSaveData.xPosition, currentCharacterSaveData.yPosition, currentCharacterSaveData.zPosition);
            CharacterController controller = GetComponent<CharacterController>();
            bool controllerWasEnabled = controller != null && controller.enabled;
            if (controller != null)
                controller.enabled = false;
            transform.SetPositionAndRotation(savedPosition, Quaternion.Euler(0, currentCharacterSaveData.yRotation, 0));
            if (controller != null)
                controller.enabled = controllerWasEnabled;

            foreach (BonfireInteractable accessPoint in FindObjectsByType<BonfireInteractable>(FindObjectsSortMode.None))
            {
                if (currentCharacterSaveData.activatedAccessPoints.Contains(accessPoint.name))
                    accessPoint.SetActivated(true);
            }

            WorldState.ApplyFrom(currentCharacterSaveData);

            WorldItemDataBase database = WorldItemDataBase.Instance;

            if (database == null)
            {
                Debug.LogWarning("PlayerManager: на сцене нет World Item Database — оружие из сохранения не загружено");
                return;
            }

            // Инвентарь оружия: в старых сохранениях списка нет — тогда остаётся стартовый
            if (currentCharacterSaveData.weaponInventoryIDs != null && currentCharacterSaveData.weaponInventoryIDs.Count > 0)
            {
                inventory.weaponInventory.Clear();
                foreach (int id in currentCharacterSaveData.weaponInventoryIDs)
                {
                    WeaponItem weapon = database.GetWeaponItemByID(id);
                    if (weapon != null)
                        inventory.weaponInventory.Add(weapon);
                }
            }

            WeaponItem unarmed = weaponSlots != null ? weaponSlots.unarmedWeapon : null;
            inventory.rightWeapon = LoadWeapon(database, currentCharacterSaveData.currentRightHandWeaponID, unarmed, inventory.weaponsInRightHandSlots, ref inventory.currentRightWeaponIndex);
            inventory.leftWeapon = LoadWeapon(database, currentCharacterSaveData.currentLeftHandWeaponID, unarmed, inventory.weaponsInLeftHandSlots, ref inventory.currentLeftWeaponIndex);

            if (weaponSlots != null)
            {
                weaponSlots.LoadWeaponOnSlot(inventory.rightWeapon, false);
                weaponSlots.LoadWeaponOnSlot(inventory.leftWeapon, true);
            }
        }

        static int ItemIDOrEmpty(Item item)
        {
            return item != null ? item.itemID : -1;
        }

        // Оружие из сохранения кладётся и в текущий слот руки, иначе смена оружия сразу вернула бы старое
        static WeaponItem LoadWeapon(WorldItemDataBase database, int weaponID, WeaponItem unarmed, WeaponItem[] slots, ref int slotIndex)
        {
            WeaponItem weapon = weaponID >= 0 ? database.GetWeaponItemByID(weaponID) : null;

            if (weapon == null)
            {
                slotIndex = -1;
                return unarmed;
            }

            int existingSlot = System.Array.IndexOf(slots, weapon);

            if (existingSlot >= 0)
            {
                slotIndex = existingSlot;
            }
            else if (slots.Length > 0)
            {
                if (slotIndex < 0 || slotIndex >= slots.Length)
                    slotIndex = 0;

                slots[slotIndex] = weapon;
            }

            return weapon;
        }
        #endregion
    }
}
