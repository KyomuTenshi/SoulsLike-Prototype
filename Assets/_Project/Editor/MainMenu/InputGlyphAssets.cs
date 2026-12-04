using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu.EditorTools
{
    // Набор значков геймпадов из Kenney Input Prompts (только актуальные: Xbox Series, PlayStation 5, Switch 2)
    public static class InputGlyphAssets
    {
        const string Root = "Assets/_ThirdParty/kenney_input-prompts_1/";
        const string AssetPath = "Assets/_Project/Data/Input/InputGlyphs.asset";

        // Порядок — PromptAction: Navigate, Confirm, Back, Interact, Pause.
        // Подтверждение — нижняя кнопка (buttonSouth), назад — правая (buttonEast), как в Input System
        static readonly string[] Xbox = { "xbox_dpad_vertical", "xbox_button_a", "xbox_button_b", "xbox_button_a", "xbox_button_menu" };
        static readonly string[] PlayStation = { "playstation_dpad_vertical", "playstation_button_cross", "playstation_button_circle", "playstation_button_cross", "playstation5_button_options" };
        static readonly string[] Nintendo = { "switch_dpad_vertical", "switch_button_b", "switch_button_a", "switch_button_b", "switch_button_plus" };

        public static InputGlyphSet Ensure()
        {
            InputGlyphSet set = AssetDatabase.LoadAssetAtPath<InputGlyphSet>(AssetPath);
            if (set == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Input"))
                    AssetDatabase.CreateFolder("Assets/_Project/Data", "Input");
                set = ScriptableObject.CreateInstance<InputGlyphSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            set.xbox = Load("Xbox Series", Xbox);
            set.playStation = Load("PlayStation Series", PlayStation);
            set.nintendo = Load("Nintendo Switch 2", Nintendo);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        static Sprite[] Load(string folder, string[] names)
        {
            var sprites = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                // Контурные значки — ближе к рамкам клавиш журнала; цвет берётся у надписи клавиши
                string path = $"{Root}{folder}/Default/{names[i]}_outline.png";
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.SaveAndReimport();
                }
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprites[i] == null)
                    Debug.LogWarning("[InputGlyphs] Нет значка " + path);
            }
            return sprites;
        }

        /// <summary>
        /// Делает подсказку переключаемой: keyboardVisual — то, что видно на клавиатуре; рядом появляется значок геймпада.
        /// </summary>
        public static InputPrompt Attach(GameObject keyboardVisual, PromptAction action, float size)
        {
            Transform parent = keyboardVisual.transform.parent;
            var go = new GameObject("Pad Glyph " + action, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            var src = (RectTransform)keyboardVisual.transform;
            rt.anchorMin = src.anchorMin;
            rt.anchorMax = src.anchorMax;
            rt.pivot = src.pivot;
            rt.anchoredPosition = src.anchoredPosition;
            rt.sizeDelta = new Vector2(size, size);

            Image glyph = go.AddComponent<Image>();
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;
            glyph.enabled = false;
            Text keyText = keyboardVisual.GetComponentInChildren<Text>(true);
            glyph.color = keyText != null ? keyText.color : Color.white;

            // Компонент — на отдельном всегда включённом объекте, чтобы прятать рамку клавиши, не выключая сам себя
            InputPrompt prompt = go.AddComponent<InputPrompt>();
            prompt.action = action;
            prompt.glyphs = Ensure();
            prompt.keyboardVisual = keyboardVisual;
            prompt.padGlyph = glyph;
            return prompt;
        }
    }
}
