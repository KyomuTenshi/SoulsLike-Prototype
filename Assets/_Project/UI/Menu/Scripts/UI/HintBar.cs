using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>Bottom band (Drakengard 3 style): context description on the left, button prompts on the right.</summary>
    public class HintBar : MonoBehaviour
    {
        public DescriptionNote description;
        public Text prompts;
        public string keyColor = "#B9A99A";

        public enum PromptSet { Navigate, Adjust, Back, AnyButton, None }
        PromptSet lastSet = (PromptSet)(-1);
        bool lastGamepad;

        public void SetDescription(string text, bool instant = false)
        {
            if (description != null) description.SetText(text != null ? Loc.T(text).ToUpperInvariant() : string.Empty, instant);
        }

        public void SetPrompts(PromptSet set)
        {
            if (prompts == null) return;
            if (set == lastSet && lastGamepad == MenuInput.UsingGamepad) return;
            lastSet = set;
            lastGamepad = MenuInput.UsingGamepad;
            string K(string key) => $"<color={keyColor}>{key}</color>";
            bool pad = MenuInput.UsingGamepad;
            string sel = pad ? K("D-Pad") : K("↑ ↓");
            string adj = K("← →");
            string ok = pad ? K("A") : K("Enter");
            string back = pad ? K("B") : K("Esc");
            prompts.text = set switch
            {
                PromptSet.Navigate => $"{sel}  {Loc.T("Выбор")}        {ok}  {Loc.T("Принять")}        {back}  {Loc.T("Назад")}",
                PromptSet.Adjust => $"{sel}  {Loc.T("Выбор")}        {adj}  {Loc.T("Изменить")}        {back}  {Loc.T("Назад")}",
                PromptSet.Back => $"{back}  {Loc.T("Назад")}",
                PromptSet.AnyButton => string.Empty,
                _ => string.Empty
            };
        }

        void Update()
        {
            // refresh glyphs when the player switches between keyboard and gamepad
            if (lastGamepad != MenuInput.UsingGamepad && (int)lastSet >= 0) SetPrompts(lastSet);
        }
    }
}
