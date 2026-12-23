using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.Player
{
    /// <summary>
    /// Reads gameplay input via Unity Input System (WebGL-safe Keyboard/Mouse polling).
    /// Active bindings per SSOT: WASD move, Mouse aim, LMB fire, RMB Ruler Slash (Tier B),
    /// Space dodge, E interact, Left Shift held to run (only where PlayerController enables walk/run). Pause (P) is handled exclusively by PauseController.
    /// No Tab pause and no Shift parry.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 MouseScreenPosition { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FirePressedThisFrame { get; private set; }
        public bool SlashPressedThisFrame { get; private set; }
        public bool DodgePressedThisFrame { get; private set; }
        public bool InteractPressedThisFrame { get; private set; }
        public bool RunHeld { get; private set; }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null)
            {
                float x = 0f;
                float y = 0f;

                if (keyboard.aKey.isPressed) x -= 1f;
                if (keyboard.dKey.isPressed) x += 1f;
                if (keyboard.sKey.isPressed) y -= 1f;
                if (keyboard.wKey.isPressed) y += 1f;

                Vector2 rawMove = new Vector2(x, y);
                MoveInput = rawMove.sqrMagnitude > 1f ? rawMove.normalized : rawMove;

                DodgePressedThisFrame = keyboard.spaceKey.wasPressedThisFrame;
                InteractPressedThisFrame = keyboard.eKey.wasPressedThisFrame;
                RunHeld = keyboard.leftShiftKey.isPressed;
            }
            else
            {
                MoveInput = Vector2.zero;
                DodgePressedThisFrame = false;
                InteractPressedThisFrame = false;
                RunHeld = false;
            }

            if (mouse != null)
            {
                MouseScreenPosition = mouse.position.ReadValue();
                FireHeld = mouse.leftButton.isPressed;
                FirePressedThisFrame = mouse.leftButton.wasPressedThisFrame;
                SlashPressedThisFrame = mouse.rightButton.wasPressedThisFrame;
            }
            else
            {
                FireHeld = false;
                FirePressedThisFrame = false;
                SlashPressedThisFrame = false;
            }
        }

        private void OnDisable()
        {
            MoveInput = Vector2.zero;
            FireHeld = false;
            FirePressedThisFrame = false;
            SlashPressedThisFrame = false;
            DodgePressedThisFrame = false;
            InteractPressedThisFrame = false;
            RunHeld = false;
        }
    }
}
