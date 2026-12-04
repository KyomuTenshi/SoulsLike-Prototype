using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Серафима: сюжет тестовой встречи.
    // 1) Через startDelay секунд (или когда игрок входит в триггер) — диалог CrashSite_Meeting.
    // 2) Команда <<start_combat_tutorial>> включает группу врагов.
    // 3) Когда все они мертвы — диалог AfterFight.
    // Эйден молчит: говорит только Серафима, её реплики сами пролистываются, игра не останавливается.
    public class SeraphimaStory : MonoBehaviour
    {
        [SerializeField] DialogueRunner storyRunner;
        [SerializeField] GameObject tutorialEnemies;
        [SerializeField] string meetingNode = "CrashSite_Meeting";
        [SerializeField] string afterFightNode = "AfterFight";
        [Tooltip("Начать встречу сразу после старта (секунд). Меньше 0 — только по триггеру")]
        [SerializeField] float startDelay = 1.5f;

        static SeraphimaStory instance;

        bool meetingStarted, combatStarted, afterFightStarted;

        void Awake()
        {
            instance = this;
            if (tutorialEnemies != null)
                tutorialEnemies.SetActive(false);
        }

        void Start()
        {
            if (startDelay >= 0f)
                Invoke(nameof(StartMeeting), startDelay);
        }

        public void StartMeeting()
        {
            if (meetingStarted || storyRunner == null)
                return;
            meetingStarted = true;
            storyRunner.StartDialogue(meetingNode);
        }

        void Update()
        {
            // Управление не отключается: Серафима говорит, пока Эйден играет
            bool running = storyRunner != null && storyRunner.IsDialogueRunning;

            // Все враги обучения мертвы — разговор после боя
            if (combatStarted && !afterFightStarted && !running && AllTutorialEnemiesDead())
            {
                afterFightStarted = true;
                storyRunner.StartDialogue(afterFightNode);
            }
        }

        // Игрок мёртв (экран смерти) или открыто меню паузы: игровой ввод должен остаться выключенным
        public static bool InputHeldElsewhere(InputHandler input)
        {
            if (input == null)
                return false;
            if (input.inventoryFlag)
                return true;
            CharacterStatsManager stats = input.GetComponent<CharacterStatsManager>();
            return stats != null && stats.isDead;
        }

        bool AllTutorialEnemiesDead()
        {
            if (tutorialEnemies == null)
                return false;
            foreach (CharacterStatsManager stats in tutorialEnemies.GetComponentsInChildren<CharacterStatsManager>(true))
                if (!stats.isDead)
                    return false;
            return true;
        }

        // Идёт ли сейчас сюжетный диалог (журнал заданий в это время не открывается)
        public static bool IsRunning => instance != null && instance.storyRunner != null && instance.storyRunner.IsDialogueRunning;

        // Запустить любой сюжетный узел (из WorldEvent). Если диалог уже идёт — дождётся его конца.
        public static void StartNode(string node)
        {
            if (instance == null || instance.storyRunner == null || string.IsNullOrEmpty(node))
                return;
            instance.StartCoroutine(instance.StartNodeWhenFree(node));
        }

        System.Collections.IEnumerator StartNodeWhenFree(string node)
        {
            while (storyRunner.IsDialogueRunning)
                yield return null;
            storyRunner.StartDialogue(node);
        }

        // <<start_combat_tutorial>> — враги обучения выходят из засады
        [YarnCommand("start_combat_tutorial")]
        public static void StartCombatTutorial()
        {
            if (instance == null || instance.tutorialEnemies == null)
                return;
            instance.tutorialEnemies.SetActive(true);
            instance.combatStarted = true;

            // Враги сразу идут на Эйдена (иначе ждали бы в засаде, пока он не подойдёт вплотную)
            PlayerManager player = FindAnyObjectByType<PlayerManager>();
            if (player == null)
                return;
            foreach (EnemyManager enemy in instance.tutorialEnemies.GetComponentsInChildren<EnemyManager>(true))
                enemy.currentTarget = player.characterStatsManager;
        }
    }
}
