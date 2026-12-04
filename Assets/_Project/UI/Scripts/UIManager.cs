using AshenMenu;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
        public GameObject settingsScreenWindow;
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
        public MenuList settingsList;
        [Tooltip("Сцена главного меню (должна быть в Build Settings)")]
        public string mainMenuScene = "MainMenu";
        [Tooltip("Подпись, когда в инвентаре нет оружия")]
        public GameObject emptyInventoryLabel;
        [Tooltip("Высота строки списка оружия")]
        public float inventoryRowHeight = 58f;

        [Header("Instructions")]
        public string selectInstruction = "Выберите раздел.";
        public string equipmentInstruction = "Выберите руку, чтобы сменить оружие.";
        public string chooseWeaponInstruction = "Выберите оружие для этой руки.";
        public string browseInventoryInstruction = "Ваше оружие. Экипировать его можно на странице «Снаряжение».";
        public string settingsInstruction = "← и → меняют значение.";

        InputHandler inputHandler;
        MenuList activeList;
        int openedFrame = -1;
        int lastEquipmentIndex;
        bool choosingWeaponForSlot;
        GameSettings workingSettings;
        MenuItem confirmItem;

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
            WireSettingsList();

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
                    case "resume":
                        item.onSubmit = CloseMenu;
                        break;
                    case "settings":
                        item.onSubmit = () => { MenuAudio.Play(Sfx.Confirm); OpenSettingsWindow(); };
                        break;
                    case "menu":
                        item.onSubmit = () => ConfirmThen(item, "Выйти в главное меню?", LoadMainMenu);
                        break;
                    case "quit":
                        item.onSubmit = () => ConfirmThen(item, "Выйти из игры?", QuitGame);
                        break;
                }
            }

            selectList.onCancel = CloseMenu;
            // Подтверждение выхода сбрасывается, как только выбрана другая строка
            selectList.SelectionChanged += _ => ResetConfirm();
        }

        // Выход из игры и в главное меню — со вторым нажатием, чтобы не потерять прогресс случайно
        void ConfirmThen(MenuItem item, string question, System.Action action)
        {
            if (confirmItem == item)
            {
                ResetConfirm();
                action();
                return;
            }

            ResetConfirm();
            confirmItem = item;
            MenuAudio.Play(Sfx.Tick);
            if (journal != null)
                journal.SetInstruction(AshenMenu.Loc.T(question) + AshenMenu.Loc.T(" Нажмите Enter ещё раз."));
        }

        void ResetConfirm()
        {
            if (confirmItem == null)
                return;
            confirmItem = null;
            if (journal != null && selectList != null && selectList.IsActive)
                journal.SetInstruction(selectInstruction);
        }

        void LoadMainMenu()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuScene);
        }

        void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void WireSettingsList()
        {
            if (settingsList == null)
                return;

            foreach (MenuItem item in settingsList.items)
            {
                if (item == null)
                    continue;

                string id = item.id;
                if (id == "back")
                    item.onSubmit = BackToSelectList;
                else
                    item.onAdjust = step => AdjustSetting(id, step);
            }

            settingsList.onCancel = BackToSelectList;
        }

        void AdjustSetting(string id, int step)
        {
            if (workingSettings == null)
                workingSettings = GameSettings.Current.Clone();
            GameSettings s = workingSettings;

            switch (id)
            {
                case "master": s.masterVolume = Mathf.Clamp01(Mathf.Round((s.masterVolume + step * 0.1f) * 10f) / 10f); break;
                case "music": s.musicVolume = Mathf.Clamp01(Mathf.Round((s.musicVolume + step * 0.1f) * 10f) / 10f); break;
                case "effects": s.effectsVolume = Mathf.Clamp01(Mathf.Round((s.effectsVolume + step * 0.1f) * 10f) / 10f); break;
                case "sensitivity": s.sensitivity = Mathf.Clamp(s.sensitivity + step, 1, 10); break;
                case "invert": s.invertY = !s.invertY; break;
                case "language": s.language = (s.language + 2 + step) % 2; break;
                case "vsync": s.vSync = !s.vSync; break;
                case "fps": s.fpsLimit = Mathf.Clamp(s.fpsLimit + step, 0, GraphicsApplier.FpsOptions.Length - 1); break;
                case "shadows": s.shadowQuality = Mathf.Clamp(s.shadowQuality + step, 0, 3); break;
                case "antialiasing": s.antiAliasing = Mathf.Clamp(s.antiAliasing + step, 0, 2); break;
                case "renderscale": s.renderScale = Mathf.Clamp(Mathf.Round((s.renderScale + step * 0.1f) * 10f) / 10f, 0.5f, 1f); break;
                case "textures": s.textureQuality = Mathf.Clamp(s.textureQuality - step, 0, 2); break;
                case "grass": s.grassQuality = Mathf.Clamp(s.grassQuality + step, 0, 2); break;
            }

            GameSettings.Commit(s, false);
            // Графика — сразу, без смены разрешения и окна (их меняют в главном меню)
            QualitySettings.vSyncCount = s.vSync ? 1 : 0;
            GraphicsApplier.Apply(GameSettings.Current);
            RefreshSettingValues();
        }

        void RefreshSettingValues()
        {
            GameSettings s = workingSettings ?? GameSettings.Current;
            SetValue("master", Mathf.RoundToInt(s.masterVolume * 100f) + " %");
            SetValue("music", Mathf.RoundToInt(s.musicVolume * 100f) + " %");
            SetValue("effects", Mathf.RoundToInt(s.effectsVolume * 100f) + " %");
            SetValue("sensitivity", s.sensitivity.ToString());
            SetValue("invert", s.invertY ? "Вкл" : "Выкл");
            SetValue("language", Loc.LanguageName(s.language));
            SetValue("vsync", s.vSync ? "Вкл" : "Выкл");
            int fps = GraphicsApplier.FpsOptions[s.fpsLimit];
            SetValue("fps", fps < 0 ? "Без ограничений" : fps.ToString());
            SetValue("shadows", new[] { "Выкл", "Низкие", "Средние", "Высокие" }[s.shadowQuality]);
            SetValue("antialiasing", new[] { "Выкл", "FXAA", "SMAA" }[s.antiAliasing]);
            SetValue("renderscale", Mathf.RoundToInt(s.renderScale * 100f) + "%");
            SetValue("textures", new[] { "Полное", "Половина", "Четверть" }[s.textureQuality]);
            SetValue("grass", new[] { "Низкая", "Средняя", "Высокая" }[s.grassQuality]);
        }

        void SetValue(string id, string text)
        {
            MenuItem item = settingsList != null ? settingsList.Find(id) : null;
            Transform value = item != null ? item.transform.Find("Value") : null;
            if (value != null && value.TryGetComponent(out Text label))
                label.text = "<  " + Loc.T(text) + "  >";
        }

        public void OpenSettingsWindow()
        {
            CloseInventoryLists();
            equipmentScreenWindow.SetActive(false);
            if (settingsScreenWindow != null)
                settingsScreenWindow.SetActive(true);

            workingSettings = GameSettings.Current.Clone();
            RefreshSettingValues();
            FocusList(settingsList, 0);

            if (journal != null)
                journal.SetInstruction(settingsInstruction);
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
            if (playerInventory == null)
                return;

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
            if (settingsScreenWindow != null)
                settingsScreenWindow.SetActive(false);
        }

        void OnDestroy()
        {
            // Если сцену сменили при открытом меню, время не должно остаться остановленным
            if (Time.timeScale == 0f)
                Time.timeScale = 1f;
        }

        public void OpenSelectWindow()
        {
            // Пауза: игровое время стоит, пока открыто меню (меню работает на unscaledDeltaTime)
            Time.timeScale = 0f;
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
            if (settingsList != null)
                settingsList.Deactivate();

            ResetConfirm();
            activeList = null;
            selectWindow.SetActive(false);
            Time.timeScale = 1f;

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
            if (settingsList != null)
                settingsList.Deactivate();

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
            if (settingsList != null && settingsList != list)
                settingsList.Deactivate();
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
