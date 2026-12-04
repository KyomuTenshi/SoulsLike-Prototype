using UnityEngine;

namespace SG {
    // Серафима: мысли о том, что делает Эйден. Сам Эйден молчит.
    // Каждая мысль — узел из Seraphima_Comments.yarn и появляется ТОЛЬКО при своём условии (случайности нет):
    //
    //  Узел                          Условие                                                     Повтор не раньше
    //  Seraphima_CombatStart         враг начал атаковать Эйдена после calmBeforeFight с тишины   —
    //  Seraphima_CombatEnd           врагов, атакующих Эйдена, нет calmSeconds; здоровья > 30 %   —
    //  Seraphima_CombatEndHurt       то же, но здоровья у Эйдена ≤ 30 %                           —
    //  Seraphima_AidenLowHealth      здоровье упало ниже lowHealth (снова — после подъёма выше     важная, всегда
    //                                rearmHealth)
    //  Seraphima_AidenHurt           один удар снял больше bigHit от максимума здоровья           hurtCooldown
    //  Seraphima_AidenKill           Эйден добил врага — только первое убийство за бой            —
    //  Seraphima_AidenKilledBoss     Эйден добил босса                                            важная, всегда
    //  Seraphima_AidenDodge          перекат в бою, когда враг ближе dodgeDistance — раз за бой   —
    //  Seraphima_AidenPickUp         Эйден подобрал предмет                                       pickUpCooldown
    //  Seraphima_AidenRest           Эйден у новой точки доступа (или вернулся к другой)          —
    //
    //  Seraphima_TooMuchKilling      (SeraphimaRelationship) Эйден убил 3 врагов за 15 с           30 с
    //  Сюжет и задания               встреча, после боя, меч на круге (SeraphimaStory, WorldEvent)
    //
    // О себе и своих действиях она не говорит.
    // Показ: одна реплика на экране, пауза между репликами, обычная реплика пропускается, если кто-то говорит.
    [RequireComponent(typeof(SeraphimaVoice))]
    public class SeraphimaCommentator : MonoBehaviour
    {
        [Header("Бой")]
        [Tooltip("В каком радиусе от Эйдена искать врагов, которые на него напали")]
        public float combatRadius = 20f;
        [Tooltip("Сколько секунд без врагов, чтобы бой считался законченным")]
        public float calmSeconds = 4f;
        [Tooltip("Сколько секунд тишины нужно, чтобы новый бой считался новым (а не продолжением)")]
        public float calmBeforeFight = 10f;
        [Tooltip("Перекат считается уклонением, если враг ближе этого, м")]
        public float dodgeDistance = 3.5f;

        [Header("Здоровье Эйдена")]
        [Range(0f, 1f)] public float lowHealth = 0.3f;
        [Tooltip("После «мало здоровья» мысль снова возможна, когда здоровье поднимется выше этого")]
        [Range(0f, 1f)] public float rearmHealth = 0.5f;
        [Tooltip("Удар сильнее этой доли здоровья — «больно»")]
        [Range(0f, 1f)] public float bigHit = 0.25f;
        public float hurtCooldown = 20f;

        [Header("Вне боя")]
        public float pickUpCooldown = 30f;

        SeraphimaVoice voice;
        SeraphimaBrain brain;
        PlayerManager aiden;
        CharacterStatsManager aidenStats;

        readonly Collider[] hits = new Collider[48];
        float nextScan;
        bool inCombat;
        float lastEnemySeen = -100f;
        float nearestAttacker = float.MaxValue;
        bool killSaid, dodgeSaid;
        int lastHealth;
        bool lowSaid, wasRolling;
        BonfireInteractable lastBonfire;

        void Awake()
        {
            voice = GetComponent<SeraphimaVoice>();
            brain = GetComponent<SeraphimaBrain>();
        }

        void Start()
        {
            aiden = FindAnyObjectByType<PlayerManager>();
            if (aiden == null)
            {
                enabled = false;
                return;
            }
            aidenStats = aiden.characterStatsManager;
            lastHealth = aidenStats.currentHealth;
            lastBonfire = BonfireInteractable.LastUsed;
        }

