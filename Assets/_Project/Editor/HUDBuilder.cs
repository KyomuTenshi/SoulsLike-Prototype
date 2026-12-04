using AshenMenu;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SG
{
    // Интерфейс игрока в стиле главного меню EIDOLON: The Godless (MainMenu-Template), раскладка — как у NieR Replicant:
    // здоровье слева вверху, ячейки быстрого доступа крестом справа внизу, метка захвата цели, меню — раскрытый журнал.
    // Бумага, скотч, чернила, ромбовые маркеры, шрифты Cinzel / EB Garamond / IM Fell English
    // и эмблема с крыльями (красная и белая).
    // Собирается вместе со сценой (Tools ▸ SoulsLike ▸ Build Test Location) или отдельно (Tools ▸ SoulsLike ▸ Build HUD).
    // Меню инвентаря — HUDBuilder.Inventory.cs, полоска здоровья врага — HUDBuilder.EnemyBar.cs.
    public static partial class HUDBuilder
    {
        const string UIArt = "Assets/_Project/Art/UI/";
        const string FontsRoot = "Assets/_ThirdParty/Fonts/";
        const string AudioRoot = "Assets/_Project/Audio/";
        const string DefaultUIActionsPath = "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";

        // Палитра главного меню
        static readonly Color Ink = new Color32(34, 33, 42, 255);
        static readonly Color Slate = new Color32(58, 60, 78, 255);
        static readonly Color Ivory = new Color32(228, 223, 210, 255);
        static readonly Color Red = new Color32(124, 28, 31, 255);
        static readonly Color PromptText = new Color32(238, 236, 232, 255);
        static readonly Color TextDark = new Color32(62, 57, 57, 255);
        static readonly Color BloodRed = new Color32(168, 28, 32, 255);
        static readonly Color JournalInk = new Color32(34, 33, 42, 255);
        static readonly Color JournalSlate = new Color32(58, 60, 78, 255);

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Left = new Vector2(0f, 0.5f);
        static readonly Vector2 Right = new Vector2(1f, 0.5f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);

        static Font fCinzelSB, fGaraB, fFellI;

        [UnityEditor.MenuItem("Tools/SoulsLike/Build HUD")]
        static void BuildInOpenScene()
        {
            foreach (string oldName in new[] { "HUD", "Player UI" })
            {
                GameObject old = GameObject.Find(oldName);
                if (old != null)
                    Object.DestroyImmediate(old);
            }

            Build();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        public static GameObject Build()
        {
            LoadFonts();

            EnsureEventSystem();

            // Как в оригинале: «Player UI» — холст, внутри окно HUD и окна меню
            GameObject canvasObject = new GameObject("Player UI", typeof(RectTransform));
            canvasObject.layer = 5;
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            // Звуки интерфейса (из главного меню): 2D, не зависят от положения камеры
            AudioSource uiAudio = canvasObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            uiAudio.volume = 0.8f;

            // Звуки меню инвентаря — тот же MenuAudio, что в главном меню (громкость из его настроек)
            MenuAudio menuAudio = canvasObject.AddComponent<MenuAudio>();
            menuAudio.sfxSource = uiAudio;
            menuAudio.move = A("SFX/UI_Move.wav");
            menuAudio.confirm = A("SFX/UI_Confirm.wav");
            menuAudio.back = A("SFX/UI_Back.wav");
            menuAudio.pageTurn = A("SFX/UI_PageTurn.wav");
            menuAudio.tick = A("SFX/UI_Tick.wav");
            menuAudio.stamp = A("SFX/UI_Stamp.wav");
            menuAudio.transition = A("SFX/UI_Transition.wav");

            GameObject hudWindow = Node("HUD", canvasObject.transform);
            Stretch(R(hudWindow));
            Transform root = hudWindow.transform;

            BuildVitality(root);
            BuildQuickSlots(root, uiAudio);
            BuildInteractAlert(root, uiAudio);
            BuildLockOnMarker(root);
            BuildProgress(root, uiAudio);
            BuildBossHealthBar(root);
            BuildPerfectDodgeFlash(root, uiAudio);
            BuildAccessPointPopUp(root, uiAudio);

            BuildInventory(canvasObject.transform, hudWindow);
            BuildGameOver(canvasObject.transform);

            return canvasObject;
        }

        // Экран смерти: тёмная бумага с разрывом, «КОНЕЦ ИГРЫ», Продолжить / Выйти (GameOverUI)
        static void BuildGameOver(Transform canvasRoot)
        {
            GameObject root = Node("Game Over", canvasRoot);
            Stretch(R(root));
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            GameOverUI ui = root.AddComponent<GameOverUI>();
            ui.group = group;

            Image black = Img(root.transform, "Black", S("Misc/White.png"), Color.black);
            Stretch(black.rectTransform);
            black.raycastTarget = true;

            Image paper = Img(root.transform, "Torn Paper", G("GameOver_Background"), Color.white);
            Place(paper.rectTransform, Center, Center, Vector2.zero, new Vector2(1920f, 1080f));
            AspectRatioFitter fit = paper.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            ui.paper = paper.rectTransform;

            GameObject titleGo = Node("Title", root.transform);
            Place(R(titleGo), Center, Center, new Vector2(0f, 20f), new Vector2(900f, 90f));
            ui.title = titleGo.AddComponent<CanvasGroup>();
            Text title = Txt(titleGo.transform, "Text", Spaced("КОНЕЦ ИГРЫ"), fGaraB, 56, new Color32(232, 230, 226, 255), TextAnchor.MiddleCenter, true, new Color(0f, 0f, 0f, 0.8f));
            Stretch(title.rectTransform);

            GameObject listGo = Node("Options", root.transform);
            Place(R(listGo), Center, Center, new Vector2(0f, -240f), new Vector2(1200f, 60f));
            MenuList list = listGo.AddComponent<MenuList>();
            list.horizontal = true;
            list.introSlide = 0f;
            foreach (var (id, label, x) in new[] { ("continue", "ПРОДОЛЖИТЬ", -240f), ("exit", "ВЫЙТИ", 240f) })
            {
                GameObject go = Node("Option – " + label, listGo.transform);
                Place(R(go), Center, Center, new Vector2(x, 0f), new Vector2(320f, 56f));
                Image hit = go.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                hit.raycastTarget = true;
                go.AddComponent<CanvasGroup>();
                AshenMenu.MenuItem item = go.AddComponent<AshenMenu.MenuItem>();
                item.id = id;

                // Мягкое свечение под выбранным пунктом, как на референсе
                Image glow = Img(go.transform, "Glow", S("Brush/Brush_Highlight.png"), new Color(1f, 1f, 1f, 0f));
                Place(glow.rectTransform, Center, Center, new Vector2(0f, 1f), new Vector2(260f, 50f));
                glow.type = Image.Type.Filled;
                glow.fillMethod = Image.FillMethod.Horizontal;
                item.brush = glow;
                item.brushMaxAlpha = 0.35f;

                Text t = Txt(go.transform, "Label", Spaced(label), fGaraB, 26, Color.white, TextAnchor.MiddleCenter, true, new Color(0f, 0f, 0f, 0.8f));
                Place(t.rectTransform, Center, Center, Vector2.zero, new Vector2(320f, 50f));
                item.label = t;
                item.normalColor = new Color(0.45f, 0.45f, 0.45f);
                item.selectedColor = new Color(0.95f, 0.94f, 0.92f);
                item.selectedNudge = 0f;
                list.items.Add(item);
            }
            ui.options = list;
        }

        // Мышь в меню (наведение и клик по строкам журнала) работает через EventSystem с модулем Input System
        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
                return;

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            InputSystemUIInputModule module = eventSystem.AddComponent<InputSystemUIInputModule>();

            // AssignDefaultActions() создаёт действия в памяти: в редакторе на них нельзя сослаться
            // (InputActionReference требует ассет). Берётся сохранённый ассет UI-действий из пакета Input System —
            // то же, что модуль получает при добавлении через инспектор.
            InputActionAsset defaultActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(DefaultUIActionsPath);
            if (defaultActions != null)
                module.actionsAsset = defaultActions;
            else
                Debug.LogWarning($"[HUDBuilder] Не найден {DefaultUIActionsPath}: назначьте Actions Asset у EventSystem вручную");
        }

        #region Vitality
        // Слева вверху, как в Drakengard 3: портрет главного героя и зелёная полоска здоровья.
        // Уровень и опыт добавляет BuildProgress.
        // Арт — слоты Assets/_Project/Art/UI/Game/ (имя файла — в скобках в имени объекта): сейчас там заглушки,
        // свой арт кладётся под тем же именем и подхватывается при следующей сборке HUD.
        static void BuildVitality(Transform root)
        {
            GameObject group = Node("Vitality", root);
            // Раскладка — как настроено вручную в сцене (блок отодвинут от края, портрет крупнее и отражён)
            Place(R(group), TopLeft, TopLeft, new Vector2(60f, -60f), new Vector2(720f, 170f));
            Transform g = group.transform;

            Image portrait = Img(g, "Portrait (Game/Portrait_Player)", G("Portrait_Player"), Color.white);
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, TopLeft, Center, new Vector2(120f, -80f), new Vector2(220f, 220f));
            portrait.rectTransform.localRotation = Quaternion.Euler(0f, 180f, 0f); // зеркально

            // Здоровье: тонкая полоса в серебряной рамке, зелёная заливка с текстурой (стиль Drakengard 3 UI)
            Slider health = BuildFramedBar(g, "Health Bar", TopLeft, Left, new Vector2(199f, -114f), new Vector2(400f, 18f),
                new Color32(126, 206, 96, 255), 1f, 4f);
            health.value = 100;
            health.gameObject.AddComponent<HealthBar>();

            // Над концом полосы — карточка Серафимы; видна, только когда она в отряде (PartyMemberCardUI)
            Image card = Img(g, "Party Seraphima (Game/HUD_Companion_Seraphima)", G("HUD_Companion_Seraphima"), Color.white);
            card.preserveAspect = true;
            Place(card.rectTransform, TopLeft, TopLeft, new Vector2(533f, -25f), new Vector2(64f, 80f));
            card.gameObject.AddComponent<CanvasGroup>();
            card.gameObject.AddComponent<PartyMemberCardUI>();
        }

        // Полоска блока здоровья: тёмная подложка с серебряной рамкой (9-slice) и тонированная заливка
        static Slider BuildStatusBar(Transform parent, string name, Vector2 position, Vector2 size, Color fillColor)
        {
            GameObject sliderObject = Node(name, parent);
            Place(R(sliderObject), TopLeft, Left, position, size);

            Image track = Img(sliderObject.transform, "Track (Game/Bar_Track)", G("Bar_Track"), Color.white);
            track.type = Image.Type.Sliced;
            Stretch(track.rectTransform);

            GameObject fillArea = Node("Fill Area", sliderObject.transform);
            Stretch(R(fillArea), 3f, 3f, 3f, 3f);
            Image fill = Img(fillArea.transform, "Fill (Game/Bar_Fill)", G("Bar_Fill"), fillColor);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.fillRect = fill.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = 0;
            return slider;
        }
        #endregion

        #region Quick Slots
        // Справа внизу, как ячейки магии в NieR Replicant: листки бумаги, повёрнутые ромбом и сложенные вплотную.
        // Слева и справа — оружие левой и правой руки, внизу — расходник, вверху — пустая ячейка.
        // Крест скрыт и появляется при смене оружия или расходника.
        static void BuildQuickSlots(Transform root, AudioSource uiAudio)
        {
            GameObject group = Node("Quick Slots", root);
            Place(R(group), BottomRight, Center, new Vector2(-250f, 220f), new Vector2(420f, 400f));

            QuickSlotUI quickSlotUI = group.AddComponent<QuickSlotUI>();
            quickSlotUI.audioSource = uiAudio;
            quickSlotUI.switchSound = A("SFX/UI_Move.wav");

            // Крест скрыт, пока игрок не сменит оружие или расходник (QuickSlotUI.Show)
            quickSlotUI.group = group.AddComponent<CanvasGroup>();
            quickSlotUI.group.alpha = 0f;
            quickSlotUI.group.blocksRaycasts = false;

            BuildDiamondSlot(group.transform, "Up Slot (empty)", new Vector2(0f, 59f), null, out _, 0.45f);
            // Внизу — расходник (фляга, бомба, мох): X — использовать, ↓ — следующий
            BuildDiamondSlot(group.transform, "Consumable Slot", new Vector2(0f, -59f), "↓", out quickSlotUI.currentConsumableIcon, 1f);
            quickSlotUI.currentConsumableCount = Txt(quickSlotUI.currentConsumableIcon.transform.parent, "Count", "", fGaraB, 22, PromptText, TextAnchor.LowerRight, true);
            Place(quickSlotUI.currentConsumableCount.rectTransform, Center, Center, new Vector2(30f, -30f), new Vector2(60f, 30f));
            quickSlotUI.currentConsumableIcon.enabled = false;
            BuildDiamondSlot(group.transform, "Left Hand", new Vector2(-59f, 0f), "←", out quickSlotUI.leftWeaponIcon, 1f);
            BuildDiamondSlot(group.transform, "Right Hand", new Vector2(59f, 0f), "→", out quickSlotUI.rightWeaponIcon, 1f);

            // Названия оружия — под крестом, на ленте
            Image divider = Img(group.transform, "Divider", S("Lines/Divider.png"), WithAlpha(Ivory, 0.75f));
            Place(divider.rectTransform, Center, Center, new Vector2(0f, -178f), new Vector2(400f, 18f));

            quickSlotUI.leftWeaponName = Txt(group.transform, "Left Weapon Name", "", fCinzelSB, 17, PromptText, TextAnchor.MiddleRight, true);
            Place(quickSlotUI.leftWeaponName.rectTransform, Center, Right, new Vector2(-24f, -154f), new Vector2(190f, 26f));

            Image fleuron = Img(group.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), WithAlpha(Ivory, 0.85f));
            Place(fleuron.rectTransform, Center, Center, new Vector2(0f, -154f), new Vector2(26f, 26f));

            quickSlotUI.rightWeaponName = Txt(group.transform, "Right Weapon Name", "", fCinzelSB, 17, PromptText, TextAnchor.MiddleLeft, true);
            Place(quickSlotUI.rightWeaponName.rectTransform, Center, Left, new Vector2(24f, -154f), new Vector2(190f, 26f));
        }

        // Листок бумаги, повёрнутый на 45° (ромб), с иконкой и клавишей смены снаружи креста
        static void BuildDiamondSlot(Transform parent, string name, Vector2 position, string key, out Image icon, float alpha)
        {
            GameObject slot = Node(name, parent);
            Place(R(slot), Center, Center, position, new Vector2(118f, 118f));

            Image paper = Img(slot.transform, "Paper", S("Paper/Sheet_Dialog.png"), new Color(1f, 1f, 1f, alpha));
            Place(paper.rectTransform, Center, Center, Vector2.zero, new Vector2(84f, 84f));
            paper.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

            Image frame = Img(slot.transform, "Ink Frame", S("Misc/White.png"), WithAlpha(Ink, 0.55f * alpha));
            Place(frame.rectTransform, Center, Center, Vector2.zero, new Vector2(88f, 88f));
            frame.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            frame.transform.SetSiblingIndex(0);

            icon = Img(slot.transform, "Icon", null, Color.white);
            icon.preserveAspect = true;
            Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(78f, 78f));

            if (key == null)
            {
                Image mark = Img(slot.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), WithAlpha(Slate, 0.6f));
                Place(mark.rectTransform, Center, Center, Vector2.zero, new Vector2(30f, 30f));
                icon.gameObject.SetActive(false);
                return;
            }

            // Клавиша смены оружия — снаружи креста, между ромбовыми маркерами
            bool isLeft = position.x < 0;
            Text keyText = Txt(slot.transform, "Key", key, fGaraB, 26, PromptText, TextAnchor.MiddleCenter, true);
            Place(keyText.rectTransform, Center, Center, new Vector2(isLeft ? -76f : 76f, 0f), new Vector2(36f, 36f));

            Image keyMarker = Img(slot.transform, "Key Marker", S("Ornaments/Marker_Diamond.png"), WithAlpha(Ivory, 0.8f));
            Place(keyMarker.rectTransform, Center, Center, new Vector2(isLeft ? -76f : 76f, -26f), new Vector2(26f, 15f));
            if (!isLeft)
                keyMarker.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
        #endregion

        #region Lock On Marker
        // Метка захваченной цели (LockOnMarkerUI): четыре ромба вокруг точки захвата и красная точка в центре
        static void BuildLockOnMarker(Transform root)
        {
            GameObject group = Node("Lock On Marker", root);
            Stretch(R(group));
            CanvasGroup canvasGroup = group.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            GameObject marker = Node("Marker", group.transform);
            Place(R(marker), Center, Center, Vector2.zero, new Vector2(120f, 120f));

            GameObject ring = Node("Ring", marker.transform);
            Place(R(ring), Center, Center, Vector2.zero, new Vector2(120f, 120f));

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.up;
                Image diamond = Img(ring.transform, "Diamond " + (i + 1), S("Ornaments/Marker_Diamond.png"), WithAlpha(Ivory, 0.95f));
                Place(diamond.rectTransform, Center, Center, direction * 40f, new Vector2(26f, 15f));
                // Большой ромб маркера смотрит к центру, малый — наружу
                diamond.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle - 90f);
            }

            Image dot = Img(marker.transform, "Center", S("Misc/Soft_Dot.png"), WithAlpha(BloodRed, 0.9f));
            Place(dot.rectTransform, Center, Center, Vector2.zero, new Vector2(16f, 16f));

            LockOnMarkerUI markerUI = group.AddComponent<LockOnMarkerUI>();
            markerUI.marker = R(marker);
            markerUI.ring = R(ring);
            markerUI.group = canvasGroup;
        }
        #endregion

        #region Interact Alert
        // InteractableUI: подсказка у предмета («Interaction Pop Up») и окно подобранного предмета («Item Pop Up »).
        // Имена объектов — как в оригинале: по ним PlayerManager находит окна.
        static void BuildInteractAlert(Transform root, AudioSource uiAudio)
        {
            GameObject alert = Node("Interact Alert", root);
            Stretch(R(alert));
            InteractableUI interactableUI = alert.AddComponent<InteractableUI>();

            // --- подсказка: записка на скотче, как описание в журнале главного меню
            GameObject popUp = Node("Interaction Pop Up", alert.transform);
            Place(R(popUp), Bottom, Bottom, new Vector2(0f, 230f), new Vector2(760f, 112f));
            AddPopup(popUp, uiAudio, A("SFX/UI_Move.wav"), new Vector2(0f, -12f));

            Image note = Img(popUp.transform, "Note Paper", S("Paper/Note_Description.png"), Color.white);
            Stretch(note.rectTransform);

            Image tape = Img(popUp.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(tape.rectTransform, Left, Center, new Vector2(26f, 6f), new Vector2(110f, 36f));
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, 87f);

            Image fleuron = Img(popUp.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), Slate);
            Place(fleuron.rectTransform, Left, Center, new Vector2(82f, 2f), new Vector2(42f, 42f));

            Text interactableText = Txt(popUp.transform, "Text", "", fGaraB, 32, Ink, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.22f));
            Place(interactableText.rectTransform, Left, Left, new Vector2(118f, 2f), new Vector2(460f, 50f));
            interactableUI.interactableText = interactableText;

            Image keyMarkerL = Img(popUp.transform, "Key Marker L", S("Ornaments/Marker_Diamond.png"), Red);
            Place(keyMarkerL.rectTransform, Right, Center, new Vector2(-112f, 2f), new Vector2(30f, 17f));
            Text key = Txt(popUp.transform, "Key", "E", fCinzelSB, 32, Red, TextAnchor.MiddleCenter);
            Place(key.rectTransform, Right, Center, new Vector2(-80f, 2f), new Vector2(40f, 44f));
            AshenMenu.EditorTools.InputGlyphAssets.Attach(key.gameObject, PromptAction.Interact, 48f);
            Image keyMarkerR = Img(popUp.transform, "Key Marker R", S("Ornaments/Marker_Diamond.png"), Red);
            Place(keyMarkerR.rectTransform, Right, Center, new Vector2(-48f, 2f), new Vector2(30f, 17f));
            keyMarkerR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            popUp.SetActive(false);

            // --- окно подобранного предмета: карточка из журнала, печать 記録, иконка и имя предмета
            GameObject itemPopUp = Node("Item Pop Up ", alert.transform);
            Place(R(itemPopUp), Center, Center, new Vector2(0f, 150f), new Vector2(860f, 200f));
            AddPopup(itemPopUp, uiAudio, A("SFX/UI_Stamp.wav"), new Vector2(0f, 18f));

            Image card = Img(itemPopUp.transform, "Card", S("Journal/Slot_Card.png"), Color.white);
            Stretch(card.rectTransform);

            Image cardTape = Img(itemPopUp.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(cardTape.rectTransform, TopLeft, Center, new Vector2(70f, -6f), new Vector2(120f, 38f));
            cardTape.rectTransform.localEulerAngles = new Vector3(0f, 0f, -8f);

            RawImage itemImage = RawImg(itemPopUp.transform, "Item Icon");
            Place(itemImage.rectTransform, Left, Center, new Vector2(110f, 0f), new Vector2(136f, 136f));
            interactableUI.itemImage = itemImage;

            Text caption = Txt(itemPopUp.transform, "Caption", "Получен предмет", fFellI, 26, Slate, TextAnchor.MiddleLeft);
            Place(caption.rectTransform, Left, Left, new Vector2(214f, 46f), new Vector2(420f, 34f));

            Text itemText = Txt(itemPopUp.transform, "Item Name", "", fCinzelSB, 40, Ink, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.2f));
            Place(itemText.rectTransform, Left, Left, new Vector2(214f, 2f), new Vector2(460f, 52f));
            interactableUI.itemText = itemText;

            Image rule = Img(itemPopUp.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), WithAlpha(Ink, 0.35f));
            Place(rule.rectTransform, Left, Left, new Vector2(210f, -30f), new Vector2(440f, 10f));

            Text close = Txt(itemPopUp.transform, "Close Hint", "<color=#7C1C1F>E</color>   Закрыть", fGaraB, 24, TextDark, TextAnchor.MiddleLeft);
            Place(close.rectTransform, Left, Left, new Vector2(214f, -58f), new Vector2(300f, 32f));

            Image seal = Img(itemPopUp.transform, "Seal (記録)", S("Misc/Seal_Recorded.png"), new Color(1f, 1f, 1f, 0.9f));
            Place(seal.rectTransform, Right, Center, new Vector2(-92f, -4f), new Vector2(118f, 118f));
            seal.rectTransform.localEulerAngles = new Vector3(0f, 0f, 9f);

            itemPopUp.SetActive(false);
        }

        static void AddPopup(GameObject go, AudioSource uiAudio, AudioClip sound, Vector2 slideFrom)
        {
            go.AddComponent<CanvasGroup>();
            HUDPopup popup = go.AddComponent<HUDPopup>();
            popup.audioSource = uiAudio;
            popup.showSound = sound;
            popup.slideFrom = slideFrom;
        }
        #endregion

        #region Helpers
        static void LoadFonts()
        {
            // Cinzel и IM Fell не содержат кириллицу, поэтому весь интерфейс набран EB Garamond
            fCinzelSB = LoadFont("EBGaramond/EBGaramond-Bold.ttf");
            fGaraB = LoadFont("EBGaramond/EBGaramond-Bold.ttf");
            fFellI = AssetDatabase.LoadAssetAtPath<Font>("Assets/_ThirdParty/EB_Garamond/static/EBGaramond-SemiBoldItalic.ttf")
                ?? LoadFont("EBGaramond/EBGaramond-SemiBold.ttf"); // курсив EB Garamond (кириллица), если файла нет — прямой
        }

        static Font LoadFont(string relativePath)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontsRoot + relativePath);
            if (font == null)
                Debug.LogWarning("[HUDBuilder] Не найден шрифт " + relativePath);
            return font;
        }

        static Sprite S(string relativePath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UIArt + relativePath);
            if (sprite == null)
                Debug.LogWarning("[HUDBuilder] Не найден спрайт " + relativePath);
            return sprite;
        }

        // Слот арта блока здоровья: Assets/_Project/Art/UI/Game/<name>.png. Импорт как спрайт; у подложки
        // полоски — границы 9-slice.
        const string GameArt = "Assets/_Project/Art/UI/Game/";

        static Sprite G(string name)
        {
            string path = GameArt + name + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
            {
                Debug.LogWarning("[HUDBuilder] Нет арта " + path);
                return null;
            }

            Vector4 border = name == "Bar_Track" || name == "HUD_Bar_Frame" ? new Vector4(6, 6, 6, 6) : Vector4.zero;
            // Портрет и тонкий арт HUD без сжатия — чтобы не мылились
            TextureImporterCompression compression = name.StartsWith("Portrait") || name.StartsWith("HUD_") ? TextureImporterCompression.Uncompressed : importer.textureCompression;
            // Портреты сильно уменьшаются на экране: без мип-мапов края идут «лесенкой»
            bool mips = name.StartsWith("Portrait") || name == "HUD_Companion_Seraphima";
            FilterMode filter = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border || importer.mipmapEnabled != mips
                || importer.textureCompression != compression || importer.filterMode != filter)
            {
                importer.textureCompression = compression;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = mips;
                importer.filterMode = filter;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static AudioClip A(string relativePath) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + relativePath);

        static GameObject Node(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform R(GameObject go) => (RectTransform)go.transform;

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Center;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            Image image = Node(name, parent).AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RawImage RawImg(Transform parent, string name)
        {
            RawImage image = Node(name, parent).AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        static Text Txt(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, bool shadow = false, Color? shadowColor = null)
        {
            GameObject go = Node(name, parent);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            go.AddComponent<LocalizedText>();

            if (shadow)
            {
                Shadow s = go.AddComponent<Shadow>();
                s.effectColor = shadowColor ?? new Color(0f, 0f, 0f, 0.55f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
            }

            return t;
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // Разрядка заглавных букв, как в меню (S t a r t)
        static string Spaced(string s) => string.Join(" ", s.ToCharArray());
        #endregion
    }
}
