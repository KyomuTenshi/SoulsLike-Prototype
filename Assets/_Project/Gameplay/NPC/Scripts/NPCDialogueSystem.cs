using System.Collections;
using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Разговоры с NPC: свой DialogueRunner (окно NPCDialoguePresenter) поверх общего Yarn-проекта NPC.
    // На время разговора ввод игрока заморожен (InputHandler.DialogueLock): он не бегает, не бьёт
    // и не открывает разговор заново той же кнопкой. Задания проверяются в Yarn функциями quest_active / quest_done.
    // Команды для Yarn: <<give_consumable "Estus Flask" 2>>, <<give_xp 150>>.
    public class NPCDialogueSystem : MonoBehaviour
    {
        public DialogueRunner runner;

        public static NPCDialogueSystem Instance { get; private set; }
        public NPCInteractable Current { get; private set; }
        public bool Busy => runner != null && runner.IsDialogueRunning;

        void Awake()
        {
            Instance = this;
            if (runner == null)
                runner = GetComponentInChildren<DialogueRunner>(true);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                InputHandler.DialogueLock = false;
            }
        }

        public void Begin(NPCInteractable npc, PlayerManager player)
        {
            if (runner == null || Busy || npc == null)
                return;

            Current = npc;
            InputHandler.DialogueLock = true;

            // Лицом друг к другу
            npc.FaceImmediately(player.transform);
            Vector3 to = npc.body.position - player.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                player.transform.rotation = Quaternion.LookRotation(to);

            runner.StartDialogue(npc.startNode);
            StartCoroutine(WaitForEnd());
        }

        IEnumerator WaitForEnd()
        {
            yield return null;
            while (runner.IsDialogueRunning)
                yield return null;
            NPCDialoguePresenter window = runner.GetComponent<NPCDialoguePresenter>();
            if (window != null)
                window.Hide();
            // Кнопка, закрывшая разговор, не должна тут же открыть его снова
            yield return new WaitForSecondsRealtime(0.25f);
            InputHandler.DialogueLock = false;
            Current = null;
        }

        // <<give_consumable "Estus Flask" 2>> — пополнить расходник игрока (не больше максимума)
        [YarnCommand("give_consumable")]
        public static void GiveConsumable(string itemName, int amount)
        {
            PlayerInventoryManager inv = FindAnyObjectByType<PlayerInventoryManager>();
            if (inv == null || inv.consumableInventory == null) return;
            foreach (ConsumableItem item in inv.consumableInventory)
            {
                if (item == null) continue;
                if (item.name != itemName && item.itemName != itemName) continue;
                item.currentItemAmount = Mathf.Min(item.maxItemAmount, item.currentItemAmount + amount);
                inv.UpdateConsumableUI(true);
                return;
            }
            Debug.LogWarning("[NPC] У игрока нет расходника " + itemName);
        }

        // <<give_xp 150>>
        [YarnCommand("give_xp")]
        public static void GiveExperience(int amount)
        {
            PlayerStatsManager stats = FindAnyObjectByType<PlayerStatsManager>();
            if (stats != null)
                stats.AddExperience(amount);
        }
    }
}
