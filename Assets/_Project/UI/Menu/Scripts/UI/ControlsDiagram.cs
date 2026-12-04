using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Экран управления: схема клавиатуры с мышью или геймпада — по тому, чем играют сейчас.
    /// У геймпада подписи кнопок меняются под Xbox, PlayStation или Nintendo.
    /// </summary>
    public class ControlsDiagram : MonoBehaviour
    {
        public GameObject keyboardDiagram;
        public GameObject gamepadDiagram;
        public Image gamepadImage;
        public Sprite xboxSprite;
        public Sprite playStationSprite;
        public Sprite nintendoSprite;
        [Tooltip("Подписи кнопок под заголовками сносок геймпада")]
        public Text[] buttonLabels;
        // Подписи по порядку buttonLabels: для каждой схемы — через «|»
        public string[] xbox;
        public string[] playStation;
        public string[] nintendo;

        InputScheme shown = (InputScheme)(-1);

        void OnEnable() => Refresh(true);
        void Update() => Refresh(false);

        void Refresh(bool force)
        {
            InputScheme scheme = InputSchemes.Current;
            if (!force && scheme == shown) return;
            shown = scheme;

            bool pad = scheme != InputScheme.KeyboardMouse;
            if (keyboardDiagram != null) keyboardDiagram.SetActive(!pad);
            if (gamepadDiagram != null) gamepadDiagram.SetActive(pad);
            if (!pad || buttonLabels == null) return;

            if (gamepadImage != null)
            {
                Sprite sprite = scheme == InputScheme.PlayStation ? playStationSprite : scheme == InputScheme.Nintendo ? nintendoSprite : xboxSprite;
                if (sprite != null) gamepadImage.sprite = sprite;
            }

            string[] names = scheme == InputScheme.PlayStation ? playStation : scheme == InputScheme.Nintendo ? nintendo : xbox;
            for (int i = 0; i < buttonLabels.Length && names != null && i < names.Length; i++)
                if (buttonLabels[i] != null) buttonLabels[i].text = Loc.T(names[i]);
        }
    }
}
