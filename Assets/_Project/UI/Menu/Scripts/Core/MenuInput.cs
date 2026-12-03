using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace AshenMenu
{
    /// <summary>
    /// Polls keyboard, gamepad and mouse through the Input System package (the project uses the new input
    /// backend only). Call <see cref="Tick"/> once per frame from a single owner.
    /// </summary>
    public static class MenuInput
    {
        const float FirstRepeatDelay = 0.38f;
        const float RepeatInterval = 0.085f;

        static Vector2Int heldDir;
        static float repeatTimer;
        static int lastTickFrame = -1;
        static bool hadFocus = true;
        static float focusGrace;

        public static Vector2Int Navigate { get; private set; }
        public static bool Submit { get; private set; }
        public static bool Cancel { get; private set; }
        public static bool AnyButton { get; private set; }
        /// <summary>Normalised -1..1 look offset (mouse position or right stick) used for parallax.</summary>
        public static Vector2 LookOffset { get; private set; }
        public static bool UsingGamepad { get; private set; }

        public static void Tick()
        {
            if (lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;

            // Ignore keys and pads while the game is not the active application: otherwise text typed in other
            // applications (W/A/S/D, Space, Enter) would drive the menu when the editor/game runs in the background.
            // A short grace period after focus returns drops keys that were already held when switching back.
            bool focused = HasFocus();
            if (focused && !hadFocus) focusGrace = 0.2f;
            hadFocus = focused;
            if (focusGrace > 0f) { focusGrace -= Time.unscaledDeltaTime; focused = false; }
            var kb = focused ? Keyboard.current : null;
            var pad = focused ? Gamepad.current : null;
            var mouse = Mouse.current;

            Vector2Int dir = Vector2Int.zero;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir.y += 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) dir.y -= 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir.x += 1;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir.x -= 1;
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (pad.dpad.up.isPressed || stick.y > 0.6f) dir.y += 1;
                if (pad.dpad.down.isPressed || stick.y < -0.6f) dir.y -= 1;
                if (pad.dpad.right.isPressed || stick.x > 0.6f) dir.x += 1;
                if (pad.dpad.left.isPressed || stick.x < -0.6f) dir.x -= 1;
            }
            dir.x = Mathf.Clamp(dir.x, -1, 1);
            dir.y = Mathf.Clamp(dir.y, -1, 1);
            if (dir.x != 0 && dir.y != 0) dir.x = 0; // vertical wins on diagonals

            Navigate = Vector2Int.zero;
            if (dir != heldDir)
            {
                heldDir = dir;
                repeatTimer = FirstRepeatDelay;
                Navigate = dir;
            }
            else if (dir != Vector2Int.zero)
            {
                repeatTimer -= Time.unscaledDeltaTime;
                if (repeatTimer <= 0f)
                {
                    repeatTimer = RepeatInterval;
                    Navigate = dir;
                }
            }

            Submit = false; Cancel = false; AnyButton = false;
            if (kb != null)
            {
                Submit |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                Cancel |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                AnyButton |= kb.anyKey.wasPressedThisFrame;
                if (kb.anyKey.wasPressedThisFrame) UsingGamepad = false;
            }
            if (pad != null)
            {
                Submit |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
                Cancel |= pad.buttonEast.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
                foreach (var control in pad.allControls)
                {
                    if (control is ButtonControl button && !control.synthetic && button.wasPressedThisFrame)
                    {
                        AnyButton = true;
                        UsingGamepad = true;
                        break;
                    }
                }
            }
            if (mouse != null)
            {
                AnyButton |= mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                if (mouse.rightButton.wasPressedThisFrame) Cancel = true;
            }

            // look offset for parallax
            Vector2 look = LookOffset;
            if (pad != null && UsingGamepad)
            {
                look = pad.rightStick.ReadValue();
            }
            else if (mouse != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 p = mouse.position.ReadValue();
                look = new Vector2(p.x / Screen.width * 2f - 1f, p.y / Screen.height * 2f - 1f);
            }
            LookOffset = Vector2.ClampMagnitude(look, 1.4f);
        }

        static bool HasFocus()
        {
#if UNITY_EDITOR
            // In the editor Application.isFocused follows the Game view, not the editor application itself.
            if (!UnityEditorInternal.InternalEditorUtility.isApplicationActive) return false;
#endif
            return Application.isFocused;
        }

        /// <summary>Clears one-shot presses so a single key press is not consumed twice in the same frame.</summary>
        public static void Consume()
        {
            Submit = false; Cancel = false; AnyButton = false; Navigate = Vector2Int.zero;
        }
    }
}
