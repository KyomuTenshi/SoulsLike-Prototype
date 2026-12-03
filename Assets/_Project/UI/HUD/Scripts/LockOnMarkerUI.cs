using UnityEngine;

namespace SG {
    // Нет в оригинале: метка захваченной цели в духе NieR Replicant — ромбы вокруг точки захвата
    // (Lock On Transform цели). Ромбы медленно вращаются и «дышат», при захвате новой цели сходятся к ней.
    public class LockOnMarkerUI : MonoBehaviour
    {
        public RectTransform marker;
        public RectTransform ring;
        public CanvasGroup group;

        [Header("Motion")]
        [Tooltip("Скорость вращения ромбов, градусов в секунду")]
        public float spinSpeed = 40f;
        [Tooltip("Насколько ромбы расходятся и сходятся, доля размера")]
        public float pulseAmount = 0.08f;
        public float pulseSpeed = 3f;
        [Tooltip("Насколько крупнее метка в момент захвата новой цели")]
        public float acquireScale = 1.8f;
        public float acquireTime = 0.2f;

        CameraHandler cameraHandler;
        InputHandler inputHandler;
        Camera mainCamera;
        RectTransform canvasRect;
        Transform lastTarget;
        float acquireTimer;

        void Start()
        {
            cameraHandler = FindFirstObjectByType<CameraHandler>();
            inputHandler = FindFirstObjectByType<InputHandler>();
            Canvas canvas = GetComponentInParent<Canvas>();
            canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
            SetVisible(false);
        }

        void LateUpdate()
        {
            Transform target = cameraHandler != null && inputHandler != null && inputHandler.lockOnFlag
                ? cameraHandler.currentLockOnTarget
                : null;

            if (mainCamera == null)
                mainCamera = Camera.main;

            if (target == null || mainCamera == null || canvasRect == null)
            {
                lastTarget = null;
                SetVisible(false);
                return;
            }

            Vector3 screenPoint = mainCamera.WorldToScreenPoint(target.position);

            // Цель за камерой
            if (screenPoint.z < 0)
            {
                SetVisible(false);
                return;
            }

            if (target != lastTarget)
            {
                lastTarget = target;
                acquireTimer = acquireTime;
            }

            SetVisible(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 localPoint);
            marker.anchoredPosition = localPoint;

            acquireTimer = Mathf.Max(0, acquireTimer - Time.unscaledDeltaTime);
            float acquire = acquireTime > 0 ? Mathf.SmoothStep(1f, acquireScale, acquireTimer / acquireTime) : 1f;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount;

            if (ring != null)
            {
                ring.localScale = Vector3.one * acquire * pulse;
                ring.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * spinSpeed);
            }
        }

        void SetVisible(bool visible)
        {
            if (group != null)
                group.alpha = visible ? 1f : 0f;
        }
    }
}
