using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SG {
    // Вход на арену босса: туман, сквозь который можно пройти, нажав кнопку взаимодействия.
    public class PassThroughFogWall : Interactable
    {
        WorldEventManager worldEventManager;

        [Header("Спутники")]
        [Tooltip("Спутники (Серафима) переходят сквозь туман вслед за игроком: их путь по NavMesh туман перекрывает")]
        public bool bringCompanions = true;
        [Tooltip("Насколько сбоку от игрока появляется спутник, м")]
        public float companionSideOffset = 1.5f;

        private void Awake()
        {
            worldEventManager = FindFirstObjectByType<WorldEventManager>();
        }

        public override void Interact(PlayerManager playerManager)
        {
            base.Interact(playerManager);

            // В туториале игрок всегда идёт по forward тумана и с обратной стороны уходил бы от стены.
            // Здесь игрок идёт сквозь туман с той стороны, с которой подошёл.
            Vector3 toPlayer = playerManager.transform.position - transform.position;
            bool isInsideArena = Vector3.Dot(toPlayer, transform.forward) > 0;

            // Пока идёт бой, с арены (по стрелке forward — внутрь) выйти нельзя, а войти можно
            if (isInsideArena && worldEventManager != null && worldEventManager.bossFightIsActive)
                return;

            Vector3 passDirection = isInsideArena ? -transform.forward : transform.forward;

            // Бой включается ДО прохода, и игрок идёт сквозь оба тумана: и вход, и стену арены.
            // Раньше стена арены появлялась уже после начала прохода, прямо перед игроком, и он в ней застревал.
            // (Unity сбрасывает IgnoreCollision у коллайдера, который включили, поэтому порядок важен.)
            if (worldEventManager != null && !isInsideArena)
                worldEventManager.ActivateBossFight();

            List<Collider> fogColliders = new List<Collider>(GetComponentsInChildren<Collider>());

            if (worldEventManager != null && worldEventManager.fogWalls != null)
            {
                foreach (FogWall fogWall in worldEventManager.fogWalls)
                {
                    if (fogWall != null && fogWall.gameObject.activeInHierarchy)
                        fogColliders.AddRange(fogWall.GetComponentsInChildren<Collider>());
                }
            }

            playerManager.PassThroughFogWallInteraction(passDirection, fogColliders.ToArray(), transform.position);

            if (bringCompanions)
                StartCoroutine(BringCompanions(playerManager, passDirection));
        }

        // Когда игрок вышел из тумана, его спутники оказываются рядом с ним по ту же сторону.
        // Обиженная Серафима, которая улетела от Эйдена (SeraphimaBrain.IsAway), не идёт.
        IEnumerator BringCompanions(PlayerManager player, Vector3 passDirection)
        {
            passDirection.y = 0f;
            passDirection.Normalize();

            // Ждём, пока игрок пройдёт плоскость тумана (как в PlayerManager.HandleFogWallPassing)
            float timer = 0f;
            while (timer < player.fogWallMaxPassTime + 0.5f &&
                   Vector3.Dot(player.transform.position - transform.position, passDirection) < player.fogWallExitDistance)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            Vector3 right = Vector3.Cross(Vector3.up, passDirection);
            int index = 0;
            foreach (EnemyManager companion in FindObjectsByType<EnemyManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (companion.companion != player || companion.characterStatsManager.isDead)
                    continue;
                SeraphimaBrain seraphima = companion.GetComponent<SeraphimaBrain>();
                if (seraphima != null && seraphima.IsAway)
                    continue;

                // Уже на той же стороне, что и игрок, — не трогаем
                bool sameSide = Vector3.Dot(companion.transform.position - transform.position, passDirection) > 0f;
                if (sameSide)
                    continue;

                // Сбоку от игрока, чуть позади него (но уже за туманом); по очереди слева и справа
                float side = (index % 2 == 0 ? 1f : -1f) * companionSideOffset * (1 + index / 2);
                Vector3 target = player.transform.position + right * side - passDirection * 0.3f;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    target = hit.position;

                Teleport(companion, target, Quaternion.LookRotation(passDirection));
                index++;
            }
        }

        static void Teleport(EnemyManager companion, Vector3 position, Quaternion rotation)
        {
            CharacterController controller = companion.GetComponent<CharacterController>();
            bool was = controller != null && controller.enabled;
            if (controller != null)
                controller.enabled = false;
            companion.transform.SetPositionAndRotation(position, rotation);
            if (controller != null)
                controller.enabled = was;

            // Цель и путь, выбранные по ту сторону тумана, больше не нужны
            companion.currentTarget = null;
        }
    }
}
