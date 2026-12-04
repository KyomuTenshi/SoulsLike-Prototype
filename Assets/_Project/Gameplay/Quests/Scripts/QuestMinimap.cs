using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SG {
    // Мини-карта в правом верхнем углу (стиль HUD: чёрное полупрозрачное поле в серебряной рамке).
    // Пока без местности (showTerrain выключен); если включить — вид сверху снимает ортографическая камера над Эйденом.
    // Север всегда вверху,
    // стрелка в центре — Эйден и куда он смотрит, золотой ромб — цель отслеживаемого задания (QuestManager).
    // Если цель дальше края карты, ромб прижимается к краю в её сторону и становится меньше.
    // Под картой — название текущей цели и расстояние до неё.
    // UI и камера создаются в коде; нужен только этот компонент (обычно рядом с QuestManager / QuestHUD).
    public class QuestMinimap : MonoBehaviour
    {
        [Header("Карта")]
        [Tooltip("Показывать местность (вид сверху с отдельной камеры). Выключено — просто чёрный полупрозрачный фон")]
        public bool showTerrain = false;
        [Tooltip("Фон карты, когда местность не показывается")]
        public Color backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("Сколько метров от Эйдена до края карты")]
        public float radius = 45f;
        [Tooltip("Высота камеры над Эйденом, м")]
        public float cameraHeight = 120f;
        [Tooltip("Размер картинки карты в пикселях текстуры")]
        public int textureSize = 320;
        [Tooltip("Какие слои видны на карте")]
        public LayerMask mapLayers = ~(1 << 5); // всё, кроме UI

        [Header("Вид")]
        public Vector2 size = new Vector2(260f, 260f);
        [Tooltip("Отступ от правого верхнего угла экрана")]
        public Vector2 margin = new Vector2(40f, 36f);
        public int sortingOrder = 48;
        [Tooltip("Серебряная рамка (Art/UI/Game/HUD_Bar_Frame, 9-slice). Пусто — простая тёмная рамка")]
        public Sprite frameSprite;
        public Font textFont;
        [Tooltip("Карта немного затемняется и холодеет, чтобы метки читались")]
        public Color mapTint = new Color(0.62f, 0.66f, 0.78f);
        public Color playerColor = new Color(0.95f, 0.95f, 0.98f);
        public Color questColor = new Color(0.95f, 0.82f, 0.45f);
        public Color textColor = new Color(0.92f, 0.90f, 0.86f);

        Camera mapCamera;
        RenderTexture texture;
        Canvas canvas;
        RectTransform mapRect, playerArrow, questMarker;
        Image questMarkerImage;
        Text objectiveText;
        Transform player;
        CharacterStatsManager playerStats;

        static Sprite triangleSprite, diamondSprite;

        void Start()
        {
            PlayerManager p = FindAnyObjectByType<PlayerManager>();
            if (p == null)
            {
                enabled = false;
                return;
            }
            player = p.transform;
            playerStats = p.characterStatsManager;
            if (textFont == null)
                textFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (showTerrain)
                CreateCamera();
            BuildUI();
        }

        void OnDestroy()
        {
            if (mapCamera != null)
                Destroy(mapCamera.gameObject);
            if (texture != null)
                texture.Release();
        }

        void CreateCamera()
        {
            texture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32) { name = "Minimap" };
            texture.Create();

            GameObject go = new GameObject("Minimap Camera");
            mapCamera = go.AddComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = radius;
            mapCamera.cullingMask = mapLayers;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.05f, 0.05f, 0.07f, 1f);
            mapCamera.nearClipPlane = 0.3f;
            mapCamera.farClipPlane = cameraHeight + 80f;
            mapCamera.targetTexture = texture;
            mapCamera.depth = -10;
            mapCamera.allowMSAA = false;
            mapCamera.allowHDR = false;

            // Карте не нужны тени и пост-обработка: так она дешевле
            UniversalAdditionalCameraData data = mapCamera.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
        }

        void LateUpdate()
        {
            if (player == null || canvas == null)
                return;

            // Пауза (меню, журнал) или экран смерти — карты не видно
            bool visible = Time.timeScale > 0f && (playerStats == null || !playerStats.isDead);
            canvas.enabled = visible;
            if (mapCamera != null)
                mapCamera.enabled = visible;
            if (!visible)
                return;

            Vector3 pos = player.position;
            if (mapCamera != null)
            {
                // Камера над Эйденом, север вверху
                mapCamera.transform.SetPositionAndRotation(pos + Vector3.up * cameraHeight, Quaternion.Euler(90f, 0f, 0f));
                mapCamera.orthographicSize = radius;
            }

            // Стрелка Эйдена смотрит туда же, куда он
            float yaw = player.eulerAngles.y;
            playerArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            UpdateQuestMarker(pos);
        }

        void UpdateQuestMarker(Vector3 playerPos)
        {
            QuestManager manager = QuestManager.Instance;
            Quest tracked = manager != null ? manager.Tracked : null;
            Vector3? target = manager != null ? manager.GetMarkerPosition(tracked) : null;
            QuestObjective objective = tracked != null ? tracked.Current : null;

            if (target == null || objective == null)
            {
                questMarker.gameObject.SetActive(false);
                objectiveText.text = "";
                return;
            }

            Vector3 delta = target.Value - playerPos;
            Vector2 flat = new Vector2(delta.x, delta.z);   // север (+Z) — вверх на карте
            float distance = flat.magnitude;
            float half = (mapRect.rect.width * 0.5f) - 12f;

            Vector2 local = flat / radius * (mapRect.rect.width * 0.5f);
            bool outside = local.magnitude > half;
            if (outside)
                local = local.normalized * half;

            questMarker.gameObject.SetActive(true);
            questMarker.anchoredPosition = local;
            questMarker.localScale = Vector3.one * (outside ? 0.7f : 1f);
            // Мягкая пульсация, чтобы метка ловила взгляд
            Color c = questColor;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            questMarkerImage.color = c;

            objectiveText.text = objective.text + "   " + Mathf.RoundToInt(distance) + " м";
        }

        // ---------- UI ----------

        void BuildUI()
        {
            GameObject canvasGo = new GameObject("Minimap Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = NewRect("Minimap", canvasGo.transform);
            root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.sizeDelta = size;
            root.anchoredPosition = new Vector2(-margin.x, -margin.y);

            // Рамка с тёмным дном
            // Фон карты: чёрный полупрозрачный (или под местностью — тот же, если камера не успела снять кадр)
            Image background = NewImage("Background", root, null, backgroundColor);
            Stretch(background.rectTransform, 6f);

            // Сама карта (с маской, чтобы метки не вылезали за рамку)
            Image maskImage = NewImage("Map Mask", root, null, Color.white);
            Stretch(maskImage.rectTransform, 8f);
            maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mapRect = maskImage.rectTransform;

            if (showTerrain)
            {
                RawImage map = NewRect("Map", mapRect).gameObject.AddComponent<RawImage>();
                map.texture = texture;
                map.color = mapTint;
                map.raycastTarget = false;
                Stretch(map.rectTransform, 0f);

                // Лёгкое затемнение к краям
                Image vignette = NewImage("Vignette", mapRect, VignetteSprite(), new Color(0f, 0f, 0f, 0.55f));
                Stretch(vignette.rectTransform, 0f);
            }

            // Метка задания
            questMarkerImage = NewImage("Quest Marker", mapRect, DiamondSprite(), questColor);
            questMarker = questMarkerImage.rectTransform;
            questMarker.anchorMin = questMarker.anchorMax = new Vector2(0.5f, 0.5f);
            questMarker.sizeDelta = new Vector2(18f, 18f);
            Shadow ms = questMarkerImage.gameObject.AddComponent<Shadow>();
            ms.effectColor = new Color(0f, 0f, 0f, 0.8f);
            questMarker.gameObject.SetActive(false);

            // Серебряная рамка поверх, середина пустая — видно полупрозрачный фон
            if (frameSprite != null)
            {
                Image frame = NewImage("Frame", root, frameSprite, Color.white);
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.pixelsPerUnitMultiplier = 0.6f; // рамка чуть толще, чем у полос здоровья
                Stretch(frame.rectTransform, 0f);
            }

            // Стрелка Эйдена в центре
            Image arrow = NewImage("Player", mapRect, TriangleSprite(), playerColor);
            playerArrow = arrow.rectTransform;
            playerArrow.anchorMin = playerArrow.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrow.sizeDelta = new Vector2(16f, 20f);
            Shadow arrowShadow = arrow.gameObject.AddComponent<Shadow>();
            arrowShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);

            // Буква «С» у верхнего края — где север
            Text north = NewText("North", root, 18, TextAnchor.UpperCenter);
            north.text = "С";
            north.rectTransform.anchorMin = north.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            north.rectTransform.pivot = new Vector2(0.5f, 1f);
            north.rectTransform.sizeDelta = new Vector2(30f, 24f);
            north.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            // Цель и расстояние под картой
            objectiveText = NewText("Objective", root, 19, TextAnchor.UpperRight);
            objectiveText.rectTransform.anchorMin = new Vector2(0f, 0f);
            objectiveText.rectTransform.anchorMax = new Vector2(1f, 0f);
            objectiveText.rectTransform.pivot = new Vector2(1f, 1f);
            objectiveText.rectTransform.sizeDelta = new Vector2(120f, 26f);
            objectiveText.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            objectiveText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            Image img = NewRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text NewText(string name, Transform parent, int fontSize, TextAnchor anchor)
        {
            Text t = NewRect(name, parent).gameObject.AddComponent<Text>();
            t.font = textFont;
            t.fontSize = fontSize;
            t.color = textColor;
            t.alignment = anchor;
            t.raycastTarget = false;
            Shadow s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.85f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        // ---------- Простые спрайты, рисуются в коде ----------

        static Sprite TriangleSprite()
        {
            if (triangleSprite != null)
                return triangleSprite;
            const int w = 32, h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // стрелка остриём вверх с выемкой снизу
                float u = (x + 0.5f) / w - 0.5f, v = (y + 0.5f) / h;
                bool inside = Mathf.Abs(u) <= 0.5f * (1f - v) && v >= 0.25f * (1f - Mathf.Abs(u) * 2f);
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
            tex.Apply();
            triangleSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return triangleSprite;
        }

        static Sprite DiamondSprite()
        {
            if (diamondSprite != null)
                return diamondSprite;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(x + 0.5f - n / 2f) + Mathf.Abs(y + 0.5f - n / 2f);
                float a = Mathf.Clamp01((n / 2f - d) / 1.5f);
                // светлая сердцевина и тёмная кайма
                Color c = d < n / 2f - 4f ? Color.white : new Color(0.25f, 0.2f, 0.1f, 1f);
                c.a = a;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            diamondSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return diamondSprite;
        }

        static Sprite vignetteSprite;
        static Sprite VignetteSprite()
        {
            if (vignetteSprite != null)
                return vignetteSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - n / 2f) / (n / 2f), dy = Mathf.Abs(y + 0.5f - n / 2f) / (n / 2f);
                float e = Mathf.Max(dx, dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((e - 0.6f) / 0.4f)));
            }
            tex.Apply();
            vignetteSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return vignetteSprite;
        }
    }
}
