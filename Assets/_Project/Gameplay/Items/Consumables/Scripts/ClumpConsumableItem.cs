using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Items/Consumables/Cure Effect Clump")]
    public class ClumpConsumableItem : ConsumableItem
    {
        [Header("Recovery FX")]
        public GameObject clumpConsumeFX;

        [Header("Cure FX")]
        public bool curePoison;
        //Cure Bleed
        //Cure Curse

        [Header("Armed Eating")]
        [Tooltip("Анимация, если в правой руке оружие: убрать меч за спину, съесть, достать меч")]
        public string consumeAnimationWithWeapon = "Sheathe Weapon";

        // В туториале модель комка создаётся прямо здесь, оружие правой руки выгружается (UnloadWeapon),
        // а яд снимается сразу при нажатии — даже если анимацию тут же прервали ударом.
        // Здесь — как у фляги: меч убирается за спину, комок появляется в руке, а яд снимается
        // в момент, когда его съели (событие клипа Drink).
        public override void AttemptToConsumeItem(PlayerAnimatorManager playerAnimatorManager, PlayerWeaponSlotManager weaponSlotManager, PlayerEffectsManager playerEffectsManager)
        {
            if (currentItemAmount <= 0)
            {
                base.AttemptToConsumeItem(playerAnimatorManager, weaponSlotManager, playerEffectsManager);
                return;
            }

            bool armed = playerEffectsManager.HasWeaponInRightHand();

            if (armed)
                playerAnimatorManager.PlayTargetAnimation(consumeAnimationWithWeapon, isInteracting);
            else
                base.AttemptToConsumeItem(playerAnimatorManager, weaponSlotManager, playerEffectsManager);

            currentItemAmount = currentItemAmount - 1;

            playerEffectsManager.StartEatingClump(this, armed);
        }
    }
}
