using UnityEngine;

namespace SG {
    // EP132: один тик накопления яда (персонаж стоит в ядовитой луже). Срабатывает один раз и удаляет себя
    [CreateAssetMenu(menuName = "Character Effects/Poison Build Up")]
    public class PoisonBuildUpEffect : CharacterEffect
    {
        // THE AMOUNT OF POISON BUILD UP GIVEN BEFORE RESISTANCES ARE CALCULATED, PER GAME TICK
        [SerializeField] public float basePoisonBuildUpAmount = 7;

        // THE AMOUNT OF POISON TIME THE CHARACTER RECEIVES IF THEY ARE POISONED
        [SerializeField] float poisonAmount = 100;

        // THE AMOUNT OF DAMAGE TAKEN FROM THE POISON PER TICK IF IT IS BUILT UP TO 100%
        [SerializeField] int poisonDamagePerTick = 1;

        public override void ProcessEffect(CharacterManager character)
        {
            CharacterEffectsManager effects = character != null ? character.characterEffectsManager : null;
            CharacterStatsManager stats = character != null ? character.characterStatsManager : null;

            if (effects == null || stats == null)
                return;

            // IF THE CHARACTER IS ALREADY POISONED, REMOVE ALL POISON BUILD UP EFFECTS
            if (effects.isPoisoned)
            {
                effects.RemoveTimedEffects<PoisonBuildUpEffect>();
                return;
            }

            // POISON BUILD UP AFTER WE FACTOR IN OUR PLAYERS RESISTANCES
            float finalPoisonBuildUp = 0;

            if (basePoisonBuildUpAmount > 0)
            {
                // IF OUR CHARACTER HAS 100 OR MORE POISON RESIST THEY ARE IMMUNE
                if (stats.poisonResistance >= 100)
                {
                    finalPoisonBuildUp = 0;
                }
                else
                {
                    float resistancePercentage = stats.poisonResistance / 100;
                    finalPoisonBuildUp = basePoisonBuildUpAmount - (basePoisonBuildUpAmount * resistancePercentage);
                }
            }

            // EACH TICK WE ADD THE BUILD UP AMOUNT TO THE CHARACTERS OVERALL BUILD UP
            effects.poisonBuildup += finalPoisonBuildUp;

            // Срабатывает один раз: лужа добавит новый, пока персонаж в ней стоит
            effects.timedEffects.Remove(this);

            // IF OUR BUILD UP IS 100 OR MORE, POISON THE CHARACTER
            if (effects.poisonBuildup >= 100)
            {
                effects.isPoisoned = true;
                effects.poisonAmount = poisonAmount;
                effects.poisonBuildup = 0;

                WorldCharacterEffectsManager world = WorldCharacterEffectsManager.Instance;

                // WE ALWAYS WANT TO INSTANTIATE A COPY OF A SCRIPTABLE, SO THE ORIGINAL IS NEVER EDITED
                PoisonedEffect poisonedEffect = Instantiate(world.poisonedEffect);
                poisonedEffect.poisonDamage = poisonDamagePerTick;
                effects.RemoveTimedEffects<PoisonedEffect>();
                effects.timedEffects.Add(poisonedEffect);

                GameObject poisonFX = world.poisonFX != null ? world.poisonFX : effects.defaultPoisonParticleFX;
                effects.AddTimedEffectParticle(poisonFX, EffectParticleType.Poison);

                CharacterSoundFXManager soundFX = character.GetComponent<CharacterSoundFXManager>();
                if (soundFX != null)
                    soundFX.PlaySoundFX(world.poisonSFX);
            }
        }
    }
}
