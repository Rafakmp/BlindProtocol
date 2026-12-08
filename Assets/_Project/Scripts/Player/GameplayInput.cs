using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlindProtocol.Player
{
    public enum GameplayControl
    {
        Forward, Backward, Left, Right, Sprint, Crouch, AlternateCrouch,
        Interact, Flashlight, DropContainer, Alpha, Beta, Gamma
    }

    // One local action map for the existing keyboard/mouse controller. UI recovery keys stay fixed.
    public static class GameplayInput
    {
        private const string PreferencesKey = "bp.settings.bindings.v1";
        private static readonly string[] DefaultKeys =
            { "w", "s", "a", "d", "leftShift", "leftCtrl", "c", "e", "f", "g", "1", "2", "3" };
        private static InputActionMap map;
        [Serializable]
        private sealed class SavedBindings { public string[] paths; }
        private static int captureEndedFrame = -1;
        public static bool Capturing { get; set; }
        public static bool SuppressShortcuts => Capturing || Time.frameCount == captureEndedFrame;
        public static void EndCapture() { Capturing = false; captureEndedFrame = Time.frameCount; }
        public static string LastBindingMessage { get; private set; } = "Select a control to change its key.";

        private static InputActionMap Map
        {
            get
            {
                if (map != null) return map;
                map = new InputActionMap("Gameplay");
                foreach (GameplayControl control in Enum.GetValues(typeof(GameplayControl)))
                    map.AddAction(control.ToString(), InputActionType.Button, "<Keyboard>/" + DefaultKeys[(int)control]);
                string saved = PlayerPrefs.GetString(PreferencesKey, string.Empty);
                if (!string.IsNullOrEmpty(saved))
                {
                    try
                    {
                        SavedBindings overrides = JsonUtility.FromJson<SavedBindings>(saved);
                        if (overrides?.paths == null || overrides.paths.Length != DefaultKeys.Length)
                            throw new ArgumentException("Invalid saved binding count.");
                        // Enum order is versioned with PreferencesKey, independent of generated action/binding GUIDs.
                        for (int index = 0; index < overrides.paths.Length; index++)
                            if (!string.IsNullOrEmpty(overrides.paths[index])) map.actions[index].ApplyBindingOverride(0, overrides.paths[index]);
                        foreach (InputAction action in map.actions)
                            if (!BindingAllowed(action.bindings[0].effectivePath, action, out _))
                                throw new ArgumentException("Invalid or conflicting saved key bindings.");
                    }
                    catch (Exception)
                    {
                        map.RemoveAllBindingOverrides();
                        LastBindingMessage = "Saved bindings were invalid. Defaults restored; use Reset to save them.";
                        Debug.LogWarning("[Blind Protocol] Invalid saved input bindings; using defaults.");
                    }
                }
                map.Enable();
                return map;
            }
        }

        public static bool Held(GameplayControl control) => !SuppressShortcuts && Map[control.ToString()].IsPressed();
        public static bool Pressed(GameplayControl control) => !SuppressShortcuts && Map[control.ToString()].WasPressedThisFrame();
        public static string Label(GameplayControl control) => Map[control.ToString()].GetBindingDisplayString();
        public static string Name(GameplayControl control) => control switch
        {
            GameplayControl.Forward => "Move forward", GameplayControl.Backward => "Move backward",
            GameplayControl.Left => "Move left", GameplayControl.Right => "Move right",
            GameplayControl.AlternateCrouch => "Crouch (alternate)", GameplayControl.DropContainer => "Break/drop container",
            GameplayControl.Alpha => "Reagent Alpha", GameplayControl.Beta => "Reagent Beta", GameplayControl.Gamma => "Reagent Gamma",
            _ => control.ToString()
        };

        public static bool TryRebind(GameplayControl control, string path)
        {
            InputAction action = Map[control.ToString()];
            if (!BindingAllowed(path, action, out string reason))
            {
                LastBindingMessage = reason;
                return false;
            }
            action.ApplyBindingOverride(0, path);
            Save();
            LastBindingMessage = control + " assigned to " + Label(control) + ".";
            return true;
        }

        private static bool BindingAllowed(string path, InputAction target, out string reason)
        {
            reason = "Choose a keyboard key. Tab, Escape, F1, F8, F9 and F10 are reserved.";
            const string prefix = "<Keyboard>/";
            if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            string name = path.Substring(prefix.Length);
            foreach (string reserved in new[] { "tab", "escape", "f1", "f8", "f9", "f10" })
                if (string.Equals(name, reserved, StringComparison.OrdinalIgnoreCase)) return false;
            bool known = false;
            foreach (var item in InputSystem.LoadLayout("Keyboard").controls)
                if (string.Equals(item.name.ToString(), name, StringComparison.OrdinalIgnoreCase)) { known = true; break; }
            if (!known) return false;
            foreach (InputAction action in map.actions)
            {
                if (action == target || !string.Equals(action.bindings[0].effectivePath, path, StringComparison.OrdinalIgnoreCase)) continue;
                reason = "Key already assigned to " + action.name + ". Choose another key or reset bindings.";
                return false;
            }
            return true;
        }

        public static void ResetBindings()
        {
            Map.RemoveAllBindingOverrides();
            Save();
            LastBindingMessage = "Default gameplay keys restored.";
        }

        private static void Save()
        {
            string[] paths = new string[DefaultKeys.Length];
            for (int index = 0; index < paths.Length; index++) paths[index] = Map.actions[index].bindings[0].overridePath;
            PlayerPrefs.SetString(PreferencesKey, JsonUtility.ToJson(new SavedBindings { paths = paths }));
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetRuntime()
        {
            map?.Dispose();
            map = null;
            Capturing = false;
            captureEndedFrame = -1;
        }
    }
}
