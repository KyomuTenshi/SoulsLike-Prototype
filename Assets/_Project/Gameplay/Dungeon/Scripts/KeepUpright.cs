using UnityEngine;

namespace SG {
    // Объект всегда смотрит вверх (пламя факела в руке)
    public class KeepUpright : MonoBehaviour
    {
        void LateUpdate() => transform.rotation = Quaternion.identity;
    }
}
