using UnityEngine;
using UnityEngine.InputSystem;

namespace SG {
    public class InputHandler : MonoBehaviour
    {
        // Пока идёт разговор с NPC, игрок стоит: ввод движения, камеры и действий не обрабатывается
        // (кнопку взаимодействия a_Input читает окно диалога)
        public static bool DialogueLock;

        public float horizontal;
        public float vertical;
        public float moveAmount;
        public float mouseX;
        public float mouseY;

        public bool b_input;
        // tap — кнопка нажата в этом кадре, hold — кнопка удерживается.
        // В туториале tap срабатывает при коротком отпускании (взаимодействие Tap). Здесь — сразу при нажатии,
        // чтобы удар не запаздывал; оружию это не мешает, ведь на одну кнопку у него обычно что-то одно.
        public bool tap_rb_Input;
        public bool tap_rt_Input;
        public bool hold_rt_Input;
        public bool a_Input;
        public bool jump_Input;
        public bool inventory_Input;
        public bool lockOnInput;
        public bool right_Stick_Right_Input;
        public bool right_Stick_Left_Input;

        public bool d_Pad_Left;
        public bool d_Pad_Down;
        public bool x_Input;
        public bool lb_Input;
        public bool d_Pad_Right;

        public bool rollFlag;
        public bool sprintFlag;
        public bool comboFlag;
        public bool lockOnFlag;
        public bool inventoryFlag;
        public float rollInputTimer;

        [Header("Roll")]
        [Tooltip("Максимальная длительность нажатия, при которой выполняется перекат, с. Если кнопка удерживается дольше, выполняется спринт.")]
        public float rollTapTime = 0.2f;

        // EP102: ПКМ нажали и держат дольше этого — заряженная атака (hold), отпустили раньше — тяжёлая (tap).
        // В туториале это делает взаимодействие Tap в Input System; у нас нажатие обрабатывается в коде.
        // Пока у оружия нет действия заряда, удержание выполняет обычную тяжёлую атаку.
        [Header("Charge Attack")]
        [Tooltip("Сколько секунд держать ПКМ, чтобы вместо тяжёлого удара начался заряженный")]
        public float chargeHoldTime = 0.2f;
        float rtHoldTimer;
        bool rtPressPending;

        // EP120: очередь ввода. Удар, нажатый во время другого действия, не теряется:
        // он ждёт default_Qued_Input_Time секунд и выполняется, как только персонаж освободится.
        [Header("Qued Inputs")]
        public bool input_Has_Been_Qued;
        public float current_Qued_Input_Timer;
        [Tooltip("Сколько секунд нажатие ждёт в очереди")]
        public float default_Qued_Input_Time = 0.35f;
        public bool qued_RB_Input;

        [Header("Camera")]
        [Tooltip("Скорость камеры со стика геймпада. Стик выдаёт не смещение за кадр, а отклонение, поэтому умножается на время.")]
        public float gamepadCameraSpeed = 220f;

        PlayerControls inputActions;
        PlayerInventoryManager playerInventory;
        PlayerManager playerManager;
        CameraHandler cameraHandler;
        public UIManager uiManager;

        Vector2 movementInput;
        Vector2 cameraInput;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventoryManager>();
            playerManager = GetComponent<PlayerManager>();
            cameraHandler = FindFirstObjectByType<CameraHandler>();

            // UIManager висит не на игроке, а на объекте UI (Canvas), поэтому GetComponent вернул бы null.
            // Окно меню выключено в сцене — ищем и среди неактивных.
            uiManager = FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
        }

