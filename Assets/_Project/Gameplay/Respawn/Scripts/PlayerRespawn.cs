using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace SG {
    // Смерть и возрождение Эйдена, как в souls-like:
    // погиб → надпись «ВЫ ПОГИБЛИ» → экран темнеет → Эйден стоит у последней точки доступа
    // (если ни одной не было — там, где начал игру) с полным здоровьем. Серафима появляется рядом.
    // Отношение, задания и убийства не сбрасываются.
    public class PlayerRespawn : MonoBehaviour
    {
        [Header("Время, с")]
        [Tooltip("Сколько показывать надпись о смерти до возрождения")]
        public float respawnDelay = 5f;
        [Tooltip("Пауза после начала анимации смерти, до надписи")]
        public float deathAnimationSeconds = 1.5f;
        public float fadeSeconds = 1f;

        [Header("Вид")]
        public Font font;
        public string deathText = "ВЫ ПОГИБЛИ";
        public Color deathColor = new Color(0.62f, 0.08f, 0.06f);

        PlayerManager player;
        PlayerStatsManager stats;
        CharacterAnimatorManager animator;
        InputHandler input;
        Vector3 startPosition;
        Quaternion startRotation;
        bool respawning;

        CanvasGroup deathGroup, blackGroup;
        Text deathLabel;

        public bool IsRespawning => respawning;

        void Start()
        {
            // В сцене есть экран смерти проекта (GameOverUI): он показывает «КОНЕЦ ИГРЫ» и загружает сохранение.
            // Два обработчика смерти одновременно накладывались бы друг на друга, поэтому этот выключается.
            if (FindAnyObjectByType<GameOverUI>(FindObjectsInactive.Include) != null)
            {
                enabled = false;
                return;
            }

            player = FindAnyObjectByType<PlayerManager>();
            if (player == null)
            {
                enabled = false;
                return;
            }
            stats = player.GetComponent<PlayerStatsManager>();
            animator = player.GetComponentInChildren<CharacterAnimatorManager>();
            input = player.GetComponent<InputHandler>();
            startPosition = player.transform.position;
            startRotation = player.transform.rotation;

            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
        }

        void Update()
        {
            if (!respawning && stats != null && stats.isDead)
                StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            respawning = true;
            yield return new WaitForSeconds(deathAnimationSeconds);

            // «ВЫ ПОГИБЛИ»
            yield return Fade(deathGroup, 0f, 1f, fadeSeconds, t => deathLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, t));
            yield return new WaitForSeconds(respawnDelay);

            // Темнота, в ней — перенос
            yield return Fade(blackGroup, 0f, 1f, fadeSeconds, null);
            deathGroup.alpha = 0f;
            if (input != null)
                input.enabled = false;

            Revive();
            yield return new WaitForSeconds(0.6f);

            yield return Fade(blackGroup, 1f, 0f, fadeSeconds, null);
            if (input != null && !SeraphimaStory.IsRunning)
                input.enabled = true;

            respawning = false;
            GameEvents.Raise("player_respawned");
        }

        void Revive()
        {
            BonfireInteractable checkpoint = BonfireInteractable.LastUsed;
            Vector3 position = checkpoint != null ? checkpoint.RespawnPosition : startPosition;
            Quaternion rotation = checkpoint != null
                ? Quaternion.LookRotation(Flat(checkpoint.transform.position - position, player.transform.forward))
                : startRotation;

            Teleport(player.transform, position, rotation);

            stats.isDead = false;
            stats.currentHealth = stats.maxHealth;
            stats.RefreshHUD();
            if (animator != null)
                animator.PlayTargetAnimation("Empty", false);

            // Враги забывают мёртвого Эйдена
            foreach (EnemyManager enemy in FindObjectsByType<EnemyManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (enemy.companion == null && enemy.currentTarget == stats)
                    enemy.currentTarget = null;

            // Серафима рядом (если не улетела от обиды)
            SeraphimaBrain seraphima = FindAnyObjectByType<SeraphimaBrain>();
            if (seraphima != null && !seraphima.IsAway)
            {
                Vector3 side = position - rotation * Vector3.forward * 1.5f + rotation * Vector3.right * 1.5f;
                if (NavMesh.SamplePosition(side, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    side = hit.position;
                Teleport(seraphima.transform, side, rotation);
                EnemyManager companion = seraphima.GetComponent<EnemyManager>();
                if (companion != null)
                    companion.currentTarget = null;
            }

            Debug.Log("[Respawn] Эйден возрождён " + (checkpoint != null ? "у точки доступа " + checkpoint.name : "в начале"));
        }

        static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 0.01f)
            {
                v = fallback;
                v.y = 0f;
            }
            return v.normalized;
        }

        static void Teleport(Transform t, Vector3 position, Quaternion rotation)
        {
            CharacterController controller = t.GetComponent<CharacterController>();
            bool was = controller != null && controller.enabled;
            if (controller != null)
                controller.enabled = false;
            t.SetPositionAndRotation(position, rotation);
            if (controller != null)
                controller.enabled = was;
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds, System.Action<float> extra)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                group.alpha = Mathf.Lerp(from, to, t);
                extra?.Invoke(t);
                yield return null;
            }
            group.alpha = to;
            extra?.Invoke(1f);
        }

        // ---------- UI ----------

        void BuildUI()
        {
            GameObject canvasGo = new GameObject("Respawn Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Надпись на тёмной полосе через весь экран
            RectTransform death = NewRect("Death", canvasGo.transform);
            death.anchorMin = new Vector2(0f, 0.5f);
            death.anchorMax = new Vector2(1f, 0.5f);
            death.sizeDelta = new Vector2(0f, 170f);
            deathGroup = death.gameObject.AddComponent<CanvasGroup>();
            deathGroup.alpha = 0f;
            deathGroup.blocksRaycasts = false;

            Image band = death.gameObject.AddComponent<Image>();
            band.sprite = BandSprite();
            band.color = new Color(0f, 0f, 0f, 0.8f);
            band.raycastTarget = false;

            RectTransform labelRect = NewRect("Label", death);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            deathLabel = labelRect.gameObject.AddComponent<Text>();
            deathLabel.font = font;
            deathLabel.fontSize = 96;
            deathLabel.alignment = TextAnchor.MiddleCenter;
            deathLabel.color = deathColor;
            deathLabel.text = deathText;
            deathLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            deathLabel.raycastTarget = false;

            // Чёрный экран для переноса
            RectTransform black = NewRect("Black", canvasGo.transform);
            black.anchorMin = Vector2.zero;
            black.anchorMax = Vector2.one;
            black.offsetMin = black.offsetMax = Vector2.zero;
            blackGroup = black.gameObject.AddComponent<CanvasGroup>();
            blackGroup.alpha = 0f;
            blackGroup.blocksRaycasts = false;
            Image blackImage = black.gameObject.AddComponent<Image>();
            blackImage.color = Color.black;
            blackImage.raycastTarget = false;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Полоса прозрачная сверху и снизу, плотная в середине
        static Sprite BandSprite()
        {
            const int h = 64;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Sin(Mathf.PI * y / (h - 1f))));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f));
        }
    }
}
