using AshenMenu;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SG {
    // Меню инвентаря. Логика окон и слотов — из оригинала; оформление и навигация — журнал главного меню EIDOLON
    // (раскрытая книга, как экраны NieR Replicant): слева разделы, справа страница раздела, внизу листок
    // с характеристиками предмета. Строки выбираются стрелками / WASD / стиком, Enter — подтвердить, Esc — назад.
    // Броня, уровень у костра, расходники и заклинания придут вместе с этими механиками.
    public class UIManager : MonoBehaviour
    {
        public PlayerInventoryManager playerInventory;
        public EquipmentWindowUI equipmentWindowUI;
        public ItemStatsWindowUI itemStatsWindowUI;

        [Header("UI Windows")]
        public GameObject hudWindow;
        public GameObject selectWindow;
        public GameObject equipmentScreenWindow;
        public GameObject weaponInventoryWindow;
        public GameObject itemStatsWindow;

        [Header("Equipment Window Slot Selected")]
        public bool rightHandSlot01Selected;
        public bool rightHandSlot02Selected;
        public bool leftHandSlot01Selected;
        public bool leftHandSlot02Selected;

        [Header("Weapon Inventory Slots")]
        // Шаблон строки списка (выключенный объект рядом со списком): новые строки создаются по числу предметов
        public GameObject weaponInventorySlotPrefab;
        public Transform weaponInventorySlotParent;
        WeaponInventorySlot[] weaponInventorySlots;

        // Нет в оригинале: навигация журнала главного меню EIDOLON (MenuList / MenuItem из MainMenu-Template)
        [Header("Journal")]
        public JournalPage journal;
        public MenuList selectList;
        public MenuList equipmentList;
        public MenuList inventoryList;
        [Tooltip("Подпись, когда в инвентаре нет оружия")]
        public GameObject emptyInventoryLabel;
        [Tooltip("Высота строки списка оружия")]
        public float inventoryRowHeight = 58f;

        [Header("Instructions")]
        public string selectInstruction = "Choose what to look into.";
        public string equipmentInstruction = "Choose a hand to change its weapon.";
        public string chooseWeaponInstruction = "Choose a weapon for this hand.";
        public string browseInventoryInstruction = "Weapons you carry. Equip them from the Equipment page.";

        InputHandler inputHandler;
        MenuList activeList;
        int openedFrame = -1;
        int lastEquipmentIndex;
        bool choosingWeaponForSlot;

        private void Awake()
        {
            // Громкость звуков меню — из настроек главного меню (PlayerPrefs)
            GameSettings.Load();
        }

        public void Start()
        {
            if (playerInventory == null)
                playerInventory = FindFirstObjectByType<PlayerInventoryManager>();

            inputHandler = playerInventory != null ? playerInventory.GetComponent<InputHandler>() : FindFirstObjectByType<InputHandler>();

            weaponInventorySlots = weaponInventorySlotParent.GetComponentsInChildren<WeaponInventorySlot>(true);
            equipmentWindowUI.LoadWeaponsOnEquipmentScreen(playerInventory);

            WireSelectList();
            WireEquipmentList();

            if (inventoryList != null)
            {
                inventoryList.onCancel = BackFromInventory;
                inventoryList.SelectionChanged += item => ShowWeaponStats(item != null ? item.GetComponent<WeaponInventorySlot>()?.Item : null);
            }

            // Курсор прячется сразу при старте (в туториале — только после первого закрытия меню):
            // иначе при повороте камеры он уходил за край окна, а клик мог попасть в другое окно.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void WireSelectList()
        {
            if (selectList == null)
                return;

            foreach (MenuItem item in selectList.items)
            {
                if (item == null)
                    continue;

                switch (item.id)
                {
                    case "equipment":
                        item.onSubmit = () => { MenuAudio.Play(Sfx.Confirm); OpenEquipmentWindow(); };
                        break;
                    case "inventory":
                        item.onSubmit = () => { MenuAudio.Play(Sfx.Confirm); ResetAllSelectedSlots(); OpenWeaponInventoryWindow(); };
                        break;
                    case "return":
                        item.onSubmit = CloseMenu;
                        break;
                }
            }

            selectList.onCancel = CloseMenu;
        }

        void WireEquipmentList()
        {
            if (equipmentList == null)
                return;

            foreach (MenuItem item in equipmentList.items)
            {
                WeaponEquipmentSlotUI slot = item != null ? item.GetComponent<WeaponEquipmentSlotUI>() : null;
                if (slot == null)
                    continue;

                item.onSubmit = () =>
                {
                    MenuAudio.Play(Sfx.Confirm);
                    lastEquipmentIndex = equipmentList.Index;
                    slot.SelectThisSlot();
                    choosingWeaponForSlot = true;
                    OpenWeaponInventoryWindow();
                };
            }

            equipmentList.onCancel = BackToSelectList;
            equipmentList.SelectionChanged += item => ShowWeaponStats(item != null ? item.GetComponent<WeaponEquipmentSlotUI>()?.Item : null);
        }

        private void Update()
        {
            if (selectWindow == null || !selectWindow.activeInHierarchy)
                return;

            MenuInput.Tick();

            // Кнопка, которой меню открыли, в этом же кадре не должна его закрыть (Esc — это ещё и «назад»)
            if (Time.frameCount == openedFrame)
            {
                MenuInput.Consume();
                return;
            }

            // Start на геймпаде закрывает меню целиком (Esc и B — на шаг назад)
            if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            {
                CloseMenu();
                return;
            }

            if (activeList != null)
                activeList.HandleInput();
        }

        public void UpdateUI()
        {
            #region Weapon Inventory Slots

            // В туториале новая ячейка создаётся, только если хотя бы одна уже есть: в пустом списке ячейки
            // не появлялись бы никогда. Здесь сначала создаётся сколько нужно, потом заполняется.
            weaponInventorySlots = weaponInventorySlotParent.GetComponentsInChildren<WeaponInventorySlot>(true);

            for (int i = weaponInventorySlots.Length; i < playerInventory.weaponInventory.Count; i++)
                Instantiate(weaponInventorySlotPrefab, weaponInventorySlotParent);

            weaponInventorySlots = weaponInventorySlotParent.GetComponentsInChildren<WeaponInventorySlot>(true);

            for (int i = 0; i < weaponInventorySlots.Length; i++)
            {
                if (i < playerInventory.weaponInventory.Count && playerInventory.weaponInventory[i] != null)
                {
                    weaponInventorySlots[i].AddItem(playerInventory.weaponInventory[i]);
                }
                else
                {
                    weaponInventorySlots[i].ClearInventorySlot();
                }
            }
            #endregion

            RebuildInventoryList();
        }

        // Строки списка оружия идут столбиком; MenuList двигает их при появлении, поэтому позиции задаются здесь
        void RebuildInventoryList()
        {
            if (inventoryList == null)
                return;

            inventoryList.items.Clear();
            int row = 0;

            foreach (WeaponInventorySlot slot in weaponInventorySlots)
            {
                if (slot == null || !slot.gameObject.activeSelf)
                    continue;

                MenuItem item = slot.GetComponent<MenuItem>();
                if (item == null)
                    continue;

                item.owner = inventoryList;
                item.onSubmit = slot.EquipThisItem;
                inventoryList.items.Add(item);
                inventoryList.SetHome(item, new Vector2(0f, -row * inventoryRowHeight));
                row++;
            }

            if (emptyInventoryLabel != null)
                emptyInventoryLabel.SetActive(row == 0);
        }

        // Окно предмета видно, пока открыта экипировка или список оружия (в туториале — отдельным SetActive).
        private void LateUpdate()
        {
            if (itemStatsWindow == null)
                return;

            bool shouldShow = IsActive(equipmentScreenWindow) || IsActive(weaponInventoryWindow);

            if (itemStatsWindow.activeSelf != shouldShow)
            {
                // Только что открылось — показываем пустое окно, пока не выбран слот
                if (shouldShow && itemStatsWindowUI != null)
                    itemStatsWindowUI.UpdateWeaponItemStats(null);

                itemStatsWindow.SetActive(shouldShow);
            }
        }

        static bool IsActive(GameObject window)
        {
            return window != null && window.activeInHierarchy;
        }

        void ShowWeaponStats(WeaponItem weapon)
        {
            if (itemStatsWindowUI == null || itemStatsWindow == null)
                return;

            // Окно включается здесь же, а не только в LateUpdate: иначе LateUpdate открыл бы его пустым
            // уже после того, как сюда пришёл выбранный предмет
            if (!itemStatsWindow.activeSelf && (IsActive(equipmentScreenWindow) || IsActive(weaponInventoryWindow)))
                itemStatsWindow.SetActive(true);

            if (itemStatsWindow.activeInHierarchy)
                itemStatsWindowUI.UpdateWeaponItemStats(weapon);
        }

        void CloseInventoryLists()
        {
            weaponInventoryWindow.SetActive(false);
        }

        public void OpenSelectWindow()
        {
            selectWindow.SetActive(true);
            openedFrame = Time.frameCount;

            CloseInventoryLists();
            equipmentScreenWindow.SetActive(false);

            if (journal != null)
                journal.Open(selectInstruction);

            if (selectList != null)
            {
                selectList.Activate(0);
                selectList.Intro(0.1f);
            }

            activeList = selectList;

            // Показываем курсор
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseSelectWindow()
        {
            if (selectList != null)
                selectList.Deactivate();
            if (equipmentList != null)
                equipmentList.Deactivate();
            if (inventoryList != null)
                inventoryList.Deactivate();

            activeList = null;
            selectWindow.SetActive(false);

            // Прячем курсор обратно в игру
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Закрыть меню целиком: ввод игрока включается обратно (InputHandler.CloseInventory)
        public void CloseMenu()
        {
            MenuAudio.Play(Sfx.Back);

            if (inputHandler != null)
            {
                inputHandler.CloseInventory();
            }
            else
            {
                CloseSelectWindow();
                CloseAllInventoryWindows();
                hudWindow.SetActive(true);
            }
        }

        public void CloseAllInventoryWindows()
        {
            CloseInventoryLists();
            equipmentScreenWindow.SetActive(false);
            ResetAllSelectedSlots();
            choosingWeaponForSlot = false;
        }

        public void OpenWeaponInventoryWindow()
        {
            equipmentScreenWindow.SetActive(false);
            weaponInventoryWindow.SetActive(true);

            UpdateUI();
            FocusList(inventoryList, 0);

            if (journal != null)
                journal.SetInstruction(choosingWeaponForSlot ? chooseWeaponInstruction : browseInventoryInstruction);

            ShowWeaponStats(inventoryList != null && inventoryList.Current != null
                ? inventoryList.Current.GetComponent<WeaponInventorySlot>()?.Item
                : null);
        }

        public void OpenEquipmentWindow()
        {
            ResetAllSelectedSlots();
            CloseInventoryLists();
            choosingWeaponForSlot = false;
            equipmentScreenWindow.SetActive(true);
            equipmentWindowUI.LoadWeaponsOnEquipmentScreen(playerInventory);

            FocusList(equipmentList, lastEquipmentIndex);

            if (journal != null)
                journal.SetInstruction(equipmentInstruction);

            ShowWeaponStats(equipmentList != null && equipmentList.Current != null
                ? equipmentList.Current.GetComponent<WeaponEquipmentSlotUI>()?.Item
                : null);
        }

        // Нет в оригинале: звук печати, когда оружие надето (как отметка «записано» в меню EIDOLON)
        public void OnWeaponEquipped()
        {
            MenuAudio.Play(Sfx.Stamp);
        }

        void BackToSelectList()
        {
            MenuAudio.Play(Sfx.Back);
            CloseAllInventoryWindows();

            if (equipmentList != null)
                equipmentList.Deactivate();
            if (inventoryList != null)
                inventoryList.Deactivate();

            if (selectList != null)
                selectList.Activate();

            activeList = selectList;

            if (journal != null)
                journal.SetInstruction(selectInstruction);
        }

        // Из списка оружия: если выбирали оружие для руки — назад к экипировке, иначе — к разделам
        void BackFromInventory()
        {
            if (choosingWeaponForSlot)
            {
                MenuAudio.Play(Sfx.Back);
                OpenEquipmentWindow();
            }
            else
            {
                BackToSelectList();
            }
        }

        void FocusList(MenuList list, int index)
        {
            if (selectList != null && selectList != list)
                selectList.Deactivate();
            // Выбранный слот экипировки остаётся подсвеченным, пока для него выбирается оружие
            if (equipmentList != null && equipmentList != list)
                equipmentList.Deactivate();
            if (inventoryList != null && inventoryList != list)
            {
                inventoryList.Deactivate();
                inventoryList.ClearSelection();
            }

            activeList = list;

            if (list == null)
                return;

            list.Activate(Mathf.Clamp(index, 0, Mathf.Max(0, list.items.Count - 1)));
            list.Intro();
        }

        public void ResetAllSelectedSlots()
        {
            rightHandSlot01Selected = false;
            rightHandSlot02Selected = false;
            leftHandSlot01Selected = false;
            leftHandSlot02Selected = false;
        }
    }
}
