using AshenMenu;
using AshenMenu.EditorTools;
using UnityEngine;
using UnityEngine.UI;

namespace SG
{
    // Меню инвентаря (UIManager) — раскрытый журнал, как экраны сложности и сохранений в MainMenu-Template
    // (они, в свою очередь, повторяют NieR Replicant): вкладка с подсказками клавиш, строка инструкции с флёроном,
    // строки с мазком кисти и чернильной линией, листок со скотчем внизу — характеристики предмета.
    public static partial class HUDBuilder
    {
        // Точка экрана 1920×1080 (отсчёт от левого верхнего угла) → позиция для якоря TopLeft
        static Vector2 TL(float x, float y) => new Vector2(x, -y);

        static void PlaceTL(RectTransform rt, Vector2 pivot, float x, float y, float w, float h)
        {
            Place(rt, TopLeft, pivot, TL(x, y), new Vector2(w, h));
        }

        static Text JText(Transform parent, string name, string text, int size, TextAnchor align, Color? color = null)
        {
            return Txt(parent, name, text, fGaraB, size, color ?? JournalInk, align, true, new Color(0f, 0f, 0f, 0.28f));
        }

        static void BuildInventory(Transform canvasRoot, GameObject hudWindow)
        {
            // --- окно меню целиком (Select Window): книга и содержимое страницы
            GameObject window = Node("Select Window", canvasRoot);
            Stretch(R(window));
            window.AddComponent<CanvasGroup>();
            ScreenPanel panel = window.AddComponent<ScreenPanel>();
            panel.hiddenOffset = new Vector2(0f, -10f);
            panel.showDuration = 0.4f;
            panel.hideDuration = 0.25f;

            JournalPage journal = window.AddComponent<JournalPage>();
            journal.panel = panel;

            UIManager uiManager = canvasRoot.gameObject.AddComponent<UIManager>();
            uiManager.hudWindow = hudWindow;
            uiManager.selectWindow = window;
            uiManager.journal = journal;

            // Затемнение игры под книгой
            Image dim = Img(window.transform, "Dim", S("Misc/White.png"), new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            GameObject book = Node("Book", window.transform);
            Place(R(book), Center, Center, Vector2.zero, new Vector2(1920f, 1080f));
            AspectRatioFitter fit = book.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            Image background = Img(book.transform, "Book Background", S("Journal/Journal_Background.png"), Color.white);
            Stretch(background.rectTransform);

            GameObject frame = Node("Page Content", window.transform);
            Place(R(frame), Center, Center, Vector2.zero, new Vector2(1920f, 1080f));
            Transform f = frame.transform;

            BuildPromptTab(f);

            Image icon = Img(f, "Instruction Icon", S("Ornaments/Fleuron_Icon.png"), JournalSlate);
            PlaceTL(icon.rectTransform, Center, 222f, 173f, 46f, 46f);
            Text instruction = JText(f, "Instruction", "", 30, TextAnchor.MiddleLeft);
            PlaceTL(instruction.rectTransform, Left, 258f, 173f, 1300f, 46f);
            journal.instruction = instruction;

            // --- разделы слева (в оригинале — кнопки Select Window)
            GameObject sections = Node("Sections", f);
            Stretch(R(sections));
            MenuList selectList = sections.AddComponent<MenuList>();
            selectList.introStagger = 0.05f;
            selectList.introSlide = 16f;
            selectList.wrap = true;
            foreach (var (id, label, y) in new[] { ("resume", "Продолжить", 287f), ("equipment", "Снаряжение", 344f), ("inventory", "Инвентарь", 401f), ("settings", "Настройки", 458f), ("menu", "Главное меню", 536f), ("quit", "Выйти из игры", 593f) })
            {
                MenuItem item = MakeJournalRow(sections.transform, id, label, 420f);
                PlaceTL(R(item.gameObject), Left, 355f, y, 420f, 58f);
                selectList.items.Add(item);
            }
            uiManager.selectList = selectList;

            BuildEquipmentWindow(f, uiManager);
            BuildWeaponInventoryWindow(f, uiManager);
            BuildSettingsWindow(f, uiManager);
            BuildItemStatsNote(f, uiManager);

            // Деньги — справа на строке инструкции (обновляет PlayerProgressUI из блока здоровья)
            PlayerProgressUI progress = canvasRoot.GetComponentInChildren<PlayerProgressUI>(true);
            if (progress != null)
            {
                Text goldTitle = JText(f, "Gold Title", "Золото", 28, TextAnchor.MiddleRight, JournalSlate);
                PlaceTL(goldTitle.rectTransform, Right, 1540f, 173f, 160f, 46f);
                progress.goldText = JText(f, "Золото", "0 З", 32, TextAnchor.MiddleRight);
                PlaceTL(progress.goldText.rectTransform, Right, 1720f, 173f, 160f, 46f);
            }

            window.SetActive(false);
        }

        // Вкладка с подсказками клавиш (как в журнале главного меню)
        static void BuildPromptTab(Transform f)
        {
            Image tab = Img(f, "Prompt Tab", S("Journal/Prompt_Tab.png"), Color.white);
            PlaceTL(tab.rectTransform, Left, 0f, 67f, 720f, 64f);
            float px = 60f;
            foreach (var (key, keyW, label, labelW) in new[] { ("↑↓", 66f, "Выбор", 92f), ("Enter", 88f, "Принять", 108f), ("Esc", 62f, "Назад", 70f) })
            {
                Image cap = Img(f, "Key " + label, S(key == "↑↓" ? "Journal/Key_Arrows.png" : $"Journal/Key_{key}.png"), Color.white);
                PlaceTL(cap.rectTransform, Left, px, 67f, keyW, 40f);
                Text kt = Txt(cap.transform, "Key", key == "↑↓" ? key : key.ToUpperInvariant(), fGaraB, key == "↑↓" ? 24 : 17, PromptText, TextAnchor.MiddleCenter);
                Stretch(kt.rectTransform);
                InputGlyphAssets.Attach(cap.gameObject, key == "↑↓" ? PromptAction.Navigate : key == "Enter" ? PromptAction.Confirm : PromptAction.Back, 44f);
                px += keyW + 12f;
                Text lt = Txt(f, "Prompt " + label, label, fGaraB, 27, PromptText, TextAnchor.MiddleLeft);
                PlaceTL(lt.rectTransform, Left, px, 66f, labelW + 20f, 40f);
                px += labelW + 34f;
            }
        }

        // Заголовок страницы раздела: курсив IM Fell и чернильная линия под ним
        static void PageHeader(Transform parent, string text)
        {
            Text header = Txt(parent, "Header", text, fFellI, 30, JournalSlate, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.2f));
            PlaceTL(header.rectTransform, Left, 862f, 236f, 600f, 40f);
            Image line = Img(parent, "Header Underline", S("Lines/Ink_Wavy_Line.png"), WithAlpha(JournalInk, 0.9f));
            PlaceTL(line.rectTransform, Left, 860f, 258f, 640f, 10f);
        }

