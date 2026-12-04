using AshenMenu;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Нет в оригинале: уровень, опыт и деньги в стиле NieR — «Lv 3» рядом с именем, тонкая полоска опыта
    // под здоровьем и счётчик денег (G). При повышении уровня подпись коротко вспыхивает, звучит печать.
    public class PlayerProgressUI : MonoBehaviour
    {
        public Text levelText;
        public Slider experienceBar;
        public Text goldText;
        public CanvasGroup levelUpFlash;
        public AudioSource audioSource;
        public AudioClip levelUpSound;

        PlayerStatsManager playerStats;

        void OnEnable()
        {
            PlayerStatsManager.ProgressChanged += Refresh;
            PlayerStatsManager.LeveledUp += OnLeveledUp;
        }

        void OnDisable()
        {
            PlayerStatsManager.ProgressChanged -= Refresh;
            PlayerStatsManager.LeveledUp -= OnLeveledUp;
        }

        void Start()
        {
            playerStats = FindFirstObjectByType<PlayerStatsManager>();

            if (levelUpFlash != null)
                levelUpFlash.alpha = 0;

            if (playerStats != null)
                Refresh(playerStats);
        }

        void Refresh(PlayerStatsManager stats)
        {
            if (levelText != null)
                levelText.text = Loc.T("Ур. ") + stats.playerLevel;

            if (experienceBar != null)
            {
                experienceBar.maxValue = Mathf.Max(1, stats.ExperienceToNextLevel);
                experienceBar.value = stats.currentExperience;
            }

            if (goldText != null)
                goldText.text = stats.gold + Loc.T(" З");
        }

        void OnLeveledUp(PlayerStatsManager stats)
        {
            if (audioSource != null && levelUpSound != null)
                audioSource.PlayOneShot(levelUpSound);

            if (levelUpFlash != null)
            {
                StopAllCoroutines();
                StartCoroutine(Flash());
            }
        }

        IEnumerator Flash()
        {
            for (float t = 0; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                levelUpFlash.alpha = t / 0.15f;
                yield return null;
            }

            levelUpFlash.alpha = 1;
            yield return new WaitForSecondsRealtime(1.4f);

            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                levelUpFlash.alpha = 1 - t / 0.6f;
                yield return null;
            }

            levelUpFlash.alpha = 0;
        }
    }
}
