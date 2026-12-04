using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // Вход на арену босса: туман, сквозь который можно пройти, нажав кнопку взаимодействия.
    public class PassThroughFogWall : Interactable
    {
        WorldEventManager worldEventManager;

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
        }
    }
}
