#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace SG {
    // Серафима: окно её мыслей вслух (в духе Drakengard 3 UI).
    // Слева небольшой бюст без рамки, справа от него тёмная плашка, растворяющаяся вправо, с именем вразрядку,
    // под именем тонкая серебряная линия, ниже — реплика. Говорит только Серафима.
    // Окно ничего не ждёт от игрока: строка печатается, висит autoAdvanceDelay + время на чтение и исчезает сама.
    // Ввод не перехватывается — можно спокойно бегать и драться, а реплику просто читать глазами.
    // Окно лежит в сцене обычным объектом (Seraphima Systems → Seraphima Dialogue Canvas → Dialogue), его создаёт
    // Setup In Test Location; оба раннера (сюжет и бой) показывают реплики в одном и том же окне.
    // Окно можно двигать и править руками — правки сохраняются со сценой. Не переименовывайте его части:
    // код находит их по именам (Name Tag, Portrait Bust, Portrait Frame, Name, Name Line, Text, Continue).
    // Если ссылки на окно нет, оно строится само при запуске.
    public class SeraphimaDialoguePresenter : DialoguePresenterBase
    {
        [System.Serializable]
        public class CharacterPortrait
        {
            public string characterName = "";
            public Sprite? portrait;
            public Color accent = Color.white;
        }

        [Header("Время")]
        [Tooltip("Сколько строка висит после того, как допечаталась, с")]
        public float autoAdvanceDelay = 1.6f;
        [Tooltip("Добавочное время на чтение: секунд на каждую букву реплики")]
        public float readSecondsPerLetter = 0.035f;
        [Tooltip("Букв в секунду (0 — сразу весь текст)")]
        public float lettersPerSecond = 45f;

        [Header("Вид")]
        public Font? nameFont;
        public Font? textFont;
        public int nameSize = 22;
        public int textSize = 25;
        [Tooltip("Левый верхний угол окна: от левого края и от центра экрана по вертикали")]
        public Vector2 position = new Vector2(60f, 150f);
        [Tooltip("Плашка под именем (Art/UI/Game/HUD_Name_Tag). Пусто — простой градиент")]
        public Sprite? nameTagSprite;
        [Tooltip("Линия под именем (Art/UI/Game/HUD_Name_Line). Пусто — простой градиент")]
        public Sprite? nameLineSprite;
        public int sortingOrder = 60;
        public Color textColor = new Color(0.92f, 0.90f, 0.86f);
        public Color bandColor = new Color(0.02f, 0.02f, 0.03f, 0.82f);

        [Tooltip("Окно в сцене (объект Dialogue). Пусто — окно построится при запуске")]
        public RectTransform? window;

        [Header("Портреты (по имени из .yarn)")]
        public List<CharacterPortrait> portraits = new List<CharacterPortrait>
        {
            new CharacterPortrait { characterName = "Серафима", accent = new Color(0.95f, 0.86f, 0.58f) },
        };

        // Раскладка как у блока Эйдена в HUD, только меньше: крупный бюст слева поверх плашки,
        // имя вразрядку на месте «Ур.», под ним серебряная линия (на месте полосы здоровья), ниже — реплика.
        // Под именем и текстом — тёмная растворяющаяся плашка, чтобы текст читался на любом фоне.
        const float WindowWidth = 620f;
        const float WindowHeight = 160f;
        const float BustSize = 160f;
        const float PortraitSize = 120f;   // запасной квадрат с буквой, если рисунка нет
        const float TextLeft = 140f;
        const float TagTop = -44f;        // верх плашки
        const float BodyTop = -90f;       // верх текста реплики
        const float TagBottomPadding = 16f;

        RectTransform root = null!;
        CanvasGroup group = null!;
        Image portraitImage = null!, portraitFrame = null!, portraitBack = null!, accentDiamond = null!;
        Text portraitInitial = null!, nameText = null!, bodyText = null!, continueMarker = null!;
        Image nameLine = null!, bustImage = null!;
        RectTransform tagRect = null!;
        Canvas canvas = null!;
        static Sprite? gradientSprite;

        float targetAlpha;
        float slide;
        Vector2 basePosition;
        float tagTop = TagTop, bodyTop = BodyTop;

        // Окно общее у двух раннеров: анимацией появления управляет тот, кто показывал реплику последним
        static SeraphimaDialoguePresenter? owner;

        // ---------- Построение UI ----------

        void Awake()
        {
            EnsureFonts();
            if (window == null || !Bind(window))
                Bind(BuildWindow(transform));
            group.alpha = 0f;
            root.gameObject.SetActive(false);
        }

        void EnsureFonts()
        {
            if (textFont == null)
                textFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (nameFont == null)
                nameFont = textFont;
        }

        // Находит части окна по именам; запоминает положение окна и отступы плашки, как их настроили в сцене
        bool Bind(RectTransform w)
        {
            T? Get<T>(Transform from, string path) where T : Component
            {
                Transform t = from.Find(path);
                return t != null ? t.GetComponent<T>() : null;
            }

            Image? tag = Get<Image>(w, "Name Tag");
            Image? bust = Get<Image>(w, "Portrait Bust");
            Image? frame = Get<Image>(w, "Portrait Frame");
            Text? nameT = Get<Text>(w, "Name");
            Image? line = Get<Image>(w, "Name Line");
            Text? body = Get<Text>(w, "Text");
            Text? cont = Get<Text>(w, "Continue");
            if (tag == null || bust == null || frame == null || nameT == null || line == null || body == null || cont == null)
            {
                Debug.LogWarning("[Seraphima] В окне диалога не хватает частей (их переименовали?) — строю окно заново.", w);
                return false;
            }

            root = w;
            CanvasGroup? cg = w.GetComponent<CanvasGroup>();
            group = cg != null ? cg : w.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            canvas = w.GetComponentInParent<Canvas>(true);
            tagRect = tag.rectTransform;
            bustImage = bust;
            portraitFrame = frame;
            portraitBack = Get<Image>(frame.transform, "Portrait Back")!;
            portraitInitial = Get<Text>(frame.transform, "Portrait Back/Initial")!;
            portraitImage = Get<Image>(frame.transform, "Portrait Back/Portrait")!;
            accentDiamond = Get<Image>(frame.transform, "Accent")!;
            nameText = nameT;
            nameLine = line;
            bodyText = body;
            continueMarker = cont;

            basePosition = w.anchoredPosition;
            tagTop = tagRect.anchoredPosition.y;
            bodyTop = bodyText.rectTransform.anchoredPosition.y;
            return true;
        }

        // Строит окно под parent (холст + Dialogue). Вызывается из Setup In Test Location (в редакторе) или при запуске.
        public RectTransform BuildWindow(Transform parent)
        {
            EnsureFonts();
            GameObject canvasGo = new GameObject("Seraphima Dialogue Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            root = NewRect("Dialogue", canvasGo.transform);
            root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0f, 1f);
            root.sizeDelta = new Vector2(WindowWidth, WindowHeight);
            root.anchoredPosition = position;
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Плашка под именем: тёмная, растворяется вправо; левый край уходит под бюст
            Image tag = NewImage("Name Tag", root, nameTagSprite != null ? nameTagSprite : GradientSprite(),
                nameTagSprite != null ? Color.white : bandColor);
            tagRect = tag.rectTransform;
            // Плашка шире текста: её правый край растворяется, а текст должен целиком лежать на тёмном
            Place(tagRect, new Vector2(96f, TagTop), new Vector2(720f, 104f));

            // Бюст без рамки
            bustImage = NewImage("Portrait Bust", root, null, Color.white);
            bustImage.preserveAspect = true;
            Place(bustImage.rectTransform, Vector2.zero, new Vector2(BustSize, BustSize));
            bustImage.enabled = false;

            // Запасной вариант без рисунка: квадрат с первой буквой имени
            portraitFrame = NewImage("Portrait Frame", root, null, Color.white);
            Place(portraitFrame.rectTransform, new Vector2(10f, -30f), new Vector2(PortraitSize, PortraitSize));
            portraitBack = NewImage("Portrait Back", portraitFrame.rectTransform, null, new Color(0.07f, 0.06f, 0.07f, 1f));
            Stretch(portraitBack.rectTransform, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            portraitInitial = NewText("Initial", portraitBack.rectTransform, nameFont!, 56, Color.white, TextAnchor.MiddleCenter);
            Stretch(portraitInitial.rectTransform, Vector2.zero, Vector2.zero);
            portraitImage = NewImage("Portrait", portraitBack.rectTransform, null, Color.white);
            portraitImage.preserveAspect = true;
            Stretch(portraitImage.rectTransform, Vector2.zero, Vector2.zero);
            accentDiamond = NewImage("Accent", portraitFrame.rectTransform, null, Color.white);
            accentDiamond.rectTransform.anchorMin = accentDiamond.rectTransform.anchorMax = new Vector2(0f, 0f);
            accentDiamond.rectTransform.sizeDelta = new Vector2(16f, 16f);
            accentDiamond.rectTransform.anchoredPosition = new Vector2(2f, 2f);
            accentDiamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            portraitFrame.gameObject.SetActive(false);

            // Имя вразрядку на плашке
            nameText = NewText("Name", root, nameFont!, nameSize, Color.white, TextAnchor.MiddleLeft);
            Place(nameText.rectTransform, new Vector2(TextLeft, -48f), new Vector2(WindowWidth - TextLeft, 32f));

            // Тонкая серебряная линия под именем
            nameLine = NewImage("Name Line", root, nameLineSprite != null ? nameLineSprite : GradientSprite(), Color.white);
            Place(nameLine.rectTransform, new Vector2(TextLeft - 10f, -82f), new Vector2(330f, 3f));

            // Реплика под линией
            bodyText = NewText("Text", root, textFont!, textSize, textColor, TextAnchor.UpperLeft);
            Place(bodyText.rectTransform, new Vector2(TextLeft, BodyTop), new Vector2(WindowWidth - TextLeft - 30f, 70f));
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            continueMarker = NewText("Continue", root, textFont!, 18, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter);
            continueMarker.text = "▼";
            Place(continueMarker.rectTransform, new Vector2(WindowWidth - 40f, -130f), new Vector2(24f, 24f));
            continueMarker.enabled = false;

            // Бюст поверх плашки и текста, как портрет Эйдена поверх полос
            bustImage.transform.SetAsLastSibling();
            portraitFrame.transform.SetAsLastSibling();

            // Пример реплики, чтобы окно было видно и его удобно было двигать в редакторе.
            // При запуске окно прячется и заполняется настоящими репликами.
            SetSpeaker(portraits.Count > 0 ? portraits[0].characterName : "");
            bodyText.text = "Молчишь? Ладно, буду говорить за двоих. У меня получается.";
            FitToText(bodyText.text);
            return root;
        }

        // Плашка по высоте реплики: 1, 2 или 3 строки — текст всегда целиком на плашке
        void FitToText(string text)
        {
            float width = bodyText.rectTransform.rect.width;
            TextGenerationSettings settings = bodyText.GetGenerationSettings(new Vector2(width, 0f));
            float height = bodyText.cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / bodyText.pixelsPerUnit;
            height = Mathf.Max(height, textSize * 1.2f);

            bodyText.rectTransform.sizeDelta = new Vector2(bodyText.rectTransform.sizeDelta.x, height);
            float tagHeight = (tagTop - bodyTop) + height + TagBottomPadding;
            tagRect.sizeDelta = new Vector2(tagRect.sizeDelta.x, tagHeight);
        }

        // Элемент от левого верхнего угла окна
        static void Place(RectTransform rt, Vector2 topLeft, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeft;
            rt.sizeDelta = size;
        }

        // ---------- Yarn ----------

        // Окно на экране всегда одно: сюжетные и боевые реплики идут разными раннерами,
        // но показываются строго по очереди — следующая ждёт, пока предыдущая исчезнет.
        static SeraphimaDialoguePresenter speaking;

        [Tooltip("Пауза между строками, с: одна исчезла — через это время появляется следующая")]
        public float pauseBetweenLines = 0.35f;

        public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

        public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            // Ждём, пока другое окно договорит и погаснет
            while (speaking != null && speaking != this)
            {
                if (token.NextContentToken.IsCancellationRequested)
                    return;
                await YarnTask.Yield();
            }
            speaking = this;

            try
            {
                string text = line.TextWithoutCharacterName.Text;
                SetSpeaker(line.CharacterName);
                FitToText(text);
                bodyText.text = "";
                continueMarker.enabled = false;
                Show();

                // Печать по буквам (игра идёт дальше; нажатия не нужны и не перехватываются)
                if (lettersPerSecond > 0f)
                {
                    float shown = 0f;
                    while (shown < text.Length)
                    {
                        if (token.NextContentToken.IsCancellationRequested)
                            return;
                        if (token.HurryUpToken.IsCancellationRequested)
                            break;
                        shown += lettersPerSecond * Time.unscaledDeltaTime;
                        bodyText.text = text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(shown)));
                        await YarnTask.Yield();
                    }
                }
                bodyText.text = text;

                // Висит, пока можно прочитать
                float until = Time.unscaledTime + autoAdvanceDelay + text.Length * readSecondsPerLetter;
                while (Time.unscaledTime < until && !token.NextContentToken.IsCancellationRequested)
                    await YarnTask.Yield();

                // Исчезает полностью, и только потом — следующая строка
                Hide();
                while (group.alpha > 0f)
                    await YarnTask.Yield();
                float pauseUntil = Time.unscaledTime + pauseBetweenLines;
                while (Time.unscaledTime < pauseUntil)
                    await YarnTask.Yield();
            }
            finally
            {
                if (speaking == this)
                    speaking = null;
                if (token.NextContentToken.IsCancellationRequested)
                    Hide();
            }
        }

        // Выбора ответов нет: если в .yarn всё же встретятся варианты, берётся первый доступный.
        public override YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            foreach (DialogueOption option in dialogueOptions)
                if (option.IsAvailable)
                    return YarnTask.FromResult<DialogueOption?>(option);
            return YarnTask.FromResult<DialogueOption?>(null);
        }
        // ---------- Показ ----------

        void Update()
        {
            if (group == null || (owner != null && owner != this))
                return;

            // Пока игра на паузе (меню, журнал), мысли не видны — они не лезут поверх меню
            canvas.enabled = Time.timeScale > 0f;

            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime * 6f);
            slide = Mathf.MoveTowards(slide, targetAlpha > 0f ? 0f : -40f, Time.unscaledDeltaTime * 260f);
            root.anchoredPosition = basePosition + new Vector2(slide, 0f);

            if (targetAlpha <= 0f && group.alpha <= 0f && root.gameObject.activeSelf)
                root.gameObject.SetActive(false);

            if (continueMarker.enabled)
                continueMarker.color = new Color(1f, 1f, 1f, 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
        }

        void Show()
        {
            owner = this;
            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
                slide = -40f;
            }
            targetAlpha = 1f;
        }

        void Hide()
        {
            targetAlpha = 0f;
            continueMarker.enabled = false;
        }

        void SetSpeaker(string? characterName)
        {
            string name = characterName ?? "";
            nameText.text = string.Join(" ", name.ToUpperInvariant().ToCharArray());

            CharacterPortrait? entry = portraits.Find(p => p.characterName == name);
            Color accent = entry != null ? entry.accent : Color.white;

            bool hasName = name.Length > 0;
            bool hasPortrait = entry != null && entry.portrait != null;

            // Есть рисунок — бюст без рамки; нет — запасной вариант: квадрат с первой буквой имени
            bustImage.enabled = hasPortrait;
            bustImage.sprite = hasPortrait ? entry!.portrait : null;
            portraitFrame.gameObject.SetActive(hasName && !hasPortrait);
            nameLine.gameObject.SetActive(hasName);

            portraitFrame.color = new Color(accent.r, accent.g, accent.b, 0.9f);
            nameLine.color = nameLineSprite != null ? Color.white : new Color(accent.r, accent.g, accent.b, 0.85f);
            accentDiamond.color = accent;

            portraitImage.enabled = false;
            portraitInitial.enabled = !hasPortrait && hasName;
            portraitInitial.text = hasName ? name.Substring(0, 1).ToUpperInvariant() : "";
            portraitInitial.color = accent;
        }

        // ---------- Помощники ----------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Sprite? sprite, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = NewRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.supportRichText = false;
            Shadow shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        // Горизонтальный градиент: непрозрачный слева, прозрачный справа
        static Sprite GradientSprite()
        {
            if (gradientSprite != null)
                return gradientSprite;

            const int width = 256;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Seraphima Dialogue Gradient"
            };
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                float a = t < 0.35f ? 1f : Mathf.Pow(1f - (t - 0.35f) / 0.65f, 1.6f);
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            gradientSprite = Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
            return gradientSprite;
        }
    }
}
