using UnityEngine;

namespace SG {
    // Серафима: запоминает, как играет игрок (агрессия, осторожность, «трудно»).
    // Ничего не меняет в коде игрока — только наблюдает за PlayerManager и здоровьем.
    [RequireComponent(typeof(PlayerManager))]
    public class PlayerStyleTracker : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] float aggression = 0.5f;
        [Range(0f, 1f)] [SerializeField] float caution = 0.5f;
        [Range(0f, 1f)] [SerializeField] float struggle = 0f;

        [Tooltip("Как быстро меняются оценки (0..1)")]
        [SerializeField] float adaptRate = 0.15f;
        [Tooltip("Дальше этого от врагов, которые его атакуют, игрок «отступает»")]
        [SerializeField] float backOffDistance = 6f;
        [SerializeField] float backOffSeconds = 2f;
        [SerializeField] float enemySenseRadius = 14f;

        PlayerManager player;
        CharacterStatsManager stats;
        bool wasAttacking, wasInvulnerable;
        int lastHealth;
        float farSince = -1f;
        float nextBackOffReport;
        readonly Collider[] hits = new Collider[32];

        public float Aggression => aggression;
        public float Caution => caution;
        public float Struggle => struggle;

        public float HealthNormalized =>
            stats != null && stats.maxHealth > 0 ? Mathf.Clamp01((float)stats.currentHealth / stats.maxHealth) : 1f;

        void Awake()
        {
            player = GetComponent<PlayerManager>();
            stats = GetComponent<CharacterStatsManager>();
        }

        void Start()
        {
            lastHealth = stats != null ? stats.currentHealth : 0;
        }

        void Update()
        {
            if (stats == null || stats.isDead)
                return;

            // Начал удар
            if (player.isAttacking && !wasAttacking)
                ReportAttack();
            wasAttacking = player.isAttacking;

            // Перекат / шаг назад (неуязвимость без атаки)
            if (player.isInvulnerable && !wasInvulnerable && !player.isAttacking)
                ReportDodge();
            wasInvulnerable = player.isInvulnerable;

            // Получил урон
            if (stats.currentHealth < lastHealth)
                ReportDamaged((float)(lastHealth - stats.currentHealth) / Mathf.Max(1, stats.maxHealth));
            lastHealth = stats.currentHealth;

            TrackBackOff();

            // «Трудно» постепенно остывает
            struggle = Mathf.MoveTowards(struggle, 0f, 0.02f * Time.deltaTime);
        }

        public void ReportAttack()  { Nudge(ref aggression, 1f); Nudge(ref caution, 0f); }
        public void ReportDodge()   { Nudge(ref caution, 1f); }
        public void ReportBackOff() { Nudge(ref caution, 1f); Nudge(ref aggression, 0f); }

        public void ReportDamaged(float fraction)
        {
            struggle = Mathf.Clamp01(struggle + fraction * 1.5f);
        }

        void Nudge(ref float value, float target)
        {
            value = Mathf.Lerp(value, target, adaptRate);
        }

        // Игрок держится далеко от врагов, которые его преследуют
        void TrackBackOff()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, enemySenseRadius, hits);
            bool engaged = false;
            float nearest = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                EnemyManager enemy = hits[i].GetComponentInParent<EnemyManager>();
                if (enemy == null || enemy.currentTarget != stats || enemy.characterStatsManager.isDead)
                    continue;

                engaged = true;
                nearest = Mathf.Min(nearest, Vector3.Distance(transform.position, enemy.transform.position));
            }

            if (!engaged || nearest < backOffDistance)
            {
                farSince = -1f;
                return;
            }

            if (farSince < 0f)
                farSince = Time.time;

            if (Time.time - farSince >= backOffSeconds && Time.time >= nextBackOffReport)
            {
                ReportBackOff();
                nextBackOffReport = Time.time + backOffSeconds;
            }
        }
    }
}
