using UnityEngine;

namespace SG {
    // Туманная стена арены босса: скрыта, пока бой не начался, и не выпускает игрока во время боя.
    public class FogWall : MonoBehaviour
    {
        private void Awake()
        {
            gameObject.SetActive(false);
        }

        public void ActivateFogWall()
        {
            gameObject.SetActive(true);
        }

        public void DeactivateFogWall()
        {
            gameObject.SetActive(false);
        }
    }
}
