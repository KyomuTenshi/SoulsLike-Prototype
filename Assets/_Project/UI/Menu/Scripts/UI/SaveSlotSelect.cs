using System;
using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    public enum SlotMode { Load, NewGame, Save }

    /// <summary>
    /// Save-file page with three slots (NieR Replicant style). Reads the real files from <see cref="SaveSystem"/>.
    /// Load: empty slots cannot be chosen. New Game / Save: a filled slot asks before it is overwritten.
    /// </summary>
    public class SaveSlotSelect : MonoBehaviour
    {
        public JournalPage page;
        public ScreenPanel content;
        public MenuList list;
        public SaveSlotView[] slots;
        public Text difficultyValue;
        public DialogBox confirm;

        Action<int> onChosen;
        Action onCancel;
        SlotMode mode;
        Difficulty shownDifficulty;
        bool bound;

        public bool IsOpen { get; private set; }

        void Bind()
        {
            if (bound) return;
            bound = true;
            for (int i = 0; i < list.items.Count; i++)
            {
                int slot = i;
                list.items[i].onSubmit = () => Submit(slot);
            }
            list.onCancel = Cancel;
            list.SelectionChanged += OnSelection;
        }

        public void Open(SlotMode slotMode, Difficulty difficulty, Action<int> chosen, Action cancel)
        {
            Bind();
            IsOpen = true;
            mode = slotMode;
            shownDifficulty = difficulty;
            onChosen = chosen;
            onCancel = cancel;
            page.Open(mode switch
            {
                SlotMode.Load => "Выберите сохранение для загрузки.",
                SlotMode.NewGame => "Выберите файл для сохранения новой игры.",
                _ => "Выберите файл для сохранения игры.",
            });
            Refresh();
            content.Show();
            list.ClearSelection();
            list.Activate(DefaultSlot());
            list.Intro(0.1f);
            page.SetNote(null);
        }

        public void Close()
        {
            IsOpen = false;
            list.Deactivate();
            content.Hide();
            page.SetNote(null);
        }

        public void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var r = SaveSystem.Read(i);
                slots[i].Show(r);
                var item = list.items[i];
                item.description = r != null
                    ? $"{r.chapter} — {r.location}."
                    : (mode == SlotMode.Load ? "В этом файле нет данных." : "Сохраните игру в этот пустой файл.");
            }
            UpdateDifficulty(list.Current);
        }

        /// <summary>Refreshes the slot and presses the red seal on it after a successful save.</summary>
        public void ShowSaved(int slot)
        {
            Refresh();
            if (slot >= 0 && slot < slots.Length && slots[slot].stamp != null) slots[slot].stamp.Play();
            page.SetNote("Игра записана в журнал.");
        }

        public void HandleInput()
        {
            if (!IsOpen) return;
            if (confirm != null && confirm.IsOpen) { confirm.HandleInput(); return; }
            list.HandleInput();
        }

        int DefaultSlot()
        {
            if (mode == SlotMode.Save && SaveSystem.Current != null) return Mathf.Clamp(SaveSystem.Current.slot, 0, slots.Length - 1);
            int newest = -1; long ticks = -1; int firstEmpty = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                var r = slots[i].Record;
                if (r == null) { if (firstEmpty < 0) firstEmpty = i; continue; }
                if (r.savedAtTicks > ticks) { ticks = r.savedAtTicks; newest = i; }
            }
            if (mode == SlotMode.NewGame && firstEmpty >= 0) return firstEmpty;
            return newest >= 0 ? newest : 0;
        }

        void OnSelection(MenuItem item)
        {
            if (!IsOpen) return;
            UpdateDifficulty(item);
            var empty = item != null && slots[list.items.IndexOf(item)].Record == null;
            page.SetNote(mode == SlotMode.Load && empty ? item.description : null);
        }

        void UpdateDifficulty(MenuItem item)
        {
            if (difficultyValue == null) return;
            if (mode == SlotMode.Load)
            {
                int i = item != null ? list.items.IndexOf(item) : -1;
                var r = i >= 0 ? slots[i].Record : null;
                difficultyValue.text = r != null ? DifficultyRules.Label(r.difficulty) : "—";
            }
            else difficultyValue.text = DifficultyRules.Label(shownDifficulty);
        }

        void Submit(int slot)
        {
            if (!IsOpen) return;
            var record = slots[slot].Record;
            if (mode == SlotMode.Load)
            {
                if (record == null)
                {
                    MenuAudio.Play(Sfx.Back);
                    page.SetNote("В этом файле нет данных.");
                    return;
                }
                MenuAudio.Play(Sfx.Confirm, 0.7f);
                onChosen?.Invoke(slot);
                return;
            }
            if (record == null || confirm == null)
            {
                MenuAudio.Play(Sfx.Confirm, 0.7f);
                onChosen?.Invoke(slot);
                return;
            }
            list.Deactivate();
            confirm.Open("Перезаписать это сохранение?\nЗапись в файле будет потеряна.", new[] { "Да", "Нет" }, choice =>
            {
                list.Activate(slot);
                if (choice == 0) { MenuAudio.Play(Sfx.Confirm, 0.7f); onChosen?.Invoke(slot); }
                else MenuAudio.Play(Sfx.Back);
            }, 1);
        }

        void Cancel()
        {
            if (!IsOpen) return;
            MenuAudio.Play(Sfx.Back);
            onCancel?.Invoke();
        }
    }
}
