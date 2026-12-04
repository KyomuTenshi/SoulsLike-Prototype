using UnityEngine;

namespace SG {
    // Персонаж, с которым можно поговорить: подсказка «Говорить» на клавише взаимодействия запускает Yarn-узел
    // startNode в окне NPCDialoguePresenter. Пока игрок рядом, NPC поворачивается к нему.
    // Компонент висит на дочерней «Talk Zone» (триггер с тегом Interactable), body — корень персонажа.
    public class NPCInteractable : Interactable
    {
        [Header("NPC")]
        public string npcName = "Гарет";
        public string startNode = "Gareth_Start";
        [Tooltip("Корень персонажа: его поворачиваем к игроку")]
        public Transform body;
        [Tooltip("На каком расстоянии NPC начинает смотреть на игрока")]
        public float lookRadius = 5f;
        public float turnSpeed = 4f;

        Transform player;
        Quaternion restRotation;

        void Awake()
        {
            if (body == null)
                body = transform.parent != null ? transform.parent : transform;
            restRotation = body.rotation;
            if (string.IsNullOrEmpty(interactableText))
                interactableText = "Говорить";
        }

        void Update()
        {
            if (player == null)
            {
                PlayerManager pm = FindAnyObjectByType<PlayerManager>();
                if (pm == null) return;
                player = pm.transform;
            }

            Vector3 to = player.position - body.position;
            to.y = 0f;
            bool near = to.sqrMagnitude < lookRadius * lookRadius && to.sqrMagnitude > 0.01f;
            Quaternion target = near ? Quaternion.LookRotation(to) : restRotation;
            body.rotation = Quaternion.Slerp(body.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }

        public override void Interact(PlayerManager playerManager)
        {
            if (NPCDialogueSystem.Instance == null)
            {
                Debug.LogWarning("[NPC] В сцене нет NPC Dialogue System");
                return;
            }
            NPCDialogueSystem.Instance.Begin(this, playerManager);
        }

        public void FaceImmediately(Transform target)
        {
            Vector3 to = target.position - body.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                body.rotation = Quaternion.LookRotation(to);
        }
    }
}
