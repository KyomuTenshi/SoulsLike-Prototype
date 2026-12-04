using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu.EditorTools
{
    /// <summary>
    /// The journal (open book) used for the difficulty page and the save-file page, laid out like the
    /// NieR Replicant screens on a 1920×1080 page. Shared by the MainMenu and Prologue scenes.
    /// </summary>
    public static partial class MainMenuSceneBuilder
    {
        static readonly Color JournalInk = new Color32(34, 33, 42, 255);
        static readonly Color JournalSlate = new Color32(58, 60, 78, 255);
        static readonly Color PromptText = new Color32(238, 236, 232, 255);

        // screen pixel (top-left origin, 1920×1080) → anchored position for TopLeft-anchored elements
        static Vector2 TL(float x, float y) => new Vector2(x, -y);

        static Text JText(Transform parent, string name, string text, int size, TextAnchor align, Color? color = null)
        {
            var t = Txt(parent, name, text, fGaraB, size, color ?? JournalInk, align);
            return t;
        }

        static void PlaceTL(RectTransform rt, Vector2 pivot, float x, float y, float w, float h)
        {
            Place(rt, TopLeft, pivot, TL(x, y), new Vector2(w, h));
        }

        public static JournalPage BuildJournal(Transform root, bool withDifficulty, out DifficultySelect difficulty, out SaveSlotSelect slots)
        {
            var go = Node("Journal", root); Stretch(R(go));
            var panel = Panel(go, Vector2.zero, false, 0.5f, 0.35f);
            var page = go.AddComponent<JournalPage>();
            page.panel = panel;

            // book background (the page keeps 16:9 and covers the screen)
            var bgRoot = Node("Book", go.transform);
            Place(R(bgRoot), Center, Center, Vector2.zero, new Vector2(1920f, 1080f));
            var fit = bgRoot.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            var bg = Img(bgRoot.transform, "Book Background", S("Journal/Journal_Background.png"), Color.white, true);
            Stretch(bg.rectTransform);

            // content area: a fixed 1920×1080 frame centred on screen
            var frame = Node("Page Content", go.transform);
            Place(R(frame), Center, Center, Vector2.zero, new Vector2(1920f, 1080f));
            var f = frame.transform;

            // prompt band (top left): ink wash with outlined key caps
            var tab = Img(f, "Prompt Band", S("Journal/Prompt_Tab.png"), Color.white);
            PlaceTL(tab.rectTransform, Left, 0f, 67f, 720f, 64f);
            float px = 60f;
            foreach (var (key, keyW, label, labelW) in new[] { ("↑↓", 66f, "Выбор", 92f), ("Enter", 88f, "Принять", 108f), ("Esc", 62f, "Назад", 70f) })
            {
                var cap = Img(f, "Key " + label, S(key == "↑↓" ? "Journal/Key_Arrows.png" : $"Journal/Key_{key}.png"), Color.white);
                PlaceTL(cap.rectTransform, Left, px, 67f, keyW, 40f);
                var kt = Txt(cap.transform, "Key", key, key == "↑↓" ? fGara : fCinzelSB, key == "↑↓" ? 24 : 17, PromptText, TextAnchor.MiddleCenter);
                Stretch(kt.rectTransform);
                if (key != "↑↓") kt.text = key.ToUpperInvariant();
                InputGlyphAssets.Attach(cap.gameObject, key == "↑↓" ? PromptAction.Navigate : key == "Enter" ? PromptAction.Confirm : PromptAction.Back, 44f);
                px += keyW + 12f;
                var lt = Txt(f, "Prompt " + label, label, fGara, 27, PromptText, TextAnchor.MiddleLeft);
                PlaceTL(lt.rectTransform, Left, px, 66f, labelW + 20f, 40f);
                px += labelW + 34f;
            }

            // instruction line with fleuron
            var icon = Img(f, "Instruction Icon", S("Ornaments/Fleuron_Icon.png"), JournalSlate);
            PlaceTL(icon.rectTransform, Center, 222f, 173f, 46f, 46f);
            var instr = JText(f, "Instruction", "", 30, TextAnchor.MiddleLeft);
            PlaceTL(instr.rectTransform, Left, 258f, 173f, 1300f, 46f);
            page.instruction = instr;

            difficulty = withDifficulty ? BuildDifficultyContent(f, page) : null;
            slots = BuildSlotContent(f, page);

            // taped description note (bottom)
            var noteGo = Node("Description Note", f);
            PlaceTL(R(noteGo), Center, 1203f, 921f, 1148f, 178f);
            var notePanel = Panel(noteGo, new Vector2(18f, 0f), false, 0.4f, 0.25f);
            var noteImg = Img(noteGo.transform, "Note Paper", S("Paper/Note_Description.png"), Color.white);
            Stretch(noteImg.rectTransform);
            var tape = Img(noteGo.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(tape.rectTransform, Left, Center, new Vector2(30f, 6f), new Vector2(168f, 52f));
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, 87f);
            var nt = JText(noteGo.transform, "Text", "", 28, TextAnchor.UpperLeft);
            Stretch(nt.rectTransform, 80f, 60f, 22f, 20f);
            var note = noteGo.AddComponent<DescriptionNote>();
            note.text = nt;
            page.notePanel = notePanel;
            page.note = note;

            // paper confirmation note (overwrite)
            slots.confirm = BuildPaperDialog(go.transform);
            return page;
        }

        // ------------------------------------------------------------------ difficulty page
        static DifficultySelect BuildDifficultyContent(Transform f, JournalPage page)
        {
            var go = Node("Difficulty", f); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -10f), false, 0.4f, 0.25f);
            var ds = go.AddComponent<DifficultySelect>();
            ds.page = page;
            ds.content = panel;

            var listGo = Node("Rows", go.transform); Stretch(R(listGo));
            var list = listGo.AddComponent<MenuList>();
            list.introStagger = 0.05f;
            list.introSlide = 16f;
            list.wrap = true;
            foreach (var (id, label, y) in new[] { ("easy", "Лёгкая", 287f), ("normal", "Обычная", 344f), ("hard", "Сложная", 402f), ("return", "Вернуться", 518f) })
            {
                var item = MakeJournalRow(listGo.transform, id, label);
                PlaceTL(R(item), Left, 355f, y, 985f, 58f);
                list.items.Add(item);
            }
            ds.list = list;

            var check = Img(listGo.transform, "Check Mark", S("Journal/Check_Mark.png"), JournalInk);
            PlaceTL(check.rectTransform, Center, 318f, 340f, 52f, 52f);
            ds.check = check.rectTransform;
            ds.checkX = 322f;
            return ds;
        }

        static MenuItem MakeJournalRow(Transform parent, string id, string label)
        {
            var go = Node("Row – " + label, parent);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<CanvasGroup>();
            var item = go.AddComponent<MenuItem>();
            item.id = id;
            var brush = Img(go.transform, "Brush", S("Brush/Brush_Highlight.png"), new Color(1f, 1f, 1f, 0f));
            Place(brush.rectTransform, Left, Left, new Vector2(-10f, 1f), new Vector2(620f, 56f));
            brush.type = Image.Type.Filled;
            brush.fillMethod = Image.FillMethod.Horizontal;
            brush.fillOrigin = (int)Image.OriginHorizontal.Left;
            var line = Img(go.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), A_(JournalInk, 0.9f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f); line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = Center; line.rectTransform.sizeDelta = new Vector2(0f, 12f);
            line.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            var t = JText(go.transform, "Label", label, 30, TextAnchor.MiddleLeft);
            Place(t.rectTransform, Left, Left, new Vector2(9f, 1f), new Vector2(600f, 50f));
            item.label = t;
            item.brush = brush;
            item.normalColor = JournalInk;
            item.selectedColor = new Color32(14, 13, 18, 255);
            item.selectedNudge = 2f;
            return item;
        }

        // ------------------------------------------------------------------ save-file page
        static SaveSlotSelect BuildSlotContent(Transform f, JournalPage page)
        {
            var go = Node("Save Files", f); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -10f), false, 0.4f, 0.25f);
            var ss = go.AddComponent<SaveSlotSelect>();
            ss.page = page;
            ss.content = panel;

            var head = JText(go.transform, "Current Difficulty Label", "Текущая сложность:", 28, TextAnchor.MiddleLeft);
            PlaceTL(head.rectTransform, Left, 1032f, 221f, 460f, 40f);
            var val = JText(go.transform, "Current Difficulty Value", "Обычная", 28, TextAnchor.MiddleRight);
            PlaceTL(val.rectTransform, Right, 1628f, 221f, 260f, 40f);
            var hl = Img(go.transform, "Difficulty Underline", S("Lines/Ink_Wavy_Line.png"), A_(JournalInk, 0.9f));
            PlaceTL(hl.rectTransform, Left, 1030f, 243f, 600f, 10f);
            ss.difficultyValue = val;

            var listGo = Node("Files", go.transform); Stretch(R(listGo));
            var list = listGo.AddComponent<MenuList>();
            list.introStagger = 0.08f;
            list.introSlide = 20f;
            list.wrap = true;
            var views = new SaveSlotView[3];
            var stampPose = new[] { (new Vector2(-566f, 36f), 8f), (new Vector2(-531f, 12f), -18f), (new Vector2(-566f, 30f), 6f) };
            for (int i = 0; i < 3; i++)
            {
                float cy = 351f + i * 236f;
                var item = MakeSlot(listGo.transform, i, stampPose[i].Item1, stampPose[i].Item2, out views[i]);
                PlaceTL(R(item), Center, 971f, cy, 1344f, 210f);
                list.items.Add(item);
            }
            ss.list = list;
            ss.slots = views;
            return ss;
        }

        static MenuItem MakeSlot(Transform parent, int index, Vector2 stampPos, float stampRot, out SaveSlotView view)
        {
            var go = Node($"File {index + 1:00}", parent);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<CanvasGroup>();
            var item = go.AddComponent<MenuItem>();
            item.id = "slot" + (index + 1);
            view = go.AddComponent<SaveSlotView>();

            var card = Img(go.transform, "Card", S("Journal/Slot_Card.png"), Color.white);
            Stretch(card.rectTransform);
            view.card = card;

            var brush = Img(go.transform, "Brush", S("Brush/Brush_Highlight.png"), new Color(1f, 1f, 1f, 0f));
            Place(brush.rectTransform, Center, Left, new Vector2(-560f, -2f), new Vector2(1180f, 168f));
            brush.type = Image.Type.Filled;
            brush.fillMethod = Image.FillMethod.Horizontal;
            brush.fillOrigin = (int)Image.OriginHorizontal.Left;
            item.brush = brush;
            item.brushMaxAlpha = 0.78f;
            item.brushSweepTime = 0.3f;
            item.selectedNudge = 0f;

            var fil = Img(go.transform, "Filigree", S("Ornaments/Filigree_Large.png"), A_(JournalSlate, 0.22f));
            Place(fil.rectTransform, Center, Center, new Vector2(499f, 0f), new Vector2(190f, 240f));

            var tape = Img(go.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(tape.rectTransform, Center, Center, new Vector2(-619f, 58f), new Vector2(200f, 58f));
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, 30f);
            var stamp = Img(go.transform, "Number Stamp", S($"Journal/Stamp_{index + 1:00}.png"), Color.white);
            Place(stamp.rectTransform, Center, Center, stampPos, new Vector2(110f, 76f));
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, stampRot);

            var data = Node("Data", go.transform); Stretch(R(data));
            view.dataRoot = data;
            Text C(Transform p, string name, string text, int size, Vector2 pivot, float x, float y, float w)
            {
                var t = JText(p, name, text, size, pivot.x > 0.5f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                Place(t.rectTransform, Center, pivot, new Vector2(x, y), new Vector2(w, 40f));
                return t;
            }
            view.nameText = C(data.transform, "Name", "Eidolon", 30, Left, -421f, 64f, 500f);
            view.levelText = C(data.transform, "Level", "Уровень 1", 30, Right, 289f, 64f, 300f);
            string[] labels = { "Дата", "Время в игре", "Локация" };
            for (int k = 0; k < 3; k++)
            {
                C(data.transform, labels[k], labels[k], 28, Left, -371f, 20f - k * 42f, 400f);
                var v = C(data.transform, labels[k] + " Value", "—", 28, Right, 289f, 20f - k * 42f, 520f);
                if (k == 0) view.dateValue = v; else if (k == 1) view.playTimeValue = v; else view.locationValue = v;
            }
            view.noDataText = C(go.transform, "Нет данных", "Нет данных", 30, Left, -421f, 64f, 400f);

            var sealGo = Node("Recorded Seal", go.transform);
            Place(R(sealGo), Center, Center, new Vector2(420f, 10f), new Vector2(130f, 130f));
            sealGo.transform.localEulerAngles = new Vector3(0f, 0f, 12f);
            sealGo.AddComponent<CanvasGroup>();
            var seal = Img(sealGo.transform, "Seal", S("Misc/Seal_Recorded.png"), Color.white);
            Stretch(seal.rectTransform);
            view.stamp = sealGo.AddComponent<SavedStamp>();
            return item;
        }

        // ------------------------------------------------------------------ paper dialog (journal confirmations)
        static DialogBox BuildPaperDialog(Transform root)
        {
            var go = Node("Journal Dialog", root); Stretch(R(go));
            var panel = Panel(go, new Vector2(0f, -16f), false, 0.4f, 0.25f);
            var box = go.AddComponent<DialogBox>();
            box.panel = panel;
            var shade = Img(go.transform, "Shade", S("Misc/White.png"), new Color(0.05f, 0.05f, 0.06f, 0.35f), true);
            Stretch(shade.rectTransform);

            var sheet = Img(go.transform, "Paper Note", S("Paper/Sheet_Dialog.png"), Color.white, true);
            Place(sheet.rectTransform, Center, Center, new Vector2(0f, 10f), new Vector2(856f, 396f));
            box.sheet = sheet.rectTransform;
            box.sheetHeightPlain = 396f;
            box.sheetHeightDetails = 396f;
            var tape = Img(sheet.transform, "Tape", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.95f));
            Place(tape.rectTransform, TopLeft, Center, new Vector2(46f, -18f), new Vector2(180f, 54f));
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, 32f);
            var tape2 = Img(sheet.transform, "Tape (right)", S("Paper/Tape.png"), new Color(1f, 1f, 1f, 0.9f));
            Place(tape2.rectTransform, TopRight, Center, new Vector2(-50f, -16f), new Vector2(160f, 50f));
            tape2.rectTransform.localEulerAngles = new Vector3(0f, 0f, -28f);
            var icon = Img(sheet.transform, "Fleuron", S("Ornaments/Fleuron_Icon.png"), A_(JournalSlate, 0.9f));
            Place(icon.rectTransform, Top, Center, new Vector2(0f, -64f), new Vector2(44f, 44f));
            var msg = JText(sheet.transform, "Message", "", 32, TextAnchor.UpperCenter);
            msg.lineSpacing = 1.1f;
            Place(msg.rectTransform, Top, Top, new Vector2(0f, -98f), new Vector2(760f, 120f));
            box.message = msg;

            var optGo = Node("Options", sheet.transform);
            Place(R(optGo), Bottom, Center, new Vector2(0f, 82f), new Vector2(760f, 70f));
            var list = optGo.AddComponent<MenuList>();
            list.horizontal = true;
            list.introStagger = 0.06f;
            list.introSlide = 0f;
            for (int i = 0; i < 3; i++)
            {
                var go2 = Node("Option " + (i + 1), optGo.transform);
                var hit = go2.AddComponent<Image>(); hit.color = new Color(0f, 0f, 0f, 0f);
                go2.AddComponent<CanvasGroup>();
                var item = go2.AddComponent<MenuItem>();
                item.id = "option" + (i + 1);
                var brush = Img(go2.transform, "Brush", S("Brush/Brush_Highlight.png"), new Color(1f, 1f, 1f, 0f));
                Place(brush.rectTransform, Center, Center, new Vector2(0f, 2f), new Vector2(250f, 62f));
                brush.type = Image.Type.Filled; brush.fillMethod = Image.FillMethod.Horizontal; brush.fillOrigin = (int)Image.OriginHorizontal.Left;
                var t = JText(go2.transform, "Label", "Да", 34, TextAnchor.MiddleCenter);
                Place(t.rectTransform, Center, Center, new Vector2(0f, 3f), new Vector2(200f, 56f));
                item.label = t; item.brush = brush;
                item.normalColor = JournalInk; item.selectedColor = new Color32(14, 13, 18, 255); item.selectedNudge = 0f;
                Place(R(item), Center, Center, new Vector2((i - 1) * 230f, 0f), new Vector2(210f, 64f));
                list.items.Add(item);
            }
            box.options = list;
            return box;
        }
    }
}
