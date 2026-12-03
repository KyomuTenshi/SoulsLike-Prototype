using UnityEngine;

namespace SG {
    public class WeaponPickUp : Interactable
    {
        // EP125: сохранение подобранных предметов (itemPickUpID) придёт вместе с системой сохранений
        [Header("Item Information")]
        [SerializeField] bool hasBeenLooted;

        [Header("Item")]
        public WeaponItem weapon;

        public override void Interact(PlayerManager playerManager)
        {
            base.Interact(playerManager);

            hasBeenLooted = true;

            // Place the item in the players inventory
            PickUpItem(playerManager);
        }

        private void PickUpItem(PlayerManager playerManager)
        {
            PlayerInventoryManager playerInventory = playerManager.GetComponent<PlayerInventoryManager>();
            PlayerAnimatorManager animatorHandler = playerManager.GetComponentInChildren<PlayerAnimatorManager>();

            animatorHandler.PlayTargetAnimation("Pick Up Item", true);
            playerInventory.weaponInventory.Add(weapon);

            // Окно подобранного предмета. В оригинале текст и картинка ищутся как первые TMP_Text и RawImage
            // в окне; здесь в окне несколько надписей, поэтому берутся поля InteractableUI (itemText, itemImage).
            InteractableUI interactableUI = playerManager.interactableUI;

            if (interactableUI != null)
            {
                if (interactableUI.itemText != null)
                    interactableUI.itemText.text = weapon.itemName;

                if (interactableUI.itemImage != null && weapon.itemIcon != null)
                    interactableUI.itemImage.texture = weapon.itemIcon.texture;
            }

            if (playerManager.itemInteractableGameObject != null)
                playerManager.itemInteractableGameObject.SetActive(true);

            Destroy(gameObject);
        }
    }
}
