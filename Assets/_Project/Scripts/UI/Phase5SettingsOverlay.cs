using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using BlindProtocol.Player;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace BlindProtocol.UI
{
    public sealed class Phase5SettingsOverlay : MonoBehaviour
    {
        private const string SensitivityKey = "bp.settings.sensitivity";
        private const string InvertKey = "bp.settings.invertY";
        private const string VolumeKey = "bp.settings.volume";
        private const string ScaleKey = "bp.settings.textScale";
        private const string ContrastKey = "bp.settings.highContrast";
        private const string SubtitlesKey = "bp.settings.subtitles";
        private const string DisplayKey = "bp.settings.displayMode";
        private PrototypeGameManager manager;
        private AgentController agent;
        private GameObject panel;
        private GameObject inputShield;
        private TextMeshProUGUI values;
        private bool paused;
        private float previousTimeScale;
        private bool previousAudioPause;
        private Transform content;
        private TextMeshProUGUI caption;
        private float captionUntil;
        private string lastMessage;
        private readonly Dictionary<TextMeshProUGUI, float> originalFonts = new();
        private readonly Dictionary<UnityEngine.UI.LayoutElement, float> originalHeights = new();
        private float sensitivity;
        private bool invertY;
        private float volume;
        private float textScale;
        private bool highContrast;
        private bool subtitles;
        private int displayMode;
        private TextMeshProUGUI displayStatus;
        private GameplayControl? rebinding;
        private float rebindDeadline;
        private int rebindStartFrame;
        private TextMeshProUGUI bindingStatus;
        private readonly Dictionary<GameplayControl, TextMeshProUGUI> bindingLabels = new();

        public bool IsOpen => panel != null && panel.activeSelf;
        public void OpenMenu() => SetOpen(true);
        public bool SubtitlesEnabled => subtitles;
        public bool HighContrastEnabled => highContrast;
        public float TextScale => textScale;

        public void Initialize(PrototypeGameManager gameManager)
        {
            manager = gameManager;
            agent = manager.Agent;
            Localization.Load();
            if (GetComponent<LocalizationBinder>() == null) gameObject.AddComponent<LocalizationBinder>();
            sensitivity = SafeValue(PlayerPrefs.GetFloat(SensitivityKey, .12f), .03f, .4f, .12f);
            invertY = PlayerPrefs.GetInt(InvertKey, 0) != 0;
            volume = SafeValue(PlayerPrefs.GetFloat(VolumeKey, 1f), 0f, 1f, 1f);
            textScale = SafeValue(PlayerPrefs.GetFloat(ScaleKey, 1f), 1f, 1.4f, 1f);
            highContrast = PlayerPrefs.GetInt(ContrastKey, 0) != 0;
            subtitles = PlayerPrefs.GetInt(SubtitlesKey, 1) != 0;
            displayMode = Mathf.Clamp(PlayerPrefs.GetInt(DisplayKey, 0), 0, 1);
            agent.ApplyLookSettings(sensitivity, invertY);
            AudioListener.volume = volume;
            Build();
            ApplyDisplayMode();
        }

        // A display change must be confirmed, or it reverts by itself.
        private const float DisplayConfirmSeconds = 10f;
        private GameObject keepDisplayButton;
        private int revertMode;
        private float revertDeadline;
        public bool DisplayChangePending => revertDeadline > 0f;
        public int DisplayMode => displayMode;

        public void SetDisplay(int mode)
        {
            mode = Mathf.Clamp(mode, 0, 1);
            if (mode == displayMode) return;
            if (!DisplayChangePending) revertMode = displayMode;
            displayMode = mode;
            ApplyDisplayMode();
            revertDeadline = mode == revertMode ? 0f : Time.unscaledTime + DisplayConfirmSeconds;
            RefreshDisplayRow();
        }

        // Only a confirmed mode is saved.
        public void KeepDisplayMode()
        {
            revertDeadline = 0f;
            PlayerPrefs.SetInt(DisplayKey, displayMode);
            PlayerPrefs.Save();
            RefreshDisplayRow();
        }

        public void RevertDisplayMode()
        {
            if (!DisplayChangePending) return;
            revertDeadline = 0f;
            displayMode = revertMode;
            ApplyDisplayMode();
            RefreshDisplayRow();
        }

        private void RefreshDisplayRow()
        {
            if (displayStatus == null) return;
            displayStatus.text = DisplayChangePending
                ? $"{DisplayLabel()} // keep it? Reverting in {Mathf.CeilToInt(revertDeadline - Time.unscaledTime)}s"
                : DisplayLabel();
            keepDisplayButton.SetActive(DisplayChangePending);
        }

        private TextMeshProUGUI languageLabel;
        private static string LanguageLabel() => "LANGUAGE / IDIOMA: " + (Localization.Language == GameLanguage.Spanish ? "ESPA\u00D1OL" : "ENGLISH");

        private string DisplayLabel() => "Display: " + (displayMode == 0 ? "Fullscreen" : "Windowed small (1280x720)");

        private void ApplyDisplayMode()
        {
            // An explicit -screen-width on the command line wins over the saved choice.
            if (Application.isEditor || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-width") >= 0) return;
            if (displayMode == 0)
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }

        private static float SafeValue(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);

        private void Start() => ApplyAccessibility();

        private void Update()
        {
            if (rebinding.HasValue) UpdateRebinding();
            else
            {
                if (Keyboard.current?.f10Key.wasPressedThisFrame == true) SetOpen(!panel.activeSelf);
            }
            if (paused && !CanPauseWorld) RestoreTime();
            if (DisplayChangePending)
            {
                if (Time.unscaledTime >= revertDeadline) RevertDisplayMode();
                else RefreshDisplayRow();
            }
            if (manager.FieldMessage != lastMessage)
            {
                lastMessage = manager.FieldMessage;
                captionUntil = Time.unscaledTime + 6f;
            }
            caption.text = (manager.RedAlert ? "[ALARM] SECURITY LOCKDOWN\n" : string.Empty)
                + (Time.unscaledTime < captionUntil ? lastMessage : string.Empty);
            // Captions stay off menus and end screens, and sit in free space for each role.
            bool blocked = panel.activeSelf || manager.MenuOpen || manager.EscapeComplete || manager.MissionFailed;
            caption.rectTransform.anchorMin = manager.HackerView ? new Vector2(.665f, .05f) : new Vector2(.2f, .16f);
            caption.rectTransform.anchorMax = manager.HackerView ? new Vector2(.975f, .24f) : new Vector2(.8f, .235f);
            caption.gameObject.SetActive(subtitles && !blocked && caption.text.Length > 0);
        }

        private bool CanPauseWorld => MultiplayerSessionController.Instance == null
            || (!MultiplayerSessionController.Instance.HasSession && !MultiplayerSessionController.Instance.IsBusy);

        private void SetOpen(bool open)
        {
            if (!open) CancelRebinding("Binding change cancelled.");
            if (!open) RevertDisplayMode();
            panel.SetActive(open);
            inputShield.SetActive(open);
            if (open && !paused && CanPauseWorld)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                paused = true;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            if (!open) RestoreTime();
            manager.SetMenuOpen(open, this);
            Refresh();
        }

        private void RestoreTime()
        {
            if (!paused) return;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            paused = false;
        }

        private void Build()
        {
            GameObject canvasObject = new("Settings UI", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.AddComponent<VisualThemeBinder>();
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            inputShield = new GameObject("Settings input shield", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            inputShield.transform.SetParent(canvasObject.transform, false);
            RectTransform shieldRect = inputShield.GetComponent<RectTransform>();
            shieldRect.anchorMin = Vector2.zero; shieldRect.anchorMax = Vector2.one;
            shieldRect.offsetMin = shieldRect.offsetMax = Vector2.zero;
            inputShield.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, .65f);
            inputShield.SetActive(false);
            panel = new GameObject("Pause and Settings", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.ScrollRect));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.28f, .08f); rect.anchorMax = new Vector2(.72f, .92f); rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.01f, .025f, .04f, .98f);
            GameObject viewport = new("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Mask));
            viewport.transform.SetParent(panel.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero; viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = viewportRect.offsetMax = Vector2.zero;
            viewport.GetComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            GameObject contentObject = new("Content", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            contentObject.transform.SetParent(viewport.transform, false);
            content = contentObject.transform;
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1); contentRect.anchorMax = Vector2.one; contentRect.pivot = new Vector2(.5f, 1); contentRect.sizeDelta = Vector2.zero;
            UnityEngine.UI.ScrollRect scroll = panel.GetComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewportRect; scroll.content = contentRect; scroll.horizontal = false; scroll.scrollSensitivity = 35;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            UnityEngine.UI.VerticalLayoutGroup layout = contentObject.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 24); layout.spacing = 10; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            contentObject.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            AddText("ACCESSIBILITY AND SETTINGS // F10", 28, 70);
            values = AddText(string.Empty, 20, 210);
            languageLabel = AddButton(LanguageLabel(), () =>
            {
                Localization.SetLanguage(Localization.Language == GameLanguage.English ? GameLanguage.Spanish : GameLanguage.English);
                languageLabel.text = LanguageLabel();
                Refresh();
            });
            // Display next, so the confirm button is visible without scrolling.
            displayStatus = AddText(DisplayLabel(), 18, 28);
            keepDisplayButton = AddButton("KEEP THIS DISPLAY", KeepDisplayMode).transform.parent.gameObject;
            keepDisplayButton.SetActive(false);
            AddButton("Display: fullscreen", () => SetDisplay(0));
            AddButton("Display: windowed small (1280x720)", () => SetDisplay(1));
            AddButton("Sensitivity -", () => { sensitivity = Mathf.Max(.03f, sensitivity - .02f); Apply(); });
            AddButton("Sensitivity +", () => { sensitivity = Mathf.Min(.4f, sensitivity + .02f); Apply(); });
            AddButton("Invert Y", () => { invertY = !invertY; Apply(); });
            AddButton("Audio volume -", () => { volume = Mathf.Max(0f, volume - .1f); Apply(); });
            AddButton("Audio volume +", () => { volume = Mathf.Min(1f, volume + .1f); Apply(); });
            AddButton("Text size", () => { textScale = textScale >= 1.4f ? 1f : textScale + .2f; Apply(); });
            AddButton("High contrast markers", () => { highContrast = !highContrast; Apply(); });
            AddButton("Subtitles / event captions", () => { subtitles = !subtitles; Apply(); });
            AddButton("Next mission difficulty", () =>
            {
                PlayerPrefs.SetInt(MissionConfiguration.DifficultyKey, ((int)MissionConfiguration.Selected + 1) % 3);
                PlayerPrefs.Save();
                Refresh();
            });
            AddButton("START NEW OFFLINE MISSION (resets progress)", StartNewOfflineMission);
            AddText("GAMEPLAY KEYS // keyboard and mouse", 24, 50);
            bindingStatus = AddText(GameplayInput.LastBindingMessage, 18, 90);
            foreach (GameplayControl control in System.Enum.GetValues(typeof(GameplayControl)))
                bindingLabels.Add(control, AddButton(control.ToString(), () => BeginRebinding(control)));
            AddButton("RESET GAMEPLAY KEYS", () =>
            {
                CancelRebinding(string.Empty);
                GameplayInput.ResetBindings();
                RefreshBindings();
            });
            AddButton("RESUME [F10]", () => SetOpen(false));
            caption = AddText(string.Empty, 24, 90);
            caption.transform.SetParent(canvasObject.transform, false);
            RectTransform captionRect = caption.rectTransform;
            captionRect.anchorMin = new Vector2(.2f, .04f); captionRect.anchorMax = new Vector2(.8f, .16f);
            captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
            caption.alignment = TextAlignmentOptions.Center;
            caption.outlineWidth = .25f;
            panel.SetActive(false);
            RefreshBindings();
        }

        private TextMeshProUGUI AddText(string text, float size, float height)
        {
            GameObject go = new("Setting Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(UnityEngine.UI.LayoutElement)); go.transform.SetParent(content, false);
            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>(); label.font = TMP_Settings.defaultFontAsset; label.fontSize = size; label.text = text; label.color = Color.white; label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height; return label;
        }

        private TextMeshProUGUI AddButton(string label, UnityEngine.Events.UnityAction action)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement)); go.transform.SetParent(content, false);
            go.GetComponent<UnityEngine.UI.Image>().color = new Color(.08f, .22f, .28f, 1f); go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 42;
            UnityEngine.UI.Button button = go.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic = go.GetComponent<UnityEngine.UI.Image>(); button.onClick.AddListener(action);
            TextMeshProUGUI text = AddText(label, 18, 38); text.alignment = TextAlignmentOptions.Center; text.transform.SetParent(go.transform, false);
            RectTransform rect = text.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            return text;
        }

        private void BeginRebinding(GameplayControl control)
        {
            rebinding = control;
            rebindStartFrame = Time.frameCount;
            rebindDeadline = Time.unscaledTime + 10f;
            GameplayInput.Capturing = true;
            bindingStatus.text = "Press a new key for " + GameplayInput.Name(control) + ". Escape cancels; timeout is 10 seconds. Duplicate/reserved keys are rejected.";
        }

        private void StartNewOfflineMission()
        {
            if (!CanPauseWorld)
            {
                bindingStatus.text = "Leave the online session before starting a new offline mission.";
                return;
            }
            SetOpen(false);
            M1LabBootstrap.MarkMissionRestart();
            SceneManager.sceneLoaded += RebuildMission;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void RebuildMission(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= RebuildMission;
            M1LabBootstrap.EnsureBuilt();
        }

        private void UpdateRebinding()
        {
            Keyboard keyboard = Keyboard.current;
            if (Time.unscaledTime >= rebindDeadline) { CancelRebinding("Timed out. Existing binding kept."); return; }
            if (keyboard == null || Time.frameCount <= rebindStartFrame) return;
            if (keyboard.escapeKey.wasPressedThisFrame) { CancelRebinding("Cancelled. Existing binding kept."); return; }
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                GameplayInput.TryRebind(rebinding.Value, "<Keyboard>/" + key.name);
                rebinding = null;
                GameplayInput.EndCapture();
                RefreshBindings();
                return;
            }
        }

        private void CancelRebinding(string message)
        {
            rebinding = null;
            GameplayInput.EndCapture();
            if (bindingStatus != null && !string.IsNullOrEmpty(message)) bindingStatus.text = message;
        }

        private void RefreshBindings()
        {
            foreach (var entry in bindingLabels) entry.Value.text = GameplayInput.Name(entry.Key) + " : " + GameplayInput.Label(entry.Key);
            if (bindingStatus != null) bindingStatus.text = GameplayInput.LastBindingMessage;
        }

        private void Apply()
        {
            if (agent != null) agent.ApplyLookSettings(sensitivity, invertY);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(SensitivityKey, sensitivity); PlayerPrefs.SetInt(InvertKey, invertY ? 1 : 0); PlayerPrefs.SetFloat(VolumeKey, volume); PlayerPrefs.SetFloat(ScaleKey, textScale); PlayerPrefs.SetInt(ContrastKey, highContrast ? 1 : 0); PlayerPrefs.SetInt(SubtitlesKey, subtitles ? 1 : 0); PlayerPrefs.Save();
            ApplyAccessibility();
            Refresh();
        }

        private void ApplyAccessibility()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (canvas.renderMode == RenderMode.WorldSpace) continue;
                foreach (TextMeshProUGUI text in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (!originalFonts.TryGetValue(text, out float size)) originalFonts[text] = size = text.fontSize;
                    text.enableAutoSizing = true;
                    text.fontSizeMin = size;
                    text.fontSizeMax = size * textScale;
                    text.fontSize = size * textScale;
                }
                foreach (UnityEngine.UI.LayoutElement element in canvas.GetComponentsInChildren<UnityEngine.UI.LayoutElement>(true))
                {
                    if (element.preferredHeight <= 0) continue;
                    if (!originalHeights.TryGetValue(element, out float height)) originalHeights[element] = height = element.preferredHeight;
                    element.preferredHeight = height * textScale;
                }
            }
            PrototypeHudPresenter hud = manager.GetComponent<PrototypeHudPresenter>();
            if (hud != null) hud.MapGraphic.HighContrast = highContrast;
        }

        private void Refresh()
        {
            if (values == null) return;
            if (languageLabel != null) languageLabel.text = LanguageLabel();
            values.text = $"{(paused ? "MISSION PAUSED" : "ONLINE MISSION CONTINUES")} // F10 close\nSensitivity: {sensitivity:0.00} // Invert Y: {(invertY ? "ON" : "OFF")}\nAudio: {volume:0%} // Text: {textScale:0.0}x\nContrast: {(highContrast ? "HIGH" : "STANDARD")} // Captions: {(subtitles ? "ON" : "OFF")}\nCurrent difficulty: {manager.DifficultyName}\nNext mission: {MissionConfiguration.Selected} (new start only)\nSettings shared on this computer. Scroll for controls.";
        }

        private void OnDestroy()
        {
            CancelRebinding(string.Empty);
            RestoreTime();
            if (manager != null) manager.SetMenuOpen(false, this);
        }
    }
}
