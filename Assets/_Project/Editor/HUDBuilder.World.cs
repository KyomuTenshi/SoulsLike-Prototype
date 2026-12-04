using UnityEngine;
using UnityEngine.UI;

namespace SG
{
    // Элементы HUD для новых механик: уровень/опыт/деньги, полоска босса, вспышка точного уклонения,
    // надпись точки доступа. Тот же стиль: бумага, чернила, кисть, шрифты меню EIDOLON.
    public static partial class HUDBuilder
    {

        // Тонкая полоска на основе Slider: подложка, заливка кистью, чернильная линия снизу
        static Slider BuildBar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color fillColor, float trackAlpha)
        {
            GameObject sliderObject = Node(name, parent);
            Place(R(sliderObject), anchor, pivot, position, size);

            Image track = Img(sliderObject.transform, "Background", S("Misc/White.png"), WithAlpha(Ivory, trackAlpha));
            Stretch(track.rectTransform);

            GameObject fillArea = Node("Fill Area", sliderObject.transform);
            Stretch(R(fillArea));
            Image fill = Img(fillArea.transform, "Fill", S("Brush/Brush_Highlight.png"), fillColor);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(0f, -3f);
            fill.rectTransform.offsetMax = new Vector2(0f, 3f);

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

        // Полоса в стиле Drakengard 3 UI: серебряная рамка (9-slice) с тёмным дном и текстурная заливка нужного цвета.
        // borderScale уменьшает толщину рамки для тонких полос, inset — отступ заливки от края рамки.
        static Slider BuildFramedBar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            Color fillColor, float borderScale, float inset)
        {
            GameObject sliderObject = Node(name, parent);
            Place(R(sliderObject), anchor, pivot, position, size);

            Image frame = Img(sliderObject.transform, "Frame (Game/HUD_Bar_Frame)", G("HUD_Bar_Frame"), Color.white);
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.1f, borderScale);
            Stretch(frame.rectTransform);

            GameObject fillArea = Node("Fill Area", sliderObject.transform);
            Stretch(R(fillArea), inset, inset, inset, inset);
            Image fill = Img(fillArea.transform, "Fill (Game/HUD_Bar_Fill)", G("HUD_Bar_Fill"), fillColor);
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

