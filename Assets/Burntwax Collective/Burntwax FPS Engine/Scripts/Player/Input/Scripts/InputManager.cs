using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Burntwax
{
    public class InputManager : MonoBehaviour
    {

        public static InputManager Instance;
        public Vector2 MoveInput = Vector2.zero;
        public Vector2 LookInput = Vector2.zero;
        public bool InvertMouseY { get; private set; } = true;

        public bool interactIsPressed = false;

        public bool moveIsPressed { get; private set; } = false;

        public bool crouchIsPressed { get; private set; } = false;
        public bool jumpIsPressed /*{ get; private set; }*/ = false;
        public bool pauseIsPressed = false;


        public float mouseScroll { get; private set; } = 0;
        public int weaponSelectID { get; private set; } = -1;
        public bool HasWeaponSelectInput { get { return weaponSelectID >= 0; } }

        public bool useGloves = false;
        public bool gloveShootIsPressed { get; private set; } = false;


        public bool aimIsPressed { get; private set; } = false;
        public bool shootIsPressed = false;
        public bool reloadIsPressed { get; private set; } = false;
        public bool sprintIsPressed { get; private set; } = false;


        public bool saveIsPressed { get; private set; } = false;
        public bool loadIsPressed { get; private set; } = false;

        PlayerInput input;

        void Awake()
        {


            Instance = this;
        }

        private void OnEnable()
        {
            input = new PlayerInput();
            input.OnFoot.Enable();
            // The increment "subscribes" to the fucntion and plus or minusing it prevents memory leaks
            input.OnFoot.Move.performed += SetMove;
            input.OnFoot.Move.canceled += SetMove;

            input.OnFoot.Look.performed += SetLook;
            input.OnFoot.Look.canceled += SetLook;

            input.OnFoot.Sprint.started += SetSprint;
            input.OnFoot.Sprint.canceled += SetSprint;

            input.OnFoot.Aim.started += SetAim;
            input.OnFoot.Aim.canceled += SetAim;

            input.OnFoot.Crouch.started += SetCrouch;
            input.OnFoot.Crouch.canceled += SetCrouch;

            input.OnFoot.Jump.started += SetJump;
            input.OnFoot.Jump.canceled += SetJump;

            input.OnFoot.Pause.started += SetPause;
            input.OnFoot.Pause.canceled += SetPause;

            input.OnFoot.Shoot.started += SetShoot;
            input.OnFoot.Shoot.canceled += SetShoot;

            input.OnFoot.Reload.started += SetReload;
            input.OnFoot.Reload.canceled += SetReload;

            input.OnFoot.WeaponScroll.performed += SetScroll;
            input.OnFoot.WeaponScroll.canceled += SetScroll;

            input.OnFoot.WeaponSelect.started += SetSelect;
            input.OnFoot.WeaponSelect.canceled += SetSelect;

            input.OnFoot.Interact.started += SetInteract;
            input.OnFoot.Interact.canceled += SetInteract;

            input.OnFoot.Gloves.started += SetGloves;
            input.OnFoot.Gloves.canceled += SetGloves;

            input.OnFoot.Save.started += SetSave;
            input.OnFoot.Save.canceled += SetSave;

            input.OnFoot.Load.started += SetLoad;
            input.OnFoot.Load.canceled += SetLoad;


        }

        // Disabling "unsubscribes"
        private void OnDisable()
        {
            input.OnFoot.Move.performed -= SetMove;
            input.OnFoot.Move.canceled -= SetMove;

            input.OnFoot.Look.performed -= SetLook;
            input.OnFoot.Look.canceled -= SetLook;

            input.OnFoot.Sprint.started -= SetSprint;
            input.OnFoot.Sprint.canceled -= SetSprint;

            input.OnFoot.Aim.started -= SetAim;
            input.OnFoot.Aim.canceled -= SetAim;

            input.OnFoot.Crouch.started -= SetCrouch;
            input.OnFoot.Crouch.canceled -= SetCrouch;

            input.OnFoot.Jump.started -= SetJump;
            input.OnFoot.Jump.canceled -= SetJump;

            input.OnFoot.Pause.started -= SetPause;
            input.OnFoot.Pause.canceled -= SetPause;

            input.OnFoot.Shoot.started -= SetShoot;
            input.OnFoot.Shoot.canceled -= SetShoot;

            input.OnFoot.Reload.started -= SetReload;
            input.OnFoot.Reload.canceled -= SetReload;

            input.OnFoot.WeaponScroll.performed -= SetScroll;
            input.OnFoot.WeaponScroll.canceled -= SetScroll;

            input.OnFoot.WeaponSelect.started -= SetSelect;
            input.OnFoot.WeaponSelect.canceled -= SetSelect;

            input.OnFoot.Interact.started -= SetInteract;
            input.OnFoot.Interact.canceled -= SetInteract;

            input.OnFoot.Gloves.started -= SetGloves;
            input.OnFoot.Gloves.canceled -= SetGloves;

            input.OnFoot.Save.started -= SetSave;
            input.OnFoot.Save.canceled -= SetSave;

            input.OnFoot.Load.started -= SetLoad;
            input.OnFoot.Load.canceled -= SetLoad;


            input.OnFoot.Disable();
        }


        private void Update()
        {


        }

        // These two functions handle the reading of the look and moving 2d values given from the player
        private void SetMove(InputAction.CallbackContext ctx)
        {
            MoveInput = ctx.ReadValue<Vector2>();
            moveIsPressed = !(MoveInput == Vector2.zero);
        }

        private void SetLook(InputAction.CallbackContext ctx)
        {
            LookInput = ctx.ReadValue<Vector2>();
        }

        // checks if context has "started" 
        private void SetSprint(InputAction.CallbackContext ctx)
        {
            sprintIsPressed = ctx.started;
        }

        private void SetAim(InputAction.CallbackContext ctx)
        {
            aimIsPressed = ctx.started;
        }

        private void SetCrouch(InputAction.CallbackContext ctx)
        {
            crouchIsPressed = ctx.started;
        }

        private void SetJump(InputAction.CallbackContext ctx)
        {
            jumpIsPressed = ctx.started;
        }

        private void SetPause(InputAction.CallbackContext ctx)
        {
            pauseIsPressed = ctx.started;
        }

        private void SetShoot(InputAction.CallbackContext ctx)
        {
            shootIsPressed = ctx.started;
        }

        private void SetReload(InputAction.CallbackContext ctx)
        {
            reloadIsPressed = ctx.started;
        }

        private void SetScroll(InputAction.CallbackContext ctx)
        {
            mouseScroll = ctx.ReadValue<float>();
        }

        private void SetSelect(InputAction.CallbackContext ctx)
        {
            weaponSelectID = GetWeaponIDFromControl(ctx.control);
        }

        private int GetWeaponIDFromControl(InputControl control)
        {
            KeyControl key = control as KeyControl;
            if (key == null)
                return -1;

            switch (key.keyCode)
            {
                case Key.Digit1:
                case Key.Numpad1:
                    return 0;
                case Key.Digit2:
                case Key.Numpad2:
                    return 1;
                case Key.Digit3:
                case Key.Numpad3:
                    return 2;
                case Key.Digit4:
                case Key.Numpad4:
                    return 3;
                case Key.Digit5:
                case Key.Numpad5:
                    return 4;
                case Key.Digit6:
                case Key.Numpad6:
                    return 5;
                case Key.Digit7:
                case Key.Numpad7:
                    return 6;
                case Key.Digit8:
                case Key.Numpad8:
                    return 7;
                case Key.Digit9:
                case Key.Numpad9:
                    return 8;
                default:
                    return -1;
            }
        }

        public void ConsumeWeaponSwitchInput()
        {
            weaponSelectID = -1;
            mouseScroll = 0f;
        }

        private void SetInteract(InputAction.CallbackContext ctx)
        {
            interactIsPressed = ctx.started;
        }

        private void SetGloves(InputAction.CallbackContext ctx)
        {
            useGloves = ctx.started;
        }

        private void SetGloveShoot(InputAction.CallbackContext ctx)
        {
            gloveShootIsPressed = ctx.started;
        }


        private void SetSave(InputAction.CallbackContext ctx)
        {
            saveIsPressed = ctx.started;
        }

        private void SetLoad(InputAction.CallbackContext ctx)
        {
            loadIsPressed = ctx.started;
        }
    }

}