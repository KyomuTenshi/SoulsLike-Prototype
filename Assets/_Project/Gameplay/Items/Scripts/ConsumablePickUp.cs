using UnityEngine;

namespace SG {
    // Нет в туториале (там расходник меняют в инспекторе): предмет на земле кладёт расходник в инвентарь и в ячейку.
    public class ConsumablePickUp : Interactable
    {
        public ConsumableItem consumable;
        public int amount = 5;

        public override void Interact(PlayerManager playerManager)
        {
            base.Interact(playerManager);

            if (consumable == null)
                return;

            PlayerInventoryManager inventory = playerManager.GetComponent<PlayerInventoryManager>();
            consumable.currentItemAmount = Mathf.Max(consumable.currentItemAmount, Mathf.Min(amount, Mathf.Max(consumable.maxItemAmount, amount)));
            inventory.AddConsumable(consumable);

            Debug.Log("В слоте расходника: " + consumable.itemName);
        }
    }
}
