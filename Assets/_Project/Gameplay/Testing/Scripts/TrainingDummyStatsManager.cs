using UnityEngine;

namespace SG {
    // Нет в оригинале: здоровье манекена. Как у врага — реакция на удар и смерть,
    // а через respawnDelay секунд после смерти манекен восстанавливается, чтобы проверять дальше.
    public class TrainingDummyStatsManager : CharacterStatsManager
    {
        CharacterAnimatorManager animatorManager;

        [Tooltip("Через сколько секунд после смерти манекен встаёт с полным здоровьем (0 — не встаёт)")]
        public float respawnDelay = 3f;
        float respawnTimer;

        private void Awake()
        {
            animatorManager = GetComponentInChildren<CharacterAnimatorManager>();
        }

        private void Start()
        {
            maxHealth = SetMaxHealthFromHealthLevel();
            currentHealth = maxHealth;
        }

        protected override void Update()
        {
            base.Update();

            if (!isDead || respawnDelay <= 0)
                return;

            respawnTimer += Time.deltaTime;

            if (respawnTimer >= respawnDelay)
            {
                respawnTimer = 0;
                isDead = false;
                currentHealth = maxHealth;
                animatorManager.PlayTargetAnimation("Empty", false);
            }
        }

        public override void TakeDamage(int physicalDamage, int fireDamage, string damageAnimation = "Damage_01")
        {
            if (isDead)
                return;

            base.TakeDamage(physicalDamage, fireDamage, damageAnimation);

            if (isDead)
                animatorManager.PlayTargetAnimation("Death_02", true);
            else
                animatorManager.PlayTargetAnimation(damageAnimation, true);
        }

        public override void TakeDamageNoAnimation(int physicalDamage, int fireDamage)
        {
            base.TakeDamageNoAnimation(physicalDamage, fireDamage);

            if (isDead)
                animatorManager.PlayTargetAnimation("Death_02", true);
        }
    }
}
