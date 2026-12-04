using UnityEngine;

namespace SG {
    public class WeaponPickUp : Interactable
    {
        // EP125: подобранный предмет записывается в WorldState и после загрузки сохранения не появляется снова
        [Header("Item Information")]
        [SerializeField] bool hasBeenLooted;

        [Header("Item")]
        public WeaponItem weapon;

        public string WorldId { get; private set; }

        void Awake()
        {
            if (string.IsNullOrEmpty(WorldId))
                WorldId = WorldState.MakeId(this);
        }

        // Предмет из сундука получает ID сундука: так он переживает загрузку, даже если его не успели поднять
        public void SetWorldId(string id)
        {
            WorldId = id;
        }

        public override void Interact(PlayerManager playerManager)
        {
            // Повторное нажатие в тот же кадр не кладёт предмет дважды
            if (hasBeenLooted)
                return;

            base.Interact(playerManager);

            hasBeenLooted = true;
            WorldState.MarkLooted(WorldId);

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
                    interactableUI.itemText.text = AshenMenu.Loc.T(weapon.itemName);

                if (interactableUI.itemImage != null && weapon.itemIcon != null)
                    interactableUI.itemImage.texture = weapon.itemIcon.texture;
            }

            if (playerManager.itemInteractableGameObject != null)
                playerManager.itemInteractableGameObject.SetActive(true);

            // Задания: «предмет подобран» (Серафима / задания)
            GameEvents.PickedUp(weapon != null ? weapon.itemName : name, gameObject);

            Destroy(gameObject);
        }
    }
}
