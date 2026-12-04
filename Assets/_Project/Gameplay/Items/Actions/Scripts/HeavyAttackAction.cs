using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Item Actions/Heavy Attack Action")]
    public class HeavyAttackAction : ItemAction
    {
        public override void PerformAction(CharacterManager character)
        {
            // EP105: тяжёлая атака (и удар в прыжке) — множители тяжёлой атаки
            character.characterCombatManager.currentAttackType = AttackType.heavy;

            //If we can perform a jumping attack, we do that if not, continue
            if (character.isSprinting && !character.isInteracting)
            {
                HandleJumpingAttack(character);
                return;
            }

            //If we can do a combo, we combo
            if (character.canDoCombo)
            {
                HandleHeavyWeaponCombo(character);
            }
            //If not, we perform a regular attack
            else
            {
                if (character.isInteracting)
                    return;

                if (character.canDoCombo)
                    return;

                HandleHeavyAttack(character);
            }
        }

        private void HandleHeavyAttack(CharacterManager character)
        {
            if (!(character.characterInventoryManager.currentItemBeingUsed is WeaponItem))
                return;

            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            if (character.isUsingLeftHand)
            {
                animator.PlayTargetAnimation(combat.oh_heavy_attack_01, true, false, true);
                combat.lastAttack = combat.oh_heavy_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (character.isUsingRightHand)
            {
                animator.PlayTargetAnimation(combat.oh_heavy_attack_01, true);
                combat.lastAttack = combat.oh_heavy_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }

        private void HandleJumpingAttack(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            if (character.isUsingLeftHand)
            {
                animator.PlayTargetAnimation(combat.oh_jumping_attack_01, true, false, true);
                combat.lastAttack = combat.oh_jumping_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (character.isUsingRightHand)
            {
                animator.PlayTargetAnimation(combat.oh_jumping_attack_01, true);
                combat.lastAttack = combat.oh_jumping_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }

        private void HandleHeavyWeaponCombo(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            animator.anim.SetBool(AnimatorParams.CanDoCombo, false);

            // Левой рукой — та же цепочка, отзеркаленная
            bool mirror = character.isUsingLeftHand;

            if (combat.lastAttack == combat.oh_heavy_attack_01)
            {
                animator.PlayTargetAnimation(combat.oh_heavy_attack_02, true, false, mirror);
                combat.lastAttack = combat.oh_heavy_attack_02;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (combat.lastAttack == combat.oh_heavy_attack_02)
            {
                animator.PlayTargetAnimation(combat.oh_heavy_attack_03, true, false, mirror);
                combat.lastAttack = combat.oh_heavy_attack_03;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (combat.lastAttack == combat.oh_heavy_attack_03)
            {
                animator.PlayTargetAnimation(combat.oh_heavy_attack_04, true, false, mirror);
                combat.lastAttack = combat.oh_heavy_attack_04;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }
    }
}
