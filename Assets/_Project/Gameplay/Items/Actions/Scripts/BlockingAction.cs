using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Item Actions/Blocking Action")]
    public class BlockingAction : ItemAction
    {
        public override void PerformAction(CharacterManager character)
        {
            if (character.isInteracting)
                return;

            if (character.isBlocking)
                return;

            // Блок не занимает игрока (isInteracting = false): можно ходить и поворачиваться.
            character.characterAnimatorManager.PlayTargetAnimation("Block Start", false, true);
            // EP107: вместо коллайдера щита — поглощение и устойчивость оружия-блока записываются в характеристики
            character.characterCombatManager.SetBlockingAbsorptionsFromBlockingWeapon();
            character.isBlocking = true;
        }
    }
}
