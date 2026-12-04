using UnityEngine;

namespace SG {
    public class EnemyBossManager : MonoBehaviour
    {
        public string bossName;

        UIBossHealthBar bossHealthBar;
        EnemyStatsManager enemyStats;
        EnemyAnimatorManager enemyAnimatorManager;
        BossCombatStanceState bossCombatStanceState;

        [Header("Second Phase FX")]
        public GameObject particleFX;

        private void Awake()
        {
            bossHealthBar = FindFirstObjectByType<UIBossHealthBar>();
            enemyStats = GetComponent<EnemyStatsManager>();
            enemyAnimatorManager = GetComponentInChildren<EnemyAnimatorManager>();
            bossCombatStanceState = GetComponentInChildren<BossCombatStanceState>();
        }

        private void Start()
        {
            // В туториале без проверки: если полоски босса нет на сцене, здесь был бы NullReferenceException
            if (bossHealthBar == null)
                return;

            bossHealthBar.SetBossName(bossName);
            bossHealthBar.SetBossMaxHealth(enemyStats.maxHealth);
        }

        public void UpdateBossHealthBar(int currentHealth, int maxHealth)
        {
            if (bossHealthBar != null)
                bossHealthBar.SetBossCurrentHealth(currentHealth);

            // В туториале без проверки bossCombatStanceState: без неё босс без BossCombatStanceState ломался.
            // Смена фазы и при смертельном ударе не нужна — босс уже умирает.
            if (bossCombatStanceState != null && currentHealth > 0
                && currentHealth <= maxHealth / 2 && !bossCombatStanceState.hasPhaseShifted)
            {
                bossCombatStanceState.hasPhaseShifted = true;
                ShiftToSecondPhase();
            }
        }

        // Бой начался (игрок прошёл сквозь туман или вошёл в зону) — босс замечает игрока и встаёт
        public void WakeUp(CharacterStatsManager target)
        {
            EnemyManager enemyManager = GetComponent<EnemyManager>();

            if (enemyManager != null)
                enemyManager.NoticeAttacker(target);
        }

        // Босс умер: бой окончен, полоска скрывается, туманные стены исчезают.
        // В туториале BossHasBeenDefeated никто не вызывает — после победы с арены нельзя было выйти.
        public void OnBossDefeated()
        {
            WorldEventManager worldEventManager = FindFirstObjectByType<WorldEventManager>();

            if (worldEventManager != null)
                worldEventManager.BossHasBeenDefeated();
            else if (bossHealthBar != null)
                bossHealthBar.SetHealthBarToInactive();
        }

        public void ShiftToSecondPhase()
        {
            //PLAY AN ANIMATION W/ AN EVENT THAT TRIGGERS PARTICLE FX/WEAPON FX
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsInvulnerable, true);
            enemyAnimatorManager.anim.SetBool(AnimatorParams.IsPhaseShifting, true);
            enemyAnimatorManager.PlayTargetAnimation("Phase Shift", true);
            //SWITCH ATTACK ACTIONS
            bossCombatStanceState.hasPhaseShifted = true;
        }
    }
}
