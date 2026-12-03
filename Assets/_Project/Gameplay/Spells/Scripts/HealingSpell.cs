using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Spells/Healing Spell")]
    public class HealingSpell : SpellItem
    {
        public int healAmount;

        [Header("FX")]
        public float warmUpFXLifetime = 1.5f;
        public float castFXLifetime = 2f;

        // Компаньон лечит хозяина (игрока): свечение на цели и восстановление здоровья
        public override void CastByCompanion(CharacterManager caster, Transform castPoint, CharacterManager target)
        {
            if (target == null || target.characterStatsManager == null || target.characterStatsManager.isDead)
                return;

            if (spellCastFX != null)
            {
                GameObject instantiatedSpellFX = Instantiate(spellCastFX, target.transform);
                Destroy(instantiatedSpellFX, castFXLifetime);
            }

            if (target.characterStatsManager is PlayerStatsManager playerStats)
            {
                playerStats.HealPlayer(healAmount);
            }
            else
            {
                CharacterStatsManager stats = target.characterStatsManager;
                stats.currentHealth = Mathf.Min(stats.currentHealth + healAmount, stats.maxHealth);
            }
        }
    }
}
