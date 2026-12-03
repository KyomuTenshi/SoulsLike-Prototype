using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Шкала накопления яда: видна, только пока яд копится
    public class PoisonBuildUpBar : MonoBehaviour
    {
        public Slider slider;

        // Slider берётся в Awake (в туториале — в Start): PlayerEffectsManager может обратиться к шкале раньше
        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.maxValue = 100;
            slider.value = 0;
        }

        private void Start()
        {
            gameObject.SetActive(false);
        }

        public void SetPoisonBuildUpAmount(int currentPoisonBuildup)
        {
            slider.value = currentPoisonBuildup;
        }
    }
}
