using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Item Actions/Light Attack Action")]
    public class LightAttackAction : ItemAction
    {
        public override void PerformAction(CharacterManager character)
        {
            // EP105: лёгкая атака (и удар в беге) — множители лёгкой атаки
            character.characterCombatManager.currentAttackType = AttackType.light;

            //If we can perform a running attack, we do that if not, continue
            // В туториале без проверки isInteracting: удар в беге запускался бы посреди ролла или другой атаки
            if (character.isSprinting && !character.isInteracting)
            {
                HandleRunningAttack(character);
                return;
            }

            //If we can do a combo, we combo
            if (character.canDoCombo)
            {
                HandleLightWeaponCombo(character);
            }
            //If not, we perform a regular attack
            else
            {
                if (character.isInteracting)
                    return;

                if (character.canDoCombo)
                    return;

                HandleLightAttack(character);
            }
        }

        // Атака пропускается, если в руке ничего нет: иначе PlayTargetAnimation ставил isInteracting = true,
        // переход в пустое состояние не выполнялся, и персонаж замирал.
        private void HandleLightAttack(CharacterManager character)
        {
            if (!(character.characterInventoryManager.currentItemBeingUsed is WeaponItem))
                return;

            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            // Левой рукой — та же анимация, отзеркаленная (параметр isMirrored у состояний атак)
            if (character.isUsingLeftHand)
            {
                animator.PlayTargetAnimation(combat.oh_light_attack_01, true, false, true);
                combat.lastAttack = combat.oh_light_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (character.isUsingRightHand)
            {
                animator.PlayTargetAnimation(combat.oh_light_attack_01, true);
                combat.lastAttack = combat.oh_light_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }

        private void HandleRunningAttack(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            if (character.isUsingLeftHand)
            {
                animator.PlayTargetAnimation(combat.oh_running_attack_01, true, false, true);
                combat.lastAttack = combat.oh_running_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (character.isUsingRightHand)
            {
                animator.PlayTargetAnimation(combat.oh_running_attack_01, true);
                combat.lastAttack = combat.oh_running_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }

        private void HandleLightWeaponCombo(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            animator.anim.SetBool(AnimatorParams.CanDoCombo, false);

            // Левой рукой — та же цепочка, отзеркаленная
            bool mirror = character.isUsingLeftHand;

            if (!character.isUsingLeftHand && !character.isUsingRightHand)
                return;

            if (combat.lastAttack == combat.oh_light_attack_01)
            {
                animator.PlayTargetAnimation(combat.oh_light_attack_02, true, false, mirror);
                combat.lastAttack = combat.oh_light_attack_02;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (combat.lastAttack == combat.oh_light_attack_02)
            {
                animator.PlayTargetAnimation(combat.oh_light_attack_03, true, false, mirror);
                combat.lastAttack = combat.oh_light_attack_03;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (combat.lastAttack == combat.oh_light_attack_03)
            {
                animator.PlayTargetAnimation(combat.oh_light_attack_04, true, false, mirror);
                combat.lastAttack = combat.oh_light_attack_04;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }
    }
}
