using UnityEngine;

namespace SG {
    // Заклинание. В этом проекте магией пользуется только компаньон (CompanionSpellCaster), игрок — нет.
    // Поля — как в оригинале, поэтому ассеты заклинаний (Fire Ball, Heal Player) подхватываются без изменений.
    public class SpellItem : Item
    {
        public GameObject spellWarmUpFX;
        public GameObject spellCastFX;
        public string spellAnimation;

        [Header("Spell Cost")]
        // В оригинале — очки концентрации игрока. Компаньон их не тратит
        public int focusPointCost;

        [Header("Spell Type")]
        public bool isFaithSpell;
        public bool isMagicSpell;
        public bool isPyroSpell;

        [Header("Spell Description")]
        [TextArea]
        public string spellDescription;

        // Момент каста (середина анимации): снаряд вылетает, лечение срабатывает
        public virtual void CastByCompanion(CharacterManager caster, Transform castPoint, CharacterManager target)
        {

        }
    }
}
