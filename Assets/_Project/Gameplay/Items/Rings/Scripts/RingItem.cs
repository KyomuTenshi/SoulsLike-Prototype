using UnityEngine;

namespace SG {
    // EP128: кольцо — предмет, который накладывает постоянный эффект, пока надет
    [CreateAssetMenu(menuName = "Items/Ring")]
    public class RingItem : Item
    {
        [SerializeField] StaticCharacterEffect effect;
        private StaticCharacterEffect effectClone;

        // FOR USER UI
        [Header("Item Effect Description")]
        [TextArea] public string itemEffectInformation;

        // CALLED WHEN EQUIPPING A RING, ADDS THE RING'S EFFECT TO OUR CHARACTER
        public void EquipRing(CharacterManager character)
        {
            if (effect == null || character == null || character.characterEffectsManager == null)
                return;

            // WE CREATE A CLONE SO THE BASE SCRIPTABLE OBJECT IS NOT EFFECTED IF IN THE FUTURE WE CHANGE ANY OF ITS VARIABLES
            effectClone = Instantiate(effect);

            character.characterEffectsManager.AddStaticEffect(effectClone);
        }

        // CALLED WHEN UNEQUIPPING A RING, REMOVES EFFECT FROM OUR CHARACTER
        public void UnEquipRing(CharacterManager character)
        {
            if (effect == null || character == null || character.characterEffectsManager == null)
                return;

            character.characterEffectsManager.RemoveStaticEffect(effect.effectID);
        }
    }
}
