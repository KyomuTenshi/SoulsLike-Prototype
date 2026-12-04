using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AshenMenu
{
    public enum PromptAction { Navigate, Confirm, Back, Interact, Pause }
    public enum InputScheme { KeyboardMouse, Xbox, PlayStation, Nintendo }

    /// <summary>Какое устройство игрок трогал последним: клавиатура с мышью или геймпад (и какой).</summary>
    public static class InputSchemes
    {
        static InputScheme current;
        static int checkedFrame = -1;

        public static InputScheme Current
        {
            get
            {
                if (checkedFrame != Time.frameCount)
                {
                    checkedFrame = Time.frameCount;
                    Detect();
                }
                return current;
            }
        }

        static void Detect()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && PadTouched(pad))
            {
                current = Classify(pad);
                return;
            }

            if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.delta.ReadValue().sqrMagnitude > 25f)))
                current = InputScheme.KeyboardMouse;
        }

        static bool PadTouched(Gamepad pad)
        {
            return pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
                || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                || pad.dpad.ReadValue().sqrMagnitude > 0.25f
                || pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.rightStick.ReadValue().sqrMagnitude > 0.25f;
        }

        // По раскладке Input System: DualShock / DualSense — PlayStation, Switch Pro — Nintendo, остальное — Xbox
        static InputScheme Classify(Gamepad pad)
        {
            string id = (pad.layout + " " + pad.displayName + " " + pad.description.manufacturer + " " + pad.description.product).ToLowerInvariant();
            if (id.Contains("dualshock") || id.Contains("dualsense") || id.Contains("sony") || id.Contains("playstation"))
                return InputScheme.PlayStation;
            if (id.Contains("switch") || id.Contains("nintendo"))
                return InputScheme.Nintendo;
            return InputScheme.Xbox;
        }
    }

    /// <summary>
    /// Подсказка кнопки: на клавиатуре — родная клавиша меню (рамка с надписью), на геймпаде — значок кнопки
    /// того геймпада, которым играют (Kenney Input Prompts, CC0).
    /// </summary>
    public class InputPrompt : MonoBehaviour
    {
        public PromptAction action;
        public InputGlyphSet glyphs;
        [Tooltip("Что показывается на клавиатуре (рамка клавиши с текстом)")]
        public GameObject keyboardVisual;
        [Tooltip("Значок кнопки геймпада")]
        public Image padGlyph;

        InputScheme shown = (InputScheme)(-1);

        void OnEnable() => Refresh(true);
        void Update() => Refresh(false);

        void Refresh(bool force)
        {
            InputScheme scheme = InputSchemes.Current;
            if (!force && scheme == shown)
                return;
            shown = scheme;

            Sprite glyph = glyphs != null ? glyphs.Get(action, scheme) : null;
            bool usePad = scheme != InputScheme.KeyboardMouse && glyph != null;

            if (keyboardVisual != null) keyboardVisual.SetActive(!usePad);
            if (padGlyph != null)
            {
                padGlyph.enabled = usePad;
                if (usePad) padGlyph.sprite = glyph;
            }
        }
    }
}
