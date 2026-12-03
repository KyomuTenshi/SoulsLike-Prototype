using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace SG {
    // В оригинале поля — TMP_Text. Здесь обычный Text: интерфейс оформлен в стиле главного меню EIDOLON
    // и его шрифтами (Cinzel, EB Garamond, IM Fell English).
    public class InteractableUI : MonoBehaviour
    {
        [FormerlySerializedAs("interavtableText")]
        public Text interactableText;
        public Text itemText;
        public RawImage itemImage;
    }
}
