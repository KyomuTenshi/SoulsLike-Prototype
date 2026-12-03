using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Сколько яда ещё осталось вывести: видна, пока персонаж отравлен
    public class PoisonAmountBar : MonoBehaviour
    {
        public Slider slider;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.maxValue = 100;
            slider.value = 100;
        }

        private void Start()
        {
            gameObject.SetActive(false);
        }

        public void SetPoisonAmount(int poisonAmount)
        {
            slider.value = poisonAmount;
        }
    }
}
