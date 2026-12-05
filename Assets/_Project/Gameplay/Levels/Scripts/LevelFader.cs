using System;
using System.Collections;
using AshenMenu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SG {
    // Переход между уровнями через экран загрузки игры (Resources/Level Loading Screen — копия экрана из главного меню,
    // создаётся Tools → SoulsLike → Create Level Loading Screen). Живёт между сценами.
    // Если префаба нет — простое затемнение, чтобы переход всё равно работал.
    public class LevelFader : MonoBehaviour
    {
        const string ScreenResource = "Level Loading Screen";

        static LevelFader instance;
        Image black;

        public static LevelFader Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("Level Fader");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<LevelFader>();
                }
                return instance;
            }
        }

        // Загрузить сцену за экраном загрузки. onBeforeActivate — перед тем, как новая сцена станет активной.
        public IEnumerator Load(string scene, Action onBeforeActivate)
        {
            GameObject prefab = Resources.Load<GameObject>(ScreenResource);
            LoadingScreen screen = null;
            GameObject screenRoot = null;
            if (prefab != null)
            {
                screenRoot = Instantiate(prefab, transform);
                screen = screenRoot.GetComponentInChildren<LoadingScreen>(true);
            }

            if (screen == null)
            {
                if (screenRoot != null) Destroy(screenRoot);
                yield return Fade(1f, 0.6f);
                onBeforeActivate?.Invoke();
                AsyncOperation op = SceneManager.LoadSceneAsync(scene);
                while (op != null && !op.isDone) yield return null;
                yield return null;
                yield return Fade(0f, 0.6f);
                yield break;
            }

            bool loaded = false;
            void OnLoaded(Scene s, LoadSceneMode m) { if (s.name == scene) loaded = true; }
            SceneManager.sceneLoaded += OnLoaded;
            screen.Load(scene, onBeforeActivate);
            while (!loaded) yield return null;
            SceneManager.sceneLoaded -= OnLoaded;

            // Пара кадров: игрок уже стоит у точки появления, камера на месте — тогда убираем экран
            yield return null;
            yield return null;
            screen.panel.Hide();
            yield return new WaitForSecondsRealtime(screen.panel.hideDuration + 0.05f);
            Destroy(screenRoot);
        }

        IEnumerator Fade(float to, float seconds)
        {
            if (black == null)
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 200;
                GameObject imageGo = new GameObject("Black", typeof(RectTransform));
                imageGo.transform.SetParent(transform, false);
                black = imageGo.AddComponent<Image>();
                black.color = new Color(0f, 0f, 0f, 0f);
                black.raycastTarget = false;
                RectTransform r = black.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            float from = black.color.a;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t));
                yield return null;
            }
            black.color = new Color(0f, 0f, 0f, to);
        }
    }
}
