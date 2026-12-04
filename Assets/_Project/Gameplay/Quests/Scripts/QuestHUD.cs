using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SG {
    // Интерфейс заданий в духе Skyrim:
    //  • компас сверху (стороны света + метка задания),
    //  • метка над целью в мире с расстоянием (у края экрана, если цель за кадром),
    //  • надписи «НОВОЕ ЗАДАНИЕ» / «ЦЕЛЬ ВЫПОЛНЕНА» / «ЗАДАНИЕ ВЫПОЛНЕНО»,
    //  • текущая цель слева,
    //  • журнал на J (игра на паузе; W/S — выбор, Enter — отслеживать).
    // Весь UI строится в коде, шрифты — из проекта.
    public class QuestHUD : MonoBehaviour
    {
        [Header("Вид")]
        public Font titleFont;
        public Font textFont;
        public Color accent = new Color(0.95f, 0.82f, 0.45f);
        public Color textColor = new Color(0.92f, 0.90f, 0.86f);
        public Color dimColor = new Color(0.58f, 0.56f, 0.53f);
        public int sortingOrder = 50;

        [Header("Компас")]
        public float compassWidth = 700f;
        [Tooltip("Сколько градусов видно на компасе")]
        public float compassFov = 200f;

        [Header("Надписи")]
        public float notificationSeconds = 3.5f;

        [Header("Клавиши")]
        public Key journalKey = Key.J;

        static QuestHUD instance;
        static Sprite sideGradient, centerGradient;

        Camera cam;
        RectTransform canvasRect, compassStrip, compassMarker, worldMarker, journalRoot;
        Image compassMarkerImage, worldMarkerImage;
        Text worldDistance, trackerTitle, trackerObjective, notifyHeader, notifyTitle, journalList, journalDetails, journalHint;
        CanvasGroup trackerGroup, notifyGroup, worldGroup, compassMarkerGroup;
        readonly List<(RectTransform rect, Graphic graphic, float angle)> compassMarks = new List<(RectTransform, Graphic, float)>();

        readonly Queue<(string header, string title)> pending = new Queue<(string, string)>();
        float notifyStart = -100f;
        bool notifyShowing;

        bool journalOpen;
        int journalIndex;
        float savedTimeScale = 1f;
        CursorLockMode savedLock;
        bool savedCursor;
        InputHandler input;

        // ---------- Для других скриптов ----------

        public static void Notify(string header, string title)
        {
            if (instance != null)
                instance.pending.Enqueue((header ?? "", title ?? ""));
        }

        // ---------- Жизненный цикл ----------

        void Awake()
        {
            instance = this;
            if (textFont == null)
                textFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleFont == null)
                titleFont = textFont;
            BuildUI();

            // Мини-карта с меткой задания (правый верхний угол). Обычно её ставит Setup In Test Location.
            if (GetComponent<QuestMinimap>() == null)
            {
                QuestMinimap minimap = gameObject.AddComponent<QuestMinimap>();
                minimap.textFont = textFont;
            }
        }

        void Start()
        {
            input = FindAnyObjectByType<InputHandler>();
        }

        void OnEnable()
        {
            QuestManager.QuestStarted += OnQuestStarted;
            QuestManager.QuestCompleted += OnQuestCompleted;
            QuestManager.ObjectiveCompleted += OnObjectiveCompleted;
        }

        void OnDisable()
        {
            QuestManager.QuestStarted -= OnQuestStarted;
            QuestManager.QuestCompleted -= OnQuestCompleted;
            QuestManager.ObjectiveCompleted -= OnObjectiveCompleted;
            if (journalOpen)
                SetJournal(false);
        }

        void OnQuestStarted(Quest q) => Notify("НОВОЕ ЗАДАНИЕ", q.title);
        void OnQuestCompleted(Quest q) => Notify("ЗАДАНИЕ ВЫПОЛНЕНО", q.title);
        void OnObjectiveCompleted(Quest q, QuestObjective o)
        {
            // Последняя цель — вместо неё будет «Задание выполнено»
            if (q.CurrentIndex < q.objectives.Count - 1)
                Notify("ЦЕЛЬ ВЫПОЛНЕНА", o.text);
        }

        void Update()
        {
            if (cam == null)
                cam = Camera.main;

            QuestManager manager = QuestManager.Instance;
            Quest tracked = manager != null ? manager.Tracked : null;
            Vector3? target = manager != null ? manager.GetMarkerPosition(tracked) : null;

            UpdateCompass(target);
            UpdateWorldMarker(target, manager);
            UpdateTracker(tracked);
            UpdateNotifications();
            UpdateJournalInput(manager);
        }

        // ---------- Компас ----------

        void UpdateCompass(Vector3? target)
        {
            if (cam == null)
                return;
            float yaw = cam.transform.eulerAngles.y;
            float half = compassWidth * 0.5f;
            float halfFov = compassFov * 0.5f;

            foreach (var mark in compassMarks)
            {
                float delta = Mathf.DeltaAngle(yaw, mark.angle);
                bool visible = Mathf.Abs(delta) <= halfFov;
                mark.rect.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                mark.rect.anchoredPosition = new Vector2(delta / halfFov * half, mark.rect.anchoredPosition.y);
                Color c = mark.graphic.color;
                c.a = 1f - Mathf.Pow(Mathf.Abs(delta) / halfFov, 2f);
                mark.graphic.color = c;
            }

            if (target == null)
            {
                compassMarkerGroup.alpha = 0f;
                return;
            }

            Vector3 from = cam.transform.position;
            Vector3 d = target.Value - from;
            float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float deltaToTarget = Mathf.DeltaAngle(yaw, bearing);
            float x = Mathf.Clamp(deltaToTarget / halfFov, -1f, 1f) * (half - 10f);
            compassMarker.anchoredPosition = new Vector2(x, compassMarker.anchoredPosition.y);
            // У края компаса метка тусклее: цель сзади
            compassMarkerGroup.alpha = Mathf.Abs(deltaToTarget) > halfFov ? 0.55f : 1f;
        }

        // ---------- Метка в мире ----------

        void UpdateWorldMarker(Vector3? target, QuestManager manager)
        {
            if (target == null || cam == null || journalOpen)
            {
                worldGroup.alpha = 0f;
                return;
            }

            Vector3 point = target.Value + Vector3.up * 2.3f;
            float distance = manager != null && manager.Player != null
                ? Vector3.Distance(manager.Player.position, target.Value)
                : Vector3.Distance(cam.transform.position, target.Value);

            // Вплотную метка не нужна
            worldGroup.alpha = Mathf.Clamp01((distance - 1.5f) / 2f);

            Vector3 screen = cam.WorldToScreenPoint(point);
            bool behind = screen.z < 0f;
            if (behind)
            {
                screen.x = Screen.width - screen.x;
                screen.y = 0f;
            }

            const float margin = 50f;
            bool clamped = behind || screen.x < margin || screen.x > Screen.width - margin
                           || screen.y < margin || screen.y > Screen.height - margin;
            screen.x = Mathf.Clamp(screen.x, margin, Screen.width - margin);
            screen.y = Mathf.Clamp(screen.y, margin, Screen.height - margin);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            worldMarker.anchoredPosition = local;
            worldMarker.localScale = Vector3.one * (clamped ? 0.8f : 1f);
            worldDistance.text = $"{distance:0} м";
        }

        // ---------- Текущая цель ----------

        void UpdateTracker(Quest tracked)
        {
            QuestObjective o = tracked != null ? tracked.Current : null;
            float targetAlpha = o != null && !journalOpen ? 1f : 0f;
            trackerGroup.alpha = Mathf.MoveTowards(trackerGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 3f);
            if (o == null)
                return;

            trackerTitle.text = tracked.title.ToUpperInvariant();
            string progress = o.total > 1 ? $"  ({o.progress}/{o.total})" : "";
            trackerObjective.text = "◆  " + o.text + progress;
        }

        // ---------- Надписи ----------

        void UpdateNotifications()
        {
            float now = Time.unscaledTime;
            if (!notifyShowing && pending.Count > 0)
            {
                var (header, title) = pending.Dequeue();
                notifyHeader.text = Spaced(header);
                notifyTitle.text = title;
                notifyStart = now;
                notifyShowing = true;
            }

            if (!notifyShowing)
            {
                notifyGroup.alpha = 0f;
                return;
            }

            float t = now - notifyStart;
            const float fade = 0.45f;
            float alpha = t < fade ? t / fade
                        : t > notificationSeconds - fade ? (notificationSeconds - t) / fade
                        : 1f;
            notifyGroup.alpha = Mathf.Clamp01(alpha);
            // Лёгкий «наезд» надписи
            notifyTitle.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, Mathf.Clamp01(t / 0.6f));
            if (t >= notificationSeconds)
                notifyShowing = false;
        }

        static string Spaced(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                sb.Append(c);
                if (c != ' ')
                    sb.Append(' ');
            }
            return sb.ToString().TrimEnd();
        }

        // ---------- Журнал ----------

        void UpdateJournalInput(QuestManager manager)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || manager == null)
                return;

            if (kb[journalKey].wasPressedThisFrame)
            {
                if (journalOpen)
                    SetJournal(false);
                else if (!SeraphimaStory.IsRunning && Time.timeScale > 0f && !SeraphimaStory.InputHeldElsewhere(input))
                    SetJournal(true); // не поверх меню паузы и не на экране смерти
            }

            if (!journalOpen)
                return;

            List<Quest> list = JournalOrder(manager);
            if (list.Count > 0)
            {
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                    journalIndex = (journalIndex + 1) % list.Count;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    journalIndex = (journalIndex - 1 + list.Count) % list.Count;
                journalIndex = Mathf.Clamp(journalIndex, 0, list.Count - 1);
                if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    && list[journalIndex].State == QuestState.Active)
                    manager.Track(list[journalIndex]);
            }
            RefreshJournal(manager, list);
        }

        static List<Quest> JournalOrder(QuestManager manager)
        {
            var active = new List<Quest>();
            var done = new List<Quest>();
            foreach (Quest q in manager.Quests)
            {
                if (q == null) continue;
                if (q.State == QuestState.Active) active.Add(q);
                else if (q.State == QuestState.Completed) done.Add(q);
            }
            active.Sort((a, b) => b.mainQuest.CompareTo(a.mainQuest));
            active.AddRange(done);
            return active;
        }

        void RefreshJournal(QuestManager manager, List<Quest> list)
        {
            string accentHex = ColorUtility.ToHtmlStringRGB(accent);
            string dimHex = ColorUtility.ToHtmlStringRGB(dimColor);

            var sb = new StringBuilder();
            if (list.Count == 0)
                sb.Append($"<color=#{dimHex}>Заданий пока нет</color>");
            for (int i = 0; i < list.Count; i++)
            {
                Quest q = list[i];
                bool selected = i == journalIndex;
                bool done = q.State == QuestState.Completed;
                string marker = manager.Tracked == q ? "◆ " : "   ";
                string color = done ? dimHex : selected ? accentHex : ColorUtility.ToHtmlStringRGB(textColor);
                string title = selected ? $"<b>{q.title}</b>" : q.title;
                sb.Append($"<color=#{color}>{marker}{title}{(done ? "  (выполнено)" : "")}</color>\n");
            }
            journalList.text = sb.ToString();

            sb.Clear();
            if (list.Count > 0)
            {
                Quest q = list[journalIndex];
                sb.Append($"<color=#{accentHex}><size={titleFontSizeDetails}>{q.title.ToUpperInvariant()}</size></color>\n\n");
                if (!string.IsNullOrEmpty(q.description))
                    sb.Append(q.description).Append("\n\n");
                for (int i = 0; i < q.objectives.Count; i++)
                {
                    QuestObjective o = q.objectives[i];
                    bool past = q.State == QuestState.Completed || i < q.CurrentIndex;
                    bool current = q.State == QuestState.Active && i == q.CurrentIndex;
                    if (!past && !current)
                        break; // будущие цели не показываются, как в Skyrim
                    sb.Append(past
                        ? $"<color=#{dimHex}>—  {o.text}  (выполнено)</color>\n"
                        : $"<color=#{accentHex}>◆</color>  {o.text}\n");
                }
            }
            journalDetails.text = sb.ToString();
        }

        const int titleFontSizeDetails = 34;

        void SetJournal(bool open)
        {
            journalOpen = open;
            journalRoot.gameObject.SetActive(open);
            if (open)
            {
                journalIndex = 0;
                savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                savedLock = Cursor.lockState;
                savedCursor = Cursor.visible;
                if (input != null)
                {
                    input.enabled = false;
                    input.horizontal = input.vertical = input.moveAmount = 0f;
                    input.mouseX = input.mouseY = 0f;
                }
            }
            else
            {
                Time.timeScale = savedTimeScale <= 0f ? 1f : savedTimeScale;
                Cursor.lockState = savedLock;
                Cursor.visible = savedCursor;
                if (input != null && !SeraphimaStory.IsRunning && !SeraphimaStory.InputHeldElsewhere(input))
                    input.enabled = true;
            }
        }

        // ---------- Построение UI ----------

        void BuildUI()
        {
            GameObject canvasGo = new GameObject("Quest HUD Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)canvasGo.transform;

            BuildCompass();
            BuildWorldMarker();
            BuildTracker();
            BuildNotification();
            BuildJournal();
        }

        void BuildCompass()
        {
            RectTransform root = NewRect("Compass", canvasRect);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(compassWidth + 80f, 44f);
            root.anchoredPosition = new Vector2(0f, -18f);

            Image band = NewImage("Band", root, CenterGradient(), new Color(0.02f, 0.02f, 0.03f, 0.75f));
            Stretch(band.rectTransform);
            Image line = NewImage("Line", root, CenterGradient(), new Color(accent.r, accent.g, accent.b, 0.6f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.offsetMin = new Vector2(0f, 0f);
            line.rectTransform.offsetMax = new Vector2(0f, 1.5f);

            compassStrip = NewRect("Strip", root);
            compassStrip.anchorMin = compassStrip.anchorMax = new Vector2(0.5f, 0.5f);
            compassStrip.sizeDelta = new Vector2(compassWidth, 44f);
            compassStrip.gameObject.AddComponent<RectMask2D>();

            string[] names = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
            for (int a = 0; a < 360; a += 15)
            {
                if (a % 45 == 0)
                {
                    bool cardinal = a % 90 == 0;
                    Text t = NewText(names[a / 45], compassStrip, titleFont, cardinal ? 24 : 16,
                        cardinal ? textColor : dimColor, TextAnchor.MiddleCenter);
                    t.rectTransform.sizeDelta = new Vector2(60f, 40f);
                    t.rectTransform.anchoredPosition = Vector2.zero;
                    compassMarks.Add((t.rectTransform, t, a));
                }
                else
                {
                    Image tick = NewImage("Tick", compassStrip, null, dimColor);
                    tick.rectTransform.sizeDelta = new Vector2(2f, 9f);
                    tick.rectTransform.anchoredPosition = new Vector2(0f, -2f);
                    compassMarks.Add((tick.rectTransform, tick, a));
                }
            }

            // Метка задания на компасе: ромб над полосой
            compassMarker = NewRect("Quest Marker", root);
            compassMarker.anchorMin = compassMarker.anchorMax = new Vector2(0.5f, 0.5f);
            compassMarker.sizeDelta = new Vector2(18f, 18f);
            compassMarker.anchoredPosition = new Vector2(0f, 0f);
            compassMarkerGroup = compassMarker.gameObject.AddComponent<CanvasGroup>();
            compassMarkerImage = Diamond(compassMarker, 16f, accent);
        }

        void BuildWorldMarker()
        {
            worldMarker = NewRect("World Marker", canvasRect);
            worldMarker.anchorMin = worldMarker.anchorMax = new Vector2(0.5f, 0.5f);
            worldMarker.sizeDelta = new Vector2(120f, 70f);
            worldGroup = worldMarker.gameObject.AddComponent<CanvasGroup>();
            worldGroup.blocksRaycasts = false;
            worldGroup.alpha = 0f;

            Diamond(worldMarker, 26f, new Color(0f, 0f, 0f, 0.6f)).rectTransform.anchoredPosition = new Vector2(1.5f, 6.5f);
            worldMarkerImage = Diamond(worldMarker, 22f, accent);
            worldMarkerImage.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            Diamond(worldMarker, 8f, new Color(0.15f, 0.1f, 0.05f, 1f)).rectTransform.anchoredPosition = new Vector2(0f, 8f);

            worldDistance = NewText("Distance", worldMarker, textFont, 20, textColor, TextAnchor.UpperCenter);
            worldDistance.rectTransform.sizeDelta = new Vector2(120f, 26f);
            worldDistance.rectTransform.anchoredPosition = new Vector2(0f, -20f);
        }

        void BuildTracker()
        {
            RectTransform root = NewRect("Tracker", canvasRect);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.sizeDelta = new Vector2(560f, 86f);
            root.anchoredPosition = new Vector2(60f, -272f); // под блоком Эйдена (его портрет доходит до ~250)
            trackerGroup = root.gameObject.AddComponent<CanvasGroup>();
            trackerGroup.alpha = 0f;

            Image band = NewImage("Band", root, SideGradient(), new Color(0.02f, 0.02f, 0.03f, 0.65f));
            Stretch(band.rectTransform);
            Image line = NewImage("Line", root, SideGradient(), new Color(accent.r, accent.g, accent.b, 0.8f));
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.offsetMin = new Vector2(0f, -1.5f);
            line.rectTransform.offsetMax = Vector2.zero;

            trackerTitle = NewText("Title", root, titleFont, 22, accent, TextAnchor.MiddleLeft);
            trackerTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            trackerTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            trackerTitle.rectTransform.pivot = new Vector2(0f, 1f);
            trackerTitle.rectTransform.offsetMin = new Vector2(16f, -38f);
            trackerTitle.rectTransform.offsetMax = new Vector2(-10f, -6f);

            trackerObjective = NewText("Objective", root, textFont, 22, textColor, TextAnchor.UpperLeft);
            trackerObjective.horizontalOverflow = HorizontalWrapMode.Wrap;
            trackerObjective.rectTransform.anchorMin = Vector2.zero;
            trackerObjective.rectTransform.anchorMax = new Vector2(1f, 1f);
            trackerObjective.rectTransform.offsetMin = new Vector2(16f, 4f);
            trackerObjective.rectTransform.offsetMax = new Vector2(-10f, -40f);
        }

        void BuildNotification()
        {
            RectTransform root = NewRect("Notification", canvasRect);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(1100f, 120f);
            root.anchoredPosition = new Vector2(0f, -150f);
            notifyGroup = root.gameObject.AddComponent<CanvasGroup>();
            notifyGroup.alpha = 0f;

            Image band = NewImage("Band", root, CenterGradient(), new Color(0.02f, 0.02f, 0.03f, 0.6f));
            Stretch(band.rectTransform);

            notifyHeader = NewText("Header", root, titleFont, 22, accent, TextAnchor.MiddleCenter);
            notifyHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            notifyHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            notifyHeader.rectTransform.pivot = new Vector2(0.5f, 1f);
            notifyHeader.rectTransform.offsetMin = new Vector2(0f, -40f);
            notifyHeader.rectTransform.offsetMax = new Vector2(0f, -8f);

            foreach (float side in new[] { -1f, 1f })
            {
                Image l = NewImage("Rule", root, CenterGradient(), new Color(accent.r, accent.g, accent.b, 0.7f));
                l.rectTransform.anchorMin = l.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                l.rectTransform.sizeDelta = new Vector2(220f, 1.5f);
                l.rectTransform.anchoredPosition = new Vector2(side * 230f, -24f);
            }

            notifyTitle = NewText("Title", root, titleFont, 46, textColor, TextAnchor.MiddleCenter);
            notifyTitle.rectTransform.anchorMin = Vector2.zero;
            notifyTitle.rectTransform.anchorMax = Vector2.one;
            notifyTitle.rectTransform.offsetMin = new Vector2(20f, 6f);
            notifyTitle.rectTransform.offsetMax = new Vector2(-20f, -40f);
        }

        void BuildJournal()
        {
            journalRoot = NewRect("Journal", canvasRect);
            journalRoot.anchorMin = journalRoot.anchorMax = new Vector2(0.5f, 0.5f);
            journalRoot.sizeDelta = new Vector2(1240f, 680f);

            Image back = NewImage("Back", journalRoot, null, new Color(0.03f, 0.03f, 0.04f, 0.92f));
            Stretch(back.rectTransform);
            foreach (float y in new[] { 0f, 1f })
            {
                Image l = NewImage("Rule", journalRoot, CenterGradient(), accent);
                l.rectTransform.anchorMin = new Vector2(0f, y);
                l.rectTransform.anchorMax = new Vector2(1f, y);
                l.rectTransform.offsetMin = new Vector2(0f, y == 0f ? 0f : -2f);
                l.rectTransform.offsetMax = new Vector2(0f, y == 0f ? 2f : 0f);
            }

            Text header = NewText("Header", journalRoot, titleFont, 30, accent, TextAnchor.MiddleCenter);
            header.text = Spaced("ЖУРНАЛ ЗАДАНИЙ");
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.offsetMin = new Vector2(0f, -70f);
            header.rectTransform.offsetMax = new Vector2(0f, -16f);

            Image divider = NewImage("Divider", journalRoot, null, new Color(accent.r, accent.g, accent.b, 0.35f));
            divider.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            divider.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            divider.rectTransform.offsetMin = new Vector2(0f, 70f);
            divider.rectTransform.offsetMax = new Vector2(1.5f, -90f);

            journalList = NewText("List", journalRoot, textFont, 26, textColor, TextAnchor.UpperLeft);
            journalList.supportRichText = true;
            journalList.lineSpacing = 1.3f;
            journalList.rectTransform.anchorMin = new Vector2(0f, 0f);
            journalList.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            journalList.rectTransform.offsetMin = new Vector2(40f, 70f);
            journalList.rectTransform.offsetMax = new Vector2(-20f, -95f);

            journalDetails = NewText("Details", journalRoot, textFont, 25, textColor, TextAnchor.UpperLeft);
            journalDetails.supportRichText = true;
            journalDetails.horizontalOverflow = HorizontalWrapMode.Wrap;
            journalDetails.lineSpacing = 1.15f;
            journalDetails.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            journalDetails.rectTransform.anchorMax = new Vector2(1f, 1f);
            journalDetails.rectTransform.offsetMin = new Vector2(40f, 70f);
            journalDetails.rectTransform.offsetMax = new Vector2(-40f, -95f);

            journalHint = NewText("Hint", journalRoot, textFont, 20, dimColor, TextAnchor.MiddleCenter);
            journalHint.text = "W / S — выбор      Enter — отслеживать      J — закрыть";
            journalHint.rectTransform.anchorMin = new Vector2(0f, 0f);
            journalHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            journalHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            journalHint.rectTransform.offsetMin = new Vector2(0f, 16f);
            journalHint.rectTransform.offsetMax = new Vector2(0f, 56f);

            journalRoot.gameObject.SetActive(false);
        }

        // ---------- Помощники ----------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image Diamond(Transform parent, float size, Color color)
        {
            Image img = NewImage("Diamond", parent, null, color);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(size, size) / 1.4142f;
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return img;
        }

        static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = NewRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // Слева непрозрачно, вправо растворяется
        static Sprite SideGradient()
        {
            if (sideGradient == null)
                sideGradient = MakeGradient(t => t < 0.3f ? 1f : Mathf.Pow(1f - (t - 0.3f) / 0.7f, 1.5f), "Quest Side Gradient");
            return sideGradient;
        }

        // В центре непрозрачно, к краям растворяется
        static Sprite CenterGradient()
        {
            if (centerGradient == null)
                centerGradient = MakeGradient(t => Mathf.Pow(1f - Mathf.Abs(t - 0.5f) * 2f, 0.7f), "Quest Center Gradient");
            return centerGradient;
        }

        static Sprite MakeGradient(System.Func<float, float> alpha, string name)
        {
            const int width = 256;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = name
            };
            for (int x = 0; x < width; x++)
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x / (width - 1f)))));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
        }
    }
}
