using System.Collections.Generic;
using UnityEngine;

namespace SG {
    public class WorldEventManager : MonoBehaviour
    {
        public List<FogWall> fogWalls;
        public UIBossHealthBar bossHealthBar;
        public EnemyBossManager boss;

        public bool bossFightIsActive;      //Is currently fighting boss
        public bool bossHasBeenAwakened;    //Woke the boss/watched cutscene but died during fight
        public bool bossHasBeenDefeated;    //Boss has been defeated

        private void Awake()
        {
            bossHealthBar = FindFirstObjectByType<UIBossHealthBar>();
        }

        public void ActivateBossFight()
        {
            // В туториале без проверок: триггер срабатывал бы на каждый коллайдер игрока и после победы над боссом
            if (bossFightIsActive || bossHasBeenDefeated)
                return;

            bossFightIsActive = true;
            bossHasBeenAwakened = true;

            if (bossHealthBar != null)
                bossHealthBar.SetUIHealthBarToActive();

            // В туториале босс замечает игрока только взглядом: сидящий босс ждал, пока к нему подойдут вплотную
            if (boss != null)
                boss.WakeUp(FindFirstObjectByType<PlayerStatsManager>());

            if (WorldMusic.Instance != null)
                WorldMusic.Instance.PlayBoss();

            foreach (var fogWall in fogWalls)
            {
                if (fogWall != null)
                    fogWall.ActivateFogWall();
            }
        }

        public void BossHasBeenDefeated()
        {
            if (bossHasBeenDefeated)
                return;

            bossHasBeenDefeated = true;
            bossFightIsActive = false;

            // Титры с авторами ассетов (через несколько секунд после победы)
            CreditsRoll.Show();

            if (WorldMusic.Instance != null)
                WorldMusic.Instance.PlayExploration();

            // В туториале полоска босса после победы оставалась на экране
            if (bossHealthBar != null)
                bossHealthBar.SetHealthBarToInactive();

            // Босс побеждён — туман на входе тоже рассеивается, как в Dark Souls
            foreach (PassThroughFogWall entrance in FindObjectsByType<PassThroughFogWall>(FindObjectsSortMode.None))
            {
                entrance.gameObject.SetActive(false);
            }

            foreach (var fogWall in fogWalls)
            {
                if (fogWall != null)
                    fogWall.DeactivateFogWall();
            }
        }
    }
}
