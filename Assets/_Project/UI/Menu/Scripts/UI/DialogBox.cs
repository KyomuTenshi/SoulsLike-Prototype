using System;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Paper note dialog: a message, optional record details and up to three horizontal options.</summary>
    public class DialogBox : MonoBehaviour
    {
        public ScreenPanel panel;
        public Text message;
        public Text detailLabels;
        public Text detailValues;
        public GameObject detailsRoot;
        public MenuList options;
        public RectTransform sheet;
        public float sheetHeightPlain = 396f;
        public float sheetHeightDetails = 560f;

        Action<int> callback;
        public bool IsOpen { get; private set; }

        public void Open(string text, string[] choices, Action<int> onChoice, int defaultIndex = 0,
                         string labels = null, string values = null)
        {
            IsOpen = true;
            callback = onChoice;
            message.text = Loc.T(text);
            bool hasDetails = !string.IsNullOrEmpty(labels);
            if (detailsRoot != null) detailsRoot.SetActive(hasDetails);
            if (detailLabels != null) detailLabels.text = labels ?? string.Empty;
            if (detailValues != null) detailValues.text = values ?? string.Empty;
            if (sheet != null) sheet.sizeDelta = new Vector2(sheet.sizeDelta.x, hasDetails ? sheetHeightDetails : sheetHeightPlain);

            for (int i = 0; i < options.items.Count; i++)
            {
                var item = options.items[i];
                bool used = i < choices.Length;
                item.gameObject.SetActive(used);
                if (!used) continue;
                item.SetLabel(Loc.T(choices[i]));
                int captured = i;
                item.onSubmit = () => Choose(captured);
            }
            LayoutOptions(choices.Length);
            options.onCancel = () => Choose(choices.Length - 1);
            panel.Show();
            options.ClearSelection();
            options.Activate(Mathf.Clamp(defaultIndex, 0, choices.Length - 1));
            options.Intro(0.12f);
            MenuAudio.Play(Sfx.PageTurn, 0.8f);
        }

        void LayoutOptions(int count)
        {
            const float spacing = 230f;
            float start = -(count - 1) * spacing * 0.5f;
            int n = 0;
            foreach (var item in options.items)
            {
                if (!item.gameObject.activeSelf) continue;
                options.SetHomeX(item, start + n * spacing);
                n++;
            }
        }

        void Choose(int index)
        {
            if (!IsOpen) return;
            IsOpen = false;
            options.Deactivate();
            panel.Hide();
            var cb = callback; callback = null;
            cb?.Invoke(index);
        }

        public bool HandleInput() => IsOpen && options.HandleInput();
    }
}
