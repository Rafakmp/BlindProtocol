using System;
using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using BlindProtocol.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    // Escape pause. Offline it freezes the world and alarm audio; online it stays a local overlay only.
    public sealed class PauseMenuPresenter : MonoBehaviour
    {
        private PrototypeGameManager manager;
        private MultiplayerSessionController session;
        private Phase5SettingsOverlay settings;
        private MainMenuPresenter mainMenu;
        private GameObject canvasObject;
        private GameObject backdrop;
        private GameObject panel;
        private GameObject rootView;
        private GameObject helpView;
        private TextMeshProUGUI context;
        private Button leaveButton;
        private Sprite buttonSprite;
        private bool open;
        private bool frozen;
        private bool leaving;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;

        public void Initialize(PrototypeGameManager gameManager, MultiplayerSessionController sessionController)
        {
            manager = gameManager != null ? gameManager : throw new ArgumentNullException(nameof(gameManager));
            session = sessionController;
            Build();
        }

        private void Update()
        {
            if (manager == null) return;
            if (leaving)
            {
                if (session == null || !session.HasSession)
                {
                    leaving = false;
                    SetOpen(false);
                    MainMenu().ShowMenu();
                }
                return;
            }
            if (open)
            {
                context.text = session != null && session.HasSession
                    ? "Paused locally. Other players continue the mission."
                    : "Mission paused.";
                leaveButton.gameObject.SetActive(session != null && session.HasSession);
                leaveButton.interactable = session != null && !session.IsBusy;
            }
            if (!GameplayInput.SuppressShortcuts && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (open) SetOpen(false);
                else if (!manager.MenuOpen) SetOpen(true);
            }
        }

        private MainMenuPresenter MainMenu() => mainMenu ??= FindAnyObjectByType<MainMenuPresenter>();

        private void SetOpen(bool value)
        {
            open = value;
            // The backdrop is a full-screen raycast target. It must follow the panel,
            // otherwise it blocks every click on the menus below it.
            backdrop.SetActive(value);
            panel.SetActive(value);
            if (value)
            {
                rootView.SetActive(true);
                helpView.SetActive(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            manager.SetMenuOpen(value, this);
            bool online = session != null && session.HasSession;
            if (value && !online && !frozen)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                frozen = true;
            }
            else if (!value && frozen)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                frozen = false;
            }
        }

        private void OpenSettings()
        {
            settings ??= FindAnyObjectByType<Phase5SettingsOverlay>();
            if (settings != null) settings.OpenMenu();
        }

        private void StartTutorial()
        {
            SetOpen(false);
            TutorialOverlay tutorial = FindAnyObjectByType<TutorialOverlay>();
            if (tutorial != null) tutorial.Begin();
        }

        private void LeaveSession()
        {
            if (session == null || !session.HasSession) return;
            leaving = true;
            session.Leave();
        }

        private void Build()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            Texture2D buttonTexture = Resources.Load<Texture2D>("BlindProtocol/UI/button_square_header_large_rectangle");
            if (buttonTexture != null)
                buttonSprite = Sprite.Create(buttonTexture, new Rect(0, 0, buttonTexture.width, buttonTexture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20f, 16f, 20f, 16f));

            canvasObject = new GameObject("Pause UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.AddComponent<VisualThemeBinder>();
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            backdrop = new GameObject("Pause Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasObject.transform, false);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, .62f);

            panel = new GameObject("Pause Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(720, 0);
            panel.GetComponent<Image>().color = new Color(.015f, .035f, .05f, .98f);
            VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 30, 30);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            rootView = new GameObject("Pause Root", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rootView.transform.SetParent(panel.transform, false);
            VerticalLayoutGroup rootLayout = rootView.GetComponent<VerticalLayoutGroup>();
            rootLayout.spacing = 10;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandHeight = false;
            rootView.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI heading = CreateText(rootView, "PAUSED", 46, 70, font);
            heading.color = new Color(.35f, .9f, 1f);
            context = CreateText(rootView, string.Empty, 18, 34, font);
            CreateButton(rootView, "RESUME (ESC)", () => SetOpen(false), font);
            CreateButton(rootView, "CONTROLS", () =>
            {
                rootView.SetActive(false);
                helpView.SetActive(true);
            }, font);
            CreateButton(rootView, "SETTINGS", OpenSettings, font);
            CreateButton(rootView, "TUTORIAL", StartTutorial, font);
            leaveButton = CreateButton(rootView, "LEAVE SESSION", LeaveSession, font);

            helpView = new GameObject("Pause Help", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            helpView.transform.SetParent(panel.transform, false);
            VerticalLayoutGroup helpLayout = helpView.GetComponent<VerticalLayoutGroup>();
            helpLayout.spacing = 10;
            helpLayout.childControlWidth = true;
            helpLayout.childControlHeight = true;
            helpLayout.childForceExpandHeight = false;
            helpView.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI helpHeading = CreateText(helpView, "CONTROLS", 40, 60, font);
            helpHeading.color = new Color(.35f, .9f, 1f);
            CreateText(helpView, MenuText.PauseHelp(), 18, 330, font);
            CreateButton(helpView, "BACK", () =>
            {
                helpView.SetActive(false);
                rootView.SetActive(true);
            }, font);

            helpView.SetActive(false);
            panel.SetActive(false);
            backdrop.SetActive(false);
        }

        private TextMeshProUGUI CreateText(GameObject parent, string value, float size, float height, TMP_FontAsset font)
        {
            GameObject go = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent.transform, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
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
            go.GetComponent<LayoutElement>().preferredHeight = 48;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => action());
            GameObject textObject = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12, 4);
            rect.offsetMax = new Vector2(-12, -4);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 21;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            if (buttonSprite != null) text.color = new Color(.03f, .07f, .09f);
            return button;
        }

        private void OnDestroy()
        {
            if (buttonSprite != null) Destroy(buttonSprite);
            if (frozen)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
            }
        }
    }
}
