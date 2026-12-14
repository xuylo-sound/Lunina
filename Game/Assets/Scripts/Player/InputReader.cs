using Lunina.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lunina.Player
{
    /// <summary>
    /// Owns the player's Input System actions (keyboard/mouse + gamepad bindings defined in code, so no
    /// generated asset is needed). Controllers read intent from here and never touch devices directly.
    /// Swap for a .inputactions asset + rebinding UI later without changing any controller.
    /// Reads as "no input" while the pause menu is open.
    /// </summary>
    public sealed class InputReader : MonoBehaviour
    {
        private InputAction _move;
        private InputAction _interact;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _attack;
        private InputAction _lure;

        private static bool Blocked => Time.timeScale == 0f || PauseMenu.BlocksGameplayInput;

        public Vector2 Move => Blocked ? Vector2.zero : _move.ReadValue<Vector2>();
        public bool InteractPressed => !Blocked && _interact.WasPressedThisFrame();
        public bool InteractHeld => !Blocked && _interact.IsPressed();
        public bool SprintHeld => !Blocked && _sprint.IsPressed();
        public bool JumpPressed => !Blocked && _jump.WasPressedThisFrame();
        public bool JumpHeld => !Blocked && _jump.IsPressed();
        public bool JumpReleased => !Blocked && _jump.WasReleasedThisFrame();
        public bool LurePressed => !Blocked && _lure.WasPressedThisFrame();
        public bool AttackPressed => !Blocked && _attack.WasPressedThisFrame();

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _interact = new InputAction("Interact", InputActionType.Button);
            _interact.AddBinding("<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonNorth");

            _sprint = new InputAction("Sprint", InputActionType.Button);
            _sprint.AddBinding("<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftShoulder");

            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _lure = new InputAction("Lure", InputActionType.Button);
            _lure.AddBinding("<Keyboard>/q");
            _lure.AddBinding("<Gamepad>/rightShoulder");
            _attack = new InputAction("Attack", InputActionType.Button);
            _attack.AddBinding("<Keyboard>/j");
            _attack.AddBinding("<Mouse>/leftButton");
            _attack.AddBinding("<Gamepad>/buttonWest");
        }

        private void OnEnable() => SetEnabled(true);
        private void OnDisable() => SetEnabled(false);

        private void OnDestroy()
        {
            _move.Dispose();
            _interact.Dispose();
            _sprint.Dispose();
            _jump.Dispose();
            _attack.Dispose();
            _lure.Dispose();
        }

        private void SetEnabled(bool on)
        {
            foreach (var a in new[] { _move, _interact, _sprint, _jump, _attack, _lure })
            {
                if (on) a.Enable();
                else a.Disable();
            }
        }
    }
}
