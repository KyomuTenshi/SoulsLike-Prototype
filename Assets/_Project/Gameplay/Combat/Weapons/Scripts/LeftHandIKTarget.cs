using UnityEngine;

namespace SG {
    //THIS IS JUST A SCRIPT TO LOCATE AN IK POSITION ON WEAPONS FOR THE LEFT HAND
    public class LeftHandIKTarget : MonoBehaviour
    {
        [Range(0, 1)] public float positionWeight = 1;

        // В туториале 1. Здесь 0: кисть встаёт на рукоять, а поворот берётся из позы TH_Idle.
        // Если повернуть цель в префабе оружия так, чтобы ладонь обхватывала рукоять, поставь 1.
        [Range(0, 1)] public float rotationWeight = 0;
    }
}