        // --- Экипировка: четыре слота рук (WeaponEquipmentSlotUI), как в оригинале
        static void BuildEquipmentWindow(Transform f, UIManager uiManager)
        {
            GameObject window = Node("Equipment Window", f);
            Stretch(R(window));
            PageHeader(window.transform, "Снаряжение");

            EquipmentWindowUI equipmentWindowUI = window.AddComponent<EquipmentWindowUI>();
            GameObject rows = Node("Slots", window.transform);
            Stretch(R(rows));
            MenuList list = rows.AddComponent<MenuList>();
            list.introStagger = 0.04f;
            list.introSlide = 14f;
            list.wrap = true;

            var slots = new System.Collections.Generic.List<WeaponEquipmentSlotUI>();
            var defs = new[] { ("right1", "Правая рука  I", 0), ("right2", "Правая рука  II", 1), ("left1", "Левая рука  I", 2), ("left2", "Левая рука  II", 3) };
            foreach (var (id, label, index) in defs)
            {
                MenuItem item = MakeJournalRow(rows.transform, id, label, 760f);
                PlaceTL(R(item.gameObject), Left, 860f, 300f + index * 66f, 760f, 58f);
                list.items.Add(item);

                WeaponEquipmentSlotUI slot = item.gameObject.AddComponent<WeaponEquipmentSlotUI>();
                slot.rightHandSlot01 = index == 0;
                slot.rightHandSlot02 = index == 1;
                slot.leftHandSlot01 = index == 2;
                slot.leftHandSlot02 = index == 3;

                slot.icon = Img(item.transform, "Icon", null, Color.white);
                slot.icon.preserveAspect = true;
                Place(slot.icon.rectTransform, Left, Center, new Vector2(400f, 2f), new Vector2(50f, 50f));
                slot.icon.enabled = false;

                slot.itemNameText = Txt(item.transform, "Weapon Name", "—", fCinzelSB, 26, JournalInk, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.2f));
                Place(slot.itemNameText.rectTransform, Left, Left, new Vector2(440f, 1f), new Vector2(320f, 50f));
                slots.Add(slot);
            }