        public void OnEnable()
        {
            if (inputActions == null)
            {
                inputActions = new PlayerControls();

                // Подписки на canceled сбрасывают ввод при отпускании: performed с нулевым значением не приходит,
                // и без сброса персонаж продолжал бы движение.
                inputActions.PlayerMovement.Movement.performed += i => movementInput = i.ReadValue<Vector2>();
                inputActions.PlayerMovement.Movement.canceled += i => movementInput = Vector2.zero;

                // Камера читается напрямую в HandleMoveInput (в туториале — через performed):
                // колбэк сохранял только последнее событие мыши за кадр.

                // Подписки делаются один раз здесь (в туториале — в Handle*Input каждый кадр):
                // каждый += добавлял ещё один обработчик, и их число росло с каждым кадром.
                // Действия названы по смыслу (в туториале — RB и RT, по кнопкам геймпада).
                inputActions.PlayerActions.LightAttack.performed += i => tap_rb_Input = true;
                // В туториале — отдельное действие QuedRB на той же кнопке; здесь подписка на тот же LightAttack
                inputActions.PlayerActions.LightAttack.performed += i => QueInput(ref qued_RB_Input);
                inputActions.PlayerActions.HeavyAttack.performed += i => tap_rt_Input = true;
                inputActions.PlayerQuickSlots.DPadRight.performed += i => d_Pad_Right = true;
                inputActions.PlayerQuickSlots.DPadLeft.performed += i => d_Pad_Left = true;
                inputActions.PlayerQuickSlots.DPadDown.performed += i => d_Pad_Down = true;
                inputActions.PlayerActions.X.performed += i => x_Input = true;
                inputActions.PlayerActions.Interactable.performed += i => a_Input = true;
                inputActions.PlayerActions.Jump.performed += i => jump_Input = true;
                inputActions.PlayerActions.Inventory.performed += i => inventory_Input = true;
                inputActions.PlayerActions.LockOn.performed += i => lockOnInput = true;
                inputActions.PlayerMovement.LockOnTargetRight.performed += i => right_Stick_Right_Input = true;
                inputActions.PlayerMovement.LockOnTargetLeft.performed += i => right_Stick_Left_Input = true;
            }

            inputActions.Enable();
        }

        private void OnDisable()
        {
            inputActions.Disable();
        }

        public void TickInput(float delta)
        {
            if (DialogueLock)
            {
                ClearForDialogue();
                return;
            }

            HandleMoveInput(delta);
            HandleRollInput(delta);

            // Удержание LB — до нажатий: если в одном кадре зажат блок и нажата атака, рука атаки должна остаться последней
            HandleHoldLBInput();
            HandleTapRBInput();
            HandleRTInput(delta);

            HandleQuickSlotsInput();
            HandleUseConsumableInput();
            HandleInventoryInput();
            HandleLockOnInput();
            HandleQuedInput(delta);
        }

        private void HandleMoveInput(float delta)
        {
            horizontal = movementInput.x;
            vertical = movementInput.y;
            moveAmount = Mathf.Clamp01(Mathf.Abs(horizontal) + Mathf.Abs(vertical));

            InputAction cameraAction = inputActions.PlayerMovement.Camera;
            cameraInput = cameraAction.ReadValue<Vector2>();

            if (cameraAction.activeControl != null && cameraAction.activeControl.device is Gamepad)
            {
                cameraInput *= gamepadCameraSpeed * delta;
            }

            // Настройки управления из меню: чувствительность 1..10 (4 — прежняя скорость) и инверсия оси Y
            AshenMenu.GameSettings settings = AshenMenu.GameSettings.Current;
            if (settings != null)
            {
                cameraInput *= Mathf.Clamp(settings.sensitivity, 1, 10) / 4f;
                if (settings.invertY)
                    cameraInput.y = -cameraInput.y;
            }

            mouseX = cameraInput.x;
            mouseY = cameraInput.y;
        }

        private void HandleRollInput(float delta)
        {
            // В актуальной версии Input System фаза Button-действия сразу переходит в Performed,
            // поэтому проверка phase == Started из туториала ненадёжна. IsPressed() возвращает true,
            // пока кнопка удерживается.
            b_input = inputActions.PlayerActions.Roll.IsPressed();

            if (b_input)
            {
                rollInputTimer += delta;
                sprintFlag = true;
            }
            else
            {
                sprintFlag = false;

                if (rollInputTimer > 0 && rollInputTimer < rollTapTime)
                {
                    rollFlag = true;
                }

                rollInputTimer = 0;
            }
        }

        // Действие предмета: персонаж запоминает руку и предмет, затем оружие выполняет своё действие.
        // Рука меняется, только если новое действие может начаться (ничего не делаешь или открыто окно комбо).
        // В туториале рука меняется при любом нажатии: нажатие посреди удара переключало его коллайдер
        // на другую руку.
        private void PerformItemAction(WeaponItem weapon, ItemAction action, bool usingRightHand, bool canContinueCombo)
        {
            if (weapon == null || action == null)
                return;

            if (playerManager.isInteracting && !(canContinueCombo && playerManager.canDoCombo))
                return;

            playerManager.UpdateWhichHandCharacterIsUsing(usingRightHand);
            playerInventory.currentItemBeingUsed = weapon;
            action.PerformAction(playerManager);
        }

        private void HandleTapRBInput()
        {
            if (tap_rb_Input)
            {
                tap_rb_Input = false;

                WeaponItem rightWeapon = playerInventory.rightWeapon;
                if (rightWeapon != null)
                    PerformItemAction(rightWeapon, rightWeapon.oh_tap_RB_Action, true, true);
            }
        }

