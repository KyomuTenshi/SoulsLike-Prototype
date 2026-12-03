using UnityEngine;

namespace SG {
    public class PlayerStatsManager : CharacterStatsManager
    {
        PlayerManager playerManager;

        HealthBar healthBar;

        // Нет в оригинале (там души и уровень у костра): опыт и деньги в стиле NieR.
        // Набрал опыта на уровень — уровень растёт сам, здоровье увеличивается и восстанавливается.
        [Header("Level")]
        public int playerLevel = 1;
        public int currentExperience;
        [Tooltip("Опыт до 2-го уровня; дальше растёт на levelExperienceGrowth за уровень")]
        public int baseExperienceToLevel = 100;
        public float levelExperienceGrowth = 1.25f;
        [Tooltip("Сколько уровней здоровья (по 10 HP) даёт каждый уровень")]
        public int healthLevelsPerLevel = 1;

        [Header("Gold")]
        public int gold;

        public int ExperienceToNextLevel => Mathf.RoundToInt(baseExperienceToLevel * Mathf.Pow(levelExperienceGrowth, playerLevel - 1));

        public static event System.Action<PlayerStatsManager> ProgressChanged;
        public static event System.Action<PlayerStatsManager> LeveledUp;
        PlayerAnimatorManager animatorHandler;

        private void Awake()
        {
            playerManager = GetComponent<PlayerManager>();
            healthBar = FindFirstObjectByType<HealthBar>();
            animatorHandler = GetComponentInChildren<PlayerAnimatorManager>();
        }

        void Start()
        {
            maxHealth = SetMaxHealthFromHealthLevel();
            currentHealth = maxHealth;

            if (healthBar != null)
            {
                healthBar.SetMaxHealth(maxHealth);
                healthBar.SetCurrentHealth(currentHealth);
            }
        }

        // Во время действия (атака, ролл) стойкость не сбрасывается, иначе пропал бы бонус атаки
        public override void HandlePoiseResetTimer()
        {
            if (poiseResetTimer > 0)
            {
                poiseResetTimer = poiseResetTimer - Time.deltaTime;
            }
            else if (poiseResetTimer <= 0 && !playerManager.isInteracting)
            {
                totalPoiseDefence = armorPoiseBonus;
            }
        }

        // Мёртвый персонаж урон не получает: иначе Damage_01 прерывал анимацию смерти.
        public override void TakeDamage(int physicalDamage, int fireDamage, string damageAnimation = "Damage_01")
        {
            // Неуязвимость в ролле: флаг включают события клипа Roll.
            if (playerManager.isInvulnerable)
                return;

            if (isDead)
                return;

            // Броня и вычитание здоровья — в CharacterStatsManager
            base.TakeDamage(physicalDamage, fireDamage, damageAnimation);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                animatorHandler.PlayTargetAnimation("Death_02", true);
                isDead = true;
            }
            else
            {
                animatorHandler.PlayTargetAnimation(damageAnimation, true);
            }

            UpdateHealthBar();
        }

        public override void TakePoisonDamage(int damage)
        {
            if (isDead)
                return;

            base.TakePoisonDamage(damage);
            UpdateHealthBar();

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
                animatorHandler.PlayTargetAnimation("Death_02", true);
            }
        }

        public override void TakeDamageAfterBlock(int physicalDamage, int fireDamage)
        {
            if (isDead)
                return;

            base.TakeDamageAfterBlock(physicalDamage, fireDamage);
            UpdateHealthBar();

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
                animatorHandler.PlayTargetAnimation("Death_02", true);
            }
        }

        // Фляга и предметы восстановления
        public void HealPlayer(int healAmount)
        {
            currentHealth = currentHealth + healAmount;

            if (currentHealth > maxHealth)
            {
                currentHealth = maxHealth;
            }

            UpdateHealthBar();
        }

        // Урон без анимации: удар, который не сбил игрока, потому что хватило стойкости.
        public override void TakeDamageNoAnimation(int physicalDamage, int fireDamage)
        {
            // Без этой проверки с появлением стойкости удары проходили бы сквозь неуязвимость ролла
            if (playerManager.isInvulnerable)
                return;

            if (isDead)
                return;

            // EP103: звук попадания (в базовом классе, но этот метод его не вызывает)
            PlayDamageSoundFX();

            // Броня работает и для ударов, которые не сбивают (в туториале здесь урон без поглощения)
            currentHealth = currentHealth - CalculateDamageAfterAbsorption(physicalDamage, fireDamage);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
            }

            UpdateHealthBar();
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0 || isDead)
                return;

            currentExperience += amount;

            bool leveled = false;
            while (currentExperience >= ExperienceToNextLevel)
            {
                currentExperience -= ExperienceToNextLevel;
                playerLevel++;
                healthLevel += healthLevelsPerLevel;
                leveled = true;
            }

            if (leveled)
            {
                maxHealth = SetMaxHealthFromHealthLevel();
                currentHealth = maxHealth;

                if (healthBar != null)
                    healthBar.SetMaxHealth(maxHealth);

                UpdateHealthBar();
                LeveledUp?.Invoke(this);
            }

            ProgressChanged?.Invoke(this);
        }

        // После загрузки сохранения: полоска здоровья и счётчики уровня/денег
        public void RefreshHUD()
        {
            if (healthBar != null)
                healthBar.SetMaxHealth(maxHealth);

            UpdateHealthBar();
            ProgressChanged?.Invoke(this);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
                return;

            gold += amount;
            ProgressChanged?.Invoke(this);
        }

        void UpdateHealthBar()
        {
            if (healthBar != null)
                healthBar.SetCurrentHealth(currentHealth);
        }
    }
}
