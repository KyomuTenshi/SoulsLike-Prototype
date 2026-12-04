using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SG {
    public enum WorldEventTrigger
    {
        OnStart,            // сразу при старте сцены
        QuestStarted,       // key = id задания
        ObjectiveCompleted, // key = "idЗадания/idЦели"
        QuestCompleted,     // key = id задания
        ItemPickedUp,       // key = имя предмета
        GameEvent,          // key = id события (GameEvents.Raise / <<game_event id>>)
        PlayerEntersArea    // игрок подошёл к этому объекту ближе areaRadius
    }

    // Ивент мира: «когда случилось X — сделать Y». Цепляет задания, диалоги, засады и реплики Серафимы.
    public class WorldEvent : MonoBehaviour
    {
        [Header("Когда")]
        public WorldEventTrigger trigger;
        public string key;
        public float areaRadius = 4f;
        [Tooltip("Задержка перед действиями, с")]
        public float delay;
        [Tooltip("Срабатывает один раз")]
        public bool once = true;

        [Header("Что сделать")]
        [Tooltip("Надпись по центру экрана (пусто — без надписи)")]
        public string notificationHeader;
        public string notificationText;
        public string barkNode;
        public string storyNode;
        public float trustDelta;
        [Tooltip("Выпустить врагов обучения (как <<start_combat_tutorial>>)")]
        public bool startCombatTutorial;
        public GameObject[] activate;
        public GameObject[] deactivate;
        public string startQuest;
        [Tooltip("Поднять ещё одно событие (цепочки ивентов)")]
        public string raiseEvent;
        public UnityEvent onTriggered;

        bool fired;
        Transform player;

        void OnEnable()
        {
            QuestManager.QuestStarted += OnQuestStarted;
            QuestManager.QuestCompleted += OnQuestCompleted;
            QuestManager.ObjectiveCompleted += OnObjectiveCompleted;
            GameEvents.ItemPickedUp += OnItemPickedUp;
            GameEvents.Raised += OnGameEvent;
        }

        void OnDisable()
        {
            QuestManager.QuestStarted -= OnQuestStarted;
            QuestManager.QuestCompleted -= OnQuestCompleted;
            QuestManager.ObjectiveCompleted -= OnObjectiveCompleted;
            GameEvents.ItemPickedUp -= OnItemPickedUp;
            GameEvents.Raised -= OnGameEvent;
        }

        void Start()
        {
            PlayerManager p = FindAnyObjectByType<PlayerManager>();
            if (p != null)
                player = p.transform;
            if (trigger == WorldEventTrigger.OnStart)
                Fire();
        }

        void Update()
        {
            if (trigger == WorldEventTrigger.PlayerEntersArea && player != null &&
                Vector3.Distance(player.position, transform.position) <= areaRadius)
                Fire();
        }

        void OnQuestStarted(Quest q)   { if (trigger == WorldEventTrigger.QuestStarted && q.id == key) Fire(); }
        void OnQuestCompleted(Quest q) { if (trigger == WorldEventTrigger.QuestCompleted && q.id == key) Fire(); }
        void OnObjectiveCompleted(Quest q, QuestObjective o)
        {
            if (trigger == WorldEventTrigger.ObjectiveCompleted && key == q.id + "/" + o.id) Fire();
        }
        void OnItemPickedUp(string item, GameObject source)
        {
            if (trigger == WorldEventTrigger.ItemPickedUp && string.Equals(item, key, System.StringComparison.OrdinalIgnoreCase)) Fire();
        }
        void OnGameEvent(string id) { if (trigger == WorldEventTrigger.GameEvent && id == key) Fire(); }

        public void Fire()
        {
            if (once && fired)
                return;
            fired = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            Debug.Log($"[Events] {name}");

            if (!string.IsNullOrEmpty(notificationText))
                QuestHUD.Notify(notificationHeader, notificationText);

            foreach (GameObject go in activate)
                if (go != null) go.SetActive(true);
            foreach (GameObject go in deactivate)
                if (go != null) go.SetActive(false);

            if (startCombatTutorial)
                SeraphimaStory.StartCombatTutorial();

            if (trustDelta != 0f)
                SeraphimaRelationship.YarnChangeTrust(trustDelta);

            if (!string.IsNullOrEmpty(barkNode))
            {
                SeraphimaVoice voice = FindAnyObjectByType<SeraphimaVoice>();
                if (voice != null)
                    voice.BarkNode(barkNode, true);
            }

            if (!string.IsNullOrEmpty(storyNode))
                SeraphimaStory.StartNode(storyNode);

            if (!string.IsNullOrEmpty(startQuest) && QuestManager.Instance != null)
                QuestManager.Instance.StartQuest(startQuest);

            GameEvents.Raise(raiseEvent);
            onTriggered?.Invoke();
        }

        void OnDrawGizmosSelected()
        {
            if (trigger != WorldEventTrigger.PlayerEntersArea)
                return;
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, areaRadius);
        }
    }
}
