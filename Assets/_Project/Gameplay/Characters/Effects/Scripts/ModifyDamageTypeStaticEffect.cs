using UnityEngine;

namespace SG {
    // EP127: прибавляет процент к урону выбранного типа, пока эффект действует
    [CreateAssetMenu(menuName = "Character Effects/Static Effects/Modify Damage Type")]
    public class ModifyDamageTypeStaticEffect : StaticCharacterEffect
    {
        [Header("Damage Type Effected")]
        [SerializeField] DamageType damageType;
        [SerializeField] int modifiedValue = 0;

        // WHEN ADDING THE EFFECT WE ADD THE MODIFIED VALUE AMOUNT TO OUR RESPECTIVE DAMAGE TYPE MODIFIER
        public override void AddStaticEffect(CharacterManager character)
        {
            base.AddStaticEffect(character);

            CharacterStatsManager stats = character != null ? character.characterStatsManager : null;
            if (stats == null)
                return;

            switch (damageType)
            {
                case DamageType.Physical: stats.physicalDamagePercentageModifier += modifiedValue;
                    break;
                case DamageType.Fire: stats.fireDamagePercentageModifier += modifiedValue;
                    break;
                default:
                    break;
            }
        }

        // WHEN REMOVING THE EFFECT, WE SUBTRACT THE AMOUNT WE ADDED
        public override void RemoveStaticEffect(CharacterManager character)
        {
            base.RemoveStaticEffect(character);

            CharacterStatsManager stats = character != null ? character.characterStatsManager : null;
            if (stats == null)
                return;

            switch (damageType)
            {
                case DamageType.Physical:
                    stats.physicalDamagePercentageModifier -= modifiedValue;
                    break;
                case DamageType.Fire:
                    stats.fireDamagePercentageModifier -= modifiedValue;
                    break;
                default:
                    break;
            }
        }
    }
}
