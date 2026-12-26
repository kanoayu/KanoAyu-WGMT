using System;
using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace KanoAyuWGMT.Input
{
    public class InputHub : MonoBehaviour
    {
        public static InputHub Instance { get; private set; }

        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }
        public bool ShiftUpPressed { get; private set; }
        public bool ShiftDownPressed { get; private set; }
        public bool HandbrakeHeld { get; private set; }
        public bool PassFlashPressed { get; private set; }
        public bool PassFlashHeld { get; private set; }
        public bool CameraPressed { get; private set; }
        public bool FullscreenTogglePressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool CancelPressed { get; private set; }
        public bool IsRebinding { get; private set; }
        public string ActiveDeviceLabel { get; private set; } = "Keyboard";

        private InputActionId _rebindAction;
        private InputDeviceKind _rebindDevice;
        private Action<string> _rebindCallback;

        private readonly Dictionary<InputActionId, string> _defaultKeys = new Dictionary<InputActionId, string>
        {
            { InputActionId.Throttle, "w" },
            { InputActionId.Brake, "s" },
            { InputActionId.SteerLeft, "a" },
            { InputActionId.SteerRight, "d" },
            { InputActionId.ShiftUp, "e" },
            { InputActionId.ShiftDown, "q" },
            { InputActionId.Handbrake, "space" },
            { InputActionId.PassFlash, "f" },
            { InputActionId.CameraSwitch, "c" },
            { InputActionId.Pause, "escape" }
        };

        private readonly Dictionary<InputActionId, string> _defaultPad = new Dictionary<InputActionId, string>
        {
            { InputActionId.Throttle, "rightTrigger" },
            { InputActionId.Brake, "leftTrigger" },
            { InputActionId.SteerLeft, "leftStickLeft" },
            { InputActionId.SteerRight, "leftStickRight" },
            { InputActionId.ShiftUp, "rightShoulder" },
            { InputActionId.ShiftDown, "leftShoulder" },
            { InputActionId.Handbrake, "buttonWest" },
            { InputActionId.PassFlash, "selectButton" },
            { InputActionId.CameraSwitch, "buttonNorth" },
            { InputActionId.Pause, "startButton" }
        };

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            ResetEdges();

            if (IsRebinding)
            {
                PollRebindCapture();
                return;
            }

            PollKeyboard();
            PollGamepad();
        }

        public void BeginRebind(InputActionId actionId, InputDeviceKind device, Action<string> onComplete)
        {
            _rebindAction = actionId;
            _rebindDevice = device;
            _rebindCallback = onComplete;
            IsRebinding = true;
        }

        public void CancelRebind()
        {
            IsRebinding = false;
            _rebindCallback = null;
        }

        public string GetBindingLabel(InputActionId actionId, InputDeviceKind device)
        {
            BindingOverrideEntry entry = SaveDataManager.GetBinding(actionId);

            if (device == InputDeviceKind.Keyboard)
            {
                string key = entry != null && !string.IsNullOrEmpty(entry.keyName) ? entry.keyName : _defaultKeys[actionId];
                return key.ToUpperInvariant();
            }

            string pad = entry != null && !string.IsNullOrEmpty(entry.gamepadControl) ? entry.gamepadControl : _defaultPad[actionId];
            return FormatPadLabel(pad);
        }

        private void ResetEdges()
        {
            Throttle = 0.0f;
            Brake = 0.0f;
            Steer = 0.0f;
            ShiftUpPressed = false;
            ShiftDownPressed = false;
            HandbrakeHeld = false;
            PassFlashPressed = false;
            PassFlashHeld = false;
            CameraPressed = false;
            FullscreenTogglePressed = false;
            PausePressed = false;
            ConfirmPressed = false;
            CancelPressed = false;
        }

        private void PollKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;

            if (kb == null)
            {
                return;
            }

            bool moved = false;

            if (IsKeyHeld(kb, InputActionId.Throttle) || kb.upArrowKey.isPressed)
            {
                Throttle = 1.0f;
                moved = true;
            }

            if (IsKeyHeld(kb, InputActionId.Brake) || kb.downArrowKey.isPressed)
            {
                Brake = 1.0f;
                moved = true;
            }

            if (IsKeyHeld(kb, InputActionId.SteerLeft) || kb.leftArrowKey.isPressed)
            {
                Steer -= 1.0f;
                moved = true;
            }

            if (IsKeyHeld(kb, InputActionId.SteerRight) || kb.rightArrowKey.isPressed)
            {
                Steer += 1.0f;
                moved = true;
            }

            if (IsKeyDown(kb, InputActionId.ShiftUp) || kb.leftShiftKey.wasPressedThisFrame)
            {
                ShiftUpPressed = true;
            }

            if (IsKeyDown(kb, InputActionId.ShiftDown) || kb.leftCtrlKey.wasPressedThisFrame)
            {
                ShiftDownPressed = true;
            }

            HandbrakeHeld = IsKeyHeld(kb, InputActionId.Handbrake);
            PassFlashPressed = IsKeyDown(kb, InputActionId.PassFlash);
            PassFlashHeld = IsKeyHeld(kb, InputActionId.PassFlash);
            CameraPressed = IsKeyDown(kb, InputActionId.CameraSwitch) || kb.vKey.wasPressedThisFrame;
            PausePressed = IsKeyDown(kb, InputActionId.Pause);

            bool cmdOrAlt = kb.leftCommandKey.isPressed || kb.rightCommandKey.isPressed
                || kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            bool enterDown = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            if (cmdOrAlt && enterDown)
            {
                FullscreenTogglePressed = true;
            }
            else if (enterDown)
            {
                ConfirmPressed = true;
            }

            CancelPressed = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;

            if (moved)
            {
                ActiveDeviceLabel = "Keyboard";
            }