        void OnEnable()
        {
            CharacterStatsManager.Died += OnCharacterDied;
            GameEvents.ItemPickedUp += OnItemPickedUp;
        }

        void OnDisable()
        {
            CharacterStatsManager.Died -= OnCharacterDied;
            GameEvents.ItemPickedUp -= OnItemPickedUp;
        }

        // Эйден мёртв или она обиделась и улетела — молчит
        bool Silent => aidenStats == null || aidenStats.isDead || (brain != null && brain.IsAway);

        void Update()
        {
            if (aiden == null || Silent)
                return;

            TrackCombat();
            TrackHealth();
            TrackDodge();
            TrackBonfire();
        }

        void TrackCombat()
        {
            if (Time.time < nextScan)
                return;
            nextScan = Time.time + 0.25f;

            bool enemyOnAiden = false;
            nearestAttacker = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(aiden.transform.position, combatRadius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                EnemyManager enemy = hits[i].GetComponentInParent<EnemyManager>();
                if (enemy == null || enemy.companion != null || enemy.currentTarget != aidenStats ||
                    enemy.characterStatsManager.isDead)
                    continue;
                enemyOnAiden = true;
                nearestAttacker = Mathf.Min(nearestAttacker, Vector3.Distance(aiden.transform.position, enemy.transform.position));
            }

            if (enemyOnAiden)
            {
                bool newFight = !inCombat && Time.time - lastEnemySeen >= calmBeforeFight;
                lastEnemySeen = Time.time;
                if (!inCombat)
                {
                    inCombat = true;
                    if (newFight)
                    {
                        killSaid = dodgeSaid = false;
                        voice.Say("Seraphima_CombatStart");
                    }
                }
            }
            else if (inCombat && Time.time - lastEnemySeen >= calmSeconds)
            {
                inCombat = false;
                float hp = (float)aidenStats.currentHealth / Mathf.Max(1, aidenStats.maxHealth);
                voice.Say(hp <= lowHealth ? "Seraphima_CombatEndHurt" : "Seraphima_CombatEnd");
            }
        }

        void TrackHealth()
        {
            int health = aidenStats.currentHealth;
            float max = Mathf.Max(1, aidenStats.maxHealth);
            float hp = health / max;

            if (health < lastHealth)
            {
                if (hp <= lowHealth && !lowSaid)
                {
                    lowSaid = true;
                    voice.Say("Seraphima_AidenLowHealth", 0f, true);
                }
                else if ((lastHealth - health) / max >= bigHit)
                {
                    voice.Say("Seraphima_AidenHurt", hurtCooldown);
                }
            }

            if (hp > rearmHealth)
                lowSaid = false;
            lastHealth = health;
        }

        // Перекат (неуязвимость без атаки) в бою, когда враг совсем рядом
        void TrackDodge()
        {
            bool rolling = aiden.isInvulnerable && !aiden.isAttacking;
            if (rolling && !wasRolling && inCombat && !dodgeSaid && nearestAttacker <= dodgeDistance)
            {
                dodgeSaid = true;
                voice.Say("Seraphima_AidenDodge");
            }
            wasRolling = rolling;
        }

        // Эйден воспользовался точкой доступа (другой, чем в прошлый раз)
        void TrackBonfire()
        {
            BonfireInteractable current = BonfireInteractable.LastUsed;
            if (current != null && current != lastBonfire)
                voice.Say("Seraphima_AidenRest");
            lastBonfire = current;
        }

        void OnCharacterDied(CharacterStatsManager victim, CharacterManager killer)
        {
            if (Silent || killer != aiden || victim == null || victim.teamIDNumber == aidenStats.teamIDNumber)
                return;

            EnemyStatsManager enemyStats = victim as EnemyStatsManager;
            if (enemyStats != null && enemyStats.isBoss)
            {
                voice.Say("Seraphima_AidenKilledBoss", 0f, true);
            }
            else if (!killSaid)
            {
                killSaid = true;
                voice.Say("Seraphima_AidenKill");
            }
        }

        void OnItemPickedUp(string itemName, GameObject source)
        {
            if (!Silent)
                voice.Say("Seraphima_AidenPickUp", pickUpCooldown);
        }
    }
}
