using UnityEngine;

namespace SG {
    [CreateAssetMenu(menuName = "Items/Consumables/Bomb Item")]
    public class BombConsumableItem : ConsumableItem
    {
        // В туториале значения подаются в AddForce как сила (50 и 50) — при массе 1 это всего ~1 м/с.
        // Здесь это скорость броска в м/с (ForceMode.VelocityChange), как и написано в заголовке.
        [Header("Velocity")]
        public int upwardVelocity = 50;
        public int forwardVelocity = 50;
        public int bombMass = 1;

        [Header("Live Bomb Model")]
        public GameObject liveBombModel;

        [Header("Base Damage")]
        public int baseDamage = 200;
        public int explosiveDamage = 75;

        public override void AttemptToConsumeItem(PlayerAnimatorManager playerAnimatorManager, PlayerWeaponSlotManager weaponSlotManager, PlayerEffectsManager playerEffectsManager)
        {
            if (currentItemAmount > 0)
            {
                playerAnimatorManager.PlayTargetAnimation(consumeAnimation, true);

                // В туториале бомба создаётся в руке, а оружие правой руки выгружается (UnloadWeapon) и
                // загружается обратно после броска. Если бросок прервут ударом, оружие так и не вернётся.
                // Здесь меч только прячется и появляется снова после броска или прерывания.
                playerEffectsManager.StartHoldingBomb(itemModel);
            }
            else
            {
                playerAnimatorManager.PlayTargetAnimation("Shrug", true);
            }
        }
    }
}
