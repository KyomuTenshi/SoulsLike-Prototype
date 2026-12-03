using UnityEngine;

namespace SG {
    // EP110: атака ИИ-гуманоида через оружие в руке. Вместо имени анимации (как у EnemyAttackAction)
    // враг выполняет действие самого оружия (лёгкая атака — tap RB, тяжёлая — tap RT), как игрок.
    [CreateAssetMenu(menuName = "A.I/Humanoid Actions/Item Based Attack Action")]
    public class ItemBasedAttackAction : ScriptableObject
    {
        [Header("Attack Type")]
        public AIAttackActionType actionAttackType = AIAttackActionType.meleeAttackAction;
        public AttackType attackType = AttackType.light;

        [Header("Action Combo Settings")]
        public bool actionCanCombo = false;

        [Header("Right Hand Or Left Hand Action")]
        public bool isRightHandedAction = true;

        [Header("Action Settings")]
        public int attackScore = 3;
        public float recoveryTime = 2;
        public float maximumAttackAngle = 35;
        public float minimumAttackAngle = -35;
        public float minimumDistanceNeededToAttack = 0;
        public float maximumDistanceNeededToAttack = 3;

        public void PerformAttackAction(EnemyManager enemy)
        {
            if (isRightHandedAction)
            {
                enemy.UpdateWhichHandCharacterIsUsing(true);
                PerformRightHandItemActionBasedOnAttackType(enemy);
            }
            else
            {
                enemy.UpdateWhichHandCharacterIsUsing(false);
                PerformLeftHandItemActionBasedOnAttackType(enemy);
            }
        }

        //DECIDE WHICH HAND PERFORMS ACTION
        private void PerformRightHandItemActionBasedOnAttackType(EnemyManager enemy)
        {
            WeaponItem weapon = enemy.characterInventoryManager.rightWeapon;

            if (weapon == null)
                return;

            enemy.characterInventoryManager.currentItemBeingUsed = weapon;

            if (actionAttackType == AIAttackActionType.meleeAttackAction)
            {
                //PERFORM RIGHT HAND MELEE ACTION
                ItemAction action;

                if (attackType == AttackType.light)
                    action = weapon.oh_tap_RB_Action;
                else
                    action = weapon.oh_tap_RT_Action;

                if (action != null)
                    action.PerformAction(enemy);
            }
            // Дальняя атака (выстрел) выполняется в AttackStateHumanoid: ей нужно знать, куда целиться
        }

        private void PerformLeftHandItemActionBasedOnAttackType(EnemyManager enemy)
        {
            WeaponItem weapon = enemy.characterInventoryManager.leftWeapon;

            if (weapon == null)
                return;

            enemy.characterInventoryManager.currentItemBeingUsed = weapon;

            // У игрока удар оружием в левой руке — R (tap LT): у нас лёгкая атака левой рукой
            if (actionAttackType == AIAttackActionType.meleeAttackAction && weapon.oh_tap_LT_Action != null)
                weapon.oh_tap_LT_Action.PerformAction(enemy);
        }
    }
}