        #region Progress
        // Уровень рядом с именем, тонкая полоска опыта под здоровьем, деньги под лентой; «LEVEL UP» вверху по центру
        static void BuildProgress(Transform root, AudioSource uiAudio)
        {
            Transform vitality = root.Find("Vitality");
            Transform parent = vitality != null ? vitality : root;

            PlayerProgressUI progress = parent.gameObject.AddComponent<PlayerProgressUI>();
            progress.audioSource = uiAudio;
            progress.levelUpSound = A("SFX/UI_Stamp.wav");

            // «Lv. N» сидит на полоске здоровья от края портрета, под ней вплотную — фиолетовая полоска опыта
            progress.levelText = Txt(parent, "Level", "Ур. 1", fCinzelSB, 24, PromptText, TextAnchor.LowerLeft, true);
            Place(progress.levelText.rectTransform, TopLeft, new Vector2(0f, 0f), new Vector2(209f, -104f), new Vector2(200f, 30f));

            // Опыт: тонкая фиолетовая полоса сразу под здоровьем, рамка вдвое тоньше
            progress.experienceBar = BuildFramedBar(parent, "Experience Bar", TopLeft, Left, new Vector2(199f, -128f), new Vector2(330f, 10f),
                new Color32(170, 112, 226, 255), 0.5f, 3f);

            // Портрет поверх полос (как в сцене): переносим его в конец, чтобы рисовался последним
            Transform portrait = parent.Find("Portrait (Game/Portrait_Player)");
            if (portrait != null)
                portrait.SetAsLastSibling();

            // Деньги — не в HUD, а на странице меню Esc (BuildInventory)

            // Ниже компаса заданий (как настроено вручную в сцене)
            GameObject flash = Node("Level Up", root);
            Place(R(flash), Top, Top, new Vector2(0f, -150f), new Vector2(520f, 90f));
            progress.levelUpFlash = flash.AddComponent<CanvasGroup>();
            progress.levelUpFlash.alpha = 0;
            progress.levelUpFlash.blocksRaycasts = false;

            Image paper = Img(flash.transform, "Paper", S("Paper/Note_Description.png"), new Color(1f, 1f, 1f, 0.95f));
            Stretch(paper.rectTransform);
            Image tape = Img(flash.transform, "Tape", S("Paper/Tape.png"), Color.white);
            Place(tape.rectTransform, Top, Center, new Vector2(0f, -4f), new Vector2(120f, 30f));
            Text label = Txt(flash.transform, "Text", Spaced("НОВЫЙ УРОВЕНЬ"), fCinzelSB, 30, Ink, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
        }
        #endregion

        #region Boss Health Bar
        // Внизу по центру (стиль Drakengard 3 UI): имя босса вразрядку над длинной тонкой полосой в серебряной рамке,
        // тёмно-красная заливка со светлой засечкой на краю, шипастые наконечники с обеих сторон.
        // UIBossHealthBar берёт первый Text и Slider; наконечники — дети полосы, поэтому прячутся вместе с ней.
        static void BuildBossHealthBar(Transform root)
        {
            GameObject group = Node("Boss Health Bar", root);
            Place(R(group), Bottom, Bottom, new Vector2(0f, 60f), new Vector2(1000f, 80f));

            Text bossName = Txt(group.transform, "Boss Name", "", fCinzelSB, 28, PromptText, TextAnchor.LowerCenter, true);
            Place(bossName.rectTransform, Top, Top, new Vector2(0f, 0f), new Vector2(1000f, 40f));

            Slider slider = BuildFramedBar(group.transform, "Health Bar", Bottom, Bottom, new Vector2(0f, 10f), new Vector2(980f, 20f),
                new Color32(150, 22, 28, 255), 1f, 5f);
            slider.value = 100;

            // Светлая засечка на краю заливки: показывает, где кончается здоровье
            Image notch = Img(slider.fillRect, "Notch (Game/HUD_Bar_Notch)", G("HUD_Bar_Notch"), Color.white);
            notch.rectTransform.anchorMin = new Vector2(1f, 0f);
            notch.rectTransform.anchorMax = new Vector2(1f, 1f);
            notch.rectTransform.pivot = Center;
            notch.rectTransform.sizeDelta = new Vector2(6f, 0f);
            notch.rectTransform.anchoredPosition = Vector2.zero;

            // Шипастые наконечники: правый как есть, левый — зеркально
            Image capRight = Img(slider.transform, "Cap Right (Game/HUD_Boss_Cap)", G("HUD_Boss_Cap"), Color.white);
            Place(capRight.rectTransform, Right, new Vector2(0f, 0.5f), new Vector2(-8f, 0f), new Vector2(58f, 42f));
            Image capLeft = Img(slider.transform, "Cap Left (Game/HUD_Boss_Cap)", G("HUD_Boss_Cap"), Color.white);
            Place(capLeft.rectTransform, Left, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(58f, 42f));
            capLeft.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            group.AddComponent<UIBossHealthBar>();
        }
        #endregion

        #region Perfect Dodge
        // Светлая вуаль на весь экран и надпись, пока идёт замедление
        static void BuildPerfectDodgeFlash(Transform root, AudioSource uiAudio)
        {
            GameObject group = Node("Perfect Dodge", root);
            Stretch(R(group));
            CanvasGroup canvasGroup = group.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            Image veil = Img(group.transform, "Veil", S("Misc/White.png"), WithAlpha(Ivory, 0.12f));
            veil.raycastTarget = false;
            Stretch(veil.rectTransform);

            Image lace = Img(group.transform, "Lace", S("Ornaments/Lace_Band.png"), WithAlpha(Ivory, 0.8f));
            Place(lace.rectTransform, Center, Center, new Vector2(0f, 150f), new Vector2(420f, 26f));

            Text label = Txt(group.transform, "Text", Spaced("ИДЕАЛЬНОЕ УКЛОНЕНИЕ"), fCinzelSB, 34, PromptText, TextAnchor.MiddleCenter, true);
            Place(label.rectTransform, Center, Center, new Vector2(0f, 190f), new Vector2(700f, 50f));

            PerfectDodgeUI dodge = group.AddComponent<PerfectDodgeUI>();
            dodge.group = canvasGroup;
            dodge.label = label;
            dodge.audioSource = uiAudio;
            dodge.sound = A("SFX/UI_Transition.wav");
        }
        #endregion

        #region Access Point
        // Надпись ACCESS POINT ACTIVATED / DATA SAVED — листок бумаги со скотчем по центру экрана
        static void BuildAccessPointPopUp(Transform root, AudioSource uiAudio)
        {
            GameObject popUp = Node("Access Point Pop Up", root);
            Place(R(popUp), Center, Center, new Vector2(0f, 120f), new Vector2(640f, 110f));
            CanvasGroup canvasGroup = popUp.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0;
            canvasGroup.blocksRaycasts = false;

            Image paper = Img(popUp.transform, "Paper", S("Paper/Sheet_Dialog.png"), Color.white);
            Stretch(paper.rectTransform);
            Image tape = Img(popUp.transform, "Tape", S("Paper/Tape.png"), Color.white);
            Place(tape.rectTransform, Top, Center, new Vector2(0f, -4f), new Vector2(130f, 32f));
            Image seal = Img(popUp.transform, "Seal", S("Misc/Seal_Recorded.png"), new Color(1f, 1f, 1f, 0.9f));
            seal.preserveAspect = true;
            Place(seal.rectTransform, Right, Center, new Vector2(-50f, -6f), new Vector2(80f, 80f));

            BonfireLitPopUpUI bonfirePopUp = popUp.AddComponent<BonfireLitPopUpUI>();
            bonfirePopUp.messageText = Txt(popUp.transform, "Text", "ТОЧКА ДОСТУПА АКТИВИРОВАНА", fCinzelSB, 30, Ink, TextAnchor.MiddleCenter);
            Stretch(bonfirePopUp.messageText.rectTransform, 20f, 90f, 0f, 0f);

            popUp.SetActive(false);
        }
        #endregion
    }
}
