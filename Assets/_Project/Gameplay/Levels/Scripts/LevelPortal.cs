using UnityEngine;
using UnityEngine.UI;

namespace SG {
    // Вход/выход на карте: Эйден подходит вплотную — затемнение и переход в targetScene к точке targetSpawn.
    // Рядом висит подсказка. Если Эйден появился прямо у входа, переход срабатывает, только когда он отойдёт и вернётся.
    public class LevelPortal : MonoBehaviour
    {
        public string targetScene;
        public string targetSpawn;
        public float radius = 1.4f;
        public string hint = "Войти";

        Transform player;
        bool armed;
        Text hintText;

        void Awake()
        {
            BuildHint();
        }

        void Update()
        {
            if (player == null)
            {
                PlayerManager pm = FindFirstObjectByType<PlayerManager>();
                if (pm == null)
                    return;
                player = pm.transform;
            }

            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            hintText.enabled = distance < radius * 2.5f && !LevelTravel.Busy;

            if (!armed)
            {
                armed = distance > radius * 1.3f;
                return;
            }
            if (distance < radius)
                LevelTravel.Go(targetScene, targetSpawn);
        }

        void BuildHint()
        {
            GameObject canvasGo = new GameObject("Portal Hint", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            GameObject textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            hintText = textGo.AddComponent<Text>();
            hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hintText.fontSize = 30;
            hintText.alignment = TextAnchor.MiddleCenter;
            hintText.color = new Color(0.95f, 0.9f, 0.8f);
            hintText.text = hint;
            hintText.raycastTarget = false;
            Outline outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            RectTransform r = hintText.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.3f);
            r.sizeDelta = new Vector2(800f, 60f);
            hintText.enabled = false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
