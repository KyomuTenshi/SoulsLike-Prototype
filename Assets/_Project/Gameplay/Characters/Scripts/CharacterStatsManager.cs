using UnityEngine;

namespace SG {
    public class CharacterStatsManager : MonoBehaviour
    {
        // Свой — чужой: персонажи одной команды не ранят друг друга и не выбирают друг друга целью
        [Header("Team I.D")]
        public int teamIDNumber = 0;

        public int maxHealth;
        public int currentHealth;

        [Header("STAT LEVELS")]
        public int healthLevel = 10;

        [Header("Poise")]
        public float totalPoiseDefence; //The TOTAL poise during damage calculation
        public float offensivePoiseBonus; //The poise you GAIN during an attack with a weapon
        public float armorPoiseBonus; //The poise you GAIN from wearing what ever you have equipped
        public float totalPoiseResetTime = 15;
        public float poiseResetTimer = 0;

        [Header("Armor Absorptions")]
        public float physicalDamageAbsorptionHead;
        public float physicalDamageAbsorptionBody;
        public float physicalDamageAbsorptionLegs;
        public float physicalDamageAbsorptionHands;

        public float fireDamageAbsorptionHead;
        public float fireDamageAbsorptionBody;
        public float fireDamageAbsorptionLegs;
        public float fireDamageAbsorptionHands;

        // EP126: весь урон, который наносит этот персонаж, умножается на эти проценты (100 — без изменений)
        [Header("Damage Type Modifiers")]
        public float physicalDamagePercentageModifier = 100;
        public float fireDamagePercentageModifier = 100;

        // EP126: входящий урон после брони дополнительно уменьшается на эти проценты (0 — без изменений)
        [Header("Damage Absorption Modifiers")]
        public float physicalAbsorptionPercentageModifier = 0;
        public float fireAbsorptionPercentageModifier = 0;

        // EP107: поглощение и устойчивость блока берутся у оружия, которым блокируют (SetBlockingAbsorptionsFromBlockingWeapon)
        [Header("Blocking Absorptions")]
        public float blockingPhysicalDamageAbsorption;
        public float blockingFireDamageAbsorption;
        public float blockingStabilityRating;

        public bool isDead;

        // Серафима: кто нанёс последний удар (пишет TakeDamageEffect / TakeBlockedDamageEffect)
        [HideInInspector] public CharacterManager lastAttacker;

        // Серафима: смерть персонажа (кто погиб, кто добил). Вызывает EnemyStatsManager.HandleDeath
        public static event System.Action<CharacterStatsManager, CharacterManager> Died;

        // Серафима: если задано и вернуло true — смерть отменяется (персонаж сам восстановил здоровье)
        public System.Func<bool> deathGuard;

        protected void RaiseDied()
        {
            Died?.Invoke(this, lastAttacker);
        }

        // EP103: звук получения урона
        CharacterSoundFXManager characterSoundFXManager;
        bool soundFXManagerSearched;

        protected void PlayDamageSoundFX()
        {
            if (!soundFXManagerSearched)
            {
                characterSoundFXManager = GetComponent<CharacterSoundFXManager>();
                soundFXManagerSearched = true;
            }

            if (characterSoundFXManager != null)
                characterSoundFXManager.PlayRandomDamageSoundFX();
        }

        protected virtual void Update()
        {
            HandlePoiseResetTimer();
        }

        // Общий урон для любого персонажа.
        // Здесь урон уменьшается бронёй и вычитается из здоровья; анимации и полоски здоровья — в наследниках.
        // EP107: урон, прошедший через блок. Без анимации (её играет AttemptBlock) и без звука попадания
        // (вместо него звучит удар о щит). Броня поглощает как обычно.
        public virtual void TakeDamageAfterBlock(int physicalDamage, int fireDamage)
        {
            if (isDead)
                return;

            currentHealth = currentHealth - CalculateDamageAfterAbsorption(physicalDamage, fireDamage);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
            }
        }

        public virtual void TakeDamage(int physicalDamage, int fireDamage, string damageAnimation = "Damage_01")
        {
            if (isDead)
                return;

            float finalDamage = CalculateDamageAfterAbsorption(physicalDamage, fireDamage); //+ magicDamage + lightningDamage + darkDamage

            PlayDamageSoundFX();

            currentHealth = Mathf.RoundToInt(currentHealth - finalDamage);

            Debug.Log("Total Damage Dealt is " + finalDamage);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
            }
        }

        // Урон без анимации реакции (удар, не пробивший стойкость).
        // В туториале этот метод теперь общий для игрока и врага; наследники дополняют его полосками здоровья.
        public virtual void TakeDamageNoAnimation(int physicalDamage, int fireDamage)
        {
            if (isDead)
                return;

            PlayDamageSoundFX();

            currentHealth = currentHealth - CalculateDamageAfterAbsorption(physicalDamage, fireDamage);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                isDead = true;
            }
        }

        // Урон после поглощения бронёй. Вынесено из TakeDamage: удар, который не сбивает (хватило стойкости),
        // идёт через TakeDamageNoAnimation, и без этого броня на нём не работала бы.
        protected int CalculateDamageAfterAbsorption(int physicalDamage, int fireDamage)
        {
            // Каждая часть брони поглощает свой процент от того, что прошло через предыдущие
            float totalPhysicalDamageAbsorption = 1 -
                (1 - physicalDamageAbsorptionHead / 100) *
                (1 - physicalDamageAbsorptionBody / 100) *
                (1 - physicalDamageAbsorptionLegs / 100) *
                (1 - physicalDamageAbsorptionHands / 100);

            float totalFireDamageAbsorption = 1 -
                (1 - fireDamageAbsorptionHead / 100) *
                (1 - fireDamageAbsorptionBody / 100) *
                (1 - fireDamageAbsorptionLegs / 100) *
                (1 - fireDamageAbsorptionHands / 100);

            // В туториале в лог выводится доля (0.44) со знаком "%" — переводим в проценты
            Debug.Log("Total Damage Absorption is " + totalPhysicalDamageAbsorption * 100 + "%");

            physicalDamage = Mathf.RoundToInt(physicalDamage - (physicalDamage * totalPhysicalDamageAbsorption));
            fireDamage = Mathf.RoundToInt(fireDamage - (fireDamage * totalFireDamageAbsorption));

            // EP126: модификаторы поглощения (кольца, эффекты) — после брони
            physicalDamage = Mathf.RoundToInt(physicalDamage - physicalDamage * (physicalAbsorptionPercentageModifier / 100));
            fireDamage = Mathf.RoundToInt(fireDamage - fireDamage * (fireAbsorptionPercentageModifier / 100));

            return physicalDamage + fireDamage;
        }

        // В туториале эти методы переезжают сюда из PlayerStatsManager и становятся public
        public int SetMaxHealthFromHealthLevel()
        {
            maxHealth = healthLevel * 10;
            return maxHealth;
        }

        // Стойкость восстанавливается до бонуса брони, если за totalPoiseResetTime секунд по персонажу не попали
        public virtual void HandlePoiseResetTimer()
        {
            if (poiseResetTimer > 0)
            {
                poiseResetTimer = poiseResetTimer - Time.deltaTime;
            }
            else
            {
                totalPoiseDefence = armorPoiseBonus;
            }
        }
    }
}