            equipmentWindowUI.weaponEquipmentSlotsUI = slots.ToArray();
            uiManager.equipmentWindowUI = equipmentWindowUI;
            uiManager.equipmentScreenWindow = window;
            uiManager.equipmentList = list;
            window.SetActive(false);
        }

        // --- Настройки: звук и мышь прямо в журнале паузы (значения меняются стрелками ← →, как в главном меню)
        static void BuildSettingsWindow(Transform f, UIManager uiManager)
        {
            GameObject window = Node("Settings Window", f);
            Stretch(R(window));
            PageHeader(window.transform, "Настройки");

            GameObject rows = Node("Rows", window.transform);
            Stretch(R(rows));
            MenuList list = rows.AddComponent<MenuList>();
            list.introStagger = 0.04f;
            list.introSlide = 14f;
            list.wrap = true;

            var defs = new[] { ("master", "Общая громкость", 0f), ("music", "Громкость музыки", 0f), ("effects", "Громкость эффектов", 0f), ("sensitivity", "Чувствительность мыши", 0f), ("invert", "Инверсия оси Y", 0f), ("language", "Язык", 0f), ("vsync", "Вертикальная синхронизация", 12f), ("fps", "Ограничение кадров", 12f), ("shadows", "Тени", 12f), ("antialiasing", "Сглаживание", 12f), ("renderscale", "Масштаб рендера", 12f), ("textures", "Качество текстур", 12f), ("grass", "Дальность травы", 12f), ("back", "Назад", 30f) };
            for (int i = 0; i < defs.Length; i++)
            {
                var (id, label, gap) = defs[i];
                MenuItem item = MakeJournalRow(rows.transform, id, label, 760f);
                // Звук и управление, затем графика: строки плотнее, чтобы всё поместилось на странице
                PlaceTL(R(item.gameObject), Left, 860f, 292f + i * 46f + gap, 760f, 44f);
                list.items.Add(item);
                if (id == "back")
                    continue;
                Text value = JText(item.transform, "Value", "", 28, TextAnchor.MiddleRight);
                Place(value.rectTransform, Right, Right, new Vector2(-12f, 1f), new Vector2(300f, 50f));
            }

            uiManager.settingsScreenWindow = window;
            uiManager.settingsList = list;
            window.SetActive(false);
        }

