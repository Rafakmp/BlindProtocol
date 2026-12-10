using System.Collections.Generic;
using BlindProtocol.Core;
using BlindProtocol.Player;
using BlindProtocol.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlindProtocol.UI
{
    public sealed class PrototypeHudPresenter : MonoBehaviour
    {
        private sealed class ButtonBinding
        {
            public UnityEngine.UI.Button Button;
            public TMPro.TextMeshProUGUI Label;
        }

        private PrototypeGameManager manager;
        private AgentFlashlight flashlight;
        private AgentInteraction interaction;
        private TMPro.TMP_FontAsset font;
        private TMPro.TextMeshProUGUI fieldStatus;
        private TMPro.TextMeshProUGUI objectiveText;
        private TMPro.TextMeshProUGUI securityText;
        private TMPro.TextMeshProUGUI cargoText;
        private TMPro.TextMeshProUGUI nextStepText;
        private TMPro.TextMeshProUGUI hintText;
        private TMPro.TextMeshProUGUI flashlightStatus;
        private TMPro.TextMeshProUGUI prompt;
        private TMPro.TextMeshProUGUI hackerHeader;
        private TMPro.TextMeshProUGUI hackerStatus;
        private TMPro.TextMeshProUGUI objectiveStatus;
        private TMPro.TextMeshProUGUI guardStatus;
        private TMPro.TextMeshProUGUI cameraStatus;
        private UnityEngine.UI.RawImage cameraImage;
        private HackerMapGraphic mapGraphic;
        private RectTransform mapSurface;
        private readonly List<MapLabel> mapLabels = new();
        private TextMeshProUGUI roleText;

        private sealed class MapLabel
        {
            public LaboratoryRoomDefinition Room;
            public RectTransform Rect;
            public TextMeshProUGUI Text;
        }
        private readonly Dictionary<PrototypeDoor, ButtonBinding> doorButtons = new();
        private readonly Dictionary<PrototypeComputer, ButtonBinding> computerButtons = new();
        private readonly Dictionary<PrototypeComputer, ButtonBinding> priorityButtons = new();
        private readonly Dictionary<PrototypeChemicalStation, ButtonBinding> chemicalButtons = new();
        private int selectedCamera;
        private GameObject helpPanel;
        private TextMeshProUGUI briefing;
        private TextMeshProUGUI missionLegend;
        private GameObject simulationRow;

        // BP-11: the sequence lock overlays the Hacker panel while a terminal request is being accepted.
        private GameObject puzzlePanel;
        private TMPro.TextMeshProUGUI puzzleHeading, puzzleCode, puzzleState;
        private GameObject victoryPanel;
        private Phase5SettingsOverlay settingsOverlay;
        private TMPro.TextMeshProUGUI victoryStats;
        private ButtonBinding victoryReplay;
        // Role switching and restart exist only offline.
        private readonly List<GameObject> offlineOnlyControls = new();

        private GameObject failurePanel;
        private TMPro.TextMeshProUGUI failureReason;
        private TMPro.TextMeshProUGUI failureProgress;
        private ButtonBinding failureRestart;
        private float nextRefresh;

        public GameObject FieldPanel { get; private set; }
        public GameObject HackerPanel { get; private set; }
        public HackerMapGraphic MapGraphic => mapGraphic;
        public int SelectedCameraIndex => selectedCamera;

        public void Initialize(PrototypeGameManager gameManager)
        {
            manager = gameManager;
            flashlight = manager.Agent.GetComponentInChildren<AgentFlashlight>();
            interaction = manager.Agent.GetComponent<AgentInteraction>();
            font = CreateRuntimeFont();
            EnsureEventSystem();
            BuildCanvas();
            Refresh();
        }

        private void Update()
        {
            if (!GameplayInput.SuppressShortcuts && UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame == true) helpPanel.SetActive(!helpPanel.activeSelf);
            if (manager == null || (Time.unscaledTime < nextRefresh && manager.HackerView == HackerPanel.activeSelf)) return;
            nextRefresh = Time.unscaledTime + .1f;
            Refresh();
        }

        public void SelectNextCamera()
        {
            selectedCamera = (selectedCamera + 1) % manager.Cameras.Count;
            manager.SelectedCameraIndex = selectedCamera;
            RefreshCamera();
        }

        public void SelectPreviousCamera()
        {
            selectedCamera = (selectedCamera - 1 + manager.Cameras.Count) % manager.Cameras.Count;
            manager.SelectedCameraIndex = selectedCamera;
            RefreshCamera();
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new("Blind Protocol UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            BuildFieldPanel(canvasObject.transform);
            BuildHackerPanel(canvasObject.transform);
            BuildCountdown(canvasObject.transform);
            BuildFailurePanel(canvasObject.transform);
            BuildVictoryPanel(canvasObject.transform);
        }

        // The escape countdown is the most urgent value on screen, for both roles. It shows the host's time.
        private GameObject countdownPanel;
        private TextMeshProUGUI countdownText;

        private void BuildCountdown(Transform parent)
        {
            countdownPanel = CreatePanel("CountdownBanner", parent, VisualTheme.WithAlpha(VisualTheme.Background, .94f),
                new Vector2(.40f, .842f), new Vector2(.60f, .908f), Vector2.zero, Vector2.zero, false);
            VisualTheme.AddBorder(countdownPanel.transform, VisualTheme.Danger);
            countdownPanel.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            countdownText = CreateText("CountdownText", countdownPanel.transform, 30f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));
            countdownText.fontStyle = FontStyles.Bold;
            countdownPanel.SetActive(false);
        }

        private void RefreshCountdown()
        {
            bool active = manager.EscapeActive && !manager.EscapeComplete && !manager.MissionFailed;
            if (countdownPanel.activeSelf != active) countdownPanel.SetActive(active);
            if (!active) return;
            // The workstation keeps it inside the header so it never covers the status strip or map.
            RectTransform banner = countdownPanel.GetComponent<RectTransform>();
            banner.anchorMin = manager.HackerView ? new Vector2(.42f, .934f) : new Vector2(.40f, .842f);
            banner.anchorMax = manager.HackerView ? new Vector2(.62f, .986f) : new Vector2(.60f, .908f);
            int seconds = Mathf.CeilToInt(manager.EscapeRemainingSeconds);
            countdownText.text = $"RED ALERT   {seconds / 60}:{seconds % 60:00}";
            countdownText.color = seconds <= 30 && seconds % 2 == 0 ? VisualTheme.TextMain : VisualTheme.Danger;
        }

        // BP-05: mission failure screen. It covers both views and blocks the game underneath.
        private void BuildFailurePanel(Transform parent)
        {
            failurePanel = CreatePanel("FailurePanel", parent, new Color(.02f, .03f, .04f, .93f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            GameObject card = CreatePanel("FailureCard", failurePanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .98f),
                new Vector2(.24f, .26f), new Vector2(.76f, .76f), Vector2.zero, Vector2.zero);
            AddAccentBar(card.transform, VisualTheme.Danger);
            VisualTheme.AddBorder(card.transform, VisualTheme.Danger);
            TextMeshProUGUI heading = CreateText("FailureHeading", card.transform, 46f, TextAlignmentOptions.Center,
                new Vector2(0f, .74f), new Vector2(1f, .93f), Vector2.zero, Vector2.zero);
            heading.text = "MISSION FAILED";
            heading.color = VisualTheme.Danger;
            heading.characterSpacing = 8f;
            failureReason = CreateText("FailureReason", card.transform, 21f, TextAlignmentOptions.Center,
                new Vector2(.05f, .58f), new Vector2(.95f, .73f), Vector2.zero, Vector2.zero);
            failureReason.color = VisualTheme.TextMain;
            failureProgress = CreateText("FailureProgress", card.transform, 18f, TextAlignmentOptions.Center,
                new Vector2(.05f, .42f), new Vector2(.95f, .57f), Vector2.zero, Vector2.zero);
            failureProgress.color = VisualTheme.TextMuted;
            failureRestart = CreateButton("FailureRestart", card.transform, "F9: RESTART SHORT MISSION",
                RestartAfterFailure, new Vector2(.06f, .22f), new Vector2(.48f, .34f));
            CreateButton("FailureMenu", card.transform, "RETURN TO MAIN MENU", ReturnToMainMenu,
                new Vector2(.52f, .22f), new Vector2(.94f, .34f));
            CreateText("FailureFooter", card.transform, 15f, TextAlignmentOptions.Center,
                new Vector2(.05f, .06f), new Vector2(.95f, .18f), Vector2.zero, Vector2.zero).text =
                "The operation is lost. Online, only the host can return the squad to the lobby.";
            failurePanel.SetActive(false);
        }

        // Leaves the session, or resets the offline mission, so the menu never sits over a finished game.
        private void ReturnToMainMenu()
        {
            MultiplayerSessionController online = MultiplayerSessionController.Instance;
            if (online != null && online.HasSession) online.Leave();
            else manager.RestartShortMission();
            MainMenuPresenter menu = UnityEngine.Object.FindAnyObjectByType<MainMenuPresenter>();
            if (menu != null) menu.ShowMenu();
        }

        private void RestartAfterFailure()
        {
            MultiplayerSessionController online = MultiplayerSessionController.Instance;
            if (online != null && online.HasSession) online.ReturnToLobby();
            else manager.RestartShortMission();
        }

        private void RefreshFailure()
        {
            bool failed = manager.MissionFailed;
            if (failurePanel.activeSelf != failed) failurePanel.SetActive(failed);
            if (!failed) return;
            failureReason.text = string.IsNullOrEmpty(manager.FailureReason) ? "The mission can no longer be completed." : manager.FailureReason;
            failureProgress.text = $"TERMINAL HACKS {manager.CompletedPcs}/{manager.RequiredPcs}   //   SYNTHESIS {manager.CompletedChemicals}/{manager.RequiredChemicals}   //   ESCAPE {(manager.EscapeComplete ? "COMPLETE" : "FAILED")}";
            MultiplayerSessionController online = MultiplayerSessionController.Instance;
            bool inSession = online != null && online.HasSession;
            failureRestart.Button.interactable = !inSession || online.CanReturnToLobby;
            failureRestart.Label.text = !inSession ? "F9: RESTART SHORT MISSION"
                : online.IsHost ? "RETURN SQUAD TO LOBBY" : "WAITING FOR THE HOST";
        }

        private void BuildFieldPanel(Transform parent)
        {
            FieldPanel = CreatePanel("FieldPanel", parent, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            GameObject brand = CreatePanel("Brand", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Background, .72f),
                new Vector2(.016f, .918f), new Vector2(.27f, .982f), Vector2.zero, Vector2.zero);
            CreateText("BrandTitle", brand.transform, 21f, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.one,
                new Vector2(14f, 26f), new Vector2(-10f, -4f)).text = "BLIND PROTOCOL";
            TextMeshProUGUI brandTitle = brand.transform.Find("BrandTitle").GetComponent<TextMeshProUGUI>();
            brandTitle.color = VisualTheme.Cyan;
            brandTitle.characterSpacing = 8f;
            CreateText("BrandSub", brand.transform, 13f, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one,
                new Vector2(14f, 2f), new Vector2(-10f, -45f)).text = "FIELD AGENT // TACTICAL FEED";

            GameObject objectives = CreatePanel("ObjectivePanel", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .88f),
                new Vector2(.016f, .715f), new Vector2(.285f, .912f), Vector2.zero, Vector2.zero);
            CreateText("ObjectiveHeading", objectives.transform, VisualTheme.LabelSize, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one,
                new Vector2(14f, -34f), new Vector2(-12f, -10f)).text = "MISSION OBJECTIVES";
            objectives.transform.Find("ObjectiveHeading").GetComponent<TextMeshProUGUI>().color = VisualTheme.Cyan;
            objectives.transform.Find("ObjectiveHeading").GetComponent<TextMeshProUGUI>().characterSpacing = 6f;
            objectiveText = CreateText("ObjectiveBody", objectives.transform, VisualTheme.BodySize, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 12f), new Vector2(-12f, -36f));

            GameObject security = CreatePanel("SecurityChip", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .88f),
                new Vector2(.80f, .918f), new Vector2(.984f, .982f), Vector2.zero, Vector2.zero);
            securityText = CreateText("SecurityLabel", security.transform, 20f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one,
                new Vector2(8f, 4f), new Vector2(-8f, -4f));
            securityText.fontStyle = FontStyles.Bold;

            GameObject flashlightChip = CreatePanel("FlashlightChip", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .8f),
                new Vector2(.845f, .862f), new Vector2(.984f, .912f), Vector2.zero, Vector2.zero);
            flashlightStatus = CreateText("FlashlightStatus", flashlightChip.transform, 15f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f));

            Texture2D crosshair = Resources.Load<Texture2D>("BlindProtocol/UI/crosshair-001");
            if (crosshair != null)
            {
                GameObject imageObject = new("Crosshair", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.RawImage));
                imageObject.transform.SetParent(FieldPanel.transform, false);
                RectTransform rect = imageObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(20f, 20f);
                UnityEngine.UI.RawImage image = imageObject.GetComponent<UnityEngine.UI.RawImage>();
                image.texture = crosshair;
                image.color = new Color(1f, 1f, 1f, .85f);
                image.raycastTarget = false;
            }
            else
            {
                CreateText("Crosshair", FieldPanel.transform, 30f, TextAlignmentOptions.Center,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-20f, -20f), new Vector2(20f, 20f)).text = "+";
            }
            AddCrosshairTicks();

            GameObject promptPanel = CreatePanel("PromptPanel", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .82f),
                new Vector2(.26f, .365f), new Vector2(.74f, .435f), Vector2.zero, Vector2.zero, false);
            AddAccentBar(promptPanel.transform, VisualTheme.Cyan);
            prompt = CreateText("InteractionPrompt", promptPanel.transform, 23f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(20f, 4f), new Vector2(-16f, -4f));
            prompt.fontStyle = FontStyles.Bold;

            cargoText = CreateText("CargoLine", FieldPanel.transform, 17f, TextAlignmentOptions.Center,
                new Vector2(.22f, .302f), new Vector2(.78f, .355f), Vector2.zero, Vector2.zero);
            cargoText.fontStyle = FontStyles.Bold;

            fieldStatus = CreateText("MissionMessage", FieldPanel.transform, 16f, TextAlignmentOptions.Center,
                new Vector2(.06f, .238f), new Vector2(.94f, .292f), Vector2.zero, Vector2.zero);
            fieldStatus.color = VisualTheme.TextMuted;

            nextStepText = CreateText("NextStep", FieldPanel.transform, 15f, TextAlignmentOptions.MidlineRight,
                new Vector2(.34f, .165f), new Vector2(.984f, .215f), Vector2.zero, Vector2.zero);
            nextStepText.color = VisualTheme.Cyan;

            roleText = CreateText("RoleBanner", FieldPanel.transform, 15f, TextAlignmentOptions.MidlineLeft,
                new Vector2(.018f, .165f), new Vector2(.34f, .215f), Vector2.zero, Vector2.zero);
            ButtonBinding switchRole = CreateButton("SwitchRole", FieldPanel.transform,
                LocalRoleRules.RoleHint(false), () => manager.SetHackerView(true),
                new Vector2(.018f, .085f), new Vector2(.28f, .16f));
            switchRole.Label.fontSize = 15f;
            ButtonBinding restart = CreateButton("RestartMission", FieldPanel.transform, "F9: RESTART SHORT MISSION", () => manager.RestartShortMission(),
                new Vector2(.018f, .015f), new Vector2(.225f, .078f));
            restart.Label.fontSize = 14f;
            offlineOnlyControls.Add(switchRole.Button.gameObject);
            offlineOnlyControls.Add(restart.Button.gameObject);
            hintText = CreateText("KeyHints", FieldPanel.transform, 14f, TextAlignmentOptions.BottomRight,
                new Vector2(.60f, .015f), new Vector2(.984f, .06f), Vector2.zero, Vector2.zero);
            hintText.color = VisualTheme.TextMuted;

            helpPanel = CreatePanel("MissionBriefing", FieldPanel.transform, VisualTheme.WithAlpha(VisualTheme.Background, .96f),
                new Vector2(.68f, .10f), new Vector2(.984f, .905f), Vector2.zero, Vector2.zero);
            TextView(helpPanel.transform, "BriefingHeading", "FIELD BRIEFING // LIVE KEY MAP", VisualTheme.Cyan, 15f,
                new Vector2(18f, 18f), new Vector2(-18f, -16f), TextAlignmentOptions.TopLeft, 26f);
            briefing = CreateText("Briefing", helpPanel.transform, 17f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 18f), new Vector2(-18f, -54f));
            briefing.text = "Press F1 to open the briefing.";
            helpPanel.SetActive(false);
        }

        private void AddCrosshairTicks()
        {
            for (int index = 0; index < 4; index++)
            {
                GameObject tick = new("Tick" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                tick.transform.SetParent(FieldPanel.transform, false);
                RectTransform rect = tick.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                bool vertical = index % 2 == 0;
                rect.sizeDelta = vertical ? new Vector2(1.5f, 8f) : new Vector2(8f, 1.5f);
                rect.anchoredPosition = index switch
                {
                    0 => new Vector2(0f, 18f),
                    1 => new Vector2(18f, 0f),
                    2 => new Vector2(0f, -18f),
                    _ => new Vector2(-18f, 0f)
                };
                Image image = tick.GetComponent<Image>();
                image.color = VisualTheme.WithAlpha(VisualTheme.Cyan, .55f);
                image.raycastTarget = false;
            }
        }

        private void BuildHackerPanel(Transform parent)
        {
            HackerPanel = CreatePanel("HackerPanel", parent, VisualTheme.WithAlpha(VisualTheme.Background, .98f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            GameObject header = CreatePanel("HeaderBar", HackerPanel.transform, VisualTheme.PanelRaised,
                new Vector2(.014f, .928f), new Vector2(.986f, .988f), Vector2.zero, Vector2.zero, false);
            AddAccentBar(header.transform, VisualTheme.Cyan);
            hackerHeader = CreateText("Header", header.transform, 23f, TextAlignmentOptions.MidlineLeft,
                new Vector2(.012f, 0f), new Vector2(.62f, 1f), new Vector2(20f, 0f), new Vector2(0f, 0f));
            hackerHeader.characterSpacing = 4f;
            hackerStatus = CreateText("Status", header.transform, 15f, TextAlignmentOptions.MidlineRight,
                new Vector2(.52f, 0f), new Vector2(.735f, 1f), Vector2.zero, new Vector2(-8f, 0f));
            ButtonBinding backToAgent = CreateButton("BackToAgent", header.transform, "TAB: FIELD AGENT", () => manager.SetHackerView(false),
                new Vector2(.745f, .16f), new Vector2(.862f, .84f));
            backToAgent.Label.fontSize = 14f;
            ButtonBinding hackerRestart = CreateButton("HackerRestart", header.transform, "F9: RESTART", () => manager.RestartShortMission(),
                new Vector2(.868f, .16f), new Vector2(.986f, .84f));
            hackerRestart.Label.fontSize = 14f;
            offlineOnlyControls.Add(backToAgent.Button.gameObject);
            offlineOnlyControls.Add(hackerRestart.Button.gameObject);

            GameObject statusStrip = CreatePanel("StatusStrip", HackerPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .9f),
                new Vector2(.014f, .878f), new Vector2(.64f, .924f), Vector2.zero, Vector2.zero);
            objectiveStatus = CreateText("Objectives", statusStrip.transform, 16f, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-10f, 0f));

            GameObject mapPanel = CreatePanel("TacticalMap", HackerPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .95f),
                new Vector2(.014f, .37f), new Vector2(.64f, .872f), Vector2.zero, Vector2.zero);
            TextView(mapPanel.transform, "MapTitle", "FACILITY MAP // LIVE TRACKING", VisualTheme.Cyan, 14f,
                new Vector2(12f, -30f), new Vector2(-12f, -8f), TextAlignmentOptions.TopLeft, 20f);
            GameObject mapObject = new("LiveMap", typeof(RectTransform), typeof(CanvasRenderer), typeof(HackerMapGraphic));
            mapObject.transform.SetParent(mapPanel.transform, false);
            SetRect(mapObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -32f));
            mapGraphic = mapObject.GetComponent<HackerMapGraphic>();
            mapGraphic.Initialize(manager);
            mapSurface = mapObject.GetComponent<RectTransform>();
            BuildMapLabels();

            BuildLegend();

            GameObject cameraPanel = CreatePanel("CameraPanel", HackerPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .95f),
                new Vector2(.31f, .10f), new Vector2(.64f, .358f), Vector2.zero, Vector2.zero);
            TextView(cameraPanel.transform, "CameraHeading", "CAMERA FEED", VisualTheme.Cyan, 13f,
                new Vector2(10f, -26f), new Vector2(-10f, -6f), TextAlignmentOptions.TopLeft, 18f);
            cameraImage = CreateRawImage("CameraFeed", cameraPanel.transform, new Vector2(.02f, .12f), new Vector2(.76f, .88f));
            cameraStatus = CreateText("CameraStatus", cameraPanel.transform, 15f, TextAlignmentOptions.TopLeft,
                new Vector2(.78f, .42f), new Vector2(.99f, .88f), Vector2.zero, Vector2.zero);
            CreateButton("PreviousCamera", cameraPanel.transform, "< CAMERA", SelectPreviousCamera,
                new Vector2(.78f, .24f), new Vector2(.99f, .38f)).Label.fontSize = 13f;
            CreateButton("NextCamera", cameraPanel.transform, "CAMERA >", SelectNextCamera,
                new Vector2(.78f, .08f), new Vector2(.99f, .22f)).Label.fontSize = 13f;

            GameObject controlsRoot = CreatePanel("Controls", HackerPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .95f),
                new Vector2(.655f, .02f), new Vector2(.986f, .924f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.ScrollRect scroll = controlsRoot.AddComponent<UnityEngine.UI.ScrollRect>();
            GameObject viewport = CreatePanel("Viewport", controlsRoot.transform, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            viewport.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            GameObject controls = CreatePanel("ControlContent", viewport.transform, Color.clear, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero, false);
            RectTransform contentRect = controls.GetComponent<RectTransform>();
            contentRect.pivot = new Vector2(.5f, 1f);
            UnityEngine.UI.ContentSizeFitter fitter = controls.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 35;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            UnityEngine.UI.VerticalLayoutGroup layout = controls.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Section(controls.transform, "SECURITY STATUS");
            guardStatus = CreateLayoutText("Guards", controls.transform, 15f, 92f);
            Section(controls.transform, "REMOTE DOORS");
            foreach (PrototypeDoor door in manager.Doors)
                doorButtons.Add(door, CreateLayoutButton(door.DisplayName, controls.transform, () => manager.ControlDoorFromHacker(door), 32f));

            Section(controls.transform, "HACK QUEUE");
            foreach (PrototypeComputer computer in manager.Computers)
            {
                GameObject row = CreateLayoutRow(computer.Id + "Row", controls.transform, 34f);
                computerButtons.Add(computer, CreateStretchButton(computer.Id + "Action", row.transform, computer.DisplayName, () => HandleComputer(computer), 0f, .74f));
                priorityButtons.Add(computer, CreateStretchButton(computer.Id + "Priority", row.transform, "TOP", () => manager.PrioritizeHack(computer), .76f, 1f));
            }

            Section(controls.transform, "CHEMISTRY AUTHORIZATION");
            foreach (PrototypeChemicalStation station in manager.Stations)
                chemicalButtons.Add(station, CreateLayoutButton(station.DisplayName, controls.transform, () => manager.ConfirmChemical(station), 32f));

            simulationRow = CreateLayoutRow("SimulationRow", controls.transform, 34f);
            CreateStretchButton("Agent2Left", simulationRow.transform, "SIM A2: CONSOLE A", () => manager.SimulateSecondAgentConsole(true), 0f, .49f);
            CreateStretchButton("Agent2Right", simulationRow.transform, "SIM A2: CONSOLE B", () => manager.SimulateSecondAgentConsole(false), .51f, 1f);

            missionLegend = CreateText("LegendFooter", HackerPanel.transform, 13f, TextAlignmentOptions.BottomLeft,
                new Vector2(.31f, .02f), new Vector2(.64f, .09f), Vector2.zero, Vector2.zero);
            // Built last so it draws over the map.
            BuildPuzzlePanel(HackerPanel.transform);
        }

        // BP-11: the Hacker's sequence lock. It only displays the manager's puzzle state and forwards input.
        private void BuildPuzzlePanel(Transform parent)
        {
            puzzlePanel = CreatePanel("SequenceLock", parent, VisualTheme.PanelRaised,
                new Vector2(.08f, .43f), new Vector2(.57f, .83f), Vector2.zero, Vector2.zero);
            AddAccentBar(puzzlePanel.transform, VisualTheme.Amber);
            puzzleHeading = CreateText("PuzzleHeading", puzzlePanel.transform, 22f, TextAlignmentOptions.Center,
                new Vector2(.03f, .82f), new Vector2(.97f, .97f), Vector2.zero, Vector2.zero);
            puzzleHeading.color = VisualTheme.Amber;
            puzzleHeading.characterSpacing = 6f;
            TextMeshProUGUI help = CreateText("PuzzleHelp", puzzlePanel.transform, 15f, TextAlignmentOptions.Center,
                new Vector2(.03f, .72f), new Vector2(.97f, .82f), Vector2.zero, Vector2.zero);
            help.text = "ENTER THE CODE FROM LEFT TO RIGHT // CLICK OR PRESS 1-4";
            help.color = VisualTheme.TextMuted;
            puzzleCode = CreateText("PuzzleCode", puzzlePanel.transform, 30f, TextAlignmentOptions.Center,
                new Vector2(.03f, .50f), new Vector2(.97f, .71f), Vector2.zero, Vector2.zero);
            puzzleCode.fontStyle = FontStyles.Bold;
            puzzleState = CreateText("PuzzleState", puzzlePanel.transform, 17f, TextAlignmentOptions.Center,
                new Vector2(.03f, .38f), new Vector2(.97f, .49f), Vector2.zero, Vector2.zero);
            for (int index = 0; index < HackingPuzzleState.SymbolCount; index++)
            {
                PuzzleSymbol symbol = (PuzzleSymbol)index;
                float x = .03f + index * .2375f;
                CreateButton("Symbol" + symbol, puzzlePanel.transform, $"{index + 1}  {SymbolLabel(symbol)}",
                    () => { manager.SubmitPuzzleSymbol(symbol); Refresh(); },
                    new Vector2(x, .17f), new Vector2(x + .2275f, .36f));
            }
            CreateButton("AbortSequence", puzzlePanel.transform, "ABORT // KEEP THE REQUEST QUEUED",
                () => { manager.CancelHackPuzzle(); Refresh(); }, new Vector2(.25f, .03f), new Vector2(.75f, .14f));
            puzzlePanel.SetActive(false);
        }

        private static string SymbolLabel(PuzzleSymbol symbol) => symbol.ToString().ToUpperInvariant();

        private void RefreshPuzzle()
        {
            HackingPuzzleState puzzle = manager.Puzzle;
            if (puzzlePanel.activeSelf != puzzle.Active) puzzlePanel.SetActive(puzzle.Active);
            if (!puzzle.Active) return;
            PrototypeComputer computer = manager.Computers.Find(item => item.Id == puzzle.TargetId);
            puzzleHeading.text = "SEQUENCE LOCK // " + (computer != null ? computer.DisplayName.ToUpperInvariant() : puzzle.TargetId);
            System.Text.StringBuilder code = new();
            for (int index = 0; index < puzzle.Code.Count; index++)
            {
                Color color = index < puzzle.Step ? VisualTheme.Success : index == puzzle.Step ? VisualTheme.Amber : VisualTheme.TextMuted;
                if (index > 0) code.Append("   >   ");
                code.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color)).Append('>')
                    .Append(SymbolLabel(puzzle.Code[index])).Append("</color>");
            }
            puzzleCode.text = code.ToString();
            puzzleState.text = $"STEP {puzzle.Step + 1}/{HackingPuzzleState.Length}   //   MISTAKES {puzzle.Mistakes}/{HackingPuzzleState.MaxMistakes}   //   {puzzle.Remaining:0.0}s";
            puzzleState.color = puzzle.Mistakes > 0 || puzzle.Remaining < 3f ? VisualTheme.Danger : VisualTheme.TextMain;
        }

        // Campaign victory: shown only after the last configured mission ends in a successful extraction.
        private void BuildVictoryPanel(Transform parent)
        {
            victoryPanel = CreatePanel("VictoryPanel", parent, new Color(.02f, .03f, .04f, .95f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            GameObject card = CreatePanel("VictoryCard", victoryPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .98f),
                new Vector2(.24f, .18f), new Vector2(.76f, .82f), Vector2.zero, Vector2.zero);
            AddAccentBar(card.transform, VisualTheme.Success);
            VisualTheme.AddBorder(card.transform, VisualTheme.Success);
            TextMeshProUGUI heading = CreateText("VictoryHeading", card.transform, 48f, TextAlignmentOptions.Center,
                new Vector2(0f, .80f), new Vector2(1f, .96f), Vector2.zero, Vector2.zero);
            heading.text = "PROTOCOL COMPLETE";
            heading.color = VisualTheme.Success;
            heading.characterSpacing = 8f;
            CreateText("VictorySummary", card.transform, 20f, TextAlignmentOptions.Center,
                new Vector2(.05f, .70f), new Vector2(.95f, .79f), Vector2.zero, Vector2.zero).text =
                "Every campaign objective is secured and the team is out of the facility.";
            victoryStats = CreateText("VictoryStats", card.transform, 20f, TextAlignmentOptions.Center,
                new Vector2(.05f, .30f), new Vector2(.95f, .68f), Vector2.zero, Vector2.zero);
            victoryStats.color = VisualTheme.TextMain;
            victoryStats.lineSpacing = 18f;
            victoryReplay = CreateButton("VictoryReplay", card.transform, "REPLAY CAMPAIGN",
                () => manager.ReplayCampaign(), new Vector2(.06f, .12f), new Vector2(.48f, .25f));
            CreateButton("VictoryMenu", card.transform, "RETURN TO MAIN MENU", ReturnToMainMenu,
                new Vector2(.52f, .12f), new Vector2(.94f, .25f));
            victoryPanel.SetActive(false);
        }

        private void RefreshVictory()
        {
            bool victory = manager.EscapeComplete && manager.CampaignComplete && !manager.MissionFailed;
            if (victoryPanel.activeSelf != victory) victoryPanel.SetActive(victory);
            if (!victory) return;
            int seconds = Mathf.RoundToInt(manager.MissionSeconds);
            victoryStats.text = $"CAMPAIGN MISSIONS   {manager.CampaignMissionCount}/{manager.CampaignMissionCount}\n"
                + $"MISSION TIME   {seconds / 60:00}:{seconds % 60:00}\n"
                + $"TERMINALS HACKED   {manager.CompletedPcs}/{manager.RequiredPcs}\n"
                + $"REAGENTS DELIVERED   {manager.CompletedChemicals}/{manager.RequiredChemicals}\n"
                + $"CONTAINERS BROKEN   {manager.ChemicalBreakageCount}";
            MultiplayerSessionController online = MultiplayerSessionController.Instance;
            bool inSession = online != null && online.HasSession;
            victoryReplay.Button.interactable = !inSession || online.CanReturnToLobby;
            victoryReplay.Label.text = !inSession ? "REPLAY CAMPAIGN"
                : online.IsHost ? "REPLAY CAMPAIGN (SQUAD TO LOBBY)" : "WAITING FOR THE HOST TO REPLAY";
        }

        private void BuildLegend()
        {
            GameObject legend = CreatePanel("Legend", HackerPanel.transform, VisualTheme.WithAlpha(VisualTheme.Panel, .95f),
                new Vector2(.014f, .10f), new Vector2(.30f, .358f), Vector2.zero, Vector2.zero);
            TextView(legend.transform, "LegendHeading", "LEGEND // LIVE SYMBOLS", VisualTheme.Cyan, 13f,
                new Vector2(10f, -26f), new Vector2(-10f, -6f), TextAlignmentOptions.TopLeft, 18f);
            string[] labels =
            {
                "AGENT // friendly", "GUARD // patrol", "GUARD // suspicious or search", "GUARD // pursuit",
                "TERMINAL // waiting", "TERMINAL // queued or processing", "TERMINAL // hacked",
                "CHEMISTRY // container", "CAMERA // door", "DELIVERY PAD // EXIT AIRLOCK"
            };
            Color[] colors =
            {
                VisualTheme.Cyan, VisualTheme.Amber, VisualTheme.Chemistry, VisualTheme.Danger,
                VisualTheme.TextMuted, VisualTheme.Amber, VisualTheme.Success,
                VisualTheme.Chemistry, Color.Lerp(VisualTheme.Cyan, Color.white, .5f), VisualTheme.Success
            };
            bool[] diamonds = { false, true, true, true, false, false, false, true, false, false };
            for (int index = 0; index < labels.Length; index++)
            {
                float y = Mathf.Lerp(.84f, .05f, index / (float)(labels.Length - 1));
                LegendRow(legend.transform, labels[index], colors[index], y, diamonds[index]);
            }
        }

        private void LegendRow(Transform parent, string label, Color color, float anchorY, bool diamond)
        {
            GameObject swatch = new("Swatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            swatch.transform.SetParent(parent, false);
            RectTransform rect = swatch.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, anchorY);
            rect.sizeDelta = new Vector2(10f, 10f);
            rect.anchoredPosition = new Vector2(18f, 0f);
            rect.localRotation = Quaternion.Euler(0f, 0f, diamond ? 45f : 0f);
            Image image = swatch.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            TextMeshProUGUI text = CreateText("Label", parent, 12f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, anchorY), new Vector2(1f, anchorY), new Vector2(30f, -8f), new Vector2(-6f, 8f));
            text.text = label;
            text.color = VisualTheme.TextMuted;
        }

        private void Section(Transform parent, string title)
        {
            TextMeshProUGUI text = CreateLayoutText(title, parent, 13f, 22f);
            text.text = title;
            text.color = VisualTheme.Cyan;
            text.characterSpacing = 6f;
        }

        private void Refresh()
        {
            RefreshFailure();
            RefreshVictory();
            RefreshCountdown();
            bool offline = manager.OfflineLocalTools;
            foreach (GameObject control in offlineOnlyControls) control.SetActive(offline);
            FieldPanel.SetActive(!manager.HackerView);
            HackerPanel.SetActive(manager.HackerView);
            simulationRow.SetActive(manager.Plan.RequiresTwoAgents && MultiplayerSessionController.Instance?.HasSession != true);
            roleText.text = LocalRoleRules.RoleLabel(manager.HackerView) + (offline ? " // OFFLINE DUAL ROLE" : " // ONLINE SQUAD");
            roleText.color = manager.HackerView ? VisualTheme.Cyan : VisualTheme.Success;
            if (manager.HackerView) RefreshHacker(); else RefreshField();
        }

        private void RefreshField()
        {
            string interactKey = GameplayInput.Label(GameplayControl.Interact);
            string security = manager.RedAlert ? "RED ALERT" : manager.Alert >= 65 ? "ACTIVE SEARCH" : manager.Alert >= 30 ? "SUSPICIOUS" : "QUIET";
            securityText.text = security + "\n" + manager.CurrentArea;
            securityText.color = VisualTheme.StatusColor(security);
            objectiveText.text =
                $"TERMINAL HACKS   {manager.CompletedPcs}/{manager.RequiredPcs}\n" +
                $"SYNTHESIS        {manager.CompletedChemicals}/{manager.RequiredChemicals}\n" +
                $"EXTRACTION       {(manager.EscapeComplete ? "COMPLETE" : manager.MissionFailed ? "FAILED" : manager.EscapeActive ? $"{manager.EscapeRemainingSeconds:0}s LEFT" : "LOCKED")}";
            objectiveText.color = VisualTheme.TextMain;

            string cargo = manager.CarryingChemical
                ? $"FRAGILE CARGO // WALK. Sprint or {GameplayInput.Label(GameplayControl.DropContainer)} destroys it."
                : SequenceText() is string sequence && sequence.Length > 0 ? sequence
                : manager.EscapeActive && !manager.EscapeComplete ? manager.MissionComplete
                    ? "ESCAPE ACTIVE // GET TO DISPATCH AND WALK THROUGH THE EXIT AIRLOCK"
                    : "RED ALERT // FINISH THE OBJECTIVES BEFORE THE COUNTDOWN ENDS"
                : string.Empty;
            cargoText.text = cargo;
            cargoText.color = manager.CarryingChemical ? VisualTheme.Amber : VisualTheme.Danger;

            fieldStatus.text = manager.FieldMessage;
            // With captions on, the same message is already shown by the caption line.
            settingsOverlay ??= UnityEngine.Object.FindAnyObjectByType<Phase5SettingsOverlay>();
            fieldStatus.enabled = settingsOverlay == null || !settingsOverlay.SubtitlesEnabled;
            nextStepText.text = NextStepText(interactKey);
            flashlightStatus.text = flashlight != null && flashlight.IsOn ? "LIGHT ON" : "LIGHT OFF";
            flashlightStatus.color = flashlight != null && flashlight.IsOn ? VisualTheme.Amber : VisualTheme.TextMuted;
            prompt.text = interaction != null ? interaction.CurrentPrompt : string.Empty;
            prompt.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(prompt.text));
            prompt.color = PromptColor();
            string toolHint = manager.OfflineLocalTools ? "TAB HACKER TOOLS" : "F8 SESSION";
            hintText.text = $"F1 BRIEFING   //   {toolHint}   //   F10 SETTINGS   //   {VisualTheme.BuildStamp}";

            briefing.text = manager.Plan.RequiresTwoAgents
                ? $"FULL MISSION // ONE HACKER, TWO OR THREE FIELD AGENTS\n\n1. Request terminal hacks at the three terminals with {interactKey}. The Hacker starts each one by solving a 3-symbol sequence lock.\n\n2. Request synthesis at Analysis and Bioprocess. The Hacker authorizes and reads the recipe.\n\n3. Enter reagents: {GameplayInput.Label(GameplayControl.Alpha)} Alpha / {GameplayInput.Label(GameplayControl.Beta)} Beta / {GameplayInput.Label(GameplayControl.Gamma)} Gamma. A wrong input resets the sequence.\n\n4. Carry containers to Dispatch. WALK. Sprint, impacts and {GameplayInput.Label(GameplayControl.DropContainer)} break them.\n\n5. Two distinct Agents activate the containment consoles, then synthesize the special reagent.\n\n6. Finish every objective. Red Alert gives 120 seconds: every Agent walks through the Dispatch exit airlock.\n\nMOVE  {GameplayInput.Label(GameplayControl.Forward)} {GameplayInput.Label(GameplayControl.Left)} {GameplayInput.Label(GameplayControl.Backward)} {GameplayInput.Label(GameplayControl.Right)}   //   SPRINT {GameplayInput.Label(GameplayControl.Sprint)}   //   CROUCH {GameplayInput.Label(GameplayControl.Crouch)}\nINTERACT {interactKey}   //   LIGHT {GameplayInput.Label(GameplayControl.Flashlight)}   //   SETTINGS F10\nTAB offline Hacker tools   //   F8 session   //   F1 close briefing"
                : $"SHORT MISSION // ONE PLAYER, BOTH ROLES\n\n1. Visit Intake and Archive. Press {interactKey} at each terminal to request the hack.\n\n2. Press TAB for the Hacker tools, press START on the queued terminal and enter the 3-symbol code (keys 1-4) before it times out.\n\n3. At Analysis, request synthesis with {interactKey}. Open the Hacker view, authorize it and read the recipe.\n\n4. Back as the Field Agent, enter the reagents: {GameplayInput.Label(GameplayControl.Alpha)} Alpha / {GameplayInput.Label(GameplayControl.Beta)} Beta / {GameplayInput.Label(GameplayControl.Gamma)} Gamma.\n\n5. Pick up the container with {interactKey}. Walk it to Dispatch. Sprint and impacts break it. Deliver with {interactKey}.\n\n6. Finish both hacks and the delivery. Red Alert gives 120 seconds: walk through the open exit airlock in Dispatch.\n\nBioprocess, the containment reagent and the two-Agent switch need the full mission.\n\nMOVE  {GameplayInput.Label(GameplayControl.Forward)} {GameplayInput.Label(GameplayControl.Left)} {GameplayInput.Label(GameplayControl.Backward)} {GameplayInput.Label(GameplayControl.Right)}   //   SPRINT {GameplayInput.Label(GameplayControl.Sprint)}   //   CROUCH {GameplayInput.Label(GameplayControl.Crouch)}\nINTERACT {interactKey}   //   LIGHT {GameplayInput.Label(GameplayControl.Flashlight)}   //   SETTINGS F10\nTAB Field Agent / Hacker   //   F9 restart short mission   //   F1 close briefing";
        }

        // Names the exact next control so the mission never stalls on a hidden step.
        private string NextStepText(string interactKey)
        {
            if (manager.EscapeComplete) return "MISSION COMPLETE // OPERATION CLOSED";
            if (manager.CarryingChemical) return "NEXT: WALK TO DISPATCH AND PRESS " + interactKey + " TO DELIVER";
            PrototypeChemicalStation awaiting = null, ready = null, pending = null, available = null, locked = null;
            foreach (PrototypeChemicalStation station in manager.Stations)
            {
                if (!manager.IsRequiredChemical(station.Id) || station.Completed) continue;
                switch (manager.GetContainerPhase(station))
                {
                    case ContainerPhase.AwaitingReagents: awaiting ??= station; break;
                    case ContainerPhase.ReadyToCarry: ready ??= station; break;
                    case ContainerPhase.AwaitingAuthorization: pending ??= station; break;
                    case ContainerPhase.Available: available ??= station; break;
                    case ContainerPhase.Locked: locked ??= station; break;
                }
            }
            if (awaiting != null) return "NEXT: ENTER THE REAGENTS AT " + awaiting.DisplayName + " // " + ReagentLabels();
            if (ready != null) return "NEXT: [" + interactKey + "] PICK UP THE CONTAINER AT " + ready.DisplayName;
            if (pending != null) return "NEXT: TAB > HACKER VIEW > AUTHORIZE " + pending.DisplayName;
            if (available != null) return "NEXT: [" + interactKey + "] REQUEST SYNTHESIS AT " + available.DisplayName;
            if (locked != null) return "NEXT: TWO-AGENT SWITCH UNLOCKS " + locked.DisplayName;
            PrototypeComputer requested = null, open = null;
            foreach (PrototypeComputer computer in manager.Computers)
            {
                if (!manager.IsRequiredComputer(computer.Id) || computer.Completed) continue;
                switch (manager.GetTerminalPhase(computer))
                {
                    case TerminalPhase.Requested: requested ??= computer; break;
                    case TerminalPhase.Available: open ??= computer; break;
                }
            }
            if (requested != null) return manager.OfflineLocalTools
                ? "NEXT: TAB > HACKER VIEW > START " + requested.DisplayName + " AND SOLVE THE LOCK"
                : "NEXT: THE HACKER STARTS " + requested.DisplayName;
            if (open != null) return "NEXT: [" + interactKey + "] REQUEST THE HACK AT " + open.DisplayName;
            if (manager.MissionComplete) return "NEXT: WALK THROUGH THE EXIT AIRLOCK IN DISPATCH";
            return string.Empty;
        }

        // Offline training shows the sequence while the container waits for reagents.
        private string SequenceText()
        {
            if (!manager.OfflineLocalTools) return string.Empty;
            foreach (PrototypeChemicalStation station in manager.Stations)
            {
                if (!manager.IsRequiredChemical(station.Id) || !station.AwaitingInput) continue;
                IReadOnlyList<ChemicalReagent> recipe = manager.GetRecipeForTraining(station);
                if (recipe.Count == 0) continue;
                string order = string.Empty;
                foreach (ChemicalReagent reagent in recipe)
                    order += (order.Length == 0 ? string.Empty : "  ") + ReagentLabel(reagent);
                return "SEQUENCE // " + order + " // " + station.DisplayName;
            }
            return string.Empty;
        }

        private static string ReagentLabels() => ReagentLabel(ChemicalReagent.Alpha) + " "
            + ReagentLabel(ChemicalReagent.Beta) + " " + ReagentLabel(ChemicalReagent.Gamma);

        private static string ReagentLabel(ChemicalReagent reagent) => GameplayInput.Label(reagent switch
        {
            ChemicalReagent.Alpha => GameplayControl.Alpha,
            ChemicalReagent.Beta => GameplayControl.Beta,
            _ => GameplayControl.Gamma
        });

        private Color PromptColor()        {
            PrototypeInteractable target = interaction != null ? interaction.CurrentTarget : null;
            if (target == null) return VisualTheme.TextMuted;
            switch (target)
            {
                case PrototypeComputer computer:
                    return manager.GetTerminalPhase(computer) switch
                    {
                        TerminalPhase.Complete => VisualTheme.Success,
                        TerminalPhase.Processing => VisualTheme.Cyan,
                        TerminalPhase.Requested => VisualTheme.Amber,
                        TerminalPhase.NotRequired => VisualTheme.TextMuted,
                        _ => VisualTheme.TextMain
                    };
                case PrototypeChemicalStation station:
                    if (station.Completed) return VisualTheme.Success;
                    if (station.ReadyToCarry || station.Unlocked) return VisualTheme.Amber;
                    return VisualTheme.Chemistry;
                case PrototypeDoor:
                    return VisualTheme.Amber;
                case PrototypeExtraction:
                    return manager.CarryingChemical || manager.MissionComplete ? VisualTheme.Success : VisualTheme.TextMuted;
                case PrototypeExitDoor exit:
                    return exit.IsOpen ? VisualTheme.Success : VisualTheme.Danger;
                default:
                    return VisualTheme.Cyan;
            }
        }

        private void RefreshHacker()
        {
            missionLegend.text = $"{(manager.Plan.RequiresTwoAgents ? "FULL MISSION // two distinct Agents synchronize biometrics." : "SHORT MISSION // Bioprocess and containment inactive.")}";
            hackerHeader.text = manager.EscapeComplete ? "BLIND PROTOCOL // OPERATION COMPLETE"
                : manager.EscapeActive ? "BLIND PROTOCOL // EXTRACTION IN PROGRESS"
                : "BLIND PROTOCOL // HACKER WORKSTATION";
            hackerHeader.color = manager.RedAlert ? VisualTheme.Danger : VisualTheme.Cyan;
            hackerStatus.text = manager.RedAlert ? "RED ALERT" : $"ALERT {manager.Alert:0}%";
            hackerStatus.color = manager.RedAlert ? VisualTheme.Danger : manager.Alert >= 30 ? VisualTheme.Amber : VisualTheme.Success;
            string escapeState = manager.EscapeComplete ? "COMPLETE"
                : manager.MissionFailed ? "FAILED"
                : manager.EscapeActive ? $"{manager.EscapeRemainingSeconds:0}s LEFT"
                : "LOCKED";
            objectiveStatus.text = $"PCs {manager.CompletedPcs}/{manager.RequiredPcs}   |   CHEM {manager.CompletedChemicals}/{manager.RequiredChemicals}   |   SWITCH {manager.SwitchStatus}   |   BREAKS {manager.ChemicalBreakageCount}/3   |   ESCAPE {escapeState}";
            objectiveStatus.color = manager.EscapeComplete ? VisualTheme.Success : manager.RedAlert ? VisualTheme.Danger : VisualTheme.TextMain;
            guardStatus.text = BuildGuardStatus();
            guardStatus.color = VisualTheme.TextMuted;

            foreach ((PrototypeDoor door, ButtonBinding binding) in doorButtons)
            {
                float wait = manager.GetDoorControlWait(door);
                binding.Label.text = $"{door.DisplayName}: {(door.IsOpen ? "OPEN" : "CLOSED")}" + (wait > 0f ? $" [{wait:0.0}s]" : string.Empty);
                binding.Button.interactable = wait <= 0 && !manager.EscapeComplete;
            }

            foreach ((PrototypeComputer computer, ButtonBinding binding) in computerButtons)
            {
                TerminalPhase phase = manager.GetTerminalPhase(computer);
                bool solving = manager.PuzzleComputerId == computer.Id;
                // One sequence lock at a time: other requests wait in the queue.
                binding.Button.interactable = phase == TerminalPhase.Processing
                    || (phase == TerminalPhase.Requested && !manager.Puzzle.Active);
                binding.Label.text = phase switch
                {
                    TerminalPhase.NotRequired => computer.DisplayName + " // NOT REQUIRED",
                    TerminalPhase.Complete => computer.DisplayName + " // HACKED",
                    TerminalPhase.Processing => $"CANCEL {computer.DisplayName} // {manager.ActiveHackProgress * 100f:0}% RISK {manager.ActiveHackRisk:0}",
                    TerminalPhase.Requested => solving ? $"SOLVING LOCK // {computer.DisplayName}"
                        : $"START {computer.DisplayName} // QUEUED {manager.GetQueuePosition(computer.Id)}",
                    _ => computer.DisplayName + " // WAITING FOR FIELD AGENT"
                };
                binding.Label.color = phase switch
                {
                    TerminalPhase.Complete => VisualTheme.Success,
                    TerminalPhase.Processing => VisualTheme.Cyan,
                    TerminalPhase.Requested => VisualTheme.Amber,
                    _ => VisualTheme.TextMuted
                };
                priorityButtons[computer].Button.interactable = phase == TerminalPhase.Requested && !solving;
            }

            foreach ((PrototypeChemicalStation station, ButtonBinding binding) in chemicalButtons)
            {
                binding.Button.interactable = station.WaitingForHacker;
                binding.Label.text = !manager.IsRequiredChemical(station.Id) ? station.DisplayName + " // NOT REQUIRED"
                    : station.WaitingForHacker ? "AUTHORIZE " + station.DisplayName
                    : station.AwaitingInput ? station.DisplayName + " // AGENT ENTERING REAGENTS"
                    : station.ReadyToCarry ? station.DisplayName + " // READY TO CARRY"
                    : station.InTransit ? station.DisplayName + " // IN TRANSIT"
                    : station.Completed ? station.DisplayName + " // DELIVERED"
                    : station.DisplayName + (station.Unlocked ? " // REQUEST SYNTHESIS AS AGENT" : " // LOCKED");
                binding.Label.color = station.Completed ? VisualTheme.Success
                    : station.WaitingForHacker ? VisualTheme.Amber
                    : VisualTheme.TextMuted;
            }

            RefreshCamera();
            RefreshMapLabels();
            mapGraphic.SetVerticesDirty();
            RefreshPuzzle();
        }

        // BP-07: labels are real UI objects placed from the same map rect as the geometry.
        private void BuildMapLabels()
        {
            mapLabels.Clear();
            if (mapSurface == null) return;
            foreach (LaboratoryRoomDefinition room in manager.Layout.Rooms)
            {
                GameObject plate = new(room.Name + " label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                plate.transform.SetParent(mapSurface, false);
                Image image = plate.GetComponent<Image>();
                image.color = VisualTheme.WithAlpha(VisualTheme.Background, .8f);
                image.raycastTarget = false;
                TextMeshProUGUI text = CreateText("Name", plate.transform, 14f, TextAlignmentOptions.Center,
                    Vector2.zero, Vector2.one, new Vector2(4f, 0f), new Vector2(-4f, 0f));
                text.text = room.Name;
                text.color = Color.Lerp(room.Accent, Color.white, .6f);
                text.characterSpacing = 2f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                plate.transform.SetAsLastSibling();
                mapLabels.Add(new MapLabel { Room = room, Rect = plate.GetComponent<RectTransform>(), Text = text });
            }
            RefreshMapLabels();
        }

        private void RefreshMapLabels()
        {
            if (mapSurface == null || mapLabels.Count == 0 || mapGraphic == null) return;
            Rect map = mapGraphic.MapRect;
            float worldWidth = manager.Layout.Maximum.x - manager.Layout.Minimum.x;
            float worldHeight = manager.Layout.Maximum.y - manager.Layout.Minimum.y;
            if (worldWidth <= .01f || worldHeight <= .01f) return;
            foreach (MapLabel entry in mapLabels)
            {
                Vector2 normalized = MapProjection.Normalize(entry.Room.Center + Vector3.forward * 7f,
                    manager.Layout.Minimum, manager.Layout.Maximum);
                Rect rect = MapProjection.LabelRect(map, normalized, 23.5f, worldWidth, 18f, 58f, 190f);
                entry.Rect.anchorMin = entry.Rect.anchorMax = new Vector2(.5f, .5f);
                entry.Rect.pivot = new Vector2(.5f, .5f);
                entry.Rect.sizeDelta = rect.size;
                Vector2 half = rect.size * .5f;
                entry.Rect.anchoredPosition = new Vector2(
                    Mathf.Clamp(rect.center.x, map.xMin + half.x, map.xMax - half.x),
                    Mathf.Clamp(rect.center.y, map.yMin + half.y, map.yMax - half.y));
                entry.Text.fontSize = Mathf.Clamp(rect.width / 10f, 11f, 15f);
            }
        }

        private void RefreshCamera()
        {
            PrototypeCamera camera = manager.Cameras[selectedCamera];
            CameraAvailability availability = manager.GetCameraAvailability(selectedCamera);
            cameraImage.texture = availability.Operational ? camera.Feed : null;
            cameraImage.color = availability.Operational ? Color.white : VisualTheme.WithAlpha(VisualTheme.Danger, .25f);
            cameraStatus.text = availability.Operational ? camera.Id + "\nONLINE" : $"{camera.Id}\nOFFLINE\n{availability.RemainingSeconds:0.0}s";
            cameraStatus.color = availability.Operational ? VisualTheme.Success : VisualTheme.Danger;
        }

        private string BuildGuardStatus()
        {
            System.Text.StringBuilder builder = new("GUARD ROSTER");
            foreach (PrototypeGuard guard in manager.Guards)
                builder.Append('\n').Append(guard.DisplayName).Append(" [").Append(guard.Role).Append("] ").Append(guard.State);
            return builder.ToString();
        }

        private void HandleComputer(PrototypeComputer computer)
        {
            if (manager.ActiveHack == computer) manager.CancelActiveHack(true);
            else manager.BeginHackPuzzle(computer);
            Refresh();
        }

        private TMPro.TMP_FontAsset CreateRuntimeFont()
        {
            return TMPro.TMP_Settings.defaultFontAsset;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            GameObject eventSystem = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Object.DontDestroyOnLoad(eventSystem);
        }

        private GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool border = true)
        {
            GameObject panel = new(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(parent, false);
            SetRect(panel.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.Image image = panel.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = color.a > .9f;
            if (border) VisualTheme.AddBorder(panel.transform, VisualTheme.WithAlpha(VisualTheme.Line, .85f));
            return panel;
        }

        private static void AddAccentBar(Transform parent, Color color)
        {
            GameObject bar = new("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bar.transform.SetParent(parent, false);
            RectTransform rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(3f, 0f);
            rect.anchoredPosition = new Vector2(1.5f, 0f);
            Image image = bar.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        // A short caption pinned to the top edge of its parent. offsetMin.y is the top gap.
        private TMPro.TextMeshProUGUI TextView(Transform parent, string name, string value, Color color, float size,
            Vector2 offsetMin, Vector2 offsetMax, TextAlignmentOptions alignment, float height)
        {
            TMPro.TextMeshProUGUI text = CreateText(name, parent, size, alignment, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform rect = text.rectTransform;
            float left = offsetMin.x;
            float right = -offsetMax.x;
            float top = -offsetMax.y;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            text.text = value;
            text.color = color;
            text.characterSpacing = 4f;
            return text;
        }

        private TMPro.TextMeshProUGUI CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject textObject = new(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            SetRect(textObject.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            TMPro.TextMeshProUGUI text = textObject.GetComponent<TMPro.TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = VisualTheme.TextMain;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private TMPro.TextMeshProUGUI CreateLayoutText(string name, Transform parent, float size, float height)
        {
            TMPro.TextMeshProUGUI text = CreateText(name, parent, size, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            LayoutElement element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return text;
        }

        private ButtonBinding CreateLayoutButton(string name, Transform parent, UnityEngine.Events.UnityAction action, float height)
        {
            ButtonBinding binding = CreateButton(name, parent, name, action, Vector2.zero, Vector2.one);
            LayoutElement element = binding.Button.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return binding;
        }

        private GameObject CreateLayoutRow(string name, Transform parent, float height)
        {
            GameObject row = new(name, typeof(RectTransform), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            LayoutElement element = row.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return row;
        }

        private ButtonBinding CreateStretchButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction action, float xMin, float xMax) =>
            CreateButton(name, parent, label, action, new Vector2(xMin, 0f), new Vector2(xMax, 1f));

        private ButtonBinding CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction action, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject buttonObject = new(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            buttonObject.transform.SetParent(parent, false);
            SetRect(buttonObject.GetComponent<RectTransform>(), anchorMin, anchorMax, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            UnityEngine.UI.Image image = buttonObject.GetComponent<UnityEngine.UI.Image>();
            UnityEngine.UI.Button button = buttonObject.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            VisualTheme.StyleButton(button, image);
            button.onClick.AddListener(action);
            TMPro.TextMeshProUGUI text = CreateText("Label", buttonObject.transform, 15f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            text.text = label;
            return new ButtonBinding { Button = button, Label = text };
        }

        private static UnityEngine.UI.RawImage CreateRawImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject imageObject = new(name, typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            imageObject.transform.SetParent(parent, false);
            SetRect(imageObject.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            UnityEngine.UI.RawImage image = imageObject.GetComponent<UnityEngine.UI.RawImage>();
            image.color = Color.white;
            image.raycastTarget = false;
            return image;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HackerMapGraphic : UnityEngine.UI.MaskableGraphic
    {
        private PrototypeGameManager manager;
        public bool HighContrast { get; set; }

        public void Initialize(PrototypeGameManager gameManager)
        {
            manager = gameManager;
            color = Color.white;
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            if (manager == null || manager.Layout == null) return;
            Rect available = rectTransform.rect;
            AddQuad(vertexHelper, available.center, new Vector2(available.width, available.height), VisualTheme.Hex(0x0A161C));
            Rect rect = MapRect;
            if (rect.width <= 1f || rect.height <= 1f) return;
            float mapWidth = Mathf.Max(1f, manager.Layout.Maximum.x - manager.Layout.Minimum.x);
            float mapHeight = Mathf.Max(1f, manager.Layout.Maximum.y - manager.Layout.Minimum.y);
            foreach (LaboratoryRoomDefinition room in manager.Layout.Rooms)
            {
                AddQuad(vertexHelper, ToMap(rect, room.Center),
                    new Vector2(rect.width * 23.5f / mapWidth, rect.height * 21.5f / mapHeight),
                    VisualTheme.WithAlpha(room.Accent, .16f));
                AddQuad(vertexHelper, ToMap(rect, room.Center),
                    new Vector2(rect.width * 23.5f / mapWidth, 1f), VisualTheme.WithAlpha(room.Accent, .5f));
            }
            for (int index = 1; index < 8; index++)
            {
                float t = index / 8f;
                AddLine(vertexHelper, new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, t), rect.yMin), new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, t), rect.yMax), 1f, VisualTheme.WithAlpha(VisualTheme.Line, .35f));
                AddLine(vertexHelper, new Vector2(rect.xMin, Mathf.Lerp(rect.yMin, rect.yMax, t)), new Vector2(rect.xMax, Mathf.Lerp(rect.yMin, rect.yMax, t)), 1f, VisualTheme.WithAlpha(VisualTheme.Line, .35f));
            }
            foreach (LaboratoryBlockDefinition block in manager.Layout.Blocks)
            {
                if (!block.DrawOnMap) continue;
                AddQuad(vertexHelper, ToMap(rect, block.Position), new Vector2(
                    Mathf.Max(2f, rect.width * block.Size.x / mapWidth),
                    Mathf.Max(2f, rect.height * block.Size.z / mapHeight)),
                    HighContrast ? Color.white : VisualTheme.Hex(0x3C4C53));
            }
            AddLine(vertexHelper, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), 2f, VisualTheme.Cyan);
            AddLine(vertexHelper, new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax, rect.yMax), 2f, VisualTheme.Cyan);
            AddLine(vertexHelper, new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), 2f, VisualTheme.Cyan);
            AddLine(vertexHelper, new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMin, rect.yMin), 2f, VisualTheme.Cyan);

            foreach (PrototypeGuard guard in manager.Guards)
            {
                for (int index = 0; index < guard.PatrolPath.Length; index++)
                    AddLine(vertexHelper, ToMap(rect, guard.PatrolPath[index]), ToMap(rect, guard.PatrolPath[(index + 1) % guard.PatrolPath.Length]), 1f, VisualTheme.WithAlpha(VisualTheme.TextMuted, .4f));
                Color guardColor = guard.State == GuardState.RedAlert || guard.State == GuardState.Chasing ? VisualTheme.Danger
                    : guard.State == GuardState.Searching ? VisualTheme.Chemistry
                    : guard.State == GuardState.Investigating || guard.State == GuardState.Suspicious ? VisualTheme.Amber
                    : VisualTheme.TextMuted;
                AddFacingMarker(vertexHelper, rect, guard.transform, guardColor, guard.State == GuardState.RedAlert ? 9f : 7f, true);
            }

            foreach (AgentController agent in manager.ActiveAgents) AddFacingMarker(vertexHelper, rect, agent.transform, VisualTheme.Cyan, 9f);
            foreach (PrototypeDoor door in manager.Doors)
            {
                Vector2 center = ToMap(rect, door.transform.position);
                AddQuad(vertexHelper, center, new Vector2(13f, 5f), door.IsOpen ? VisualTheme.Success : VisualTheme.Amber);
            }
            foreach (PrototypeComputer computer in manager.Computers)
            {
                if (!manager.IsRequiredComputer(computer.Id)) continue;
                Vector2 center = ToMap(rect, computer.transform.position);
                (Color color, float size) = manager.GetTerminalPhase(computer) switch
                {
                    TerminalPhase.Complete => (VisualTheme.Success, 11f),
                    TerminalPhase.Processing => (VisualTheme.Cyan, 14f),
                    TerminalPhase.Requested => (VisualTheme.Amber, 12f),
                    TerminalPhase.NotRequired => (VisualTheme.TextMuted, 8f),
                    _ => (VisualTheme.TextMuted, 8f)
                };
                AddQuad(vertexHelper, center, Vector2.one * size, color);
                if (manager.GetTerminalPhase(computer) == TerminalPhase.Complete) AddQuad(vertexHelper, center, Vector2.one * 5f, VisualTheme.Background);
            }
            foreach (PrototypeChemicalStation station in manager.Stations)
            {
                if (!manager.IsRequiredChemical(station.Id)) continue;
                Vector2 center = ToMap(rect, station.transform.position);
                AddQuad(vertexHelper, center, Vector2.one * 11f, station.Completed ? VisualTheme.Success : VisualTheme.Chemistry, 45f);
            }
            for (int index = 0; index < manager.Cameras.Count; index++)
                AddQuad(vertexHelper, ToMap(rect, manager.Cameras[index].transform.position), new Vector2(3f, 11f),
                    manager.GetCameraAvailability(index).Operational ? Color.Lerp(VisualTheme.Cyan, Color.white, .5f) : VisualTheme.TextMuted);
            Color extractionColor = manager.EscapeComplete ? VisualTheme.Success
                : manager.EscapeActive ? VisualTheme.Amber : VisualTheme.TextMuted;
            AddQuad(vertexHelper, ToMap(rect, manager.ExtractionPosition), new Vector2(15f, 4f), extractionColor);
            AddQuad(vertexHelper, ToMap(rect, manager.ExtractionPosition), new Vector2(4f, 15f), extractionColor);
            // The exit airlock: a framed square, red while locked and green once objectives are done.
            Vector2 exit = ToMap(rect, manager.ExitPosition);
            AddQuad(vertexHelper, exit, Vector2.one * 15f, manager.MissionComplete ? VisualTheme.Success : VisualTheme.Danger);
            AddQuad(vertexHelper, exit, Vector2.one * 9f, VisualTheme.Background);
        }

        private void AddFacingMarker(VertexHelper helper, Rect rect, Transform target, Color markerColor, float size, bool diamond = false)
        {
            Vector2 center = ToMap(rect, target.position);
            AddQuad(helper, center, Vector2.one * size, markerColor, diamond ? 45f : 0f);
            Vector3 facing = target.forward;
            AddLine(helper, center, center + new Vector2(facing.x, facing.z).normalized * 18f, 2f, markerColor);
        }

        // BP-07: the map rect is computed once and used by both the geometry and the room labels.
        public Rect MapRect => MapProjection.Fit(rectTransform.rect, manager.Layout.Maximum.x - manager.Layout.Minimum.x,
            manager.Layout.Maximum.y - manager.Layout.Minimum.y);

        private Vector2 ToMap(Rect rect, Vector3 world) => MapProjection.ToMap(rect,
            MapProjection.Normalize(world, manager.Layout.Minimum, manager.Layout.Maximum));

        private static void AddQuad(VertexHelper helper, Vector2 center, Vector2 size, Color color)
        {
            int start = helper.currentVertCount;
            Vector2 half = size * .5f;
            helper.AddVert(center + new Vector2(-half.x, -half.y), color, Vector2.zero);
            helper.AddVert(center + new Vector2(-half.x, half.y), color, Vector2.zero);
            helper.AddVert(center + new Vector2(half.x, half.y), color, Vector2.zero);
            helper.AddVert(center + new Vector2(half.x, -half.y), color, Vector2.zero);
            helper.AddTriangle(start, start + 1, start + 2);
            helper.AddTriangle(start, start + 2, start + 3);
        }

        private static void AddLine(VertexHelper helper, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 center = (from + to) * .5f;
            AddQuad(helper, center, new Vector2(Vector2.Distance(from, to), width), color, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private static void AddQuad(VertexHelper helper, Vector2 center, Vector2 size, Color color, float rotation)
        {
            int start = helper.currentVertCount;
            Quaternion quaternion = Quaternion.Euler(0f, 0f, rotation);
            Vector2 half = size * .5f;
            helper.AddVert(center + (Vector2)(quaternion * new Vector3(-half.x, -half.y)), color, Vector2.zero);
            helper.AddVert(center + (Vector2)(quaternion * new Vector3(-half.x, half.y)), color, Vector2.zero);
            helper.AddVert(center + (Vector2)(quaternion * new Vector3(half.x, half.y)), color, Vector2.zero);
            helper.AddVert(center + (Vector2)(quaternion * new Vector3(half.x, -half.y)), color, Vector2.zero);
            helper.AddTriangle(start, start + 1, start + 2);
            helper.AddTriangle(start, start + 2, start + 3);
        }
    }
    // Styles a screen once it is fully built. It changes colour only, never layout or handlers.
    public sealed class VisualThemeBinder : MonoBehaviour
    {
        private bool applied;
        private void OnEnable() => applied = false;
        private void LateUpdate()
        {
            if (applied) return;
            applied = true;
            VisualTheme.ApplyTo(gameObject);
        }
    }

    public static class VisualTheme
    {
        public const string BuildStamp = "BUILD 13 // 2026-12-10";

        public static readonly Color Background = Hex(0x071014);
        public static readonly Color Panel = Hex(0x101A20);
        public static readonly Color PanelRaised = Hex(0x18262D);
        public static readonly Color TextMain = Hex(0xE8EFF2);
        public static readonly Color TextMuted = Hex(0x91A1A8);
        public static readonly Color Cyan = Hex(0x67D9F0);
        public static readonly Color Success = Hex(0x73E39A);
        public static readonly Color Amber = Hex(0xF2B84B);
        public static readonly Color Danger = Hex(0xF04F45);
        public static readonly Color Chemistry = Hex(0xA88BF2);
        public static readonly Color Line = Hex(0x2C3E46);

        public const float LabelSize = 14f;
        public const float BodySize = 19f;
        public const float TitleSize = 26f;

        public static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f,
            1f);

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static Color StatusColor(string security)
        {
            if (security == "RED ALERT") return Danger;
            if (security == "ACTIVE SEARCH") return Amber;
            if (security == "SUSPICIOUS") return Amber;
            return Success;
        }

        // A flat panel with a hairline border drawn by four thin strips.
        public static GameObject CreatePanel(string name, Transform parent, Color fill, bool border = true)
        {
            GameObject panel = new(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            Image image = panel.GetComponent<Image>();
            image.color = fill;
            image.raycastTarget = fill.a > .9f;
            if (border)
            {
                AddBorder(panel.transform, WithAlpha(Line, .9f));
                AddBrackets(panel.transform, WithAlpha(Cyan, .55f));
            }
            return panel;
        }

        public static void AddBorder(Transform parent, Color color)
        {
            AddEdge(parent, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), 1f, color);
            AddEdge(parent, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), 1f, color);
            AddEdge(parent, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), 1f, color);
            AddEdge(parent, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), 1f, color);
        }

        // Corner brackets mark a panel as part of the tactical system.
        public static void AddBrackets(Transform parent, Color color)
        {
            Strip(parent, "BracketTopA", new Vector2(0f, 1f), new Vector2(22f, 3f), color);
            Strip(parent, "BracketTopB", new Vector2(0f, 1f), new Vector2(3f, 22f), color);
            Strip(parent, "BracketLowA", new Vector2(1f, 0f), new Vector2(22f, 3f), color);
            Strip(parent, "BracketLowB", new Vector2(1f, 0f), new Vector2(3f, 22f), color);
        }

        // A faint drafting grid and two signal rails behind the full-screen menus.
        public static void AddBackdropGrid(Transform backdrop)
        {
            Color line = WithAlpha(Cyan, .05f);
            for (int column = 1; column < 16; column++)
                Stretch(backdrop, new Vector2(column / 16f, 0f), new Vector2(column / 16f, 1f), new Vector2(1f, 0f), line);
            for (int row = 1; row < 9; row++)
                Stretch(backdrop, new Vector2(0f, row / 9f), new Vector2(1f, row / 9f), new Vector2(0f, 1f), line);
            Stretch(backdrop, new Vector2(.04f, .93f), new Vector2(.96f, .93f), new Vector2(0f, 2f), WithAlpha(Cyan, .45f));
            Stretch(backdrop, new Vector2(.04f, .07f), new Vector2(.96f, .07f), new Vector2(0f, 2f), WithAlpha(Cyan, .45f));
            Stretch(backdrop, new Vector2(.04f, .93f), new Vector2(.16f, .93f), new Vector2(0f, 8f), Cyan);
            Stretch(backdrop, new Vector2(.84f, .07f), new Vector2(.96f, .07f), new Vector2(0f, 8f), Cyan);
        }

        private static Image Decoration(Transform parent, string name, Color color)
        {
            GameObject piece = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            piece.transform.SetParent(parent, false);
            piece.GetComponent<LayoutElement>().ignoreLayout = true;
            Image image = piece.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Strip(Transform parent, string name, Vector2 corner, Vector2 size, Color color)
        {
            RectTransform rect = Decoration(parent, name, color).rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = size;
        }

        private static void Stretch(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            RectTransform rect = Decoration(parent, "Rail", color).rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private static void AddEdge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float thickness, Color color)
        {
            GameObject edge = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            edge.transform.SetParent(parent, false);
            edge.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = edge.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            bool horizontal = Mathf.Approximately(anchorMin.y, anchorMax.y);
            rect.sizeDelta = horizontal ? new Vector2(0f, thickness) : new Vector2(thickness, 0f);
            rect.anchoredPosition = Vector2.zero;
            Image image = edge.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            edge.transform.SetAsFirstSibling();
        }

        // BP-08: one look for every existing screen. Only near-neutral colours are replaced, so
        // intentional accent, warning and danger colours keep their meaning.
        public static void ApplyTo(GameObject root)
        {
            if (root == null) return;
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image == null || !IsNeutral(image.color)) continue;
                image.color = image.color.a >= .9f ? Panel : WithAlpha(PanelRaised, image.color.a);
            }
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button == null) continue;
                Image target = button.targetGraphic as Image;
                if (target == null) target = button.GetComponent<Image>();
                if (target != null) StyleButton(button, target);
            }
            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text == null || !IsNeutral(text.color)) continue;
                text.color = text.fontSize >= 22f ? Cyan : text.color.a < .9f ? TextMuted : TextMain;
            }
        }

        private static bool IsNeutral(Color color)
        {
            float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            float min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            return max - min <= .06f;
        }

        public static void StyleButton(Button button, Image image, bool primary = false)
        {
            if (button == null || image == null) return;
            // Flat buttons on every screen; hover and press brighten instead of fading out.
            image.sprite = null;
            image.color = primary ? WithAlpha(Cyan, .22f) : PanelRaised;
            if (button.transform.Find("Accent") == null)
            {
                RectTransform bar = Decoration(button.transform, "Accent", WithAlpha(Cyan, .85f)).rectTransform;
                bar.anchorMin = Vector2.zero;
                bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, .5f);
                bar.sizeDelta = new Vector2(4f, 0f);
                bar.anchoredPosition = Vector2.zero;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.5f, .5f, .5f, 1f);
            colors.highlightedColor = new Color(.8f, 1f, 1.05f, 1f);
            colors.selectedColor = new Color(.75f, .9f, .95f, 1f);
            colors.pressedColor = new Color(1f, 1.3f, 1.4f, 1f);
            colors.disabledColor = new Color(.5f, .5f, .5f, .4f);
            colors.colorMultiplier = 2f;
            colors.fadeDuration = .08f;
            button.colors = colors;
        }
    }
}
