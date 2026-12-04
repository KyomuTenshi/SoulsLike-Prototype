using System;
using UnityEngine;

namespace AshenMenu
{
    /// <summary>"Select the game's difficulty level." — Easy / Normal / Hard / Return, with a check by the current choice.</summary>
    public class DifficultySelect : MonoBehaviour
    {
        public JournalPage page;
        public ScreenPanel content;
        public MenuList list;
        public RectTransform check;
        public float checkX = 322f;
        public string instructionText = "Select the game's difficulty level.";

        static readonly string[] Ids = { "easy", "normal", "hard" };

        Action<Difficulty> onChosen;
        Action onCancel;
        Difficulty marked = Difficulty.Normal;
        bool bound;

        public bool IsOpen { get; private set; }

        void Bind()
        {
            if (bound) return;
            bound = true;
            for (int i = 0; i < Ids.Length; i++)
            {
                var item = list.Find(Ids[i]);
                if (item == null) continue;
                var d = (Difficulty)i;
                item.description = DifficultyRules.Describe(d);
                item.onSubmit = () => Choose(d);
            }
            var ret = list.Find("return");
            if (ret != null)
            {
                ret.description = "Return to the title menu.";
                ret.onSubmit = Cancel;
            }
            list.onCancel = Cancel;
            list.SelectionChanged += item => { if (IsOpen) page.SetNote(item != null ? item.description : null); };
        }

        public void Open(Difficulty current, Action<Difficulty> chosen, Action cancel)
        {
            Bind();
            IsOpen = true;
            marked = current;
            onChosen = chosen;
            onCancel = cancel;
            page.Open(instructionText);
            content.Show();
            list.ClearSelection();
            list.Activate((int)current);
            list.Intro(0.1f);
            page.SetNote(list.Current != null ? list.Current.description : null);
        }

        public void Close()
        {
            IsOpen = false;
            list.Deactivate();
            content.Hide();
        }

        public void HandleInput()
        {
            if (IsOpen) list.HandleInput();
        }

        void Choose(Difficulty d)
        {
            if (!IsOpen) return;
            marked = d;
            MenuAudio.Play(Sfx.Confirm, 0.7f);
            onChosen?.Invoke(d);
        }

        void Cancel()
        {
            if (!IsOpen) return;
            MenuAudio.Play(Sfx.Back);
            onCancel?.Invoke();
        }

        void LateUpdate()
        {
            if (check == null) return;
            var item = list.Find(Ids[(int)marked]);
            if (item == null) return;
            var y = ((RectTransform)item.transform).anchoredPosition.y;
            check.anchoredPosition = new Vector2(checkX, y - 2f);
            var cg = item.GetComponent<CanvasGroup>();
            var img = check.GetComponent<UnityEngine.UI.Graphic>();
            if (img != null && cg != null) { var c = img.color; c.a = cg.alpha; img.color = c; }
        }
    }
}
