using UnityEngine;

namespace SG {
    public class Item : ScriptableObject
    {
        [Header("Item Info")]
        public Sprite itemIcon;
        public string itemName;
        // EP124: по этому номеру предмет записывается в сохранение. Уникальные номера раздаёт Build Save System
        public int itemID;
    }
}
