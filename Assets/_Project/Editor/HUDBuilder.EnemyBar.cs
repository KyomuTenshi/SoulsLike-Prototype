using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SG
{
    // Полоска здоровья над врагом (UIEnemyHealthBar) в стиле HUD: тонкая чернильная подложка, заливка — мазок кисти,
    // слева ромбовый маркер. Как у NieR Replicant, полоска появляется только после удара.
    public static partial class HUDBuilder
    {
        // Холст в мире: 1 м = 200 точек холста
        const float EnemyBarCanvasScale = 0.005f;

        public static UIEnemyHealthBar BuildEnemyHealthBar(Transform enemy, float height)
        {
            LoadFonts();

            GameObject canvasObject = new GameObject("Enemy Health Bar", typeof(RectTransform));
            canvasObject.layer = 5;
            canvasObject.transform.SetParent(enemy, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4;

            RectTransform canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.sizeDelta = new Vector2(220f, 60f);
            canvasRect.localPosition = new Vector3(0f, height, 0f);
            canvasRect.localScale = Vector3.one * EnemyBarCanvasScale;

            GameObject sliderObject = Node("Health Bar", canvasObject.transform);
            Place(R(sliderObject), Center, Center, new Vector2(8f, 0f), new Vector2(170f, 9f));

            Image background = Img(sliderObject.transform, "Health Bar Background", S("Misc/White.png"), WithAlpha(Ink, 0.75f));
            Place(background.rectTransform, Center, Center, Vector2.zero, new Vector2(174f, 13f));
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = new Vector2(-2f, -2f);
            background.rectTransform.offsetMax = new Vector2(2f, 2f);

            GameObject fillArea = Node("Fill Area", sliderObject.transform);
            Stretch(R(fillArea));
            Image fill = Img(fillArea.transform, "Health Bar Fill", S("Brush/Brush_Highlight.png"), BloodRed);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(0f, -3f);
            fill.rectTransform.offsetMax = new Vector2(0f, 3f);

            Image line = Img(sliderObject.transform, "Ink Line", S("Lines/Ink_Wavy_Line.png"), WithAlpha(Ivory, 0.6f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = Top;
            line.rectTransform.sizeDelta = new Vector2(0f, 6f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -2f);

            Image marker = Img(sliderObject.transform, "Marker", S("Ornaments/Marker_Diamond.png"), WithAlpha(Ivory, 0.9f));
            Place(marker.rectTransform, Left, Center, new Vector2(-16f, 0f), new Vector2(22f, 12f));

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.fillRect = fill.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = 100;

            UIEnemyHealthBar healthBar = canvasObject.AddComponent<UIEnemyHealthBar>();

            // «Жёлтая» полоска потерянного здоровья — цвета слоновой кости, число урона — шрифтом Cinzel
            SerializedObject serialized = new SerializedObject(healthBar);
            serialized.FindProperty("yellowBarColor").colorValue = WithAlpha(Ivory, 0.85f);
            serialized.FindProperty("damageFont").objectReferenceValue = fCinzelSB;
            serialized.FindProperty("damageTextColor").colorValue = PromptText;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Полоска появляется после первого удара
            sliderObject.SetActive(false);
            return healthBar;
        }
    }
}
