using System.Linq;
using BlindProtocol.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    public sealed class MultiplayerMenuPresenter : MonoBehaviour
    {
        private MultiplayerSessionController controller;
        private GameObject panel;
        private TextMeshProUGUI status;
        private TextMeshProUGUI roster;
        private TextMeshProUGUI lanAddressChoices;
        private TMP_InputField codeInput;
        private TMP_InputField lanAddressInput;
        private GameObject onlineLabel;
        private GameObject lanLabel;
        private UnityEngine.UI.Button hostButton;
        private UnityEngine.UI.Button joinButton;
        private UnityEngine.UI.Button readyButton;
        private UnityEngine.UI.Button startButton;
        private UnityEngine.UI.Button leaveButton;
        private UnityEngine.UI.Button reconnectButton;
        private UnityEngine.UI.Button copyInviteButton;
        private UnityEngine.UI.Button lanHostButton;
        private UnityEngine.UI.Button lanJoinButton;
        private UnityEngine.UI.Button onlineModeButton;
        private UnityEngine.UI.Button lanModeButton;
        private bool onlineMode = true;
        private Sprite buttonSprite;

        public void Initialize(MultiplayerSessionController sessionController)
        {
            controller = sessionController;
            Build();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (!BlindProtocol.Player.GameplayInput.SuppressShortcuts && Keyboard.current?.f8Key.wasPressedThisFrame == true) SetVisible(!panel.activeSelf);
            if (!panel.activeSelf) return;
            status.text = controller.Status + (controller.IsOnline && !string.IsNullOrEmpty(controller.JoinCode) ? "\nCODE: " + controller.JoinCode : string.Empty);
            bool showLanAddresses = controller.IsLanMode && controller.IsHost;
            lanAddressChoices.gameObject.SetActive(showLanAddresses);
            if (showLanAddresses)
            {
                string addresses = "HOST IP OPTIONS (same network):\n" + string.Join("\n", controller.LanServerAddresses.Select(address => address + ":" + controller.LanPort));
                if (lanAddressChoices.text != addresses)
                {
                    lanAddressChoices.text = addresses;
                    lanAddressChoices.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 24f + controller.LanServerAddresses.Length * 22f;
                }
            }
            MultiplayerPlayerSnapshot[] players = controller.AuthoritySnapshot?.Players;
            roster.text = players == null ? "One Field Agent: short mission. Two or three: full biometric mission." : string.Join("\n", players.Select(player =>
                $"{(player.Role == MultiplayerRole.Hacker ? "HACKER" : "AGENT " + player.AgentNumber)}  {(player.Connected ? "ONLINE" : "RECONNECTING")}  {(player.Ready ? "READY" : "NOT READY")}"));

            bool offline = !controller.HasSession;
            onlineModeButton.gameObject.SetActive(offline);
            lanModeButton.gameObject.SetActive(offline);
            onlineLabel.SetActive(offline && onlineMode);
            codeInput.gameObject.SetActive(offline && onlineMode);
            lanLabel.SetActive(offline && !onlineMode);
            lanAddressInput.gameObject.SetActive(offline && !onlineMode);
            hostButton.gameObject.SetActive(offline && !controller.IsBusy && onlineMode);
            joinButton.gameObject.SetActive(offline && !controller.IsBusy && onlineMode);
            lanHostButton.gameObject.SetActive(offline && !controller.IsBusy && !onlineMode);
            lanJoinButton.gameObject.SetActive(offline && !controller.IsBusy && !onlineMode);
            bool lobby = controller.AuthoritySnapshot?.Phase == MultiplayerSessionPhase.Lobby;
            readyButton.gameObject.SetActive(controller.IsOnline && lobby);
            startButton.gameObject.SetActive(controller.IsHost && lobby);
            startButton.interactable = controller.CanStart;
            leaveButton.gameObject.SetActive(controller.HasSession);
            leaveButton.interactable = !controller.IsBusy;
            reconnectButton.gameObject.SetActive(controller.IsDisconnected);
            copyInviteButton.gameObject.SetActive(controller.IsOnline
                && (!string.IsNullOrEmpty(controller.JoinCode) || controller.IsHost));
        }

        private void SetVisible(bool visible)
        {
            panel.SetActive(visible);
            BlindProtocol.Core.PrototypeGameManager.Instance.SetMenuOpen(visible, this);
        }

        private void Build()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            Texture2D buttonTexture = Resources.Load<Texture2D>("BlindProtocol/UI/button_square_header_small_rectangle");
            if (buttonTexture != null)
                buttonSprite = Sprite.Create(buttonTexture, new Rect(0, 0, buttonTexture.width, buttonTexture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18f, 14f, 18f, 14f));
            GameObject canvasObject = new("Multiplayer UI", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            panel = new GameObject("Session Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(24, -24);
            rect.sizeDelta = new Vector2(470, 0);
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.015f, .035f, .05f, .98f);
            UnityEngine.UI.VerticalLayoutGroup layout = panel.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 18);
            layout.spacing = 8;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            panel.GetComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI heading = CreateText("COOPERATIVE SESSION", 26, 38, font);
            heading.color = new Color(.35f, .9f, 1f);
            status = CreateText("Offline", 19, 58, font);
            lanAddressChoices = CreateText(string.Empty, 15, 24, font);
            lanAddressChoices.gameObject.SetActive(false);
            roster = CreateText(string.Empty, 17, 100, font);
            onlineModeButton = CreateButton("ONLINE BY CODE", () => onlineMode = true, font);
            lanModeButton = CreateButton("LAN (LOCAL IP)", () => onlineMode = false, font);
            onlineLabel = CreateText("Online room code (Relay / internet)", 15, 24, font).gameObject;
            codeInput = CreateInput(font);
            lanLabel = CreateText("LAN host IPv4:port (same local network)", 15, 24, font).gameObject;
            lanAddressInput = CreateInput(font, 21, true);
            lanAddressInput.text = "192.168.1.20:7777";
            hostButton = CreateButton("ONLINE: HOST AS HACKER", controller.Host, font);
            joinButton = CreateButton("ONLINE: JOIN BY CODE", () => controller.Join(codeInput.text), font);
            lanHostButton = CreateButton("LAN: HOST AS HACKER", () => controller.HostLan(), font);
            lanJoinButton = CreateButton("LAN: JOIN BY IP", JoinLan, font);
            readyButton = CreateButton("READY", () => controller.SetReady(!controller.LocalPlayerReady), font);
            startButton = CreateButton("START MATCH", controller.StartMatch, font);
            reconnectButton = CreateButton("RECONNECT", controller.Reconnect, font);
            copyInviteButton = CreateButton("COPY CODE / PRIMARY LAN IP", CopyInvite, font);
            leaveButton = CreateButton("LEAVE SESSION", controller.Leave, font);
            CreateButton("CLOSE [F8]", () => SetVisible(false), font);
        }

        private void JoinLan()
        {
            string endpoint = lanAddressInput.text.Trim();
            int separator = endpoint.LastIndexOf(':');
            if (separator <= 0 || separator == endpoint.Length - 1)
            {
                controller.JoinLan(string.Empty, BlindProtocol.Multiplayer.MultiplayerSessionController.DefaultLanPort);
                return;
            }
            string address = endpoint.Substring(0, separator).Trim();
            if (!ushort.TryParse(endpoint.Substring(separator + 1), out ushort port))
            {
                controller.JoinLan(string.Empty, 0);
                return;
            }
            controller.JoinLan(address, port);
        }

        private void CopyInvite()
        {
            string invite = !string.IsNullOrEmpty(controller.JoinCode)
                ? controller.JoinCode
                : controller.LanServerAddress + ":" + controller.LanPort;
            if (!string.IsNullOrWhiteSpace(invite)) GUIUtility.systemCopyBuffer = invite;
        }

        private TextMeshProUGUI CreateText(string value, float size, float height, TMP_FontAsset font)
        {
            GameObject go = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(panel.transform, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            return text;
        }

        private UnityEngine.UI.Button CreateButton(string label, UnityEngine.Events.UnityAction action, TMP_FontAsset font)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(panel.transform, false);
            UnityEngine.UI.Image background = go.GetComponent<UnityEngine.UI.Image>();
            background.color = buttonSprite != null ? Color.white : new Color(.08f, .2f, .25f, 1f);
            if (buttonSprite != null)
            {
                background.sprite = buttonSprite;
                background.type = UnityEngine.UI.Image.Type.Sliced;
            }
            go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 38;
            UnityEngine.UI.Button button = go.GetComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(action);
            GameObject textObject = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 18;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            return button;
        }

        private void OnDestroy()
        {
            if (buttonSprite != null) Destroy(buttonSprite);
        }

        private TMP_InputField CreateInput(TMP_FontAsset font, int characterLimit = 12, bool allowAddressPunctuation = false)
        {
            GameObject root = new("Join Code", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(TMP_InputField), typeof(UnityEngine.UI.LayoutElement));
            root.transform.SetParent(panel.transform, false);
            root.GetComponent<UnityEngine.UI.Image>().color = new Color(.04f, .08f, .1f, 1f);
            root.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 42;
            GameObject viewport = new("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            viewport.transform.SetParent(root.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(10, 2);
            viewportRect.offsetMax = new Vector2(-10, -2);
            GameObject textObject = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(viewport.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 20;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.textViewport = viewportRect;
            input.textComponent = text;
            text.raycastTarget = false;
            input.characterLimit = characterLimit;
            input.contentType = allowAddressPunctuation ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Alphanumeric;
            return input;
        }
    }
}
