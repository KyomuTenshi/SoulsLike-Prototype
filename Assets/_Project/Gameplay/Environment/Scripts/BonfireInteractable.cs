using UnityEngine;

namespace SG {
    // EP104: костёр. В стиле NieR это точка доступа (Access Point): первое взаимодействие её включает
    // (свечение, звук, надпись ACCESS POINT ACTIVATED), дальше — сохранение: здоровье и расходники восполняются,
    // игра записывается в файл. Уровня у костра нет — он растёт сам от опыта (PlayerStatsManager).
    // Класс не переименован, чтобы ссылки в префабах сохранились.
    public class BonfireInteractable : Interactable
    {
        [Header("Bonfire Teleport Transform")]
        public Transform bonfireTeleportTransform;

        [Header("Activation Status")]
        public bool hasBeenActivated;

        // В туториале — ParticleSystem. Здесь включается объект; пустое поле — ищется дочерний "Bonfire Flames"
        [Header("Access Point FX")]
        public GameObject activationFX;
        public GameObject fireFX;
        public AudioClip bonfireActivationSoundFX;
        public AudioClip saveSoundFX;

        [Header("Text")]
        public string activateText = "Активировать точку доступа";
        public string saveText = "Точка доступа: сохранить";
        public string activatedMessage = "ТОЧКА ДОСТУПА АКТИВИРОВАНА";
        public string savedMessage = "ИГРА СОХРАНЕНА";

        AudioSource audioSource;

        // Последняя точка доступа, у которой был игрок: здесь он появится после смерти (PlayerRespawn)
        public static BonfireInteractable LastUsed { get; private set; }

        // Куда ставить игрока при возрождении
        public Vector3 RespawnPosition => bonfireTeleportTransform != null
            ? bonfireTeleportTransform.position
            : transform.position + transform.forward * 1.5f;

        private void Awake()
        {
            if (fireFX == null)
            {
                Transform flames = transform.Find("Bonfire Flames");
                if (flames != null)
                    fireFX = flames.gameObject;
            }

            SetActivated(hasBeenActivated);

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1;
            }
        }

        // Вызывается и при загрузке сохранения: уже включённая точка горит без вспышки и надписи
        public void SetActivated(bool activated)
        {
            hasBeenActivated = activated;
            interactableText = activated ? saveText : activateText;

            if (fireFX != null)
                fireFX.SetActive(activated);
        }

        public override void Interact(PlayerManager playerManager)
        {
            LastUsed = this;

            if (hasBeenActivated)
            {
                RestAndSave(playerManager);
                return;
            }

            SetActivated(true);

            if (activationFX != null)
                Instantiate(activationFX, transform.position, Quaternion.identity);

            if (bonfireActivationSoundFX != null)
                audioSource.PlayOneShot(bonfireActivationSoundFX);

            ShowPopUp(activatedMessage);

            // Включение точки — тоже сохранение, как в NieR
            RestAndSave(playerManager, false);
        }

        void RestAndSave(PlayerManager playerManager, bool showMessage = true)
        {
            PlayerStatsManager stats = playerManager.playerStatsManager;
            if (stats != null && !stats.isDead)
                stats.HealPlayer(stats.maxHealth);

            PlayerInventoryManager inventory = playerManager.playerInventoryManager;
            if (inventory != null)
            {
                foreach (ConsumableItem consumable in inventory.consumableInventory)
                {
                    if (consumable != null)
                        consumable.currentItemAmount = consumable.maxItemAmount;
                }

                inventory.UpdateConsumableUI();
            }

            WorldSaveGameManager saveManager = WorldSaveGameManager.instance;
            if (saveManager != null)
                saveManager.SaveGame();
            else
                Debug.LogWarning("Access Point: на сцене нет WorldSaveGameManager — игра не сохранена");

            if (showMessage)
            {
                if (saveSoundFX != null)
                    audioSource.PlayOneShot(saveSoundFX);

                ShowPopUp(savedMessage);
            }
        }

        static void ShowPopUp(string message)
        {
            BonfireLitPopUpUI popUp = FindFirstObjectByType<BonfireLitPopUpUI>(FindObjectsInactive.Include);
            if (popUp != null)
                popUp.DisplayPopUp(message);
        }
    }
}
