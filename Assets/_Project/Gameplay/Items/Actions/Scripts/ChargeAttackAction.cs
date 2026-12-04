using UnityEngine;

namespace SG {
    // EP102: заряженная атака. Держишь ПКМ — замах (состояние *_Charge), отпустил — удар (*_Release),
    // додержал до конца замаха — удар с полным зарядом (*_Full_Release, урон ×2).
    [CreateAssetMenu(menuName = "Item Actions/Charge Attack Action")]
    public class ChargeAttackAction : ItemAction
    {
        public override void PerformAction(CharacterManager character)
        {
            // Заряженный удар — тяжёлый
            character.characterCombatManager.currentAttackType = AttackType.heavy;

            //If we can do a combo, we combo
            if (character.canDoCombo)
            {
                HandleChargeWeaponCombo(character);
            }
            //If not, we perform a regular attack
            else
            {
                if (character.isInteracting)
                    return;

                if (character.canDoCombo)
                    return;

                HandleChargeAttack(character);
            }
        }

        private void HandleChargeAttack(CharacterManager character)
        {
            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            // Во время замаха можно доворачивать (canRotate = true): клип отпускания выключит поворот к удару
            if (character.isUsingLeftHand)
            {
                animator.PlayTargetAnimation(combat.oh_charge_attack_01, true, true, true);
                combat.lastAttack = combat.oh_charge_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
            else if (character.isUsingRightHand)
            {
                animator.PlayTargetAnimation(combat.oh_charge_attack_01, true, true);
                combat.lastAttack = combat.oh_charge_attack_01;
                animator.anim.SetBool(AnimatorParams.IsAttacking, true);
            }
        }

        private void HandleChargeWeaponCombo(CharacterManager character)
        {

            CharacterAnimatorManager animator = character.characterAnimatorManager;
            CharacterCombatManager combat = character.characterCombatManager;

            animator.anim.SetBool(AnimatorParams.CanDoCombo, false);

            bool mirror = character.isUsingLeftHand;
            string first = combat.oh_charge_attack_01;
            string second = combat.oh_charge_attack_02;

            // Цепочка 1 → 2 → 1 → 2… В туториале после второго удара снова идёт первый.
            // Из любой другой атаки (лёгкой, тяжёлой) комбо начинается с первого заряженного удара.
            string next = combat.lastAttack == first ? second : first;

            animator.PlayTargetAnimation(next, true, true, mirror);
            combat.lastAttack = next;
            animator.anim.SetBool(AnimatorParams.IsAttacking, true);
        }
    }
}
