using System;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Журнал заданий: запускает задания, следит за целями, выбирает отслеживаемое задание (на него указывает метка).
    // Из Yarn: <<start_quest id>>, <<complete_objective id>>, quest_active("id"), quest_done("id").
    [DefaultExecutionOrder(-50)]
    public class QuestManager : MonoBehaviour
    {
        [Tooltip("Пусто — найдёт все Quest в сцене")]
        [SerializeField] List<Quest> quests = new List<Quest>();

        public static QuestManager Instance { get; private set; }

        public static event Action<Quest> QuestStarted;
        public static event Action<Quest> QuestCompleted;
        public static event Action<Quest, QuestObjective> ObjectiveStarted;
        public static event Action<Quest, QuestObjective> ObjectiveCompleted;

        public IReadOnlyList<Quest> Quests => quests;
        public Quest Tracked { get; private set; }
        public Transform Player { get; private set; }

        void Awake()
        {
            Instance = this;
            if (quests.Count == 0)
                quests.AddRange(FindObjectsByType<Quest>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            PlayerManager player = FindAnyObjectByType<PlayerManager>();
            if (player != null)
                Player = player.transform;
        }

        void Start()
        {
            foreach (Quest q in quests)
                if (q.startOnBegin)
                    StartQuest(q);
        }

        void OnEnable()
        {
            GameEvents.ItemPickedUp += OnItemPickedUp;
            GameEvents.Raised += OnGameEvent;
        }

        void OnDisable()
        {
            GameEvents.ItemPickedUp -= OnItemPickedUp;
            GameEvents.Raised -= OnGameEvent;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ---------- Управление ----------

        public Quest Find(string id)
        {
            foreach (Quest q in quests)
                if (q != null && q.id == id)
                    return q;
            return null;
        }

        public bool StartQuest(string id)
        {
            Quest q = Find(id);
            if (q == null)
            {
                Debug.LogWarning("[Quests] Нет задания " + id);
                return false;
            }
            return StartQuest(q);
        }

        public bool StartQuest(Quest q)
        {
            if (q == null || q.State != QuestState.NotStarted)
                return false;

            q.State = QuestState.Active;
            q.CurrentIndex = 0;
            Debug.Log("[Quests] Новое задание: " + q.title);
            QuestStarted?.Invoke(q);
            // Новое задание сразу отслеживается, если другого нет или оно главное
            if (Tracked == null || Tracked.State != QuestState.Active || q.mainQuest)
                Track(q);

            if (q.objectives.Count == 0)
                Complete(q);
            else
                BeginObjective(q);
            return true;
        }

        public void Track(Quest q)
        {
            Tracked = q;
        }

        // Выполнить текущую цель вручную (из Yarn или кода)
        public void CompleteCurrentObjective(string questId)
        {
            Quest q = Find(questId);
            if (q != null && q.Current != null)
                FinishObjective(q);
        }

        public static bool IsActive(string id) => Instance != null && Instance.Find(id) is Quest q && q.State == QuestState.Active;
        public static bool IsDone(string id) => Instance != null && Instance.Find(id) is Quest q && q.State == QuestState.Completed;

        void BeginObjective(Quest q)
        {
            QuestObjective o = q.Current;
            if (o == null)
                return;
            o.done = false;
            o.progress = 0;
            o.targetWasSet = o.target != null;
            o.total = o.type == ObjectiveType.KillTargets ? CountTargets(o) : Mathf.Max(1, o.requiredCount);
            ObjectiveStarted?.Invoke(q, o);
        }

        void FinishObjective(Quest q)
        {
            QuestObjective o = q.Current;
            if (o == null)
                return;
            o.done = true;
            o.progress = o.total;
            ObjectiveCompleted?.Invoke(q, o);

            q.CurrentIndex++;
            if (q.CurrentIndex >= q.objectives.Count)
                Complete(q);
            else
                BeginObjective(q);
        }

        void Complete(Quest q)
        {
            q.State = QuestState.Completed;
            Debug.Log("[Quests] Задание выполнено: " + q.title);
            QuestCompleted?.Invoke(q);

            if (Tracked == q)
            {
                Tracked = null;
                foreach (Quest other in quests)
                    if (other.State == QuestState.Active) { Tracked = other; break; }
            }
        }

        // ---------- Проверка целей ----------

        void Update()
        {
            for (int i = 0; i < quests.Count; i++)
            {
                Quest q = quests[i];
                QuestObjective o = q != null ? q.Current : null;
                if (o == null)
                    continue;

                switch (o.type)
                {
                    case ObjectiveType.KillTargets:
                        o.total = Mathf.Max(o.total, CountTargets(o));
                        o.progress = CountDead(o);
                        if (o.total > 0 && o.progress >= o.total)
                            FinishObjective(q);
                        break;

                    case ObjectiveType.ReachLocation:
                        if (Player != null && o.target != null && Vector3.Distance(Player.position, o.target.position) <= o.reachRadius)
                            FinishObjective(q);
                        break;

                    case ObjectiveType.PickUpItem:
                        // Подстраховка: предмет на земле исчез (подобран) — цель выполнена
                        if (o.targetWasSet && o.target == null)
                            FinishObjective(q);
                        break;
                }
            }
        }

        void OnItemPickedUp(string itemName, GameObject source)
        {
            foreach (Quest q in quests)
            {
                QuestObjective o = q != null ? q.Current : null;
                if (o == null || o.type != ObjectiveType.PickUpItem)
                    continue;

                bool match = string.IsNullOrEmpty(o.key)
                    ? o.target != null && source == o.target.gameObject
                    : string.Equals(o.key, itemName, StringComparison.OrdinalIgnoreCase);
                if (!match)
                    continue;

                o.progress++;
                if (o.progress >= o.total)
                    FinishObjective(q);
            }
        }

        void OnGameEvent(string id)
        {
            foreach (Quest q in quests)
            {
                QuestObjective o = q != null ? q.Current : null;
                if (o == null || o.type != ObjectiveType.GameEvent || o.key != id)
                    continue;
                o.progress++;
                if (o.progress >= o.total)
                    FinishObjective(q);
            }
        }

        static int CountTargets(QuestObjective o) =>
            o.target != null ? o.target.GetComponentsInChildren<CharacterStatsManager>(true).Length : 0;

        static int CountDead(QuestObjective o)
        {
            if (o.target == null)
                return 0;
            int dead = 0;
            foreach (CharacterStatsManager s in o.target.GetComponentsInChildren<CharacterStatsManager>(true))
                if (s.isDead)
                    dead++;
            return dead;
        }

        // ---------- Метка ----------

        // Куда указывает метка задания (null — некуда)
        public Vector3? GetMarkerPosition(Quest q)
        {
            QuestObjective o = q != null ? q.Current : null;
            if (o == null || o.target == null)
                return null;

            if (o.type != ObjectiveType.KillTargets)
                return o.target.position;

            // Ближайший живой враг из группы
            Vector3 from = Player != null ? Player.position : o.target.position;
            Vector3? best = null;
            float bestDistance = float.MaxValue;
            foreach (CharacterStatsManager s in o.target.GetComponentsInChildren<CharacterStatsManager>(false))
            {
                if (s.isDead)
                    continue;
                float d = (s.transform.position - from).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = s.transform.position;
                }
            }
            return best;
        }

        // ---------- Yarn ----------

        [YarnCommand("start_quest")]
        public static void YarnStartQuest(string id)
        {
            if (Instance != null)
                Instance.StartQuest(id);
        }

        [YarnCommand("complete_objective")]
        public static void YarnCompleteObjective(string questId)
        {
            if (Instance != null)
                Instance.CompleteCurrentObjective(questId);
        }

        [YarnFunction("quest_active")]
        public static bool YarnQuestActive(string id) => IsActive(id);

        [YarnFunction("quest_done")]
        public static bool YarnQuestDone(string id) => IsDone(id);
    }
}
