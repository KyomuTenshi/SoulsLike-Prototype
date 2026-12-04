using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace SG {
    public enum SeraphimaAction { None, LightAttack, Shield, Heal, Distract }

    // Серафима: «мозг» поверх компаньона проекта.
    // Движение, анимации и погоня остаются на состояниях компаньона (CompanionState*),
    // а решения в бою она принимает сама — игрок ею не управляет.
    //
    // Как она решает:
    //  1) Раз в roleInterval секунд выбирает «роль» — чем ей сейчас заниматься: огонь, щит, лечение или отвлечение.
    //     Роль зависит от её характера (смелость, сострадание, озорство, осторожность),
    //     от того, как играет Эйден (PlayerStyleTracker: агрессия, осторожность, «трудно»),
    //     от боя (сколько врагов, кто на кого идёт, сколько у Эйдена здоровья) и от отношения к нему.
    //     Текущая роль держится, пока другая не станет заметно выгоднее, — так её поведение выглядит осмысленным.
    //  2) Каждые thinkInterval секунд применяет действие роли, если хватает энергии и прошла перезарядка.
    //     Если действие роли недоступно, может сделать другое — если оно сейчас действительно нужно.
    //
    // Лечит только при отношении >= 20. Ниже -30 не помогает совсем; при -100 улетает от Эйдена и ждёт там.
    [RequireComponent(typeof(EnemyManager))]
    public class SeraphimaBrain : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] PlayerStyleTracker style;
        [SerializeField] SeraphimaVoice voice;
        [SerializeField] SeraphimaRelationship relationship;
        [SerializeField] SeraphimaMoveToPointState moveToPointState;
        [SerializeField] State idleState;

        [Header("Заклинания (ассеты проекта)")]
        [SerializeField] ProjectileSpell attackSpell;
        [SerializeField] HealingSpell healSpell;

        [Header("Характер (0..1)")]
        [Tooltip("Смелость: охотнее бьёт сама, а не прикрывает")]
        [Range(0f, 1f)] [SerializeField] float courage = 0.6f;
        [Tooltip("Сострадание: раньше лечит и защищает Эйдена")]
        [Range(0f, 1f)] [SerializeField] float compassion = 0.7f;
        [Tooltip("Озорство: любит дразнить врагов и отвлекать их на себя")]
        [Range(0f, 1f)] [SerializeField] float mischief = 0.5f;
        [Tooltip("Осторожность: бережёт энергию, выбирает дешёвые действия")]
        [Range(0f, 1f)] [SerializeField] float prudence = 0.4f;

        [Header("Бой")]
        [SerializeField] LayerMask characterMask = ~0;
        [SerializeField] float senseRadius = 15f;
        [SerializeField] float attackRange = 12f;
        [Tooltip("Насколько щит уменьшает урон по Эйдену, %")]
        [SerializeField] float shieldAbsorption = 70f;
        [SerializeField] float shieldSeconds = 3f;
        [SerializeField] float stunSeconds = 2.5f;
        [SerializeField] float thinkInterval = 0.25f;
        [Tooltip("Как часто она пересматривает роль, с")]
        [SerializeField] float roleInterval = 1.5f;
        [Tooltip("Насколько другая роль должна быть выгоднее, чтобы она её сменила")]
        [SerializeField] float roleStickiness = 0.15f;

        [Header("Уход при отношении -100")]
        [Tooltip("Как далеко от Эйдена она улетает")]
        [SerializeField] float leaveDistance = 35f;
        [SerializeField] float leaveFlightSeconds = 2.5f;
        [SerializeField] float leaveFlightHeight = 6f;
        [SerializeField] Color leaveColor = new Color(0.55f, 0.1f, 0.9f);

        [Header("Стоимость энергии")]
        [SerializeField] float costLight = 15f, costShield = 30f, costHeal = 40f, costDistract = 20f;

        [Header("Перезарядка, с")]
        [SerializeField] float cdLight = 1.5f, cdShield = 8f, cdHeal = 12f, cdDistract = 10f;

        [Header("Свет эффектов")]
        [SerializeField] Color shieldColor = new Color(0.4f, 0.7f, 1f);
        [SerializeField] Color distractColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] Color stunColor = new Color(0.7f, 0.4f, 1f);

        EnemyManager self;
        EnemyStatsManager selfStats;
        EnemyAnimatorManager animatorManager;
        CompanionSpellCaster caster;
        SeraphimaEnergy energy;

        float nextThink, nextRoleCheck, stunnedUntil;
        float readyLight, readyShield, readyHeal, readyDistract;
        float baseLeash, baseReturn;
        int lastHealth;
        readonly Collider[] hits = new Collider[32];
        readonly float[] desire = new float[5]; // по индексу SeraphimaAction

        public bool IsStunned => Time.time < stunnedUntil;
        public SeraphimaAction LastAction { get; private set; }

        // Чем она сейчас занимается (выбрала сама) и почему — внутреннее состояние, игроку не показывается
        public SeraphimaAction Role { get; private set; } = SeraphimaAction.None;
        public string RoleReason { get; private set; } = "";
        public event System.Action<SeraphimaAction> RoleChanged;

        public bool CanHeal => relationship == null || relationship.CanHeal;
        public bool CanHelp => relationship == null || relationship.CanHelp;
        // Улетела (или летит) от Эйдена
        public bool IsAway { get; private set; }
        public bool IsFlying { get; private set; }
        public bool ShieldActive { get; private set; }

        CharacterManager Host => self.companion;
        CharacterStatsManager HostStats => Host != null ? Host.characterStatsManager : null;

        void Awake()
        {
            self = GetComponent<EnemyManager>();
            selfStats = GetComponent<EnemyStatsManager>();
            animatorManager = GetComponentInChildren<EnemyAnimatorManager>();
            caster = GetComponent<CompanionSpellCaster>();
            energy = GetComponent<SeraphimaEnergy>();

            baseLeash = self.maxDistanceFromCompanion;
            baseReturn = self.returnDistanceFromCompanion;

            // Серафима не умирает: удар, который убил бы, только оглушает
            if (selfStats != null)
                selfStats.deathGuard = PreventDeath;

            // Мысли о действиях Эйдена. Обычно их ставит Setup In Test Location; здесь — на случай сцены, настроенной раньше.
            if (GetComponent<SeraphimaCommentator>() == null && GetComponent<SeraphimaVoice>() != null)
                gameObject.AddComponent<SeraphimaCommentator>();
        }

        void Start()
        {
            lastHealth = selfStats != null ? selfStats.currentHealth : 0;
        }

        void Update()
        {
            if (selfStats == null || Host == null)
                return;

            // Любой удар по ней — оглушение, здоровье сразу возвращается
            if (selfStats.currentHealth < lastHealth)
            {
                selfStats.currentHealth = selfStats.maxHealth;
                if (selfStats.enemyHealthBar != null)
                    selfStats.enemyHealthBar.SetHealth(selfStats.currentHealth);
                if (!IsStunned)
                    Stun(stunSeconds);
            }
            lastHealth = selfStats.currentHealth;

            UpdateAbandon();
            if (IsAway)
                return; // далеко и обижена: ничего не делает

            UpdateLeash();

            // Ниже -30 она в бой за Эйдена не вступает: просто идёт следом
            if (!CanHelp && self.currentTarget != null)
                self.currentTarget = null;

            if (IsStunned || self.isInteracting || Time.time < nextThink)
                return;

            nextThink = Time.time + thinkInterval;
            Think();
        }

        // Чем хуже отношение, тем дальше она держится от Эйдена
        void UpdateLeash()
        {
            float extra = 0f;
            if (relationship != null)
            {
                if (relationship.Tier == RelationshipTier.Hostile) extra = 3f;
                else if (relationship.Tier == RelationshipTier.Wary) extra = 1f;
            }

            self.returnDistanceFromCompanion = baseReturn + extra;
            self.maxDistanceFromCompanion = baseLeash + extra;
        }

        // ---------- Уход при отношении -100 ----------

        void UpdateAbandon()
        {
            bool abandoned = relationship != null && relationship.Abandoned;
            if (abandoned && !IsAway)
                StartCoroutine(FlyAway());
            else if (!abandoned && IsAway && !IsFlying)
                ComeBack();
        }

        IEnumerator FlyAway()
        {
            IsAway = true;
            IsFlying = true;
            self.currentTarget = null;
            LastAction = SeraphimaAction.None;
            SetRole(SeraphimaAction.None, "", false);
            // Поводок не тянет её обратно
            self.maxDistanceFromCompanion = float.MaxValue;

            Vector3 start = transform.position;
            Vector3 landing = FindLeavePoint(start);
            FaceTo(landing);

            // В полёте состояния компаньона не работают (иначе она «бежала» бы по воздуху)
            self.currentState = null;

            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;
            if (animatorManager != null)
            {
                animatorManager.anim.SetFloat("Vertical", 0f);
                animatorManager.anim.SetFloat("Horizontal", 0f);
            }

            Light glow = CreateLight(transform, leaveColor, 6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.1f, leaveFlightSeconds))
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(start, landing, e) + Vector3.up * Mathf.Sin(Mathf.PI * t) * leaveFlightHeight;
                yield return null;
            }
            transform.position = landing;
            if (glow != null)
                Destroy(glow.gameObject);

            if (controller != null)
                controller.enabled = true;

            Debug.Log($"[Seraphima] Отношение {relationship.Trust:0}: улетела, до Эйдена {Vector3.Distance(landing, Host.transform.position):0} м");

            // Стоит на месте: «иди в точку» с бесконечным ожиданием в точке приземления
            if (moveToPointState != null)
            {
                moveToPointState.Begin(landing, float.PositiveInfinity);
                self.currentState = moveToPointState;
            }
            else
            {
                self.currentState = idleState;
            }
            IsFlying = false;
        }

        // Точка на NavMesh в leaveDistance от Эйдена, в сторону от него (если там стена — ближе)
        Vector3 FindLeavePoint(Vector3 from)
        {
            Vector3 hostPos = Host.transform.position;
            Vector3 dir = from - hostPos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
                dir = -Host.transform.forward;
            dir.Normalize();

            for (float distance = leaveDistance; distance >= 8f; distance -= 4f)
            {
                // Прямо от Эйдена, потом немного в стороны
                for (int i = 0; i < 5; i++)
                {
                    float angle = i == 0 ? 0f : (i % 2 == 1 ? 1 : -1) * 35f * ((i + 1) / 2);
                    Vector3 candidate = hostPos + Quaternion.Euler(0f, angle, 0f) * dir * distance;
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                        return hit.position;
                }
            }
            return from;
        }

        void ComeBack()
        {
            IsAway = false;
            if ((self.currentState == moveToPointState || self.currentState == null) && idleState != null)
                self.currentState = idleState; // idle увидит, что Эйден далеко, и побежит к нему
        }

        // ---------- Решение ----------

        void Think()
        {
            CharacterStatsManager hostStats = HostStats;
            if (hostStats == null || hostStats.isDead)
                return;

            // Отношение ниже -30: в бою не помогает совсем
            if (!CanHelp)
            {
                LastAction = SeraphimaAction.None;
                SetRole(SeraphimaAction.None, "Не хочет помогать", false);
                return;
            }

            CharacterStatsManager target = FindTarget(out int enemyCount, out int enemiesOnHost);
            EvaluateDesires(hostStats, target, enemyCount, enemiesOnHost);

            if (Time.time >= nextRoleCheck)
            {
                nextRoleCheck = Time.time + roleInterval;
                ChooseRole();
            }

            // Сначала — действие своей роли
            if (Role != SeraphimaAction.None && desire[(int)Role] > 0f && CanDoNow(Role, target, hostStats))
            {
                Execute(Role, target);
                return;
            }

            // Роль сейчас недоступна (перезарядка, энергия): другое действие — только если оно правда нужно
            SeraphimaAction fallback = SeraphimaAction.None;
            float best = 0.55f;
            for (int a = 1; a < desire.Length; a++)
            {
                SeraphimaAction action = (SeraphimaAction)a;
                if (action != Role && desire[a] > best && CanDoNow(action, target, hostStats))
                {
                    best = desire[a];
                    fallback = action;
                }
            }
            if (fallback != SeraphimaAction.None)
                Execute(fallback, target);
        }

        // Насколько ей сейчас хочется каждого действия (0 — незачем или нельзя)
        void EvaluateDesires(CharacterStatsManager hostStats, CharacterStatsManager target, int enemyCount, int enemiesOnHost)
        {
            float hpLoss = hostStats.maxHealth > 0 ? 1f - (float)hostStats.currentHealth / hostStats.maxHealth : 0f;
            float struggle = style != null ? style.Struggle : 0f;
            float playerAggression = style != null ? style.Aggression : 0.5f;
            float playerCaution = style != null ? style.Caution : 0.5f;
            float help = relationship != null ? relationship.Helpfulness : 1f;
            float energy01 = energy != null && energy.Max > 0f ? energy.Current / energy.Max : 1f;
            // Осторожная и уставшая — бережёт энергию на дорогие действия
            float thrift = prudence * (1f - energy01);

            for (int i = 0; i < desire.Length; i++)
                desire[i] = 0f;

            // Лечение — и в бою, и вне его. Чем сострадательнее, тем раньше.
            if (CanHeal && healSpell != null && hpLoss > Mathf.Lerp(0.4f, 0.15f, compassion))
                desire[(int)SeraphimaAction.Heal] =
                    (hpLoss * 1.4f + struggle * 0.5f + compassion * 0.3f - thrift * 0.4f) * help;

            if (target == null)
                return;

            bool inRange = Vector3.Distance(transform.position, target.transform.position) <= attackRange;

            // Огонь: Эйден держит дистанцию — урон должен кто-то наносить; смелой — просто нравится
            if (attackSpell != null && inRange)
                desire[(int)SeraphimaAction.LightAttack] =
                    0.25f + playerCaution * 0.35f + courage * 0.4f - struggle * 0.2f * compassion;

            // Щит: Эйден лезет вперёд или ему тяжело, на него идут враги
            if (enemiesOnHost > 0 && !ShieldActive)
                desire[(int)SeraphimaAction.Shield] =
                    (playerAggression * 0.45f + struggle * 0.45f + compassion * 0.25f + 0.1f * enemiesOnHost
                     - courage * 0.15f - thrift * 0.3f) * help;

            // Отвлечение: врагов несколько и они давят на Эйдена; озорной — в радость
            if (enemiesOnHost > 0)
                desire[(int)SeraphimaAction.Distract] =
                    ((enemyCount >= 2 ? 0.35f : 0.05f) + mischief * 0.35f + struggle * 0.3f - prudence * 0.15f) * help;
        }

        void ChooseRole()
        {
            SeraphimaAction best = SeraphimaAction.None;
            float bestScore = 0.2f; // ниже — ей незачем вмешиваться
            for (int a = 1; a < desire.Length; a++)
            {
                float score = desire[a] + ((SeraphimaAction)a == Role ? roleStickiness : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = (SeraphimaAction)a;
                }
            }
            SetRole(best, ReasonFor(best), true);
        }

        // Короткое объяснение для плашки: почему она выбрала эту роль
        string ReasonFor(SeraphimaAction role)
        {
            float struggle = style != null ? style.Struggle : 0f;
            switch (role)
            {
                case SeraphimaAction.Heal:
                    return "Эйден ранен";
                case SeraphimaAction.Shield:
                    if (struggle > 0.5f) return "Эйдену тяжело";
                    return style != null && style.Aggression > 0.6f ? "Эйден лезет вперёд" : "Враги рядом с Эйденом";
                case SeraphimaAction.LightAttack:
                    return style != null && style.Caution > 0.6f ? "Эйден держит дистанцию" : "Сама рвётся в бой";
                case SeraphimaAction.Distract:
                    return "Врагов слишком много";
                default:
                    return "";
            }
        }

        void SetRole(SeraphimaAction role, string reason, bool comment)
        {
            RoleReason = reason;
            if (role == Role)
                return;
            Role = role;
            RoleChanged?.Invoke(role);
        }

        bool CanDoNow(SeraphimaAction action, CharacterStatsManager target, CharacterStatsManager hostStats)
        {
            switch (action)
            {
                case SeraphimaAction.LightAttack:
                    return target != null && attackSpell != null && caster != null && Ready(readyLight, costLight)
                           && Vector3.Distance(transform.position, target.transform.position) <= attackRange;
                case SeraphimaAction.Shield:
                    return !ShieldActive && Ready(readyShield, costShield);
                case SeraphimaAction.Heal:
                    return CanHeal && healSpell != null && caster != null && Ready(readyHeal, costHeal)
                           && hostStats.currentHealth < hostStats.maxHealth;
                case SeraphimaAction.Distract:
                    return target != null && Ready(readyDistract, costDistract);
                default:
                    return false;
            }
        }

        bool Ready(float readyAt, float cost) => Time.time >= readyAt && energy != null && energy.Current >= cost;

        void Execute(SeraphimaAction action, CharacterStatsManager target)
        {
            switch (action)
            {
                case SeraphimaAction.LightAttack:
                    if (target == null || caster == null || !energy.TrySpend(costLight)) return;
                    readyLight = Time.time + cdLight;
                    FaceTo(target.transform.position);
                    caster.Cast(attackSpell, target.GetComponent<CharacterManager>());
                    break;

                case SeraphimaAction.Shield:
                    if (!energy.TrySpend(costShield)) return;
                    readyShield = Time.time + cdShield;
                    PlayCastAnimation("Spell_Heal_Start");
                    StartCoroutine(ShieldRoutine(HostStats));
                    break;

                case SeraphimaAction.Heal:
                    if (caster == null || !energy.TrySpend(costHeal)) return;
                    readyHeal = Time.time + cdHeal;
                    caster.Cast(healSpell, Host);
                    break;

                case SeraphimaAction.Distract:
                    if (target == null || !energy.TrySpend(costDistract)) return;
                    readyDistract = Time.time + cdDistract;
                    FaceTo(target.transform.position);
                    PlayCastAnimation("Spell_Throw_Start");
                    if (target.TryGetComponent(out EnemyManager enemy))
                        enemy.currentTarget = selfStats; // враг переключается на неё
                    StartCoroutine(FlashLight(transform, distractColor, 1f, 6f));
                    break;

                default:
                    return;
            }

            LastAction = action;
        }

        // Цель: текущая цель компаньона, иначе ближайший враг рядом с Эйденом.
        // enemiesOnHost — сколько врагов сейчас идут именно на Эйдена.
        CharacterStatsManager FindTarget(out int enemyCount, out int enemiesOnHost)
        {
            enemyCount = 0;
            enemiesOnHost = 0;
            CharacterStatsManager nearest = null;
            CharacterStatsManager threat = null; // ближайший из тех, кто идёт на Эйдена
            float nearestDistance = float.MaxValue, threatDistance = float.MaxValue;
            int myTeam = selfStats.teamIDNumber;
            CharacterStatsManager hostStats = HostStats;

            int count = Physics.OverlapSphereNonAlloc(Host.transform.position, senseRadius, hits, characterMask);
            for (int i = 0; i < count; i++)
            {
                CharacterStatsManager stats = hits[i].GetComponentInParent<CharacterStatsManager>();
                if (stats == null || stats.isDead || stats.teamIDNumber == myTeam)
                    continue;

                // Один персонаж может попасть в список несколько раз (несколько коллайдеров)
                bool duplicate = false;
                for (int j = 0; j < i; j++)
                    if (hits[j].GetComponentInParent<CharacterStatsManager>() == stats) { duplicate = true; break; }
                if (duplicate)
                    continue;

                enemyCount++;
                float d = (stats.transform.position - transform.position).sqrMagnitude;
                if (d < nearestDistance)
                {
                    nearestDistance = d;
                    nearest = stats;
                }

                if (stats.TryGetComponent(out EnemyManager enemy) && enemy.currentTarget == hostStats)
                {
                    enemiesOnHost++;
                    if (d < threatDistance)
                    {
                        threatDistance = d;
                        threat = stats;
                    }
                }
            }

            // Кто давит на Эйдена — тот и главная цель
            if (threat != null)
                return threat;
            if (self.currentTarget != null && !self.currentTarget.isDead && self.currentTarget.teamIDNumber != myTeam)
                return self.currentTarget;
            return nearest;
        }

        void PlayCastAnimation(string animation)
        {
            if (animatorManager != null)
                animatorManager.PlayTargetAnimation(animation, true);
        }

        void FaceTo(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(d);
        }

        // Щит: на время уменьшает весь входящий урон Эйдена
        IEnumerator ShieldRoutine(CharacterStatsManager hostStats)
        {
            if (hostStats == null)
                yield break;

            hostStats.physicalAbsorptionPercentageModifier += shieldAbsorption;
            hostStats.fireAbsorptionPercentageModifier += shieldAbsorption;
            ShieldActive = true;

            Light glow = CreateLight(hostStats.transform, shieldColor, 4f);
            yield return new WaitForSeconds(shieldSeconds);
            if (glow != null)
                Destroy(glow.gameObject);

            hostStats.physicalAbsorptionPercentageModifier -= shieldAbsorption;
            hostStats.fireAbsorptionPercentageModifier -= shieldAbsorption;
            ShieldActive = false;
        }

        IEnumerator FlashLight(Transform parent, Color color, float seconds, float intensity)
        {
            Light glow = CreateLight(parent, color, intensity);
            yield return new WaitForSeconds(seconds);
            if (glow != null)
                Destroy(glow.gameObject);
        }

        static Light CreateLight(Transform parent, Color color, float intensity)
        {
            GameObject go = new GameObject("Seraphima FX Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 1.2f;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 4f;
            return light;
        }

        // ---------- Оглушение вместо смерти ----------

        bool PreventDeath()
        {
            selfStats.currentHealth = selfStats.maxHealth;
            lastHealth = selfStats.currentHealth;
            Stun(stunSeconds);
            return true;
        }

        public void Stun(float seconds)
        {
            stunnedUntil = Time.time + seconds;
            StartCoroutine(FlashLight(transform, stunColor, seconds, 3f));
        }
    }
}
