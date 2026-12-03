using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Полоска здоровья над врагом (World Space Canvas). Появляется при уроне и прячется через несколько секунд.
    // EP129: за красной полоской тянется жёлтая (сколько здоровья только что потеряно), над ней — число урона.
    // В оригинале число урона — TMP_Text; здесь обычный Text шрифтом главного меню EIDOLON.
    public class UIEnemyHealthBar : MonoBehaviour
    {
        Slider slider;
        Camera mainCamera;
        float timeUntilBarIsHidden = 0;

        [Tooltip("Сколько секунд полоска видна после урона")]
        public float timeToHide = 3;

        [Header("Yellow Bar")]
        [Tooltip("Сколько секунд жёлтая полоска стоит на месте после удара, прежде чем догнать красную")]
        [SerializeField] float yellowBarTimer = 1;
        [Tooltip("Скорость, с которой жёлтая полоска догоняет красную (доля полной полоски в секунду)")]
        [SerializeField] float yellowBarSpeed = 0.6f;
        [SerializeField] Color yellowBarColor = new Color(1f, 0.8f, 0.1f);

        [Header("Damage Text")]
        [SerializeField] Text damageText;
        [SerializeField] Font damageFont;
        [SerializeField] Color damageTextColor = new Color(0.93f, 0.92f, 0.9f);
        [SerializeField] int currentDamageTaken;

        RectTransform yellowBarFill;
        float yellowValue;
        float yellowTimer;

        // В туториале — Start. Awake: EnemyStatsManager.Start может вызвать SetMaxHealth раньше Start полоски.
        private void Awake()
        {
            slider = GetComponentInChildren<Slider>(true);
            mainCamera = Camera.main;
            CreateYellowBar();
            CreateDamageText();
        }

        // В туториале жёлтая полоска и текст урона — отдельные объекты в новом префабе полоски.
        // Здесь они создаются из уже существующей полоски врага, префаб менять не нужно.
        void CreateYellowBar()
        {
            if (slider == null || slider.fillRect == null)
                return;

            RectTransform fill = slider.fillRect;
            GameObject yellow = new GameObject("Yellow Bar Fill", typeof(RectTransform), typeof(Image));
            yellowBarFill = yellow.GetComponent<RectTransform>();
            yellowBarFill.SetParent(fill.parent, false);
            // Под красной полоской: видна только та часть, где здоровья уже нет
            yellowBarFill.SetSiblingIndex(fill.GetSiblingIndex());
            yellowBarFill.anchorMin = fill.anchorMin;
            yellowBarFill.anchorMax = fill.anchorMax;
            yellowBarFill.offsetMin = fill.offsetMin;
            yellowBarFill.offsetMax = fill.offsetMax;
            yellowBarFill.pivot = fill.pivot;

            Image fillImage = fill.GetComponent<Image>();
            Image yellowImage = yellow.GetComponent<Image>();
            if (fillImage != null)
            {
                yellowImage.sprite = fillImage.sprite;
                yellowImage.type = fillImage.type;
            }
            yellowImage.color = yellowBarColor;
            yellowImage.raycastTarget = false;
        }

        void CreateDamageText()
        {
            if (damageText != null || slider == null)
                return;

            GameObject textObject = new GameObject("Damage Taken Text", typeof(RectTransform));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            rect.SetParent(sliderRect, false);
            // Число — слева над полоской
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 0);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(sliderRect.rect.width, Mathf.Max(sliderRect.rect.height * 2, 10));

            Text text = textObject.AddComponent<Text>();
            text.font = damageFont != null ? damageFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 1;
            text.resizeTextMaxSize = 72;
            text.alignment = TextAnchor.LowerLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = damageTextColor;
            text.raycastTarget = false;
            text.text = "";
            damageText = text;
        }

        public void SetHealth(int health)
        {
            if (slider == null)
                return;

            // Урон копится, пока полоска видна (серия ударов показывает общий урон)
            int damage = Mathf.RoundToInt(slider.value) - health;
            if (damage > 0)
            {
                currentDamageTaken = currentDamageTaken + damage;

                if (damageText != null)
                    damageText.text = currentDamageTaken.ToString();

                // EVERY TIME WE GET HIT, WE RENEW THE TIMER
                yellowTimer = yellowBarTimer;
            }

            slider.value = health;
            timeUntilBarIsHidden = timeToHide;
        }

        public void SetMaxHealth(int maxHealth)
        {
            if (slider == null)
                return;

            slider.maxValue = maxHealth;
            slider.value = maxHealth;
            yellowValue = maxHealth;
            UpdateYellowBar();
        }

        private void Update()
        {
            // В туториале после Destroy слайдера Update продолжал к нему обращаться (MissingReferenceException).
            if (slider == null)
                return;

            HandleYellowBar();

            timeUntilBarIsHidden = timeUntilBarIsHidden - Time.deltaTime;

            if (timeUntilBarIsHidden <= 0)
            {
                timeUntilBarIsHidden = 0;

                if (slider.gameObject.activeSelf)
                {
                    slider.gameObject.SetActive(false);
                    // RESETS DAMAGE TAKEN TEXT POP UP ON DISABLE
                    currentDamageTaken = 0;
                    if (damageText != null)
                        damageText.text = "";
                    yellowValue = slider.value;
                    UpdateYellowBar();
                }
            }
            else
            {
                if (!slider.gameObject.activeInHierarchy)
                {
                    slider.gameObject.SetActive(true);
                }
            }

            if (slider.value <= 0 && yellowValue <= 0)
            {
                Destroy(slider.gameObject);
                slider = null;
            }
        }

        // HOW LONG YOU WANT THE BAR TO WAIT BEFORE SUBTRACTING/EQUALIZING
        void HandleYellowBar()
        {
            if (yellowValue < slider.value)
            {
                // Лечение: жёлтая полоска сразу вровень с красной
                yellowValue = slider.value;
            }
            else if (yellowValue > slider.value)
            {
                if (yellowTimer > 0)
                {
                    yellowTimer = yellowTimer - Time.deltaTime;
                }
                else
                {
                    yellowValue = Mathf.MoveTowards(yellowValue, slider.value, slider.maxValue * yellowBarSpeed * Time.deltaTime);
                }
            }

            UpdateYellowBar();
        }

        void UpdateYellowBar()
        {
            if (yellowBarFill == null || slider == null || slider.maxValue <= 0)
                return;

            RectTransform fill = slider.fillRect;
            float fraction = Mathf.Clamp01((yellowValue - slider.minValue) / (slider.maxValue - slider.minValue));
            // Красная полоска Slider растягивает по якорям; жёлтая — так же, но по своему значению
            yellowBarFill.anchorMin = new Vector2(0, fill.anchorMin.y);
            yellowBarFill.anchorMax = new Vector2(fraction, fill.anchorMax.y);
            yellowBarFill.gameObject.SetActive(yellowValue > slider.value);
        }

        // Полоска всегда повёрнута к камере (в туториале поворачивалась вместе с врагом).
        private void LateUpdate()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            if (mainCamera != null)
                transform.rotation = mainCamera.transform.rotation;
        }
    }
}
