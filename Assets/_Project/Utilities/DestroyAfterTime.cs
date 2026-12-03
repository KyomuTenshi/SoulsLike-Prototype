using UnityEngine;

namespace SG {
    // Удаляет объект через заданное время (эффекты, которые создаются и больше не нужны)
    public class DestroyAfterTime : MonoBehaviour
    {
        public float timeUntilDestroyed = 3;

        private void Awake()
        {
            Destroy(gameObject, timeUntilDestroyed);
        }
    }
}
