using UnityEngine;

namespace SG {
    // EP132: персонаж отравлен. Каждый тик — урон ядом, пока яд не выведен (poisonAmount)
    [CreateAssetMenu(menuName = "Character Effects/Poisoned")]
    public class PoisonedEffect : CharacterEffect
    {
        public int poisonDamage = 1;
        [Tooltip("Сколько яда выводится за тик")]
        public float poisonAmountReducedPerTick = 2;

        public override void ProcessEffect(CharacterManager character)
        {
            CharacterEffectsManager effects = character != null ? character.characterEffectsManager : null;
            CharacterStatsManager stats = character != null ? character.characterStatsManager : null;

            if (effects == null || stats == null)
                return;

            // IF THE CHARACTER IS POISONED, DAMAGE THEM
            if (effects.isPoisoned)
            {
                if (effects.poisonAmount > 0)
                {
                    effects.poisonAmount -= poisonAmountReducedPerTick;

                    // DAMAGE THE PLAYER
                    stats.TakePoisonDamage(poisonDamage);
                    return;
                }

                effects.isPoisoned = false;
                effects.poisonAmount = effects.defaultPoisonAmount;
            }

            // Яд выведен — эффект и облачко снимаются
            effects.timedEffects.Remove(this);
            effects.RemoveTimedEffectParticle(EffectParticleType.Poison);
        }
    }
}
