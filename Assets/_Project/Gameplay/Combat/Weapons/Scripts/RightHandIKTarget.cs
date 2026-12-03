using UnityEngine;

namespace SG {
    //THIS IS JUST A SCRIPT TO LOCATE AN IK POSITION ON WEAPONS FOR THE RIGHT HAND
    public class RightHandIKTarget : MonoBehaviour
    {
        // В туториале веса всегда 1 (с пометкой "assign this from a weapon variable if you'd like")
        [Range(0, 1)] public float positionWeight = 1;
        [Range(0, 1)] public float rotationWeight = 1;

        [Tooltip("При загрузке оружия цель совмещается с кистью правой руки (правая рука и так держит оружие)")]
        public bool alignToHandOnLoad = true;
    }
}