#endif
        }

        private void PollGamepad()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad pad = Gamepad.current;

            if (pad == null)
            {
                return;
            }

            float rt = ReadPadAnalog(pad, InputActionId.Throttle);
            float lt = ReadPadAnalog(pad, InputActionId.Brake);
            float stickX = pad.leftStick.ReadValue().x;

            if (Mathf.Abs(stickX) < 0.12f)
            {
                stickX = 0.0f;
            }

            float dpadX = pad.dpad.ReadValue().x;

            if (rt > 0.05f || lt > 0.05f || Mathf.Abs(stickX) > 0.15f)
            {
                ActiveDeviceLabel = pad.displayName;
            }

            Throttle = Mathf.Max(Throttle, rt);
            Brake = Mathf.Max(Brake, lt);
            Steer = Mathf.Clamp(Steer + (Mathf.Abs(stickX) > Mathf.Abs(dpadX) ? stickX : dpadX), -1.0f, 1.0f);

            if (IsPadDown(pad, InputActionId.ShiftUp) || pad.buttonEast.wasPressedThisFrame)
            {
                ShiftUpPressed = true;
            }

            if (IsPadDown(pad, InputActionId.ShiftDown))
            {
                ShiftDownPressed = true;
            }

            if (IsPadHeld(pad, InputActionId.Handbrake))
            {
                HandbrakeHeld = true;
            }

            if (IsPadDown(pad, InputActionId.PassFlash))
            {
                PassFlashPressed = true;
            }

            if (IsPadHeld(pad, InputActionId.PassFlash))
            {
                PassFlashHeld = true;
            }

            if (IsPadDown(pad, InputActionId.CameraSwitch))
            {
                CameraPressed = true;
            }

            if (IsPadDown(pad, InputActionId.Pause))
            {
                PausePressed = true;
            }

            if (pad.buttonSouth.wasPressedThisFrame)
            {
                ConfirmPressed = true;
            }

            if (pad.buttonEast.wasPressedThisFrame)
            {
                CancelPressed = true;
            }
#endif
        }

        private void PollRebindCapture()
        {
#if ENABLE_INPUT_SYSTEM
            if (_rebindDevice == InputDeviceKind.Keyboard && Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CancelRebind();
                    return;
                }

                foreach (KeyControl kc in Keyboard.current.allKeys)
                {
                    if (kc != null && kc.wasPressedThisFrame)
                    {
                        SaveAndFinish(kc.name);
                        return;
                    }
                }
            }

            if (_rebindDevice == InputDeviceKind.Gamepad && Gamepad.current != null)
            {
                string captured = DetectPadControl(Gamepad.current);

                if (!string.IsNullOrEmpty(captured))
                {
                    SaveAndFinish(captured);
                }
            }
