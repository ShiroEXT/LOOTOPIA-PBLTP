using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Lootopia
{
    public enum InputDeviceFamily
    {
        KeyboardMouse = 0,
        Xbox = 1,
        PlayStation = 2,
        GenericGamepad = 3
    }

    public enum RebindableGamepadAction
    {
        Jump = 0,
        Attack = 1,
        PowerStrike = 2,
        Dash = 3
    }

    /// <summary>
    /// Centralized, scene-persistent input device detector, gamepad settings store,
    /// interactive button rebinder, rumble/haptics controller, and controller UI focus manager.
    /// Keeps keyboard & mouse bindings untouched while unifying Xbox, DualShock, DualSense,
    /// and Generic USB gamepads across Main Menu and Gameplay.
    /// </summary>
    public class LootopiaInputManager : MonoBehaviour
    {
        private const string PrefVibrationKey = "Lootopia_PadVibration";
        private const string PrefDeadzoneKey = "Lootopia_PadDeadzone";
        private const string PrefSensitivityKey = "Lootopia_PadSensitivity";
        private const string PrefBindPrefix = "Lootopia_PadBind_";

        private static readonly float[] DeadzonePresets = { 0.10f, 0.20f, 0.30f, 0.40f };
        private static readonly float[] SensitivityPresets = { 0.75f, 1.00f, 1.25f, 1.50f };

        private static readonly string[] RebindCandidateControls =
        {
            "buttonSouth",
            "buttonEast",
            "buttonWest",
            "buttonNorth",
            "leftShoulder",
            "rightShoulder",
            "leftTrigger",
            "rightTrigger"
        };

        public static LootopiaInputManager Instance { get; private set; }

        public static event Action<InputDeviceFamily> OnActiveDeviceChanged;
        public static event Action OnBindingsChanged;
        public static event Action OnControllerSettingsChanged;

        public InputDeviceFamily ActiveDeviceFamily { get; private set; } = InputDeviceFamily.KeyboardMouse;
        public bool IsUsingController => ActiveDeviceFamily != InputDeviceFamily.KeyboardMouse;
        public Gamepad CurrentGamepad { get; private set; }
        public int ConnectedGamepadCount => Gamepad.all.Count;

        public bool VibrationEnabled { get; private set; } = true;
        public float StickDeadzone { get; private set; } = 0.20f;
        public float StickSensitivity { get; private set; } = 1.00f;

        public bool IsRebinding { get; private set; }
        public RebindableGamepadAction PendingRebindAction { get; private set; }

        public bool IsGameplayInputSuppressed => gameplaySuppressTimer > 0f;
        public float LastRumbleLow { get; private set; }
        public float LastRumbleHigh { get; private set; }
        public bool IsRumbling => rumbleTimer > 0f;

        private readonly string[] actionBindings = new string[4];
        private float gameplaySuppressTimer;
        private float rumbleTimer;
        private Gamepad rumblingPad;
        private Coroutine rebindCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnActiveDeviceChanged = null;
            OnBindingsChanged = null;
            OnControllerSettingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static LootopiaInputManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<LootopiaInputManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("LootopiaInputManager");
            return go.AddComponent<LootopiaInputManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadSettingsAndBindings();
            RefreshConnectedGamepad(false);
            EnsureEventSystemUIActions();
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += HandleDeviceChange;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= HandleDeviceChange;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            StopVibration();
        }

        private void OnDestroy()
        {
            StopVibration();
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit()
        {
            StopVibration();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StopVibration();
            EnsureEventSystemUIActions();
        }

        public static void EnsureEventSystemUIActions()
        {
            var uiMod = FindFirstObjectByType<InputSystemUIInputModule>();
            if (uiMod != null && uiMod.move == null)
            {
                uiMod.AssignDefaultActions();
            }
        }

        private void LoadSettingsAndBindings()
        {
            VibrationEnabled = PlayerPrefs.GetInt(PrefVibrationKey, 1) == 1;
            StickDeadzone = Mathf.Clamp(PlayerPrefs.GetFloat(PrefDeadzoneKey, 0.20f), 0.08f, 0.45f);
            StickSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSensitivityKey, 1.00f), 0.50f, 1.75f);

            for (int i = 0; i < 4; i++)
            {
                var act = (RebindableGamepadAction)i;
                string def = GetDefaultControlName(act);
                string saved = PlayerPrefs.GetString(PrefBindPrefix + act, def);
                actionBindings[i] = IsValidRebindControl(saved) ? saved : def;
            }
        }

        public static string GetDefaultControlName(RebindableGamepadAction action)
        {
            switch (action)
            {
                case RebindableGamepadAction.Jump: return "buttonSouth";        // A / Cross
                case RebindableGamepadAction.Attack: return "buttonWest";       // X / Square
                case RebindableGamepadAction.PowerStrike: return "buttonNorth"; // Y / Triangle
                case RebindableGamepadAction.Dash: return "buttonEast";         // B / Circle
                default: return "buttonSouth";
            }
        }

        private static bool IsValidRebindControl(string controlName)
        {
            if (string.IsNullOrEmpty(controlName)) return false;
            for (int i = 0; i < RebindCandidateControls.Length; i++)
            {
                if (RebindCandidateControls[i] == controlName) return true;
            }
            return false;
        }

        public string GetBindingControlName(RebindableGamepadAction action)
        {
            int idx = (int)action;
            if (idx < 0 || idx >= actionBindings.Length || string.IsNullOrEmpty(actionBindings[idx]))
            {
                return GetDefaultControlName(action);
            }
            return actionBindings[idx];
        }

        public string GetBindingPath(RebindableGamepadAction action)
        {
            return "<Gamepad>/" + GetBindingControlName(action);
        }

        public static string StaticGetBindingPath(RebindableGamepadAction action)
        {
            return EnsureInstance().GetBindingPath(action);
        }

        public static string StaticGetBindingControlName(RebindableGamepadAction action)
        {
            return EnsureInstance().GetBindingControlName(action);
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad pad)) return;

            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                    CurrentGamepad = pad;
                    SetActiveDeviceFamily(ClassifyGamepad(pad));
                    OnControllerSettingsChanged?.Invoke();
                    break;

                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                    if (rumblingPad == pad)
                    {
                        rumbleTimer = 0f;
                        rumblingPad = null;
                    }
                    CancelInteractiveRebind();
                    RefreshConnectedGamepad(true);
                    OnControllerSettingsChanged?.Invoke();
                    break;
            }
        }

        private void RefreshConnectedGamepad(bool fallbackToKeyboardIfNone)
        {
            if (Gamepad.current != null)
            {
                CurrentGamepad = Gamepad.current;
            }
            else if (Gamepad.all.Count > 0)
            {
                CurrentGamepad = Gamepad.all[Gamepad.all.Count - 1];
            }
            else
            {
                CurrentGamepad = null;
                if (fallbackToKeyboardIfNone && ActiveDeviceFamily != InputDeviceFamily.KeyboardMouse)
                {
                    SetActiveDeviceFamily(InputDeviceFamily.KeyboardMouse);
                }
            }
        }

        public static InputDeviceFamily ClassifyGamepad(Gamepad pad)
        {
            if (pad == null) return InputDeviceFamily.GenericGamepad;
            string signature = $"{pad.GetType().Name} {pad.layout} {pad.description.manufacturer} {pad.description.product} {pad.displayName}".ToLowerInvariant();

            if (signature.Contains("dualshock") || signature.Contains("dualsense") ||
                signature.Contains("sony") || signature.Contains("playstation") ||
                signature.Contains("ps4") || signature.Contains("ps5") ||
                signature.Contains("wireless controller"))
            {
                return InputDeviceFamily.PlayStation;
            }

            if (signature.Contains("xinput") || signature.Contains("xbox") || signature.Contains("microsoft"))
            {
                return InputDeviceFamily.Xbox;
            }

            return InputDeviceFamily.GenericGamepad;
        }

        public string GetConnectedControllerStatusText()
        {
            RefreshConnectedGamepad(false);
            if (CurrentGamepad == null && Gamepad.all.Count == 0)
            {
                return LootopiaLocalization.Get("pad_status_none");
            }

            Gamepad pad = CurrentGamepad != null ? CurrentGamepad : Gamepad.all[0];
            InputDeviceFamily fam = ClassifyGamepad(pad);
            string typeName;
            switch (fam)
            {
                case InputDeviceFamily.PlayStation:
                    string prod = (pad.displayName ?? "").ToLowerInvariant();
                    typeName = prod.Contains("dualsense") ? "PlayStation DualSense" : "PlayStation Controller";
                    break;
                case InputDeviceFamily.Xbox:
                    typeName = "Xbox Controller";
                    break;
                default:
                    typeName = string.IsNullOrWhiteSpace(pad.displayName) ? "USB Gamepad" : pad.displayName;
                    break;
            }
            return LootopiaLocalization.Format("pad_status_connected", typeName);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (gameplaySuppressTimer > 0f)
            {
                gameplaySuppressTimer = Mathf.Max(0f, gameplaySuppressTimer - dt);
            }

            if (rumbleTimer > 0f)
            {
                rumbleTimer -= dt;
                if (rumbleTimer <= 0f)
                {
                    StopVibration();
                }
            }

            DetectActiveInputDevice();
        }

        private void DetectActiveInputDevice()
        {
            // 1. Check all connected gamepads for active intentional input
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad == null) continue;
                if (DidGamepadActThisFrame(pad, Mathf.Max(0.22f, StickDeadzone + 0.05f)))
                {
                    CurrentGamepad = pad;
                    SetActiveDeviceFamily(ClassifyGamepad(pad));
                    return;
                }
            }

            if (IsRebinding) return;

            // 2. Check Keyboard or Mouse intentional input (ignore tiny sub-pixel mouse jitter)
            bool kbPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            bool mouseActed = false;
            if (Mouse.current != null)
            {
                mouseActed = Mouse.current.leftButton.wasPressedThisFrame ||
                             Mouse.current.rightButton.wasPressedThisFrame ||
                             Mouse.current.middleButton.wasPressedThisFrame ||
                             Mouse.current.scroll.ReadValue().sqrMagnitude > 0.1f ||
                             Mouse.current.delta.ReadValue().sqrMagnitude > 48f;
            }

            if (kbPressed || mouseActed)
            {
                SetActiveDeviceFamily(InputDeviceFamily.KeyboardMouse);
            }
        }

        private static bool DidGamepadActThisFrame(Gamepad pad, float stickThreshold)
        {
            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
                pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
                pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame ||
                pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                pad.leftTrigger.ReadValue() > 0.4f || pad.rightTrigger.ReadValue() > 0.4f)
            {
                return true;
            }

            if (pad.leftStick.ReadValue().magnitude > stickThreshold ||
                pad.rightStick.ReadValue().magnitude > stickThreshold)
            {
                return true;
            }

            return false;
        }

        public void SetActiveDeviceFamily(InputDeviceFamily family)
        {
            if (ActiveDeviceFamily == family) return;
            ActiveDeviceFamily = family;
            OnActiveDeviceChanged?.Invoke(ActiveDeviceFamily);
        }

        public float ProcessHorizontalInput(float rawValue, InputControl activeControl)
        {
            // Only apply analog deadzone & sensitivity curve to gamepad sticks (keep keyboard & D-Pad crisp 1:1)
            bool isAnalogStick = activeControl != null && activeControl.device is Gamepad &&
                                 activeControl.path != null && activeControl.path.ToLowerInvariant().Contains("stick");
            if (!isAnalogStick)
            {
                return Mathf.Clamp(rawValue, -1f, 1f);
            }

            float abs = Mathf.Abs(rawValue);
            if (abs <= StickDeadzone) return 0f;

            float normalized = (abs - StickDeadzone) / Mathf.Max(0.01f, 1f - StickDeadzone);
            float curved = Mathf.Clamp01(normalized * StickSensitivity);
            return Mathf.Sign(rawValue) * curved;
        }

        public void SuppressGameplayInputBriefly(float durationSeconds = 0.15f)
        {
            gameplaySuppressTimer = Mathf.Max(gameplaySuppressTimer, durationSeconds);
        }

        // =========================================================================
        // CONTROLLER SETTINGS & INTERACTIVE REBINDING
        // =========================================================================

        public void SetVibrationEnabled(bool enabled)
        {
            VibrationEnabled = enabled;
            PlayerPrefs.SetInt(PrefVibrationKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled)
            {
                StopVibration();
            }
            else
            {
                TriggerVibration(0.20f, 0.30f, 0.10f);
            }
            OnControllerSettingsChanged?.Invoke();
        }

        public void CycleDeadzone()
        {
            int nextIdx = 0;
            for (int i = 0; i < DeadzonePresets.Length; i++)
            {
                if (Mathf.Abs(StickDeadzone - DeadzonePresets[i]) < 0.03f)
                {
                    nextIdx = (i + 1) % DeadzonePresets.Length;
                    break;
                }
            }
            SetStickDeadzone(DeadzonePresets[nextIdx]);
        }

        public void SetStickDeadzone(float deadzone)
        {
            StickDeadzone = Mathf.Clamp(deadzone, 0.08f, 0.45f);
            PlayerPrefs.SetFloat(PrefDeadzoneKey, StickDeadzone);
            PlayerPrefs.Save();
            OnControllerSettingsChanged?.Invoke();
        }

        public void CycleSensitivity()
        {
            int nextIdx = 0;
            for (int i = 0; i < SensitivityPresets.Length; i++)
            {
                if (Mathf.Abs(StickSensitivity - SensitivityPresets[i]) < 0.06f)
                {
                    nextIdx = (i + 1) % SensitivityPresets.Length;
                    break;
                }
            }
            SetStickSensitivity(SensitivityPresets[nextIdx]);
        }

        public void SetStickSensitivity(float sensitivity)
        {
            StickSensitivity = Mathf.Clamp(sensitivity, 0.50f, 1.75f);
            PlayerPrefs.SetFloat(PrefSensitivityKey, StickSensitivity);
            PlayerPrefs.Save();
            OnControllerSettingsChanged?.Invoke();
        }

        public void StartInteractiveRebind(RebindableGamepadAction action, Action onCompleted = null)
        {
            CancelInteractiveRebind();
            IsRebinding = true;
            PendingRebindAction = action;
            OnControllerSettingsChanged?.Invoke();
            rebindCoroutine = StartCoroutine(InteractiveRebindRoutine(action, onCompleted));
        }

        public void CancelInteractiveRebind()
        {
            if (rebindCoroutine != null)
            {
                StopCoroutine(rebindCoroutine);
                rebindCoroutine = null;
            }
            if (IsRebinding)
            {
                IsRebinding = false;
                OnControllerSettingsChanged?.Invoke();
            }
        }

        private IEnumerator InteractiveRebindRoutine(RebindableGamepadAction targetAction, Action onCompleted)
        {
            // Wait 1 unscaled frame so the button press that opened rebind isn't immediately captured
            yield return null;
            SuppressGameplayInputBriefly(0.25f);

            float timeout = 6.0f;
            while (timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;

                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    break;
                }

                var pads = Gamepad.all;
                for (int p = 0; p < pads.Count; p++)
                {
                    var pad = pads[p];
                    if (pad == null) continue;
                    if (pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame)
                    {
                        timeout = -1f;
                        break;
                    }

                    for (int c = 0; c < RebindCandidateControls.Length; c++)
                    {
                        string ctrlName = RebindCandidateControls[c];
                        var btn = pad.TryGetChildControl<ButtonControl>(ctrlName);
                        if (btn != null && btn.wasPressedThisFrame)
                        {
                            CurrentGamepad = pad;
                            SetActiveDeviceFamily(ClassifyGamepad(pad));
                            AssignGamepadBinding(targetAction, ctrlName);
                            IsRebinding = false;
                            rebindCoroutine = null;
                            SuppressGameplayInputBriefly(0.22f);
                            UIClickAudioSystem.PlayGlobalClick();
                            onCompleted?.Invoke();
                            yield break;
                        }
                    }
                }

                yield return null;
            }

            IsRebinding = false;
            rebindCoroutine = null;
            OnControllerSettingsChanged?.Invoke();
            onCompleted?.Invoke();
        }

        public void AssignGamepadBinding(RebindableGamepadAction action, string newControlName)
        {
            if (!IsValidRebindControl(newControlName)) return;

            int targetIdx = (int)action;
            string previousControl = actionBindings[targetIdx];

            // Swap cleanly if another core action already uses newControlName so zero actions end up duplicate/unbound
            for (int i = 0; i < actionBindings.Length; i++)
            {
                if (i != targetIdx && actionBindings[i] == newControlName)
                {
                    actionBindings[i] = previousControl;
                    PlayerPrefs.SetString(PrefBindPrefix + (RebindableGamepadAction)i, previousControl);
                }
            }

            actionBindings[targetIdx] = newControlName;
            PlayerPrefs.SetString(PrefBindPrefix + action, newControlName);
            PlayerPrefs.Save();

            OnBindingsChanged?.Invoke();
            OnControllerSettingsChanged?.Invoke();
        }

        public void ResetControllerBindings()
        {
            CancelInteractiveRebind();
            for (int i = 0; i < 4; i++)
            {
                var act = (RebindableGamepadAction)i;
                string def = GetDefaultControlName(act);
                actionBindings[i] = def;
                PlayerPrefs.SetString(PrefBindPrefix + act, def);
            }
            PlayerPrefs.Save();
            OnBindingsChanged?.Invoke();
            OnControllerSettingsChanged?.Invoke();
        }

        // =========================================================================
        // CONTROLLER VIBRATION / HAPTICS
        // =========================================================================

        public void TriggerVibration(float lowFrequency, float highFrequency, float durationSeconds)
        {
            if (!VibrationEnabled || durationSeconds <= 0f) return;

            Gamepad pad = CurrentGamepad != null ? CurrentGamepad : Gamepad.current;
            if (pad == null && Gamepad.all.Count > 0) pad = Gamepad.all[0];
            if (pad == null) return;

            float low = Mathf.Clamp01(lowFrequency);
            float high = Mathf.Clamp01(highFrequency);
            try
            {
                pad.SetMotorSpeeds(low, high);
                rumblingPad = pad;
                rumbleTimer = Mathf.Max(rumbleTimer, Mathf.Clamp(durationSeconds, 0.04f, 0.6f));
                LastRumbleLow = low;
                LastRumbleHigh = high;
            }
            catch
            {
                // Gracefully ignore controllers/drivers that do not support dual-motor rumble
            }
        }

        public void StopVibration()
        {
            rumbleTimer = 0f;
            LastRumbleLow = 0f;
            LastRumbleHigh = 0f;
            try
            {
                if (rumblingPad != null)
                {
                    rumblingPad.SetMotorSpeeds(0f, 0f);
                    rumblingPad = null;
                }
                var pads = Gamepad.all;
                for (int i = 0; i < pads.Count; i++)
                {
                    pads[i]?.SetMotorSpeeds(0f, 0f);
                }
            }
            catch
            {
                // Ignore unsupported motor stop exceptions
            }
        }

        // =========================================================================
        // UI FOCUS SELECTION HELPER
        // =========================================================================

        public static bool SelectFirstInteractable(GameObject container, Selectable preferred = null)
        {
            if (EventSystem.current == null) return false;

            if (preferred != null && preferred.gameObject.activeInHierarchy && preferred.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(preferred.gameObject);
                return true;
            }

            if (container == null) return false;
            var selectables = container.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < selectables.Length; i++)
            {
                var s = selectables[i];
                if (s != null && s.gameObject.activeInHierarchy && s.IsInteractable() && s.navigation.mode != Navigation.Mode.None)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    EventSystem.current.SetSelectedGameObject(s.gameObject);
                    return true;
                }
            }
            return false;
        }

        public static void EnsureValidSelectionInContainer(GameObject activeContainer, Selectable preferred = null)
        {
            if (EventSystem.current == null || activeContainer == null || !activeContainer.activeInHierarchy) return;

            var cur = EventSystem.current.currentSelectedGameObject;
            if (cur != null && cur.activeInHierarchy && cur.transform.IsChildOf(activeContainer.transform))
            {
                var sel = cur.GetComponent<Selectable>();
                if (sel != null && sel.IsInteractable())
                {
                    return;
                }
            }

            SelectFirstInteractable(activeContainer, preferred);
        }
    }
}