        // ПКМ: короткое нажатие — тяжёлая атака (tap_RT), удержание — заряженная (hold_RT)
        private void HandleRTInput(float delta)
        {
            bool rtPressed = inputActions.PlayerActions.HeavyAttack.IsPressed();

            hold_rt_Input = rtPressed;
            // EP102: замах длится, пока кнопка зажата: отпустил — аниматор переходит к удару
            if (playerManager.characterAnimatorManager != null)
                playerManager.characterAnimatorManager.anim.SetBool(AnimatorParams.IsChargingAttack, hold_rt_Input);

            if (tap_rt_Input)
            {
                tap_rt_Input = false;
                rtPressPending = true;
                rtHoldTimer = 0;
            }

            if (!rtPressPending)
                return;

            WeaponItem rightWeapon = playerInventory.rightWeapon;

            if (rtPressed)
            {
                rtHoldTimer += delta;

                if (rtHoldTimer >= chargeHoldTime)
                {
                    rtPressPending = false;

                    if (rightWeapon != null)
                    {
                        ItemAction holdAction = rightWeapon.oh_hold_RT_Action;

                        // У оружия без заряда удержание — обычная тяжёлая атака
                        if (holdAction == null)
                            holdAction = rightWeapon.oh_tap_RT_Action;

                        PerformItemAction(rightWeapon, holdAction, true, true);
                    }
                }
            }
            else
            {
                rtPressPending = false;

                if (rightWeapon != null)
                    PerformItemAction(rightWeapon, rightWeapon.oh_tap_RT_Action, true, true);
            }
        }

        private void HandleQuickSlotsInput()
        {
            // Оружие не меняется посреди атаки или ролла (в туториале проверки нет):
            // иначе новая модель появлялась в руке посреди удара старым оружием.
            if (playerManager.isInteracting)
                return;

            if (d_Pad_Right)
            {
                playerInventory.ChangeRightWeapon();
            }
            else if (d_Pad_Left)
            {
                playerInventory.ChangeLeftWeapon();
            }
            else if (d_Pad_Down)
            {
                playerInventory.ChangeConsumable();
            }
        }

        // EP107: удержание LB (Left Ctrl / LB) — блок оружием левой руки (щитом). Состояние читается каждый кадр.
        private void HandleHoldLBInput()
        {
            lb_Input = inputActions.PlayerActions.LB.IsPressed();

            // В воздухе и в спринте LB не работает
            if (playerManager.isInAir || playerManager.isSprinting)
                lb_Input = false;

            if (lb_Input)
            {
                WeaponItem leftWeapon = playerInventory.leftWeapon;
                if (leftWeapon != null)
                    PerformItemAction(leftWeapon, leftWeapon.oh_hold_LB_Action, false, false);
            }
            else
            {
                playerManager.isBlocking = false;
            }
        }

        void ClearForDialogue()
        {
            horizontal = vertical = moveAmount = 0f;
            mouseX = mouseY = 0f;
            b_input = tap_rb_Input = tap_rt_Input = hold_rt_Input = false;
            jump_Input = inventory_Input = lockOnInput = false;
            right_Stick_Right_Input = right_Stick_Left_Input = false;
            d_Pad_Left = d_Pad_Down = d_Pad_Right = x_Input = lb_Input = false;
            rollFlag = sprintFlag = false;
            rollInputTimer = 0f;
            input_Has_Been_Qued = qued_RB_Input = false;
            playerManager.isBlocking = false;
        }

        // X (кнопка X / West): использовать расходник из нижней ячейки
        private void HandleUseConsumableInput()
        {
            if (x_Input)
            {
                x_Input = false;

                // В туториале проверки нет: пить можно было посреди атаки или ролла.
                if (playerManager.isInteracting)
                    return;

                if (playerInventory.currentConsumable == null)
                    return;

                playerInventory.currentConsumable.AttemptToConsumeItem(
                    playerManager.characterAnimatorManager as PlayerAnimatorManager,
                    GetComponentInChildren<PlayerWeaponSlotManager>(),
                    playerManager.characterEffectsManager as PlayerEffectsManager);
            }
        }

        // Меню открывается кнопкой инвентаря (Esc / Start). Закрывает его само меню (UIManager):
        // Esc там — «назад» по страницам, а на первой странице — закрыть. Иначе одно нажатие Esc
        // и закрывало бы меню здесь, и возвращало бы на страницу назад там.
        private void HandleInventoryInput()
        {
            if (!inventory_Input || inventoryFlag)
                return;

            if (uiManager == null)
                return;

            inventoryFlag = true;
            SetGameplayInputEnabled(false);

            uiManager.OpenSelectWindow();
            uiManager.UpdateUI();
            uiManager.hudWindow.SetActive(false);
        }

