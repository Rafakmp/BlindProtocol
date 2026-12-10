using System.Collections.Generic;
using System.Linq;
using BlindProtocol.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    // Player-facing lobby for the existing Relay/NGO room-code session. LAN stays legacy-only and is not shown.
    public sealed class MultiplayerMenuPresenter : MonoBehaviour
    {
        private MultiplayerSessionController controller;
        private GameObject panel;
        private TextMeshProUGUI status;
        private TextMeshProUGUI roomCode;
        private TextMeshProUGUI roster;
        private TextMeshProUGUI mission;
        private TextMeshProUGUI requirements;
        private TextMeshProUGUI copyFeedback;
        private UnityEngine.UI.Button readyButton;
        private UnityEngine.UI.Button startButton;
        private UnityEngine.UI.Button leaveButton;
        private UnityEngine.UI.Button reconnectButton;
        private UnityEngine.UI.Button copyCodeButton;
        private Sprite buttonSprite;
        private float copyFeedbackUntil;
        private MultiplayerSessionPhase? lastPhase;

        public void Initialize(MultiplayerSessionController sessionController)
        {
            controller = sessionController;
            Build();
            panel.SetActive(false);
        }

        public void Show(bool visible) => SetVisible(visible);

        private void Update()
        {
            if (!BlindProtocol.Player.GameplayInput.SuppressShortcuts && Keyboard.current?.f8Key.wasPressedThisFrame == true
                && (panel.activeSelf || BlindProtocol.Core.PrototypeGameManager.Instance?.MenuOpen != true))
                SetVisible(!panel.activeSelf);
            // The lobby gets out of the way when the match starts and comes back for a rematch.
            MultiplayerSessionPhase? phase = controller.HasSession ? controller.AuthoritySnapshot?.Phase : null;
            if (phase != lastPhase)
            {
                if (lastPhase == MultiplayerSessionPhase.Lobby && phase == MultiplayerSessionPhase.Running) SetVisible(false);
                else if (phase == MultiplayerSessionPhase.Lobby && lastPhase != null) SetVisible(true);
                lastPhase = phase;
            }
            if (!panel.activeSelf) return;
            if (!controller.HasSession)
            {
                SetVisible(false);
                FindAnyObjectByType<MainMenuPresenter>()?.ShowMenu();
                return;
            }

            status.text = controller.Status;
            bool hasCode = !string.IsNullOrEmpty(controller.JoinCode);
            roomCode.text = hasCode ? "ROOM CODE  " + controller.JoinCode : "ROOM CODE  —";
            copyCodeButton.gameObject.SetActive(hasCode);
            copyFeedback.text = Time.unscaledTime < copyFeedbackUntil ? "Room code copied to the clipboard." : string.Empty;

            MultiplayerPlayerSnapshot[] players = controller.AuthoritySnapshot?.Players?.ToArray();
            roster.text = players == null || players.Length == 0
                ? "Waiting for players…"
                : string.Join("\n", players.Select(player =>
                    $"{(player.Role == MultiplayerRole.Hacker ? "HACKER" : "FIELD AGENT " + player.AgentNumber)}   "
                    + $"{(player.Connected ? "ONLINE" : "RECONNECTING")}   {(player.Ready ? "READY" : "NOT READY")}"));

            int connected = controller.ConnectedPlayers;
            string missionName = connected >= 3 ? "FULL MISSION — 3 terminals, 3 reagents, biometric switch"
                : connected == 2 ? "SHORT MISSION — 2 terminals, 1 reagent, extraction"
                : "MISSION SIZE — chosen from the player count at start";
            mission.text = hasCode ? $"PLAYERS {connected}/{AuthoritativeSessionState.MaximumPlayers}\n{missionName}" : string.Empty;

            bool lobby = controller.AuthoritySnapshot?.Phase == MultiplayerSessionPhase.Lobby;
            // The host readies up too: the match starts only when every connected player is ready.
            readyButton.gameObject.SetActive(controller.IsOnline && lobby);
            readyButton.GetComponentInChildren<TextMeshProUGUI>().text = controller.LocalPlayerReady ? "CANCEL READY" : "READY";
            startButton.gameObject.SetActive(controller.IsHost && lobby);
            startButton.interactable = controller.CanStart;
            leaveButton.gameObject.SetActive(controller.HasSession);
            leaveButton.interactable = !controller.IsBusy;
            reconnectButton.gameObject.SetActive(controller.IsDisconnected);
            requirements.text = !controller.IsOnline ? string.Empty
                : controller.IsHost
                    ? (controller.CanStart ? "All players are ready. Start the match." : "START NEEDS: a Field Agent connected, and everyone (you too) READY.")
                    : "Press READY, then wait for the Hacker to start the match.";
        }

        private void SetVisible(bool visible)
        {
            panel.SetActive(visible);
            BlindProtocol.Core.PrototypeGameManager.Instance.SetMenuOpen(visible, this);
        }

        private void CopyCode()
        {
            if (string.IsNullOrEmpty(controller.JoinCode)) return;
            GUIUtility.systemCopyBuffer = controller.JoinCode;
            copyFeedbackUntil = Time.unscaledTime + 4f;
        }

        private void Build()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            Texture2D buttonTexture = Resources.Load<Texture2D>("BlindProtocol/UI/button_square_header_small_rectangle");
            if (buttonTexture != null)
                buttonSprite = Sprite.Create(buttonTexture, new Rect(0, 0, buttonTexture.width, buttonTexture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18f, 14f, 18f, 14f));
            GameObject canvasObject = new("Multiplayer UI", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.AddComponent<VisualThemeBinder>();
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
            rect.sizeDelta = new Vector2(540, 0);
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
            status = CreateText("Offline development mode", 18, 48, font);
            roomCode = CreateText("ROOM CODE  —", 24, 38, font);
            roomCode.color = new Color(.95f, .8f, .4f);
            copyCodeButton = CreateButton("COPY ROOM CODE", CopyCode, font);
            copyFeedback = CreateText(string.Empty, 16, 24, font);
            roster = CreateText(string.Empty, 17, 96, font);
            mission = CreateText(string.Empty, 16, 44, font);
            requirements = CreateText(string.Empty, 16, 44, font);
            readyButton = CreateButton("READY", () => controller.SetReady(!controller.LocalPlayerReady), font);
            startButton = CreateButton("START MATCH", controller.StartMatch, font);
            reconnectButton = CreateButton("RECONNECT", controller.Reconnect, font);
            leaveButton = CreateButton("LEAVE SESSION", controller.Leave, font);
            CreateButton("CLOSE [F8]", () => SetVisible(false), font);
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
            text.raycastTarget = false;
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
            go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 40;
            UnityEngine.UI.Button button = go.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = background;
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
    }
}
