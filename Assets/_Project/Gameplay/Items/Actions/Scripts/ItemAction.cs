using UnityEngine;

namespace SG {
    // Действие предмета: что делает оружие по нажатию или удержанию кнопки.
    // Оружие хранит свои действия (WeaponItem → Item Actions), а InputHandler только решает, какое из них выполнить.
    public class ItemAction : ScriptableObject
    {
        // EP111: в туториале параметр сменился на CharacterManager — теперь действия оружия выполняет и ИИ
        public virtual void PerformAction(CharacterManager character)
        {

        }
    }
}