        // Вызывает UIManager, когда меню закрылось
        public void CloseInventory()
        {
            inventoryFlag = false;
            SetGameplayInputEnabled(true);

            if (uiManager != null)
            {
                uiManager.CloseSelectWindow();
                uiManager.CloseAllInventoryWindows();
                uiManager.hudWindow.SetActive(true);
            }
        }

        // Пока открыто меню, игровые действия выключены (в туториале ввод не блокируется):
        // иначе клик ЛКМ по ячейке инвентаря запускал бы атаку, мышь крутила бы камеру,
        // а стрелки при навигации меню переключали бы оружие.
        public void SetGameplayInputEnabled(bool enabled)
        {
            foreach (InputAction action in inputActions)
            {
                if (enabled)
                    action.Enable();
                else
                    action.Disable();
            }

            // Сброс, чтобы удержание Shift в момент открытия меню не превратилось в перекат или спринт,
            // а движение не продолжалось после закрытия.
            rollInputTimer = 0;
            sprintFlag = false;
            movementInput = Vector2.zero;
        }

        private void HandleLockOnInput()
        {
            // Нет в оригинале: цель умерла или исчезла — захват снимается (раньше камера оставалась на теле)
            if (lockOnFlag && !cameraHandler.IsLockOnTargetValid())
            {
                lockOnFlag = false;
                cameraHandler.ClearLockOnTargets();
            }

            if (lockOnInput && lockOnFlag == false)
            {
                lockOnInput = false;
                cameraHandler.HandleLockOn();
                if (cameraHandler.nearestLockOnTarget != null)
                {
                    cameraHandler.currentLockOnTarget = cameraHandler.nearestLockOnTarget;
                    lockOnFlag = true;
                }
            }
            else if (lockOnInput && lockOnFlag == true)
            {
                lockOnInput = false;
                lockOnFlag = false;
                cameraHandler.ClearLockOnTargets();
            }

            if (lockOnFlag && right_Stick_Right_Input)
            {
                right_Stick_Right_Input = false;
                cameraHandler.HandleLockOn();
                if (cameraHandler.rightLockOnTarget != null)
                {
                    cameraHandler.currentLockOnTarget = cameraHandler.rightLockOnTarget;
                }
            }

            if (lockOnFlag && right_Stick_Left_Input)
            {
                right_Stick_Left_Input = false;
                cameraHandler.HandleLockOn();
                if (cameraHandler.leftLockOnTarget != null)
                {
                    cameraHandler.currentLockOnTarget = cameraHandler.leftLockOnTarget;
                }
            }

            cameraHandler.SetCameraHeight();
        }

        private void QueInput(ref bool quedInput)
        {
            // DISABLE ALL OTHER QUED INPUTS
            qued_RB_Input = false;
            //qued_LB_Input = false;
            //qued_RT_Input = false;

            // ENABLE THE REFERENCED INPUT BY REFERENCE
            // If we are interacting, we can que an input, otherwise queing is not needed.
            // Нажатие в открытое окно комбо и так выполняется сразу — в очередь его не ставим (иначе ударил бы дважды)
            if (playerManager != null && playerManager.isInteracting && !playerManager.canDoCombo)
            {
                quedInput = true;
                current_Qued_Input_Timer = default_Qued_Input_Time;
                input_Has_Been_Qued = true;
            }
        }

        private void HandleQuedInput(float delta)
        {
            if (!input_Has_Been_Qued)
                return;

            if (current_Qued_Input_Timer > 0)
            {
                current_Qued_Input_Timer = current_Qued_Input_Timer - delta;
                ProcessQuedInput();
            }
            else
            {
                input_Has_Been_Qued = false;
                current_Qued_Input_Timer = 0;
                qued_RB_Input = false;
            }
        }

        // В туториале нажатие из очереди повторяется каждый кадр, пока не выйдет таймер: после первого удара
        // оно же запускало комбо. Здесь оно выполняется один раз — когда персонаж может начать действие
        // (свободен или открыто окно комбо) — и очередь очищается.
        private void ProcessQuedInput()
        {
            if (playerManager.isInteracting && !playerManager.canDoCombo)
                return;

            if (qued_RB_Input)
                tap_rb_Input = true;
            //if qued LB Input => Tap LB Input = true
            //if qued LT Input => Tap LT Input = true

            input_Has_Been_Qued = false;
            current_Qued_Input_Timer = 0;
            qued_RB_Input = false;
        }
    }
}
