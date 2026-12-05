using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Реплики жителей «на ходу»: короткие фразы, когда Эйден проходит мимо. Показываются сбоку экрана
    // (справа посередине) столбиком, сами гаснут. Во время разговора скрыты.
    public class VillageBarks : MonoBehaviour
    {
        public static VillageBarks Instance { get; private set; }

        public Font nameFont;
        public Font textFont;
        public int nameSize = 24;
        public int textSize = 24;
        public int maxEntries = 3;
        public int sortingOrder = 55;

        const float EntryWidth = 560f;
        const float EntryHeight = 92f;

        class Entry
        {
            public RectTransform rect;
            public CanvasGroup group;
            public float timeLeft;
            public float y;
        }

        readonly List<Entry> entries = new List<Entry>();
        RectTransform column;
        CanvasGroup columnGroup;
        static Sprite fadeSprite;

        void Awake()
        {
            Instance = this;
            if (textFont == null)
                textFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (nameFont == null)
                nameFont = textFont;

            GameObject canvasGo = new GameObject("Barks Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject columnGo = new GameObject("Barks", typeof(RectTransform));
            columnGo.transform.SetParent(canvasGo.transform, false);
            column = (RectTransform)columnGo.transform;
            column.anchorMin = column.anchorMax = new Vector2(1f, 0.5f);
            column.pivot = new Vector2(1f, 1f);
            column.anchoredPosition = new Vector2(-30f, 200f);
            column.sizeDelta = new Vector2(EntryWidth, 400f);
            columnGroup = columnGo.AddComponent<CanvasGroup>();
            columnGroup.blocksRaycasts = false;
            columnGroup.interactable = false;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Show(string speaker, string text, Color accent)
        {
            if (entries.Count >= maxEntries)
                Remove(entries[0]);

            GameObject go = new GameObject("Bark", typeof(RectTransform));
            go.transform.SetParent(column, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(EntryWidth, EntryHeight);
            CanvasGroup group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            // Тёмная подложка, растворяющаяся к центру экрана, и цветная черта у края
            Image back = NewImage("Back", rect, FadeSprite(), new Color(0f, 0f, 0f, 0.7f));
            Stretch(back.rectTransform);
            Image bar = NewImage("Accent", rect, null, accent);
            bar.rectTransform.anchorMin = new Vector2(1f, 0f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(1f, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(4f, -14f);

            Text name = NewText("Name", rect, nameFont, nameSize, accent, TextAnchor.UpperRight, FontStyle.Normal);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(1f, 1f);
            name.rectTransform.sizeDelta = new Vector2(-24f, 32f);
            name.rectTransform.anchoredPosition = new Vector2(-18f, -8f);
            name.text = speaker;

            Text line = NewText("Text", rect, textFont, textSize, new Color(0.93f, 0.91f, 0.87f), TextAnchor.UpperRight, FontStyle.Italic);
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.offsetMin = new Vector2(30f, 6f);
            line.rectTransform.offsetMax = new Vector2(-18f, -40f);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.verticalOverflow = VerticalWrapMode.Overflow;
            line.text = "«" + text + "»";

            var entry = new Entry { rect = rect, group = group, timeLeft = 3.2f + text.Length * 0.05f };
            entry.y = entries.Count * (EntryHeight + 8f);
            rect.anchoredPosition = new Vector2(40f, -entry.y);
            entries.Add(entry);
        }

        void Update()
        {
            bool talking = VillageDialogue.Instance != null && VillageDialogue.Instance.IsTalking;
            columnGroup.alpha = Mathf.MoveTowards(columnGroup.alpha, talking ? 0f : 1f, Time.unscaledDeltaTime * 6f);

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry e = entries[i];
                if (!talking)
                    e.timeLeft -= Time.deltaTime;
                if (e.timeLeft <= 0f)
                {
                    e.group.alpha = Mathf.MoveTowards(e.group.alpha, 0f, Time.deltaTime * 2.5f);
                    if (e.group.alpha <= 0f)
                        Remove(e);
                    continue;
                }
                e.group.alpha = Mathf.MoveTowards(e.group.alpha, 1f, Time.deltaTime * 4f);
            }

            // Записи плавно съезжают вверх, когда старые исчезают; новые выезжают справа
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                e.y = Mathf.Lerp(e.y, i * (EntryHeight + 8f), 1f - Mathf.Exp(-10f * Time.deltaTime));
                float x = Mathf.Lerp(e.rect.anchoredPosition.x, 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
                e.rect.anchoredPosition = new Vector2(x, -e.y);
            }
        }

        void Remove(Entry e)
        {
            entries.Remove(e);
            if (e.rect != null)
                Destroy(e.rect.gameObject);
        }

        // ---------- UI ----------

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // Прозрачно слева, плотно справа
        static Sprite FadeSprite()
        {
            if (fadeSprite != null)
                return fadeSprite;
            const int w = 256;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t * 1.6f)));
            }
            tex.Apply();
            fadeSprite = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
            return fadeSprite;
        }
    }
}
