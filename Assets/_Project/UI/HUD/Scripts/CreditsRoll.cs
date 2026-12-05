using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Титры после победы над боссом: тёмный экран, список авторов медленно ползёт вверх.
    // Любая кнопка взаимодействия / Esc / Enter — пропустить. Вызывает WorldEventManager.BossHasBeenDefeated.
    public class CreditsRoll : MonoBehaviour
    {
        public const float StartDelay = 4f;
        const float Speed = 55f;

        static readonly string[] Lines =
        {
            "<size=54>Спасибо за игру</size>", "", "", "",
            "<size=38>Музыка</size>",
            "AlkaKrab",
            "10 Ambient RPG Tracks · 10 Medieval Tracks · Game Piano Music · Piano Instrumental Loops",
            "Rodrigo Flores — Ethereal Choir: Sacred Fantasy Music", "", "",
            "<size=38>Звуки</size>",
            "TomMusic — Free Fantasy SFX Pack",
            "Atelier Magicae (Riri Hinasaki) — Fantasy UI SFX", "", "",
            "<size=38>Анимации</size>",
            "Quaternius — Universal Animation Library",
            "Kevin Iglesias — Human Animations", "", "",
            "<size=38>Интерфейс и эффекты</size>",
            "Kenney — Input Prompts",
            "Vefects — Free Fire VFX URP", "", "",
            "<size=38>Шрифты</size>",
            "EB Garamond — The EB Garamond Project Authors",
            "Cinzel — The Cinzel Project Authors",
            "IM FELL English — Igino Marini",
            "Shippori Mincho — The Shippori Mincho Project Authors", "", "",
            "<size=38>Технологии</size>",
            "URP-PSX — Codrin-Mihail",
            "Yarn Spinner — Secret Lab", "", "", "",
        };

        static CreditsRoll active;

        public static void Show(float delay = StartDelay)
        {
            if (active != null) return;
            GameObject go = new GameObject("Credits Roll");
            active = go.AddComponent<CreditsRoll>();
            active.StartCoroutine(active.Run(delay));
        }

        IEnumerator Run(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            Image bg = new GameObject("Dark", typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(transform, false);
            bg.color = new Color(0f, 0f, 0f, 0.92f);
            Stretch(bg.rectTransform);

            Text text = new GameObject("Credits", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(transform, false);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Font f in Resources.FindObjectsOfTypeAll<Font>())
                if (f.name.StartsWith("EBGaramond")) { font = f; break; }
            text.font = font;
            text.fontSize = 30;
            text.lineSpacing = 1.35f;
            text.alignment = TextAnchor.UpperCenter;
            text.color = new Color(0.93f, 0.9f, 0.84f);
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = string.Join("\n", Lines);
            RectTransform rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(1500f, 10f);
            rt.anchoredPosition = Vector2.zero;

            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.5f) { group.alpha = t; yield return null; }
            group.alpha = 1f;

            float height = text.preferredHeight + 1080f;
            float y = 0f;
            while (y < height && !SkipPressed())
            {
                y += Speed * Time.unscaledDeltaTime;
                rt.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 1.2f) { group.alpha = t; yield return null; }
            active = null;
            Destroy(gameObject);
        }

        static bool SkipPressed()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
            var g = UnityEngine.InputSystem.Gamepad.current;
            return g != null && g.startButton.wasPressedThisFrame;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
