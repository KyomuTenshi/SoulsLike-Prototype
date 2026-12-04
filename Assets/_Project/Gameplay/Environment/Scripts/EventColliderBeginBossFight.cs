using UnityEngine;

namespace SG {
    public class EventColliderBeginBossFight : MonoBehaviour
    {
        WorldEventManager worldEventManager;

        private void Awake()
        {
            worldEventManager = FindFirstObjectByType<WorldEventManager>();
        }

        private void OnTriggerEnter(Collider other)
        {
            // В туториале — other.tag == "Player". В проекте у игрока тег Hittable (по нему его находит урон),
            // поэтому игрока узнаём по PlayerManager. Только капсула на самом игроке: меч и другие дочерние
            // коллайдеры тоже входят в триггер, и взмах оружием у края зоны начинал бой.
            if (other.GetComponent<PlayerManager>() != null && worldEventManager != null)
            {
                worldEventManager.ActivateBossFight();
            }
        }
    }
}
