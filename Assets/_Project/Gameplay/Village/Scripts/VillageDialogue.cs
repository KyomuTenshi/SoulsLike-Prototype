using UnityEngine;
using Yarn.Unity;

namespace SG {
    // Разговоры с жителями деревни. Один DialogueRunner на всю деревню: переменные Yarn ($honor, обещания,
    // кто что сказал) общие, поэтому жители и Королева помнят, как Эйден говорил с другими.
    // Пока идёт разговор, управление Эйденом выключено, курсор показан (ответы можно выбирать мышью),
    // Эйден и собеседник поворачиваются друг к другу.
    public class VillageDialogue : MonoBehaviour
    {
        public static VillageDialogue Instance { get; private set; }

        public DialogueRunner runner;
        public float playerTurnSpeed = 8f;

        VillagerInteractable current;
        PlayerManager player;
        InputHandler input;
        bool talking;
        int startFrame;
        CursorLockMode savedLock;
        bool savedVisible;

        public bool IsTalking => talking;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (talking)
                InputHandler.DialogueLock = false;
        }

        public void Talk(VillagerInteractable villager, PlayerManager playerManager)
        {
            if (talking || runner == null || runner.IsDialogueRunning || string.IsNullOrEmpty(villager.dialogueNode))
                return;

            current = villager;
            player = playerManager;
            input = playerManager.GetComponent<InputHandler>();

            SetDialogueMode(true);
            startFrame = Time.frameCount;
            current.LookAt(player.transform);
            runner.StartDialogue(villager.dialogueNode);
        }

        void Update()
        {
            if (!talking)
                return;

            // Эйден поворачивается к собеседнику
            if (player != null && current != null)
            {
                Vector3 dir = current.transform.position - player.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(dir),
                        1f - Mathf.Exp(-playerTurnSpeed * Time.deltaTime));
            }

            if (Time.frameCount > startFrame + 1 && !runner.IsDialogueRunning)
                EndTalk();
        }

        void EndTalk()
        {
            if (current != null)
                current.LookAt(null);
            current = null;
            SetDialogueMode(false);
        }

        void SetDialogueMode(bool on)
        {
            talking = on;

            if (input != null)
            {
                // Выключение InputHandler отменяет зажатые клавиши: персонаж останавливается
                input.enabled = !on;
                // Общая блокировка ввода на время разговора (как у Гарета): подсказка «Говорить» скрыта
                InputHandler.DialogueLock = on;
                input.horizontal = input.vertical = input.moveAmount = 0f;
                input.mouseX = input.mouseY = 0f;
            }

            if (on)
            {
                savedLock = Cursor.lockState;
                savedVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = savedLock;
                Cursor.visible = savedVisible;
            }
        }
    }
}
