using UnityEngine;

namespace SG {
    public class EnemyStatsManager : CharacterStatsManager
    {
        EnemyManager enemyManager;
        EnemyAnimatorManager enemyAnimatorManager;

        public UIEnemyHealthBar enemyHealthBar;

        // В оригинале — души (soulsAwardedOnDeath). В стиле NieR — опыт и деньги
        [Header("Rewards")]
        public int experienceAwardedOnDeath = 50;
        public int goldAwardedOnDeath = 30;

        // Босс: вместо полоски над головой — полоска внизу экрана (UIBossHealthBar через EnemyBossManager)
        public bool isBoss;
        EnemyBossManager enemyBossManager;

        // Души (EP), стамина (EP110), босс и его полоска внизу экрана придут вместе с этими механиками

        private void Awake()
        {
            enemyManager = GetComponent<EnemyManager>();
            enemyAnimatorManager = GetComponentInChildren<EnemyAnimatorManager>();
            enemyBossManager = GetComponent<EnemyBossManager>();
            maxHealth = SetMaxHealthFromHealthLevel();
            currentHealth = maxHealth;
        }

        void Start()
        {
            if (!isBoss && enemyHealthBar != null)
                enemyHealthBar.SetMaxHealth(maxHealth);
        }

        // Полоска над головой. В туториале обновляется только в TakeDamage; вынесено в метод,
        // чтобы удар, не пробивший стойкость (TakeDamageNoAnimation), тоже её обновлял.
        private void UpdateHealthBar()
        {
            if (!isBoss)
            {
                if (enemyHealthBar != null)
                    enemyHealthBar.SetHealth(currentHealth);
            }
            else if (enemyBossManager != null)
            {
                enemyBossManager.UpdateBossHealthBar(currentHealth, maxHealth);
            }
        }

        // Мёртвый враг урон не получает: иначе Damage_01 прерывал анимацию смерти.
        public override void TakeDamage(int physicalDamage, int fireDamage, string damageAnimation = "Damage_01")
        {
            if (isDead)
                return;

            // Броня и вычитание здоровья — в CharacterStatsManager
            base.TakeDamage(physicalDamage, fireDamage, damageAnimation);

            UpdateHealthBar();

            if (currentHealth <= 0)
            {
                HandleDeath();
            }
            else if (!enemyManager.isPhaseShifting)
            {
                // Смену фазы босса удар не прерывает
                enemyAnimatorManager.PlayTargetAnimation(damageAnimation, true);
            }
        }

        private void HandleDeath()
        {
            currentHealth = 0;
            enemyAnimatorManager.PlayTargetAnimation("Death_02", true);
            isDead = true;

            if (isBoss && enemyBossManager != null)
                enemyBossManager.OnBossDefeated();
        }

        public override void TakeDamageAfterBlock(int physicalDamage, int fireDamage)
        {
            if (isDead)
                return;

            base.TakeDamageAfterBlock(physicalDamage, fireDamage);
            UpdateHealthBar();

            if (currentHealth <= 0)
                HandleDeath();
        }

        public override void TakePoisonDamage(int damage)
        {
            if (isDead)
                return;

            base.TakePoisonDamage(damage);
            UpdateHealthBar();

            if (currentHealth <= 0)
            {
                HandleDeath();
            }
        }

        // Урон, не пробивший стойкость: без анимации реакции
        public override void TakeDamageNoAnimation(int physicalDamage, int fireDamage)
        {
            if (isDead)
                return;

            base.TakeDamageNoAnimation(physicalDamage, fireDamage);

            UpdateHealthBar();

            if (isDead)
                HandleDeath();
        }
    }
}
