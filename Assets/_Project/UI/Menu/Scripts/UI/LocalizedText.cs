using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Переводит надпись при смене языка и при каждом включении (см. Loc).</summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        Text text;

        void Awake() => text = GetComponent<Text>();

        void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.Changed -= Refresh;

        void Refresh()
        {
            if (text == null) text = GetComponent<Text>();
            string translated = Loc.Translate(text.text);
            if (translated != text.text) text.text = translated;
        }
    }
}
