using System.Collections;
using AshenMenu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SG {
    // Экран смерти: через пару секунд после гибели игрока затемнение, разорванная бумага,
    // «КОНЕЦ ИГРЫ» и выбор «Продолжить» (с последнего сохранения у точки доступа) или «Выйти» (в главное меню).
    public class GameOverUI : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform paper;
        public CanvasGroup title;
        public MenuList options;
        public string mainMenuScene = "MainMenu";
        public float delayAfterDeath = 2.2f;

        PlayerStatsManager playerStats;
        InputHandler inputHandler;
        bool shown;
        bool busy;

        void Start()
        {
            playerStats = FindFirstObjectByType<PlayerStatsManager>();
            inputHandler = FindFirstObjectByType<InputHandler>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            gameObject.SetActive(true);

            if (options != null)
            {
                MenuItem resume = options.Find("continue");
                if (resume != null) resume.onSubmit = Continue;
                MenuItem exit = options.Find("exit");
                if (exit != null) exit.onSubmit = Exit;
            }
        }

        void Update()
        {
            if (!shown)
            {
                if (playerStats != null && playerStats.isDead)
                    StartCoroutine(Show());
                return;
            }

            if (busy || options == null || !options.IsActive)
                return;

            MenuInput.Tick();
            options.HandleInput();
        }

        IEnumerator Show()
        {
            shown = true;
            if (WorldMusic.Instance != null) WorldMusic.Instance.FadeOut(delayAfterDeath);
            yield return new WaitForSecondsRealtime(delayAfterDeath);

            if (inputHandler != null) inputHandler.SetGameplayInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            group.blocksRaycasts = true;
            title.alpha = 0f;

            yield return Tween.Run(1.6f, k => group.alpha = k, Tween.EaseInOutSine);
            MenuAudio.Play(Sfx.PageTurn, 0.8f);
            yield return Tween.Run(0.9f, k =>
            {
                if (paper != null) paper.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, k);
            }, Tween.EaseOutCubic);
            yield return Tween.Run(1.2f, k => title.alpha = k, Tween.EaseInOutSine);

            if (options != null)
            {
                options.Intro(0.1f);
                options.Activate(0);
            }
        }

        void Continue()
        {
            if (busy) return;
            busy = true;
            MenuAudio.Play(Sfx.Confirm);
            StartCoroutine(Leave(() =>
            {
                // Есть сохранение — загрузка с последней точки доступа, иначе локация начинается заново
                WorldSaveGameManager save = WorldSaveGameManager.instance;
                if (save != null && save.HasSaveFile())
                    save.LoadGame();
                else
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }));
        }

        void Exit()
        {
            if (busy) return;
            busy = true;
            MenuAudio.Play(Sfx.Back);
            StartCoroutine(Leave(() => SceneManager.LoadScene(mainMenuScene)));
        }

        IEnumerator Leave(System.Action next)
        {
            if (options != null) options.Deactivate();
            yield return Tween.Run(1f, k => title.alpha = 1f - k, Tween.EaseInOutSine);
            Time.timeScale = 1f;
            next();
        }
    }
}
