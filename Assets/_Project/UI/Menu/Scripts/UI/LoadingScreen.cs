using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// NOW LOADING screen: a hooded wanderer walks along the progress line while a passage from the
    /// journal fades in. Loads the target scene asynchronously and only activates it after a minimum time.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public ScreenPanel panel;
        public Image wanderer;
        public Sprite[] walkFrames;
        public float framesPerSecond = 9f;
        [Header("Floating figure (single sprite)")]
        public float bobAmplitude = 7f;
        public float bobSpeed = 2.1f;
        public float swayDegrees = 1.4f;
        [Tooltip("Faded copies trailing behind the figure (drawn behind it).")]
        public Image[] afterimages;
        public float afterimageSpacing = 16f;
        public RectTransform progressTrack;
        public Image progressFill;
        public Text loadingLabel;
        public Text quote;
        public CanvasGroup quoteGroup;
        public float minimumDuration = 4.2f;
        [TextArea(2, 4)]
        public string[] quotes =
        {
            "Колокола Сен-Вэля не звонили сто зим,\nно каждую ночь я слышу их во сне.",
            "Здесь пепел падает, как снег, и никогда не тает,\nа что горело — уже никто не помнит.",
            "Я вписал твоё имя на последнюю страницу,\nчтобы у книги появилась причина закончиться.",
            "Мост сломали задолго до войны.\nМы просто перестали делать вид, что его починят.",
        };

        public bool IsLoading { get; private set; }

        public void Load(string sceneName, Action onBeforeActivate = null)
        {
            if (IsLoading) return;
            StartCoroutine(Run(sceneName, onBeforeActivate));
        }

        IEnumerator Run(string sceneName, Action onBeforeActivate)
        {
            IsLoading = true;
            if (quote != null && quotes != null && quotes.Length > 0) quote.text = Loc.T(quotes[UnityEngine.Random.Range(0, quotes.Length)]);
            if (quoteGroup != null) quoteGroup.alpha = 0f;
            SetProgress(0f);
            panel.Show();
            yield return Tween.Wait(panel.showDuration);
            if (quoteGroup != null) StartCoroutine(Tween.Fade(quoteGroup, 1f, 1.6f));

            AsyncOperation op = null;
            bool canLoad = Application.CanStreamedLevelBeLoaded(sceneName);
            if (canLoad)
            {
                op = SceneManager.LoadSceneAsync(sceneName);
                op.allowSceneActivation = false;
            }
            else
            {
                Debug.LogWarning($"[AshenMenu] Scene '{sceneName}' is not in the Build Settings – showing the loading screen only.");
            }

            float t = 0f, shown = 0f;
            int frame = 0; float frameTimer = 0f;
            float baseY = wanderer != null ? wanderer.rectTransform.anchoredPosition.y : 0f;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float real = op != null ? Mathf.Clamp01(op.progress / 0.9f) : 1f;
                float timeGate = Mathf.Clamp01(t / minimumDuration);
                float target = Mathf.Min(real, timeGate);
                shown = Mathf.MoveTowards(shown, target, dt * 0.6f);
                SetProgress(shown);

                AnimateFigure(t, baseY);

                frameTimer += dt;
                if (walkFrames != null && walkFrames.Length > 1 && frameTimer >= 1f / framesPerSecond)
                {
                    frameTimer = 0f; frame = (frame + 1) % walkFrames.Length;
                    wanderer.sprite = walkFrames[frame];
                }
                if (loadingLabel != null)
                {
                    var c = loadingLabel.color; c.a = 0.7f + 0.3f * Mathf.Sin(t * 2.4f); loadingLabel.color = c;
                }
                if (shown >= 0.999f) break;
                yield return null;
            }

            if (quoteGroup != null) yield return Tween.Fade(quoteGroup, 0f, 0.8f);
            onBeforeActivate?.Invoke();
            if (op != null)
            {
                op.allowSceneActivation = true;
            }
            else
            {
                panel.Hide();
                IsLoading = false;
            }
        }

        void AnimateFigure(float t, float baseY)
        {
            if (wanderer == null) return;
            var rt = wanderer.rectTransform;
            var p = rt.anchoredPosition;
            p.y = baseY + Mathf.Sin(t * bobSpeed) * bobAmplitude;
            rt.anchoredPosition = p;
            rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * bobSpeed * 0.5f) * swayDegrees);
            if (afterimages == null) return;
            for (int i = 0; i < afterimages.Length; i++)
            {
                var a = afterimages[i];
                if (a == null) continue;
                float lag = (i + 1) * 0.35f;
                var ap = a.rectTransform.anchoredPosition;
                ap.x = p.x - (i + 1) * afterimageSpacing;
                ap.y = baseY + Mathf.Sin((t - lag) * bobSpeed) * bobAmplitude;
                a.rectTransform.anchoredPosition = ap;
                a.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin((t - lag) * bobSpeed * 0.5f) * swayDegrees);
                a.sprite = wanderer.sprite;
            }
        }

        void SetProgress(float k)
        {
            if (progressFill != null) progressFill.fillAmount = k;
            if (wanderer != null && progressTrack != null)
            {
                var rt = wanderer.rectTransform;
                float w = progressTrack.rect.width;
                var p = rt.anchoredPosition;
                p.x = progressTrack.anchoredPosition.x - w * 0.5f + w * k;
                rt.anchoredPosition = p;
            }
        }
    }
}
