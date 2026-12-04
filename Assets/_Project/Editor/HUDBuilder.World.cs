using UnityEngine;
using UnityEngine.UI;

namespace SG
{
    // Элементы HUD для новых механик: уровень/опыт/деньги, яд, полоска босса, вспышка точного уклонения,
    // надпись точки доступа. Тот же стиль: бумага, чернила, кисть, шрифты меню EIDOLON.
    public static partial class HUDBuilder
    {
        static readonly Color PoisonGreen = new Color32(112, 138, 74, 255);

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
            progress.levelText = Txt(parent, "Level", "Lv. 1", fCinzelSB, 24, PromptText, TextAnchor.LowerLeft, true);
            Place(progress.levelText.rectTransform, TopLeft, new Vector2(0f, 0f), new Vector2(212f, -94f), new Vector2(200f, 30f));

            progress.experienceBar = BuildStatusBar(parent, "Experience Bar", new Vector2(202f, -118f), new Vector2(330f, 10f), new Color32(170, 112, 226, 255));

            // Деньги — справа над полоской, на одной линии с уровнем
            progress.goldText = Txt(parent, "Gold", "0 G", fGaraB, 20, PromptText, TextAnchor.LowerRight, true);
            Place(progress.goldText.rectTransform, TopLeft, new Vector2(1f, 0f), new Vector2(598f, -94f), new Vector2(200f, 30f));

            GameObject flash = Node("Level Up", root);
            Place(R(flash), Top, Top, new Vector2(0f, -40f), new Vector2(520f, 90f));
            progress.levelUpFlash = flash.AddComponent<CanvasGroup>();
            progress.levelUpFlash.alpha = 0;
            progress.levelUpFlash.blocksRaycasts = false;

            Image paper = Img(flash.transform, "Paper", S("Paper/Note_Description.png"), new Color(1f, 1f, 1f, 0.95f));
            Stretch(paper.rectTransform);
            Image tape = Img(flash.transform, "Tape", S("Paper/Tape.png"), Color.white);
            Place(tape.rectTransform, Top, Center, new Vector2(0f, -4f), new Vector2(120f, 30f));
            Text label = Txt(flash.transform, "Text", Spaced("LEVEL UP"), fCinzelSB, 30, Ink, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
        }
        #endregion

        #region Poison
        // Под здоровьем: накопление яда (светлая) и сам яд (зелёная). Скрыты, пока яда нет
        static void BuildPoisonBars(Transform root)
        {
            // Под полоской опыта, в блоке здоровья: сначала копится яд (бледная), потом действует (зелёная).
            // Одновременно видна только одна; обе скрыты, пока яда нет (показывает PlayerEffectsManager).
            Transform vitality = root.Find("Vitality");
            Transform parent = vitality != null ? vitality : root;

            Slider buildUp = BuildStatusBar(parent, "Poison Build Up Bar", new Vector2(202f, -132f), new Vector2(260f, 8f), WithAlpha(PoisonGreen, 0.55f));
            buildUp.gameObject.AddComponent<PoisonBuildUpBar>();
            buildUp.gameObject.SetActive(false);

            Slider amount = BuildStatusBar(parent, "Poison Amount Bar", new Vector2(202f, -132f), new Vector2(260f, 8f), PoisonGreen);
            amount.gameObject.AddComponent<PoisonAmountBar>();
            amount.gameObject.SetActive(false);
        }
        #endregion

        #region Boss Health Bar
        // Внизу по центру: имя босса над длинной полоской (UIBossHealthBar берёт первый Text и Slider)
        static void BuildBossHealthBar(Transform root)
        {
            GameObject group = Node("Boss Health Bar", root);
            Place(R(group), Bottom, Bottom, new Vector2(0f, 70f), new Vector2(1000f, 80f));

            Text bossName = Txt(group.transform, "Boss Name", "", fCinzelSB, 26, PromptText, TextAnchor.MiddleLeft, true);
            Place(bossName.rectTransform, Top, Top, new Vector2(0f, 0f), new Vector2(1000f, 34f));

            Slider slider = BuildBar(group.transform, "Health Bar", Bottom, Bottom, new Vector2(0f, 20f), new Vector2(1000f, 12f), BloodRed, 0.22f);
            slider.value = 100;

            Image line = Img(slider.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), WithAlpha(Ivory, 0.7f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = Top;
            line.rectTransform.sizeDelta = new Vector2(0f, 8f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -3f);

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

            Text label = Txt(group.transform, "Text", Spaced("PERFECT DODGE"), fCinzelSB, 34, PromptText, TextAnchor.MiddleCenter, true);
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
            bonfirePopUp.messageText = Txt(popUp.transform, "Text", "ACCESS POINT ACTIVATED", fCinzelSB, 30, Ink, TextAnchor.MiddleCenter);
            Stretch(bonfirePopUp.messageText.rectTransform, 20f, 90f, 0f, 0f);

            popUp.SetActive(false);
        }
        #endregion
    }
}
