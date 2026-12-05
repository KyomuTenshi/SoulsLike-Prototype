using UnityEngine;

namespace SG {
    // Где появляется Эйден, придя в сцену через вход с этим id (синяя стрелка — направление взгляда)
    public class LevelSpawnPoint : MonoBehaviour
    {
        public string id;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.4f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward * 1.2f);
        }
    }
}
