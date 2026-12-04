using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Main menu flow, following the structure of the reference video:
    ///   Title (Press Any Button) → Main [New Game · Load Game · Options · Exit]
    ///   New Game  → confirmation → loading → first scene
    ///   Load Game → record confirmation (or "no record") → loading → saved scene
    ///   Options   → [Graphics · Sound · Gameplay · Return] → settings page (Apply / Restore Defaults / Return)
    ///               Gameplay → Controls screen, Graphics → Brightness calibration
    ///   Exit      → fade out and quit
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        enum State { Intro, Title, Main, Options, Settings, Controls, Calibration, Difficulty, Slots, Busy }

        [Header("Flow")]
        public bool showPressAnyButton = true;
        public string newGameScene = "Prologue";

        [Header("Title screen")]
        public ScreenPanel titleScreen;
        public Text pressAnyButton;

        [Header("Main layer")]
        [Tooltip("Game logo (title text + logo art). Visible on the title and main screens.")]
        public ScreenPanel logoPanel;
        public ScreenPanel menuStrip;
        public ScreenPanel titleBlock;
        public ScreenPanel hintBarPanel;
        public HintBar hintBar;
        public MenuList mainList;
        public MenuList optionsList;
        public Text listCaption;

        [Header("Overlays")]
        public ScreenPanel dimmer;
        public DialogBox dialog;
        public CanvasGroup fadeOverlay;

        [Header("Settings")]
        public SettingsSheet graphicsSheet;
        public SettingsSheet soundSheet;
        public SettingsSheet gameplaySheet;
        public ScreenPanel descriptionPanel;
        public DescriptionNote descriptionNote;

        [Header("Sub screens")]
        public ScreenPanel controlsScreen;
        public MenuList controlsList;
        public ScreenPanel calibrationScreen;
        public SettingValueView calibrationGauge;

        [Header("Journal (difficulty & save files)")]
        public JournalPage journal;
        public DifficultySelect difficultySelect;
        public SaveSlotSelect slotSelect;

        [Header("Loading")]
        public LoadingScreen loading;

        State state = State.Intro;
        SettingsSheet activeSheet;
        GameSettings working;
        float titleTime;

        static void Show(ScreenPanel p, float delay = 0f) { if (p != null) { if (delay > 0f) p.ShowDelayed(delay); else p.Show(); } }
        static void Hide(ScreenPanel p) { if (p != null) p.Hide(); }

        // ------------------------------------------------------------------ setup
        void Start()
        {
            GameSettings.Load();
            GameSettings.ApplyDisplay(GameSettings.Current);
            GameSettings.Preview(GameSettings.Current);
            working = GameSettings.Current.Clone();

            BindMainList();
            BindOptionsList();
            BindGraphics();
            BindSound();
            BindGameplay();
            BindSubScreens();

            mainList.SetVisibleInstant(false);
            optionsList.SetVisibleInstant(false);
            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 1f;
                fadeOverlay.blocksRaycasts = true;
                yield return Tween.Wait(0.25f);
                StartCoroutine(Tween.Run(2.2f, k => fadeOverlay.alpha = 1f - k, Tween.EaseInOutSine));
                fadeOverlay.blocksRaycasts = false;
            }
            if (showPressAnyButton)
            {
                Show(logoPanel, 0.6f);
                titleScreen.ShowDelayed(1.4f);
                hintBar.SetPrompts(HintBar.PromptSet.AnyButton);
                yield return Tween.Wait(1.6f);
                state = State.Title;
            }
            else
            {
                Show(logoPanel, 0.3f);
                yield return Tween.Wait(0.6f);
                yield return EnterMain();
            }
        }

        void BindMainList()
        {
            Bind(mainList, "new", "Begin a new journey from the first page.", OnNewGame);
            Bind(mainList, "load", "Continue a journey recorded in one of the save files.", OnLoadGame);
            Bind(mainList, "options", "Adjust graphics, sound and gameplay settings.", () => StartCoroutine(SwapLists(mainList, optionsList, State.Options, "Settings")));
            Bind(mainList, "exit", "Close the book and leave this world.", () => StartCoroutine(ExitGame()));
            mainList.SelectionChanged += item => hintBar.SetDescription(item != null ? item.description : null);
            mainList.onCancel = () => { if (showPressAnyButton) StartCoroutine(BackToTitle()); };
        }

        void BindOptionsList()
        {
            Bind(optionsList, "graphics", "Adjust brightness, resolution and image quality.", () => OpenSettings(graphicsSheet));
            Bind(optionsList, "sound", "Adjust the volume of music and sound effects.", () => OpenSettings(soundSheet));
            Bind(optionsList, "gameplay", "Adjust camera sensitivity and review the controls.", () => OpenSettings(gameplaySheet));
            Bind(optionsList, "return", "Return to the title menu.", () => StartCoroutine(SwapLists(optionsList, mainList, State.Main, null)));
            optionsList.SelectionChanged += item => hintBar.SetDescription(item != null ? item.description : null);
            optionsList.onCancel = () => { MenuAudio.Play(Sfx.Back); StartCoroutine(SwapLists(optionsList, mainList, State.Main, null)); };
        }

        static void Bind(MenuList list, string id, string description, System.Action submit)
        {
            var item = list.Find(id);
            if (item == null) { Debug.LogWarning($"[AshenMenu] Menu item '{id}' not found in {list.name}"); return; }
            if (string.IsNullOrEmpty(item.description)) item.description = description;
            item.onSubmit = () => { MenuAudio.Play(Sfx.Confirm, 0.7f); submit(); };
        }

        // ------------------------------------------------------------------ update loop
        void Update()
        {
            MenuInput.Tick();
            titleTime += Time.unscaledDeltaTime;
            if (pressAnyButton != null)
            {
                var c = pressAnyButton.color;
                c.a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(titleTime * 2.2f));
                pressAnyButton.color = c;
            }

            if (state == State.Busy || state == State.Intro) return;
            if (dialog.IsOpen) { dialog.HandleInput(); return; }

            switch (state)
            {
                case State.Title:
                    if (MenuInput.AnyButton) { MenuInput.Consume(); MenuAudio.Play(Sfx.Confirm); StartCoroutine(EnterMain()); }
                    break;
                case State.Main: mainList.HandleInput(); break;
                case State.Options: optionsList.HandleInput(); break;
                case State.Settings: if (activeSheet != null) activeSheet.list.HandleInput(); break;
                case State.Controls:
                    controlsList.HandleInput();
                    break;
                case State.Calibration: HandleCalibration(); break;
                case State.Difficulty: difficultySelect.HandleInput(); break;
                case State.Slots: slotSelect.HandleInput(); break;
            }
        }

        // ------------------------------------------------------------------ title ↔ main
        IEnumerator EnterMain()
        {
            state = State.Busy;
            titleScreen.Hide();
            yield return Tween.Wait(0.35f);
            menuStrip.Show();
            Show(titleBlock, 0.25f);
            hintBarPanel.ShowDelayed(0.4f);
            hintBar.SetPrompts(HintBar.PromptSet.Navigate);
            SetCaption(null);
            mainList.Intro(0.35f);
            yield return Tween.Wait(0.5f);
            mainList.Activate(0);
            hintBar.SetDescription(mainList.Current != null ? mainList.Current.description : null, true);
            state = State.Main;
        }

        IEnumerator BackToTitle()
        {
            state = State.Busy;
            MenuAudio.Play(Sfx.Back);
            mainList.Deactivate();
            yield return mainList.PlayOutro(0.3f);
            menuStrip.Hide();
            Hide(titleBlock);
            hintBarPanel.Hide();
            yield return Tween.Wait(0.3f);
            titleScreen.Show();
            yield return Tween.Wait(0.4f);
            state = State.Title;
        }

        IEnumerator SwapLists(MenuList from, MenuList to, State next, string caption)
        {
            state = State.Busy;
            from.Deactivate();
            MenuAudio.Play(Sfx.PageTurn, 0.6f);
            yield return from.PlayOutro(0.28f);
            from.ClearSelection();
            SetCaption(caption);
            to.Intro(0f);
            yield return Tween.Wait(0.18f);
            to.Activate(0);
            hintBar.SetDescription(to.Current != null ? to.Current.description : null);
            state = next;
        }

        void SetCaption(string caption)
        {
            if (listCaption == null) return;
            listCaption.text = caption ?? string.Empty;
        }

        // ------------------------------------------------------------------ new game / load / exit
        // New Game: difficulty page → save-file page (choose a file for the new game) → loading → first scene.
        // Load Game: save-file page (only filled files can be chosen) → loading → the scene stored in the file.
        void OnNewGame()
        {
            mainList.Deactivate();
            StartCoroutine(OpenJournal(() => OpenDifficulty(SaveSystem.LastDifficulty)));
        }

        void OpenDifficulty(Difficulty current)
        {
            state = State.Difficulty;
            difficultySelect.Open(current, OnDifficultyChosen, () => StartCoroutine(CloseJournal()));
        }

        void OnDifficultyChosen(Difficulty difficulty)
        {
            difficultySelect.Close();
            state = State.Slots;
            slotSelect.Open(SlotMode.NewGame, difficulty, slot =>
            {
                SaveSystem.BeginNew(slot, difficulty, newGameScene);
                StartCoroutine(BeginLoad(newGameScene));
            }, () =>
            {
                slotSelect.Close();
                OpenDifficulty(difficulty);
            });
        }

        void OnLoadGame()
        {
            mainList.Deactivate();
            if (!SaveSystem.HasAnySave())
            {
                dimmer.Show();
                dialog.Open("No game data could be found in the journal.", new[] { "Return" }, _ => ReturnFromDialog(mainList));
                return;
            }
            StartCoroutine(OpenJournal(() =>
            {
                state = State.Slots;
                slotSelect.Open(SlotMode.Load, SaveSystem.LastDifficulty, slot =>
                {
                    var record = SaveSystem.BeginLoaded(slot);
                    if (record == null) return;
                    StartCoroutine(BeginLoad(string.IsNullOrEmpty(record.scene) ? newGameScene : record.scene));
                }, () => StartCoroutine(CloseJournal()));
            }));
        }

        IEnumerator OpenJournal(System.Action then)
        {
            state = State.Busy;
            Hide(logoPanel);
            menuStrip.Hide();
            Hide(titleBlock);
            hintBarPanel.Hide();
            yield return Tween.Wait(0.2f);
            then();
        }

        IEnumerator CloseJournal()
        {
            state = State.Busy;
            if (difficultySelect != null && difficultySelect.IsOpen) difficultySelect.Close();
            if (slotSelect != null && slotSelect.IsOpen) slotSelect.Close();
            journal.Close();
            yield return Tween.Wait(0.3f);
            Show(logoPanel);
            menuStrip.Show();
            Show(titleBlock);
            hintBarPanel.Show();
            hintBar.SetPrompts(HintBar.PromptSet.Navigate);
            mainList.Activate();
            hintBar.SetDescription(mainList.Current != null ? mainList.Current.description : null);
            state = State.Main;
        }

        void ReturnFromDialog(MenuList list)
        {
            MenuAudio.Play(Sfx.Back, 0.8f);
            dimmer.Hide();
            list.Activate();
        }

        IEnumerator BeginLoad(string scene)
        {
            state = State.Busy;
            mainList.Deactivate();
            MenuAudio.Play(Sfx.Transition, 0.8f);
            if (MenuAudio.Instance != null) MenuAudio.Instance.FadeMusic(0f, 2.5f);
            yield return Tween.Wait(0.4f);
            dimmer.Hide();
            if (slotSelect != null && slotSelect.IsOpen) slotSelect.Close();
            if (journal != null) journal.Close();
            menuStrip.Hide();
            Hide(logoPanel);
            Hide(titleBlock);
            hintBarPanel.Hide();
            yield return Tween.Wait(0.5f);
            loading.Load(scene);
        }

        IEnumerator ExitGame()
        {
            state = State.Busy;
            mainList.Deactivate();
            MenuAudio.Play(Sfx.Transition, 0.8f);
            if (MenuAudio.Instance != null) MenuAudio.Instance.FadeMusic(0f, 1.6f);
            if (fadeOverlay != null)
            {
                fadeOverlay.blocksRaycasts = true;
                yield return Tween.Run(1.6f, k => fadeOverlay.alpha = k, Tween.EaseInOutSine);
            }
            yield return Tween.Wait(0.4f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ settings pages
        void OpenSettings(SettingsSheet sheet)
        {
            state = State.Busy;
            activeSheet = sheet;
            working = GameSettings.Current.Clone();
            RefreshAll(sheet);
            optionsList.Deactivate();
            menuStrip.Hide();
            Hide(logoPanel);
            dimmer.Show();
            sheet.panel.Show();
            Show(descriptionPanel, 0.15f);
            hintBar.SetPrompts(HintBar.PromptSet.Adjust);
            hintBar.SetDescription(sheet.category + " settings");
            sheet.list.ClearSelection();
            sheet.list.Intro(0.1f);
            sheet.list.Activate(0);
            descriptionNote.SetText(sheet.list.Current != null ? sheet.list.Current.description : string.Empty, true);
            MenuAudio.Play(Sfx.PageTurn);
            state = State.Settings;
        }

        void CloseSettings()
        {
            if (activeSheet == null) return;
            if (!working.SameAs(GameSettings.Current))
            {
                activeSheet.list.Deactivate();
                dialog.Open("Apply the changes you have made?", new[] { "Apply", "Discard" }, choice =>
                {
                    if (choice == 0) { GameSettings.Commit(working); activeSheet.stamp.Play(); }
                    else { working = GameSettings.Current.Clone(); GameSettings.Preview(GameSettings.Current); }
                    StartCoroutine(CloseSettingsRoutine(choice == 0 ? 0.9f : 0f));
                });
                return;
            }
            MenuAudio.Play(Sfx.Back);
            StartCoroutine(CloseSettingsRoutine(0f));
        }

        IEnumerator CloseSettingsRoutine(float delay)
        {
            state = State.Busy;
            var sheet = activeSheet;
            sheet.list.Deactivate();
            if (delay > 0f) yield return Tween.Wait(delay);
            sheet.panel.Hide();
            Hide(descriptionPanel);
            dimmer.Hide();
            yield return Tween.Wait(0.25f);
            Show(logoPanel);
            menuStrip.Show();
            hintBar.SetPrompts(HintBar.PromptSet.Navigate);
            optionsList.Intro(0.1f);
            optionsList.Activate();
            hintBar.SetDescription(optionsList.Current != null ? optionsList.Current.description : null);
            activeSheet = null;
            state = State.Options;
        }

        void WireSheet(SettingsSheet sheet)
        {
            sheet.list.SelectionChanged += item => { if (activeSheet == sheet) descriptionNote.SetText(item != null ? item.description : string.Empty); };
            sheet.list.onCancel = CloseSettings;
            foreach (var item in sheet.list.items)
            {
                if (item == null) continue;
                if (item.valueView != null) item.valueView.item = item;
                switch (item.id)
                {
                    case "apply":
                        item.description = "Apply and record the changes made on this page.";
                        item.onSubmit = () =>
                        {
                            GameSettings.Commit(working);
                            working = GameSettings.Current.Clone();
                            sheet.stamp.Play();
                        };
                        break;
                    case "defaults":
                        item.description = "Restore the default settings for this page.";
                        item.onSubmit = () =>
                        {
                            MenuAudio.Play(Sfx.Confirm, 0.6f);
                            sheet.list.Deactivate();
                            dialog.Open("Restore the default settings for this page?", new[] { "Yes", "No" }, choice =>
                            {
                                if (choice == 0) { RestoreDefaults(sheet.category); RefreshAll(sheet); GameSettings.Preview(working); }
                                sheet.list.Activate();
                            }, 1);
                        };
                        break;
                    case "return":
                        item.description = "Return to the options menu.";
                        item.onSubmit = CloseSettings;
                        break;
                }
            }
        }

        void RestoreDefaults(SettingsCategory c)
        {
            var d = GameSettings.Defaults();
            switch (c)
            {
                case SettingsCategory.Graphics:
                    working.brightness = d.brightness; working.resolutionIndex = d.resolutionIndex;
                    working.fullscreen = d.fullscreen; working.qualityIndex = d.qualityIndex; working.vSync = d.vSync;
                    break;
                case SettingsCategory.Sound:
                    working.masterVolume = d.masterVolume; working.musicVolume = d.musicVolume; working.effectsVolume = d.effectsVolume;
                    break;
                case SettingsCategory.Gameplay:
                    working.sensitivity = d.sensitivity; working.invertY = d.invertY;
                    break;
            }
        }

        void Row(SettingsSheet sheet, string id, string description, System.Action<int> adjust, System.Action<int> segmentClick = null, System.Action submit = null)
        {
            var item = sheet.list.Find(id);
            if (item == null) { Debug.LogWarning($"[AshenMenu] Row '{id}' not found on {sheet.name}"); return; }
            item.description = description;
            item.onAdjust = dir => { adjust(dir); GameSettings.Preview(working); RefreshRow(item); };
            if (submit != null) item.onSubmit = () => { MenuAudio.Play(Sfx.Confirm, 0.6f); submit(); };
            if (item.valueView != null && segmentClick != null)
                item.valueView.onSegmentClicked = i => { segmentClick(i); GameSettings.Preview(working); RefreshRow(item); };
        }

        void BindGraphics()
        {
            var s = graphicsSheet;
            Row(s, "brightness", "Adjust screen brightness. Confirm to open the calibration chart.",
                d => working.brightness = Mathf.Clamp(Mathf.Round((working.brightness + d * 0.1f) * 10f) / 10f, 0.5f, 1.5f),
                i => working.brightness = 0.5f + (i + 1) * 0.1f,
                OpenCalibration);
            Row(s, "resolution", "Select the screen resolution. Applied when changes are recorded.",
                d => working.resolutionIndex = Mathf.Clamp(working.resolutionIndex + d, 0, GameSettings.AvailableResolutions.Count - 1));
            Row(s, "fullscreen", "Play in full screen or in a window.", d => working.fullscreen = !working.fullscreen);
            Row(s, "quality", "Select the overall quality of shadows, textures and effects.",
                d => working.qualityIndex = Mathf.Clamp(working.qualityIndex + d, 0, QualitySettings.names.Length - 1));
            Row(s, "vsync", "Synchronise frames with the display to prevent tearing.", d => working.vSync = !working.vSync);
            WireSheet(s);
        }

        void BindSound()
        {
            var s = soundSheet;
            Row(s, "master", "Adjust the overall volume.", d => working.masterVolume = Step01(working.masterVolume, d), i => working.masterVolume = (i + 1) / 10f);
            Row(s, "music", "Adjust the volume of background music.", d => working.musicVolume = Step01(working.musicVolume, d), i => working.musicVolume = (i + 1) / 10f);
            Row(s, "effects", "Adjust the volume of sound effects.", d => working.effectsVolume = Step01(working.effectsVolume, d), i => working.effectsVolume = (i + 1) / 10f);
            WireSheet(s);
        }

        void BindGameplay()
        {
            var s = gameplaySheet;
            Row(s, "sensitivity", "Adjust how quickly the camera responds to the controller and mouse.",
                d => working.sensitivity = Mathf.Clamp(working.sensitivity + d, 1, 10), i => working.sensitivity = i + 1);
            Row(s, "invert", "Invert vertical camera movement.", d => working.invertY = !working.invertY);
            var controls = s.list.Find("controls");
            if (controls != null)
            {
                controls.description = "Review the keyboard and mouse controls.";
                controls.onSubmit = () => { MenuAudio.Play(Sfx.Confirm, 0.6f); OpenControls(); };
            }
            WireSheet(s);
        }

        static float Step01(float v, int d) => Mathf.Clamp01(Mathf.Round((v + d * 0.1f) * 10f) / 10f);

        void RefreshAll(SettingsSheet sheet)
        {
            foreach (var item in sheet.list.items) if (item != null) RefreshRow(item);
        }

        void RefreshRow(MenuItem item)
        {
            var v = item.valueView;
            if (v == null) return;
            switch (item.id)
            {
                case "brightness": v.SetGauge(Mathf.RoundToInt((working.brightness - 0.5f) * 10f), working.brightness.ToString("0.0")); break;
                case "resolution": v.SetText(GameSettings.ResolutionLabel(working.resolutionIndex)); break;
                case "fullscreen": v.SetText(working.fullscreen ? "Full Screen" : "Windowed"); break;
                case "quality": v.SetText(GameSettings.QualityLabel(working.qualityIndex)); break;
                case "vsync": v.SetText(working.vSync ? "On" : "Off"); break;
                case "master": v.SetGauge(Mathf.RoundToInt(working.masterVolume * 10f), Mathf.RoundToInt(working.masterVolume * 100f) + "%"); break;
                case "music": v.SetGauge(Mathf.RoundToInt(working.musicVolume * 10f), Mathf.RoundToInt(working.musicVolume * 100f) + "%"); break;
                case "effects": v.SetGauge(Mathf.RoundToInt(working.effectsVolume * 10f), Mathf.RoundToInt(working.effectsVolume * 100f) + "%"); break;
                case "sensitivity": v.SetGauge(working.sensitivity, working.sensitivity.ToString()); break;
                case "invert": v.SetText(working.invertY ? "Inverted" : "Normal"); break;
            }
        }

        // ------------------------------------------------------------------ controls & calibration
        void BindSubScreens()
        {
            if (controlsList != null)
            {
                var back = controlsList.Find("back");
                if (back != null) back.onSubmit = CloseControls;
                controlsList.onCancel = CloseControls;
            }
            if (calibrationGauge != null)
            {
                calibrationGauge.onSegmentClicked = i => { working.brightness = 0.5f + (i + 1) * 0.1f; GameSettings.Preview(working); RefreshCalibration(); };
                calibrationGauge.onArrowClicked = d =>
                {
                    working.brightness = Mathf.Clamp(Mathf.Round((working.brightness + d * 0.1f) * 10f) / 10f, 0.5f, 1.5f);
                    GameSettings.Preview(working); RefreshCalibration();
                };
            }
        }

        void OpenControls()
        {
            state = State.Busy;
            activeSheet.list.Deactivate();
            activeSheet.panel.Hide();
            Hide(descriptionPanel);
            controlsScreen.Show();
            hintBar.SetPrompts(HintBar.PromptSet.Back);
            hintBar.SetDescription("Controls");
            controlsList.Activate(0);
            MenuAudio.Play(Sfx.PageTurn);
            state = State.Controls;
        }

        void CloseControls()
        {
            MenuAudio.Play(Sfx.Back);
            controlsList.Deactivate();
            controlsScreen.Hide();
            activeSheet.panel.Show();
            Show(descriptionPanel);
            hintBar.SetPrompts(HintBar.PromptSet.Adjust);
            hintBar.SetDescription(activeSheet.category + " settings");
            activeSheet.list.Activate();
            descriptionNote.SetText(activeSheet.list.Current != null ? activeSheet.list.Current.description : string.Empty, true);
            state = State.Settings;
        }

        void OpenCalibration()
        {
            state = State.Busy;
            activeSheet.list.Deactivate();
            activeSheet.panel.Hide();
            Hide(descriptionPanel);
            calibrationScreen.Show();
            hintBar.SetPrompts(HintBar.PromptSet.Adjust);
            hintBar.SetDescription("Brightness");
            RefreshCalibration();
            if (calibrationGauge != null) calibrationGauge.SetSelected(true);
            state = State.Calibration;
        }

        void HandleCalibration()
        {
            int dx = MenuInput.Navigate.x;
            if (dx != 0)
            {
                working.brightness = Mathf.Clamp(Mathf.Round((working.brightness + dx * 0.1f) * 10f) / 10f, 0.5f, 1.5f);
                GameSettings.Preview(working);
                RefreshCalibration();
                MenuAudio.Play(Sfx.Tick);
            }
            if (MenuInput.Submit || MenuInput.Cancel)
            {
                MenuInput.Consume();
                MenuAudio.Play(Sfx.Back);
                calibrationScreen.Hide();
                activeSheet.panel.Show();
                Show(descriptionPanel);
                RefreshAll(activeSheet);
                hintBar.SetPrompts(HintBar.PromptSet.Adjust);
                hintBar.SetDescription(activeSheet.category + " settings");
                activeSheet.list.Activate();
                descriptionNote.SetText(activeSheet.list.Current != null ? activeSheet.list.Current.description : string.Empty, true);
                state = State.Settings;
            }
        }

        void RefreshCalibration()
        {
            if (calibrationGauge != null)
                calibrationGauge.SetGauge(Mathf.RoundToInt((working.brightness - 0.5f) * 10f), working.brightness.ToString("0.0"));
            var row = graphicsSheet.list.Find("brightness");
            if (row != null) RefreshRow(row);
        }
    }
}