#endif
        }

        private void SaveAndFinish(string controlName)
        {
            SaveDataManager.SetBinding(_rebindAction, _rebindDevice, controlName);
            IsRebinding = false;
            Action<string> cb = _rebindCallback;
            _rebindCallback = null;
            cb?.Invoke(controlName);
        }

#if ENABLE_INPUT_SYSTEM
        private KeyControl FindKey(Keyboard kb, InputActionId actionId)
        {
            BindingOverrideEntry entry = SaveDataManager.GetBinding(actionId);
            string keyName = entry != null && !string.IsNullOrEmpty(entry.keyName) ? entry.keyName : _defaultKeys[actionId];
            return kb.FindKeyOnCurrentKeyboardLayout(keyName) ?? kb[keyName] as KeyControl;
        }

        private bool IsKeyHeld(Keyboard kb, InputActionId actionId)
        {
            KeyControl kc = FindKey(kb, actionId);
            return kc != null && kc.isPressed;
        }

        private bool IsKeyDown(Keyboard kb, InputActionId actionId)
        {
            KeyControl kc = FindKey(kb, actionId);
            return kc != null && kc.wasPressedThisFrame;
        }

        private string GetPadName(InputActionId actionId)
        {
            BindingOverrideEntry entry = SaveDataManager.GetBinding(actionId);
            return entry != null && !string.IsNullOrEmpty(entry.gamepadControl) ? entry.gamepadControl : _defaultPad[actionId];
        }

        private ButtonControl GetPadButton(Gamepad pad, string name)
        {
            switch (name)
            {
                case "buttonSouth": return pad.buttonSouth;
                case "buttonEast": return pad.buttonEast;
                case "buttonWest": return pad.buttonWest;
                case "buttonNorth": return pad.buttonNorth;
                case "leftShoulder": return pad.leftShoulder;
                case "rightShoulder": return pad.rightShoulder;
                case "leftTrigger": return pad.leftTrigger;
                case "rightTrigger": return pad.rightTrigger;
                case "selectButton": return pad.selectButton;
                case "startButton": return pad.startButton;
                case "leftStickButton": return pad.leftStickButton;
                case "rightStickButton": return pad.rightStickButton;
                default: return null;
            }
        }

        private float ReadPadAnalog(Gamepad pad, InputActionId actionId)
        {
            ButtonControl btn = GetPadButton(pad, GetPadName(actionId));
            return btn != null ? btn.ReadValue() : 0.0f;
        }

        private bool IsPadDown(Gamepad pad, InputActionId actionId)
        {
            ButtonControl btn = GetPadButton(pad, GetPadName(actionId));
            return btn != null && btn.wasPressedThisFrame;
        }

        private bool IsPadHeld(Gamepad pad, InputActionId actionId)
        {
            ButtonControl btn = GetPadButton(pad, GetPadName(actionId));
            return btn != null && btn.isPressed;
        }

        private string DetectPadControl(Gamepad pad)
        {
            string[] names =
            {
                "buttonSouth", "buttonEast", "buttonWest", "buttonNorth",
                "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
                "selectButton", "startButton", "leftStickButton", "rightStickButton"
            };

            foreach (string n in names)
            {
                ButtonControl btn = GetPadButton(pad, n);

                if (btn != null && btn.wasPressedThisFrame)
                {
                    return n;
                }
            }

            return null;
        }
#endif

        private string FormatPadLabel(string raw)
        {
            switch (raw)
            {
                case "rightTrigger": return "RT / R2";
                case "leftTrigger": return "LT / L2";
                case "rightShoulder": return "RB / R1";
                case "leftShoulder": return "LB / L1";
                case "buttonSouth": return "A / ×";
                case "buttonEast": return "B / ○";
                case "buttonWest": return "X / □";
                case "buttonNorth": return "Y / △";
                case "startButton": return "START";
                case "selectButton": return "SELECT";
                case "leftStickLeft": return "L-STICK ←";
                case "leftStickRight": return "L-STICK →";
                default: return raw.ToUpperInvariant();
            }
        }
    }
}
