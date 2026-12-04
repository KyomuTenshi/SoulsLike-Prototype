#nullable enable
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

namespace SG {
    // Окно разговора с NPC (в отличие от мыслей Серафимы — ждёт игрока):
    //  - текст печатается; клавиша взаимодействия (E) / Пробел / Enter / A на геймпаде — допечатать, потом дальше;
    //  - варианты ответа — столбиком справа над окном: W/S, стрелки, крестовина, стик; подтверждение той же клавишей;
    //  - имя говорящего на плашке в стиле HUD (имя из строки Yarn «Гарет: …»).
    // Окно строится само при запуске; шрифты и спрайты плашки задаёт NPCSetupBuilder.
    public class NPCDialoguePresenter : DialoguePresenterBase
    {
        public Font? nameFont;
        public Font? textFont;
        public Sprite? nameTagSprite;
        public Sprite? nameLineSprite;
        public int sortingOrder = 70;
        public float charsPerSecond = 48f;
        public Color textColor = new Color(0.93f, 0.91f, 0.86f);
        public Color optionColor = new Color(0.82f, 0.8f, 0.76f);
        public Color selectedColor = new Color(0.98f, 0.82f, 0.45f);

        Canvas canvas = null!;
        CanvasGroup group = null!;
        Text nameText = null!, bodyText = null!, marker = null!;
        RectTransform optionsRoot = null!;
        readonly List<(Image back, Text text)> rows = new List<(Image, Text)>();
        float lineStarted;

        void Awake()
        {
            Build();
            SetVisible(false);
        }

        // ------------------------------------------------------------ Yarn
        public override YarnTask OnDialogueStartedAsync(CancellationToken token) { SetVisible(true); return YarnTask.CompletedTask; }
        public override YarnTask OnDialogueCompleteAsync(CancellationToken token) { SetVisible(false); return YarnTask.CompletedTask; }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            SetVisible(true);
            ShowOptions(null, 0);
            pendingSubmit = false;
            pendingMove = 0;
            string text = line.TextWithoutCharacterName.Text;
            SetName(line.CharacterName);
            marker.enabled = false;
            lineStarted = Time.unscaledTime;