        // --- Список оружия (WeaponInventorySlot): строки создаются из шаблона по числу предметов
        static void BuildWeaponInventoryWindow(Transform f, UIManager uiManager)
        {
            GameObject window = Node("Weapon Inventory Window", f);
            Stretch(R(window));
            PageHeader(window.transform, "Оружие");

            // Окно списка: всё, что ниже, обрезается (до листка с характеристиками)
            GameObject viewport = Node("Viewport", window.transform);
            PlaceTL(R(viewport), TopLeft, 840f, 280f, 820f, 520f);
            viewport.AddComponent<RectMask2D>();

            GameObject rows = Node("Inventory Slot Parent", viewport.transform);
            Place(R(rows), TopLeft, TopLeft, new Vector2(20f, -6f), new Vector2(780f, 500f));
            MenuList list = rows.AddComponent<MenuList>();
            list.introStagger = 0.04f;
            list.introSlide = 14f;
            list.wrap = true;

            // Шаблон строки — выключен и лежит вне списка, поэтому сам строкой не считается
            MenuItem template = MakeJournalRow(window.transform, "weapon", "", 760f);
            template.name = "Weapon Inventory Slot (Template)";
            Place(R(template.gameObject), TopLeft, TopLeft, Vector2.zero, new Vector2(760f, 58f));
            WeaponInventorySlot slot = template.gameObject.AddComponent<WeaponInventorySlot>();
            slot.icon = Img(template.transform, "Icon", null, Color.white);
            slot.icon.preserveAspect = true;
            Place(slot.icon.rectTransform, Left, Center, new Vector2(30f, 2f), new Vector2(50f, 50f));
            // Подпись строки — название оружия, правее иконки
            template.label.rectTransform.anchoredPosition = new Vector2(70f, 1f);
            template.label.font = fCinzelSB;
            template.label.fontSize = 27;
            slot.itemNameText = template.label;
            template.gameObject.SetActive(false);

            Text empty = Txt(window.transform, "Empty Label", "Нечего экипировать.", fFellI, 28, JournalSlate, TextAnchor.MiddleLeft);
            PlaceTL(empty.rectTransform, Left, 870f, 310f, 600f, 40f);
            empty.gameObject.SetActive(false);

            uiManager.weaponInventoryWindow = window;
            uiManager.weaponInventorySlotParent = rows.transform;
            uiManager.weaponInventorySlotPrefab = template.gameObject;
            uiManager.inventoryList = list;
            uiManager.emptyInventoryLabel = empty.gameObject;
            window.SetActive(false);
        }

        // --- Листок со скотчем внизу страницы: характеристики предмета (ItemStatsWindowUI)
        static void BuildItemStatsNote(Transform f, UIManager uiManager)
        {
            GameObject note = Node("Item Stats Window", f);
            PlaceTL(R(note), Center, 1203f, 921f, 1148f, 178f);

            Image paper = Img(note.transform, "Note Paper", S("Paper/Note_Description.png"), Color.white);
            Stretch(paper.rectTransform);
            Image tape = Img(note.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(tape.rectTransform, Left, Center, new Vector2(30f, 6f), new Vector2(168f, 52f));
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, 87f);

            ItemStatsWindowUI stats = note.AddComponent<ItemStatsWindowUI>();

            stats.itemIconImage = Img(note.transform, "Item Icon", null, Color.white);
            stats.itemIconImage.preserveAspect = true;
            Place(stats.itemIconImage.rectTransform, Left, Center, new Vector2(150f, 0f), new Vector2(120f, 120f));

            stats.itemNameText = Txt(note.transform, "Item Name", "", fCinzelSB, 34, JournalInk, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.2f));
            Place(stats.itemNameText.rectTransform, Left, Left, new Vector2(230f, 42f), new Vector2(520f, 44f));

            stats.emptyText = Txt(note.transform, "Empty", "Выберите предмет, чтобы прочитать о нём.", fFellI, 28, JournalSlate, TextAnchor.MiddleLeft);
            Place(stats.emptyText.rectTransform, Left, Left, new Vector2(110f, 0f), new Vector2(800f, 40f));

            GameObject weaponStats = Node("Weapon Stats", note.transform);
            Stretch(R(weaponStats));
            stats.weaponStats = weaponStats;

