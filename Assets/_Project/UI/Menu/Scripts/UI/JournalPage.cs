using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// The open book used by the difficulty and save-slot screens (NieR Replicant style): background page,
    /// prompt tab, instruction line with a fleuron and a taped description note.
    /// </summary>
    public class JournalPage : MonoBehaviour
    {
        public ScreenPanel panel;
        public Text instruction;
        public ScreenPanel notePanel;
        public DescriptionNote note;

        public bool IsOpen => panel != null && panel.IsVisible;

        public void Open(string instructionText)
        {
            if (panel != null && !panel.IsVisible) { panel.Show(); MenuAudio.Play(Sfx.PageTurn, 0.8f); }
            SetInstruction(instructionText);
        }

        public void Close()
        {
            if (panel != null) panel.Hide();
            if (notePanel != null) notePanel.Hide();
        }

        public void SetInstruction(string text)
        {
            if (instruction != null) instruction.text = Loc.T(text) ?? string.Empty;
        }

        /// <summary>Shows the taped note with <paramref name="text"/>, or hides it for an empty string.</summary>
        public void SetNote(string text, bool instant = false)
        {
            if (notePanel == null || note == null) return;
            if (string.IsNullOrEmpty(text)) { notePanel.Hide(); return; }
            text = Loc.T(text);
            if (!notePanel.IsVisible) { notePanel.Show(); note.SetText(text, true); }
            else note.SetText(text, instant);
        }
    }
}