            float shown = 0f;
            while (shown < text.Length && !token.IsNextContentRequested)
            {
                if (Advance()) break;
                if (Time.timeScale > 0f) shown += Time.unscaledDeltaTime * charsPerSecond;
                bodyText.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));
                await YarnTask.Yield();
            }
            bodyText.text = text;
            marker.enabled = true;
            await YarnTask.Yield();
            lineStarted = Time.unscaledTime;

            while (!token.IsNextContentRequested && !Advance())
            {
                marker.color = new Color(1f, 1f, 1f, 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
                await YarnTask.Yield();
            }
            marker.enabled = false;
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            var available = new List<DialogueOption>();
            foreach (DialogueOption o in dialogueOptions)
                if (o.IsAvailable) available.Add(o);
            if (available.Count == 0)
                return null;

            int selected = 0;
            pendingMove = 0;
            ShowOptions(available, selected);
            lineStarted = Time.unscaledTime;
            await YarnTask.Yield();

            while (!token.IsNextContentRequested)
            {
                int move = NavigateDelta();
                if (move != 0)
                {
                    selected = (selected + move + available.Count) % available.Count;
                    ShowOptions(available, selected);
                }
                if (Advance())
                    break;
                await YarnTask.Yield();
            }
            ShowOptions(null, 0);
            return available[selected];
        }

        // ------------------------------------------------------------ input
        bool pendingSubmit;
        int pendingMove;

        // Для кнопок на экране и отладки: «дальше / выбрать» и перемещение по вариантам
        public void Submit() => pendingSubmit = true;
        public void Move(int delta) => pendingMove = delta;

        // Дальше / выбрать: клавиша взаимодействия (E, A на геймпаде), Пробел или Enter
        bool Advance()
        {
            if (Time.timeScale <= 0f || Time.unscaledTime - lineStarted < 0.15f)
                return false;
            if (pendingSubmit) { pendingSubmit = false; return true; }
            InputHandler? ih = InputHandlerInstance();
            if (ih != null && ih.a_Input) return true;
            Keyboard? k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                return true;
            Gamepad? g = Gamepad.current;
            return g != null && g.buttonSouth.wasPressedThisFrame;
        }

        float stickReady;
        int NavigateDelta()
        {
            if (Time.timeScale <= 0f) return 0;
            if (pendingMove != 0) { int d = pendingMove; pendingMove = 0; return d; }
            Keyboard? k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) return -1;
                if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) return 1;
            }
            Gamepad? g = Gamepad.current;
            if (g != null)
            {
                if (g.dpad.up.wasPressedThisFrame) return -1;
                if (g.dpad.down.wasPressedThisFrame) return 1;
                float y = g.leftStick.ReadValue().y;
                if (Mathf.Abs(y) < 0.3f) stickReady = 0f;
                else if (Time.unscaledTime >= stickReady && Mathf.Abs(y) > 0.6f)
                {
                    stickReady = Time.unscaledTime + 0.25f;
                    return y > 0 ? -1 : 1;
                }
            }
            return 0;
        }

        static InputHandler? cachedInput;
        static InputHandler? InputHandlerInstance()
        {
            if (cachedInput == null) cachedInput = FindAnyObjectByType<InputHandler>();
            return cachedInput;
        }

        // ------------------------------------------------------------ UI
        public void Hide() => SetVisible(false);

        void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            canvas.enabled = visible;
            if (!visible) ShowOptions(null, 0);
        }

        void SetName(string? who)
        {
            if (string.IsNullOrEmpty(who)) { nameText.text = ""; nameText.transform.parent.gameObject.SetActive(false); return; }
            nameText.transform.parent.gameObject.SetActive(true);
            nameText.text = string.Join(" ", who!.ToUpperInvariant().ToCharArray());
        }

        void ShowOptions(List<DialogueOption>? options, int selected)
        {
            int n = options?.Count ?? 0;
            while (rows.Count < n) rows.Add(NewRow(rows.Count));
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = i < n;
                rows[i].back.gameObject.SetActive(on);
                if (!on) continue;
                bool sel = i == selected;
                rows[i].text.text = (sel ? "›  " : "   ") + options![i].Line.TextWithoutCharacterName.Text;
                rows[i].text.color = sel ? selectedColor : optionColor;
                rows[i].back.color = sel ? new Color(0.18f, 0.14f, 0.08f, 0.88f) : new Color(0f, 0f, 0f, 0.72f);
                RectTransform rt = rows[i].back.rectTransform;
                rt.anchoredPosition = new Vector2(0f, (n - 1 - i) * 50f);
            }
        }

        (Image, Text) NewRow(int index)
        {
            Image back = NewImage("Option " + index, optionsRoot, null, new Color(0, 0, 0, 0.72f));
            RectTransform rt = back.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(620f, 44f);
            Text t = NewText("Text", rt, textFont!, 24, optionColor, TextAnchor.MiddleLeft);
            Stretch(t.rectTransform, new Vector2(22f, 0f), new Vector2(-16f, 0f));
            return (back, t);
        }

        void Build()
        {
            if (textFont == null) textFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (nameFont == null) nameFont = textFont;

            GameObject cgo = new GameObject("NPC Dialogue Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            group = cgo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            // Окно внизу по центру
            Image panel = NewImage("Window", cgo.transform, null, new Color(0f, 0f, 0f, 0.74f));
            RectTransform prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.sizeDelta = new Vector2(1180f, 210f);
            prt.anchoredPosition = new Vector2(0f, 44f);

            if (nameLineSprite != null)
            {
                Image line = NewImage("Top Line", prt, nameLineSprite, new Color(1f, 1f, 1f, 0.85f));
                RectTransform lrt = line.rectTransform;
                lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(1f, 1f);
                lrt.pivot = new Vector2(0.5f, 0.5f);
                lrt.sizeDelta = new Vector2(0f, 4f);
                lrt.anchoredPosition = Vector2.zero;
            }

            // Плашка с именем над левым краем окна
            Image tag = NewImage("Name Tag", prt, nameTagSprite, nameTagSprite != null ? Color.white : new Color(0.12f, 0.1f, 0.08f, 0.9f));
            RectTransform trt = tag.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 0f);
            trt.sizeDelta = new Vector2(440f, 46f);
            trt.anchoredPosition = new Vector2(18f, 2f);
            nameText = NewText("Name", trt, nameFont!, 24, Color.white, TextAnchor.MiddleLeft);
            Stretch(nameText.rectTransform, new Vector2(24f, 0f), new Vector2(-10f, 0f));

            bodyText = NewText("Text", prt, textFont!, 28, textColor, TextAnchor.UpperLeft);
            Stretch(bodyText.rectTransform, new Vector2(44f, 30f), new Vector2(-44f, -30f));
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.1f;

            marker = NewText("Continue", prt, textFont!, 22, Color.white, TextAnchor.MiddleCenter);
            RectTransform mrt = marker.rectTransform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(1f, 0f);
            mrt.sizeDelta = new Vector2(40f, 30f);
            mrt.anchoredPosition = new Vector2(-34f, 24f);
            marker.text = "»";
            marker.enabled = false;

            // Ответы — над правым краем окна
            optionsRoot = NewRect("Options", prt);
            optionsRoot.anchorMin = optionsRoot.anchorMax = new Vector2(1f, 1f);
            optionsRoot.pivot = new Vector2(1f, 0f);
            optionsRoot.sizeDelta = new Vector2(620f, 10f);
            optionsRoot.anchoredPosition = new Vector2(-18f, 58f);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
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
            t.supportRichText = true;
            return t;
        }

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
