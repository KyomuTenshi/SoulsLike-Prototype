using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Placeholder first scene reached by New Game / Load Game. A journal page writes itself line by line;
    /// then the player can record the game into a save file (the same save page as the menu, in Save mode)
    /// or return to the title. Play time keeps counting and is stored with the save.
    /// Replace this scene with your real first level and set its name on the MenuController.
    /// </summary>
    public class PrologueController : MonoBehaviour
    {
        public string menuScene = "MainMenu";
        [Tooltip("Scene loaded once the page is written. Leave empty to show the save / title choice instead.")]
        public string nextScene = "TestLocation";
        public float holdAfterText = 2.5f;
        public CanvasGroup fade;
        public Text dateLine;
        public Text[] lines;
        public Text prompt;
        public MenuList actions;
        public ScreenPanel actionsPanel;
        public JournalPage journal;
        public SaveSlotSelect slotSelect;
        public float lineDelay = 1.1f;

        [TextArea(3, 8)] public string newGameText =
            "The last bell of Saint Vael fell silent at dusk.\n" +
            "I found the book beneath the altar, its pages blank,\n" +
            "and a sword someone had left standing in the ash.\n" +
            "I think it was waiting for me.";

        [TextArea(3, 8)] public string continueText =
            "I have returned to the broken bridge again.\n" +
            "The ash still falls; the pages still remember.\n" +
            "Whatever I wrote yesterday has quietly changed.\n" +
            "I will keep writing until the book lets me go.";

        bool ready;
        bool saving;
        bool leaving;

        IEnumerator Start()
        {
            SaveSystem.EnsureSession(SceneManager.GetActiveScene().name);
            var rec = SaveSystem.Current;
            string[] text = (SaveSystem.ContinuedSession ? continueText : newGameText).Split('\n');
            if (dateLine != null)
                dateLine.text = (SaveSystem.ContinuedSession ? "The journal, continued" : "The first page") + "  ·  " + rec.difficulty;
            foreach (var l in lines) if (l != null) { var c = l.color; c.a = 0f; l.color = c; }
            if (actionsPanel != null) actionsPanel.Hide(true);
            if (actions != null)
            {
                var save = actions.Find("save");
                if (save != null) save.onSubmit = () => { MenuAudio.Play(Sfx.Confirm, 0.7f); OpenSave(); };
                var leave = actions.Find("title");
                if (leave != null) leave.onSubmit = () => { MenuAudio.Play(Sfx.Back); StartCoroutine(Leave()); };
                actions.onCancel = () => { MenuAudio.Play(Sfx.Back); StartCoroutine(Leave()); };
            }
            if (fade != null) { fade.alpha = 1f; yield return Tween.Run(1.8f, k => fade.alpha = 1f - k, Tween.EaseInOutSine); }
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null) continue;
                lines[i].text = i < text.Length ? text[i] : string.Empty;
                var t = lines[i];
                var rt = t.rectTransform; var basePos = rt.anchoredPosition;
                StartCoroutine(Tween.Run(1.4f, k =>
                {
                    var c = t.color; c.a = k; t.color = c;
                    rt.anchoredPosition = basePos + new Vector2((1f - k) * -14f, 0f);
                }));
                yield return Tween.Wait(lineDelay);
            }
            if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
            {
                // hold the finished page for a moment (any confirm skips), then go straight into the game
                for (float t = 0f; t < holdAfterText && !MenuInput.Submit; t += Time.unscaledDeltaTime) yield return null;
                SaveSystem.Current.scene = nextScene; // Load Game resumes in the game, not on this page
                yield return Leave(nextScene);
                yield break;
            }
            if (actionsPanel != null) actionsPanel.Show();
            if (actions != null) { actions.Intro(0.1f); actions.Activate(0); }
            ready = true;
        }

        void Update()
        {
            MenuInput.Tick();
            if (!leaving) SaveSystem.Tick(Time.unscaledDeltaTime);
            if (!ready || leaving) return;
            if (saving) { slotSelect.HandleInput(); return; }
            if (actions != null) actions.HandleInput();
        }

        void OpenSave()
        {
            if (slotSelect == null) return;
            saving = true;
            actions.Deactivate();
            slotSelect.Open(SlotMode.Save, SaveSystem.CurrentDifficulty, slot =>
            {
                SaveSystem.SaveTo(slot);
                slotSelect.ShowSaved(slot);
                StartCoroutine(CloseSaveAfter(1.8f));
            }, CloseSave);
        }

        IEnumerator CloseSaveAfter(float seconds)
        {
            slotSelect.list.Deactivate();
            yield return Tween.Wait(seconds);
            CloseSave();
        }

        void CloseSave()
        {
            if (!saving) return;
            slotSelect.Close();
            journal.Close();
            saving = false;
            actions.Activate();
        }

        IEnumerator Leave() => Leave(menuScene);

        IEnumerator Leave(string scene)
        {
            if (leaving) yield break;
            leaving = true;
            if (actions != null) actions.Deactivate();
            if (fade != null) yield return Tween.Run(1.2f, k => fade.alpha = k, Tween.EaseInOutSine);
            SceneManager.LoadScene(scene);
        }
    }
}
