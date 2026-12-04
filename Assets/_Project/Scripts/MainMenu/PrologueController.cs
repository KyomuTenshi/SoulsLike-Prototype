using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Пролог — катсцена из анимированных иллюстраций с текстом в духе визуальной новеллы.
    /// Каждый кадр: картинка (или чёрный экран) с медленным движением камеры, текст печатается по буквам.
    /// Enter / пробел / клик — допечатать или дальше, Esc — пропустить пролог. После титра загружается игра.
    /// Иллюстрации временные: замените спрайты в списке кадров на объекте Prologue.
    /// </summary>
    public class PrologueController : MonoBehaviour
    {
        public enum Motion { Static, ZoomIn, ZoomOut, PanLeft, PanRight }

        [Serializable]
        public class Shot
        {
            [Tooltip("Пусто — чёрный экран")]
            public Sprite image;
            [TextArea(2, 6)] public string text;
            public Motion motion = Motion.ZoomIn;
            [Tooltip("Сколько секунд кадр держится без нажатия, если текста нет (или после текста)")]
            public float hold = 3f;
            [Tooltip("Короткая вспышка картинки, почти незаметная; ввод не ждёт")]
            public bool flash;
            public bool snow;
            [Tooltip("Картинка постепенно покрывается инеем")]
            public bool frost;
            [Tooltip("В начале кадра обрывается звук и вздрагивает экран (падает кубок)")]
            public bool silence;
            [Tooltip("Звук в начале кадра")]
            public AudioClip sound;

            [Header("Карта: шаги завоеваний")]
            [Tooltip("Следующие состояния карты по порядку. Каждое «растекается» поверх предыдущего, пока идёт текст")]
            public Sprite[] stages;
            [Tooltip("Карта раскрытия: в каналах R, G, B, A — когда закрашивается каждый пиксель на шагах 1–4")]
            public Texture2D revealMap;
            [Tooltip("Сколько секунд растекается один шаг")]
            public float stageSeconds = 1.3f;
            [Tooltip("Пауза между шагами")]
            public float stagePause = 0.3f;
        }

        public string menuScene = "MainMenu";
        public string nextScene = "TestLocation";

        [Header("Сцена")]
        public CanvasGroup fade;
        public RectTransform imageFrame;
        public Image image;
        public CanvasGroup imageGroup;
        public Image frostOverlay;
        [Tooltip("Картинка поверх иллюстрации для шагов карты (шейдер UI/MapReveal)")]
        public Image revealImage;
        public Shader revealShader;
        public Text centerText;
        public Text bottomText;
        public CanvasGroup bottomBox;
        public RectTransform snowLayer;
        public Sprite snowFlake;
        public CanvasGroup titleGroup;
        public Text skipHint;
        public AudioSource sfxSource;

        [Header("Темп")]
        public float charsPerSecond = 32f;
        public float crossFade = 1.2f;
        public float readTimePerChar = 0.045f;

        public Shot[] shots = Array.Empty<Shot>();

        bool leaving;
        bool advance;
        Coroutine motionRoutine;
        RectTransform[] flakes;
        Vector2[] flakeVelocity;
        float snowAlpha, snowTarget;
        CanvasGroup snowGroup;
        Material revealMaterial;
        bool stagesPlaying, skipStages;

        IEnumerator Start()
        {
            SaveSystem.EnsureSession(SceneManager.GetActiveScene().name);

            // «Загрузить игру» пролог не показывает
            if (SaveSystem.ContinuedSession)
            {
                if (fade != null) fade.alpha = 1f;
                yield return Leave(GameScene());
                yield break;
            }

            if (fade != null) fade.alpha = 1f;
            if (imageGroup != null) imageGroup.alpha = 0f;
            if (bottomBox != null) bottomBox.alpha = 0f;
            if (titleGroup != null) titleGroup.alpha = 0f;
            if (frostOverlay != null) SetAlpha(frostOverlay, 0f);
            SetText(centerText, "");
            SetText(bottomText, "");
            BuildSnow();

            if (fade != null) yield return Tween.Run(1.2f, k => fade.alpha = 1f - k, Tween.EaseInOutSine);

            foreach (Shot shot in shots)
            {
                if (leaving) yield break;
                yield return PlayShot(shot);
            }

            yield return Title();
            SaveSystem.Current.scene = GameScene();
            yield return Leave(GameScene());
        }

        string GameScene() => !string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene) ? nextScene : menuScene;

        IEnumerator PlayShot(Shot shot)
        {
            snowTarget = shot.snow ? 1f : 0f;

            if (shot.sound != null && sfxSource != null)
                sfxSource.PlayOneShot(shot.sound, GameSettings.Current.effectsVolume);

            if (shot.silence)
            {
                if (MenuAudio.Instance != null) MenuAudio.Instance.FadeMusic(0f, 0.05f);
                StartCoroutine(Shake(0.35f, 14f));
            }

            // Вспышка: кадр мелькает и гаснет, ввод не ждёт
            if (shot.flash)
            {
                ShowImage(shot, instant: true);
                yield return Tween.Wait(0.12f);
                imageGroup.alpha = 0f;
                yield return Tween.Wait(0.35f);
                yield break;
            }

            bool hasImage = shot.image != null;
            yield return SwapImage(shot);

            // Карта: шаги завоеваний растекаются, пока печатается и висит текст
            if (hasImage && shot.stages != null && shot.stages.Length > 0)
                StartCoroutine(PlayStages(shot));

            Text target = hasImage ? bottomText : centerText;
            if (hasImage && bottomBox != null) StartCoroutine(Tween.Run(0.5f, k => bottomBox.alpha = Mathf.Max(bottomBox.alpha, k)));
            if (!hasImage && bottomBox != null && bottomBox.alpha > 0f) StartCoroutine(FadeGroup(bottomBox, 0f, 0.4f));

            if (string.IsNullOrEmpty(shot.text))
            {
                yield return WaitOrAdvance(shot.hold);
            }
            else
            {
                yield return Type(target, Loc.T(shot.text));
                yield return WaitOrAdvance(shot.hold + shot.text.Length * readTimePerChar);
            }

            // Кадр не уходит, пока карта не дорастёт; нажатие — сразу последнее состояние
            while (stagesPlaying && !leaving)
            {
                if (advance) { advance = false; skipStages = true; }
                yield return null;
            }

            if (!string.IsNullOrEmpty(shot.text))
                yield return FadeText(target, 0.5f);
        }

        // ---------- карта: шаги завоеваний

        IEnumerator PlayStages(Shot shot)
        {
            if (revealImage == null || revealShader == null || shot.revealMap == null)
            {
                // Без шейдера — просто последнее состояние карты
                image.sprite = shot.stages[shot.stages.Length - 1];
                yield break;
            }

            stagesPlaying = true;
            skipStages = false;
            if (revealMaterial == null)
                revealMaterial = new Material(revealShader);
            revealMaterial.SetTexture("_RevealTex", shot.revealMap);
            revealMaterial.SetFloat("_Progress", -1f);
            revealImage.material = revealMaterial;
            revealImage.preserveAspect = true;
            revealImage.enabled = true;

            float soft = revealMaterial.GetFloat("_Softness");
            float edge = revealMaterial.GetFloat("_EdgeWidth");

            // Дать карте показаться, прежде чем она начнёт меняться
            for (float t = 0f; t < 0.4f && !skipStages && !leaving; t += Time.unscaledDeltaTime)
                yield return null;

            int count = Mathf.Min(shot.stages.Length, 4);
            for (int k = 0; k < count && !leaving; k++)
            {
                revealImage.sprite = shot.stages[k];
                revealMaterial.SetVector("_Channel", new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, k == 3 ? 1 : 0));

                for (float t = 0f; t < shot.stageSeconds && !skipStages && !leaving; t += Time.unscaledDeltaTime)
                {
                    float e = Tween.EaseInOutSine(t / shot.stageSeconds);
                    revealMaterial.SetFloat("_Progress", Mathf.Lerp(-soft, 1f + edge, e));
                    yield return null;
                }

                // Шаг закончен: новое состояние становится основой, верхний слой прячется
                image.sprite = shot.stages[k];
                revealMaterial.SetFloat("_Progress", -1f);

                if (k < count - 1)
                    for (float t = 0f; t < shot.stagePause && !skipStages && !leaving; t += Time.unscaledDeltaTime)
                        yield return null;
            }

            if (skipStages)
                image.sprite = shot.stages[count - 1];
            revealImage.enabled = false;
            stagesPlaying = false;
        }

        // ---------- картинка и её движение

        IEnumerator SwapImage(Shot shot)
        {
            if (imageGroup.alpha > 0f)
                yield return FadeGroup(imageGroup, 0f, shot.image != null ? crossFade * 0.5f : crossFade);

            if (shot.image == null)
                yield break;

            ShowImage(shot, instant: false);
            yield return FadeGroup(imageGroup, 1f, crossFade);
        }

        void ShowImage(Shot shot, bool instant)
        {
            image.sprite = shot.image;
            image.preserveAspect = true;
            if (frostOverlay != null) SetAlpha(frostOverlay, 0f);
            if (motionRoutine != null) StopCoroutine(motionRoutine);
            motionRoutine = StartCoroutine(Move(shot));
            if (instant) imageGroup.alpha = 1f;
        }

        // Эффект движения: медленный наезд, отъезд или панорама (Кен Бёрнс)
        IEnumerator Move(Shot shot)
        {
            const float duration = 14f;
            Vector2 from = Vector2.zero, to = Vector2.zero;
            float s0 = 1.04f, s1 = 1.04f;
            switch (shot.motion)
            {
                case Motion.ZoomIn: s0 = 1.0f; s1 = 1.12f; break;
                case Motion.ZoomOut: s0 = 1.14f; s1 = 1.02f; break;
                case Motion.PanLeft: s0 = s1 = 1.1f; from = new Vector2(50f, 0f); to = new Vector2(-50f, 0f); break;
                case Motion.PanRight: s0 = s1 = 1.1f; from = new Vector2(-50f, 0f); to = new Vector2(50f, 0f); break;
            }
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                imageFrame.localScale = Vector3.one * Mathf.Lerp(s0, s1, k);
                imageFrame.anchoredPosition = Vector2.Lerp(from, to, k);
                if (shot.frost && frostOverlay != null)
                {
                    SetAlpha(frostOverlay, Mathf.SmoothStep(0f, 0.75f, k * 1.6f));
                    image.color = Color.Lerp(Color.white, new Color(0.78f, 0.86f, 0.95f), k * 1.4f);
                }
                else image.color = Color.white;
                yield return null;
            }
        }

        IEnumerator Shake(float duration, float strength)
        {
            RectTransform rt = (RectTransform)imageFrame.parent;
            Vector2 basePos = rt.anchoredPosition;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float f = 1f - t / duration;
                rt.anchoredPosition = basePos + UnityEngine.Random.insideUnitCircle * strength * f;
                yield return null;
            }
            rt.anchoredPosition = basePos;
        }

        // ---------- текст

        IEnumerator Type(Text target, string text)
        {
            if (target == null) yield break;
            SetAlpha(target, 1f);
            advance = false;
            for (float shown = 0f; shown < text.Length; shown += Time.unscaledDeltaTime * charsPerSecond)
            {
                if (leaving) yield break;
                if (advance) { advance = false; break; }
                target.text = text.Substring(0, Mathf.Min(text.Length, (int)shown + 1));
                yield return null;
            }
            target.text = text;
        }

        IEnumerator WaitOrAdvance(float seconds)
        {
            advance = false;
            for (float t = 0f; t < seconds && !leaving; t += Time.unscaledDeltaTime)
            {
                if (advance) { advance = false; MenuAudio.Play(Sfx.PageTurn, 0.35f); yield break; }
                yield return null;
            }
        }

        IEnumerator FadeText(Text target, float duration)
        {
            if (target == null) yield break;
            float a0 = target.color.a;
            yield return Tween.Run(duration, k => SetAlpha(target, Mathf.Lerp(a0, 0f, k)));
            target.text = "";
        }

        IEnumerator Title()
        {
            snowTarget = 0f;
            if (imageGroup.alpha > 0f) yield return FadeGroup(imageGroup, 0f, crossFade);
            if (bottomBox != null) yield return FadeGroup(bottomBox, 0f, 0.4f);
            yield return Tween.Wait(1.5f);
            if (titleGroup == null) yield break;
            yield return FadeGroup(titleGroup, 1f, 2.5f);
            yield return WaitOrAdvance(4f);
            yield return FadeGroup(titleGroup, 0f, 1.5f);
        }

        // ---------- снег поверх кадра

        void BuildSnow()
        {
            if (snowLayer == null) return;
            const int count = 90;
            flakes = new RectTransform[count];
            flakeVelocity = new Vector2[count];
            Rect r = snowLayer.rect;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Flake", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(snowLayer, false);
                var img = go.GetComponent<Image>();
                img.sprite = snowFlake;
                img.raycastTarget = false;
                float size = UnityEngine.Random.Range(3f, 9f);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(r.xMin, r.xMax), UnityEngine.Random.Range(r.yMin, r.yMax));
                flakes[i] = rt;
                flakeVelocity[i] = new Vector2(UnityEngine.Random.Range(-18f, 10f), -UnityEngine.Random.Range(30f, 80f) * (size / 6f));
            }
            snowGroup = snowLayer.GetComponent<CanvasGroup>();
            snowGroup.alpha = 0f;
        }

        void Update()
        {
            MenuInput.Tick();
            if (!leaving) SaveSystem.Tick(Time.unscaledDeltaTime);

            if (!leaving)
            {
                if (MenuInput.Cancel) { MenuInput.Consume(); StartCoroutine(Skip()); }
                else if (MenuInput.Submit || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)) { MenuInput.Consume(); advance = true; }
            }

            if (flakes == null) return;
            snowAlpha = Mathf.MoveTowards(snowAlpha, snowTarget, Time.unscaledDeltaTime * 0.5f);
            snowGroup.alpha = snowAlpha;
            if (snowAlpha <= 0f) return;
            Rect r = snowLayer.rect;
            float time = Time.unscaledTime;
            for (int i = 0; i < flakes.Length; i++)
            {
                Vector2 p = flakes[i].anchoredPosition;
                p += (flakeVelocity[i] + new Vector2(Mathf.Sin(time * 0.8f + i) * 12f, 0f)) * Time.unscaledDeltaTime;
                if (p.y < r.yMin - 10f) p = new Vector2(UnityEngine.Random.Range(r.xMin, r.xMax), r.yMax + 10f);
                if (p.x < r.xMin - 10f) p.x = r.xMax + 10f;
                flakes[i].anchoredPosition = p;
            }
        }

        // ---------- выход

        IEnumerator Skip()
        {
            SaveSystem.Current.scene = GameScene();
            yield return Leave(GameScene());
        }

        IEnumerator Leave(string scene)
        {
            if (leaving) yield break;
            leaving = true;
            if (MenuAudio.Instance != null) MenuAudio.Instance.FadeMusic(0f, 1f);
            if (fade != null && fade.alpha < 1f) yield return Tween.Run(1.2f, k => fade.alpha = Mathf.Max(fade.alpha, k), Tween.EaseInOutSine);
            SceneManager.LoadScene(scene);
        }

        // ---------- помощники

        IEnumerator FadeGroup(CanvasGroup group, float to, float duration)
        {
            float from = group.alpha;
            yield return Tween.Run(duration, k => group.alpha = Mathf.Lerp(from, to, k), Tween.EaseInOutSine);
        }

        static void SetText(Text t, string s) { if (t != null) t.text = s; }

        static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            var c = g.color; c.a = a; g.color = c;
        }
    }
}
