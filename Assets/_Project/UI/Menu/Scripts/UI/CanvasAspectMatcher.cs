using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Keeps the 1920×1080 layout fully on screen at any aspect ratio: match height on wide screens,
    /// match width on narrow (4:3, 16:10, portrait) ones.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasScaler))]
    public class CanvasAspectMatcher : MonoBehaviour
    {
        public float referenceAspect = 16f / 9f;
        CanvasScaler scaler;

        void OnEnable() { scaler = GetComponent<CanvasScaler>(); Apply(); }
        void Update() => Apply();

        void Apply()
        {
            if (scaler == null || Screen.height == 0) return;
            float aspect = (float)Screen.width / Screen.height;
            scaler.matchWidthOrHeight = aspect >= referenceAspect ? 1f : 0f;
        }
    }
}
