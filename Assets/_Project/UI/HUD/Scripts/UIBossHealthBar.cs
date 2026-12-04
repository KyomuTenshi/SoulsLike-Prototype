using AshenMenu;
using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Полоска здоровья босса внизу экрана: имя босса и его здоровье.
    public class UIBossHealthBar : MonoBehaviour
    {
        // Как в туториале — UnityEngine.UI.Text (шрифт Cinzel из меню EIDOLON)
        public Text bossName;
        public Slider slider;

        private void Awake()
        {
            slider = GetComponentInChildren<Slider>(true);
            bossName = GetComponentInChildren<Text>(true);
        }

        private void Start()
        {
            SetHealthBarToInactive();
        }

        public void SetBossName(string name)
        {
            // Заглавными вразрядку: «Х Р А Н И Т Е Л Ь   Р У И Н» (между словами — тройной пробел)
            string upper = Loc.T(name).ToUpperInvariant();
            bossName.text = string.Join("   ", System.Array.ConvertAll(upper.Split(' '), w => string.Join(" ", w.ToCharArray())));
        }

        public void SetUIHealthBarToActive()
        {
            slider.gameObject.SetActive(true);
            // В туториале прячется и показывается только слайдер, а имя босса оставалось на экране всегда
            bossName.gameObject.SetActive(true);
        }

        public void SetHealthBarToInactive()
        {
            slider.gameObject.SetActive(false);
            bossName.gameObject.SetActive(false);
        }

        public void SetBossMaxHealth(int maxHealth)
        {
            slider.maxValue = maxHealth;
            slider.value = maxHealth;
        }

        public void SetBossCurrentHealth(int currentHealth)
        {
            slider.value = currentHealth;
        }
    }
}
