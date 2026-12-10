using System;
using System.Linq;
using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using BlindProtocol.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    // Player-facing boot menu: Play Online (create/join by room code), How to Play, Settings, Exit.
    // It reuses MultiplayerSessionController, MultiplayerMenuPresenter and Phase5SettingsOverlay.
    public sealed class MainMenuPresenter : MonoBehaviour
    {
        private MultiplayerSessionController session;
        private PrototypeGameManager manager;
        private GameObject canvasObject;
        private GameObject backdrop;
        private GameObject rootView;
        private GameObject onlineView;
        private GameObject helpView;
        private TextMeshProUGUI onlineStatus;
        private TMP_InputField codeInput;
        private Button createButton;
        private Button firstButton;
        private Button joinButton;
        private Button backButton;
        private Sprite buttonSprite;
        private Phase5SettingsOverlay settings;
        private bool open;
        private bool worldFrozen;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;

        // Visible on screen so the player can tell one build from another.
        public const string BuildStamp = VisualTheme.BuildStamp;

        public bool IsOpen => open;

        public void ShowMenu() => SetOpen(true);

        public void Initialize(MultiplayerSessionController controller, PrototypeGameManager gameManager)
        {
            session = controller != null ? controller : throw new ArgumentNullException(nameof(controller));
            manager = gameManager != null ? gameManager : throw new ArgumentNullException(nameof(gameManager));
            Build();
            SetOpen(true);
        }

        private void Update()
        {
            if (session == null || !open) return;
            bool busy = session.IsBusy;
            onlineStatus.text = session.Status;
            createButton.interactable = !busy && !session.HasSession;
            joinButton.interactable = !busy && !session.HasSession && !string.IsNullOrWhiteSpace(codeInput.text);
            // While connecting, Back becomes Cancel.
            backButton.interactable = !busy || session.CanCancel;
            backButton.GetComponentInChildren<TextMeshProUGUI>().text = busy ? "CANCEL" : "BACK";
            if (session.HasSession) ShowLobby();
        }

        private void ShowLobby()
        {
            SetOpen(false);
            MultiplayerMenuPresenter lobby = FindAnyObjectByType<MultiplayerMenuPresenter>();
            if (lobby != null) lobby.Show(true);
        }

        private void SetOpen(bool value)
        {
            if (open == value && canvasObject.activeSelf) return;
            open = value;
            backdrop.SetActive(value);
            rootView.SetActive(value);
            if (!value)
            {
                onlineView.SetActive(false);
                helpView.SetActive(false);
            }
            manager.SetMenuOpen(value, this);
            if (value)
            {
                // A locked cursor cannot point at the buttons. Show it while the menu is open.
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (EventSystem.current != null && firstButton != null)
                    EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
            }
            if (value && !worldFrozen)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                worldFrozen = true;
            }
            else if (!value && worldFrozen)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                worldFrozen = false;
            }
        }

        private void OpenOnline()
        {
            if (session.HasSession) { ShowLobby(); return; }
            rootView.SetActive(false);
            helpView.SetActive(false);
            onlineView.SetActive(true);
            onlineStatus.text = session.Status;
        }

        private void OpenHelp()
        {
            rootView.SetActive(false);
            onlineView.SetActive(false);
            helpView.SetActive(true);
        }

        private void BackToRoot()
        {
            if (session.IsBusy) { session.CancelOperation(); return; }
            if (session.HasSession) { session.Leave(); return; }
            onlineView.SetActive(false);
            helpView.SetActive(false);
            rootView.SetActive(true);
        }

        private void OpenSettings()
        {
            settings ??= FindAnyObjectByType<Phase5SettingsOverlay>();
            if (settings != null) settings.OpenMenu();
        }

        private void PlayOffline()
        {
            // Never drop the player back into a finished or failed mission.
            if (manager.EscapeComplete || manager.MissionFailed) manager.RestartShortMission();
            SetOpen(false);
        }

        private void StartTutorial()
        {
            SetOpen(false);
            TutorialOverlay tutorial = FindAnyObjectByType<TutorialOverlay>();
            if (tutorial != null) tutorial.Begin();
        }

        private static void ExitGame()
        {
#if UNITY_EDITOR
            Debug.Log("[Blind Protocol] Exit Game pressed. The Unity Editor stays open.");
#else
            Application.Quit();
#endif
        }

        private void Build()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            Texture2D buttonTexture = Resources.Load<Texture2D>("BlindProtocol/UI/button_square_header_large_rectangle");
            if (buttonTexture != null)
                buttonSprite = Sprite.Create(buttonTexture, new Rect(0, 0, buttonTexture.width, buttonTexture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20f, 16f, 20f, 16f));

            canvasObject = new GameObject("Main Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.AddComponent<VisualThemeBinder>();
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasObject.transform, false);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(.012f, .028f, .04f, .99f);
            VisualTheme.AddBackdropGrid(backdrop.transform);

            rootView = CreatePanel("Main Menu", new Vector2(760, 0), font);
            CreateText(rootView, "BLIND PROTOCOL", 64, 86, font, new Color(.35f, .9f, 1f), TextAlignmentOptions.Center);
            CreateText(rootView, "Asymmetric cooperative stealth // one Hacker, one to three Field Agents", 19, 46, font, new Color(.72f, .82f, .88f), TextAlignmentOptions.Center);
            firstButton = CreateButton(rootView, "PLAY ONLINE", OpenOnline, font);
            CreateButton(rootView, "HOW TO PLAY", OpenHelp, font);
            CreateButton(rootView, "TUTORIAL (2-3 MINUTES)", StartTutorial, font);
            CreateButton(rootView, "SETTINGS", OpenSettings, font);
            CreateButton(rootView, "PLAY OFFLINE (SHORT MISSION)", PlayOffline, font);
            CreateButton(rootView, "EXIT GAME", ExitGame, font);
            CreateText(rootView, "Online play uses a private Relay room. The host is the Hacker.", 17, 34, font, new Color(.55f, .66f, .72f), TextAlignmentOptions.Center);
            CreateText(rootView, BuildStamp, 15, 26, font, new Color(.4f, .5f, .56f), TextAlignmentOptions.Center);

            onlineView = CreatePanel("Play Online", new Vector2(760, 0), font);
            CreateText(onlineView, "PLAY ONLINE", 42, 66, font, new Color(.35f, .9f, 1f), TextAlignmentOptions.Center);
            CreateText(onlineView, "Host as the Hacker and share the room code. Joining players are Field Agents.", 19, 60, font, Color.white, TextAlignmentOptions.Center);
            createButton = CreateButton(onlineView, "CREATE ROOM (HOST AS HACKER)", () => session.Host(), font);
            CreateText(onlineView, "ROOM CODE", 18, 26, font, new Color(.72f, .82f, .88f), TextAlignmentOptions.Left);
            codeInput = CreateInput(onlineView, font);
            joinButton = CreateButton(onlineView, "JOIN WITH CODE", () => session.Join(codeInput.text), font);
            onlineStatus = CreateText(onlineView, "Offline development mode", 18, 70, font, new Color(.95f, .8f, .4f), TextAlignmentOptions.Left);
            backButton = CreateButton(onlineView, "BACK", BackToRoot, font);
            onlineView.SetActive(false);

            helpView = CreatePanel("How To Play", new Vector2(900, 0), font);
            CreateText(helpView, "HOW TO PLAY", 42, 66, font, new Color(.35f, .9f, 1f), TextAlignmentOptions.Center);
            CreateText(helpView, MenuText.HowToPlay(), 18, 520, font, Color.white, TextAlignmentOptions.TopLeft);
            CreateButton(helpView, "BACK", BackToRoot, font);
            helpView.SetActive(false);
        }

        private GameObject CreatePanel(string name, Vector2 size, TMP_FontAsset font)
        {
            GameObject panel = new(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = new Color(.02f, .045f, .06f, .96f);
            VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 34, 34);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            VisualTheme.AddBorder(panel.transform, VisualTheme.WithAlpha(VisualTheme.Line, .9f));
            VisualTheme.AddBrackets(panel.transform, VisualTheme.Cyan);
            return panel;
        }

        private TextMeshProUGUI CreateText(GameObject parent, string value, float size, float height, TMP_FontAsset font,
            Color color, TextAlignmentOptions alignment)
        {
            GameObject go = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent.transform, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            go.GetComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        private Button CreateButton(GameObject parent, string label, Action action, TMP_FontAsset font)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent.transform, false);
            Image background = go.GetComponent<Image>();
            if (buttonSprite != null)
            {
                background.sprite = buttonSprite;
                background.type = Image.Type.Sliced;
                background.color = new Color(.72f, .95f, 1f);
            }
            else background.color = new Color(.08f, .22f, .28f, 1f);
            go.GetComponent<LayoutElement>().preferredHeight = 52;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => action());
            GameObject textObject = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12, 6);
            rect.offsetMax = new Vector2(-12, -6);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            text.color = VisualTheme.TextMain;
            return button;
        }

        private TMP_InputField CreateInput(GameObject parent, TMP_FontAsset font)
        {
            GameObject root = new("Room Code", typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
            root.transform.SetParent(parent.transform, false);
            root.GetComponent<Image>().color = new Color(.04f, .09f, .11f, 1f);
            root.GetComponent<LayoutElement>().preferredHeight = 52;
            GameObject viewport = new("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(root.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(12, 2);
            viewportRect.offsetMax = new Vector2(-12, -2);
            GameObject textObject = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(viewport.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 24;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.textViewport = viewportRect;
            input.textComponent = text;
            input.characterLimit = 12;
            input.contentType = TMP_InputField.ContentType.Alphanumeric;
            return input;
        }

        private void OnDestroy()
        {
            if (buttonSprite != null) Destroy(buttonSprite);
            if (worldFrozen)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
            }
        }
    }
}
