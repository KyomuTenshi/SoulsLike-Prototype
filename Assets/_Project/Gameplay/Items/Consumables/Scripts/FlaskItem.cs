using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Items/Consumables/Flask")]
    public class FlaskItem : ConsumableItem
    {
        [Header("Recovery Amount")]
        public int healthRecoverAmount;

        [Header("Recovery FX")]
        public GameObject recoveryFX;

        [Header("Armed Drinking")]
        [Tooltip("Анимация, если в правой руке оружие: убрать меч за спину, выпить, достать меч")]
        public string consumeAnimationWithWeapon = "Sheathe Weapon";

        public override void AttemptToConsumeItem(PlayerAnimatorManager playerAnimatorManager, PlayerWeaponSlotManager weaponSlotManager, PlayerEffectsManager playerEffectsManager)
        {
            if (currentItemAmount <= 0)
            {
                base.AttemptToConsumeItem(playerAnimatorManager, weaponSlotManager, playerEffectsManager);
                return;
            }

            // С оружием в руке — цепочка Sheathe Weapon → Drink Armed → Draw Weapon (меч за спину и обратно).
            bool armed = playerEffectsManager.HasWeaponInRightHand();

            // Анимация запускается первой: PlayTargetAnimation отменяет прошлый глоток, и фляга, созданная раньше,
            // сразу бы удалилась.
            if (armed)
                playerAnimatorManager.PlayTargetAnimation(consumeAnimationWithWeapon, isInteracting);
            else
                base.AttemptToConsumeItem(playerAnimatorManager, weaponSlotManager, playerEffectsManager);

            currentItemAmount = currentItemAmount - 1;

            playerEffectsManager.StartDrinking(this, armed);
        }
    }
}
