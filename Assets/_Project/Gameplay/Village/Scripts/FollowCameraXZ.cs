using UnityEngine;

namespace SG {
    // Держит объект (снегопад) над камерой: частицы симулируются в мировых координатах,
    // поэтому снег падает вокруг игрока, куда бы он ни пошёл, и не тянется за ним.
    public class FollowCameraXZ : MonoBehaviour
    {
        public float height = 12f;

        Transform target;

        void LateUpdate()
        {
            if (target == null)
            {
                Camera cam = Camera.main;
                if (cam == null)
                    cam = FindFirstObjectByType<Camera>();
                if (cam == null)
                    return;
                target = cam.transform;
            }

            Vector3 p = target.position;
            transform.position = new Vector3(p.x, p.y + height, p.z);
        }
    }
}