            Image rule = Img(weaponStats.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), WithAlpha(JournalInk, 0.35f));
            Place(rule.rectTransform, Left, Left, new Vector2(226f, 16f), new Vector2(780f, 10f));

            stats.physicalDamageText = StatPair(weaponStats.transform, "Attack Power", "Физ.", 230f, -16f);
            stats.fireDamageText = StatPair(weaponStats.transform, "Attack Power Fire", "Огонь", 470f, -16f);
            stats.physicalAbsorptionText = StatPair(weaponStats.transform, "Guard", "Блок", 650f, -16f);
            stats.fireAbsorptionText = StatPair(weaponStats.transform, "Guard Fire", "Огонь", 890f, -16f);

            Text attackTitle = Txt(weaponStats.transform, "Attack Title", "Атака", fFellI, 22, JournalSlate, TextAnchor.MiddleLeft);
            Place(attackTitle.rectTransform, Left, Left, new Vector2(230f, -52f), new Vector2(200f, 28f));
            Text guardTitle = Txt(weaponStats.transform, "Guard Title", "Поглощение урона при блоке", fFellI, 22, JournalSlate, TextAnchor.MiddleLeft);
            Place(guardTitle.rectTransform, Left, Left, new Vector2(650f, -52f), new Vector2(420f, 28f));

            Image seal = Img(note.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), WithAlpha(JournalSlate, 0.7f));
            Place(seal.rectTransform, Right, Center, new Vector2(-60f, 40f), new Vector2(40f, 40f));

            uiManager.itemStatsWindowUI = stats;
            uiManager.itemStatsWindow = note;
            note.SetActive(false);
        }

        // «Подпись  значение» в одну строку: подпись — EB Garamond, значение — Cinzel
        static Text StatPair(Transform parent, string name, string label, float x, float y)
        {
            Text title = Txt(parent, name + " Label", label, fGaraB, 26, JournalSlate, TextAnchor.MiddleLeft);
            Place(title.rectTransform, Left, Left, new Vector2(x, y), new Vector2(140f, 34f));
            Text value = Txt(parent, name + " Value", "0", fCinzelSB, 28, JournalInk, TextAnchor.MiddleLeft, true, new Color(0f, 0f, 0f, 0.2f));
            Place(value.rectTransform, Left, Left, new Vector2(x + 120f, y), new Vector2(110f, 34f));
            return value;
        }

        // Строка журнала: мазок кисти проявляется под выбранной строкой, снизу — чернильная линия (MenuItem)
        static MenuItem MakeJournalRow(Transform parent, string id, string label, float width)
        {
            GameObject go = Node("Row – " + (string.IsNullOrEmpty(label) ? id : label.Trim()), parent);
            Image hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<CanvasGroup>();
            MenuItem item = go.AddComponent<MenuItem>();
            item.id = id;

            Image brush = Img(go.transform, "Brush", S("Brush/Brush_Highlight.png"), new Color(1f, 1f, 1f, 0f));
            Place(brush.rectTransform, Left, Left, new Vector2(-4f, 1f), new Vector2(Mathf.Min(440f, width), 58f));
            brush.type = Image.Type.Filled;
            brush.fillMethod = Image.FillMethod.Horizontal;
            brush.fillOrigin = (int)Image.OriginHorizontal.Left;

            Image line = Img(go.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), WithAlpha(JournalInk, 0.9f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = Center;
            line.rectTransform.sizeDelta = new Vector2(0f, 12f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 2f);

            Text t = JText(go.transform, "Label", label, 30, TextAnchor.MiddleLeft);
            Place(t.rectTransform, Left, Left, new Vector2(9f, 1f), new Vector2(380f, 50f));

            item.label = t;
            item.brush = brush;
            item.normalColor = JournalInk;
            item.selectedColor = new Color32(14, 13, 18, 255);
            item.selectedNudge = 2f;
            return item;
        }
    }
}
