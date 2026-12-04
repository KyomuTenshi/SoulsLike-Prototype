using UnityEngine;

namespace AshenMenu
{
    /// <summary>Значки кнопок для подсказок: по одному на действие (порядок как в PromptAction) для каждого геймпада.</summary>
    [CreateAssetMenu(menuName = "Ashen Menu/Input Glyph Set")]
    public class InputGlyphSet : ScriptableObject
    {
        public Sprite[] xbox = new Sprite[5];
        public Sprite[] playStation = new Sprite[5];
        public Sprite[] nintendo = new Sprite[5];

        public Sprite Get(PromptAction action, InputScheme scheme)
        {
            Sprite[] set = scheme switch
            {
                InputScheme.Xbox => xbox,
                InputScheme.PlayStation => playStation,
                InputScheme.Nintendo => nintendo,
                _ => null,
            };
            int i = (int)action;
            return set != null && i < set.Length ? set[i] : null;
        }
    }
}
