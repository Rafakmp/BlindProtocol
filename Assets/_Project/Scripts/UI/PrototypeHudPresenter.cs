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
        private TMPro.TextMeshProUGUI flashlightStatus;
        private TMPro.TextMeshProUGUI prompt;
        private TMPro.TextMeshProUGUI hackerHeader;
        private TMPro.TextMeshProUGUI objectiveStatus;
        private TMPro.TextMeshProUGUI guardStatus;
        private TMPro.TextMeshProUGUI cameraStatus;
        private UnityEngine.UI.RawImage cameraImage;
        private HackerMapGraphic mapGraphic;
        private TextMeshProUGUI roleText;
        private readonly Dictionary<PrototypeDoor, ButtonBinding> doorButtons = new();
        private readonly Dictionary<PrototypeComputer, ButtonBinding> computerButtons = new();
        private readonly Dictionary<PrototypeComputer, ButtonBinding> priorityButtons = new();
        private readonly Dictionary<PrototypeChemicalStation, ButtonBinding> chemicalButtons = new();
        private int selectedCamera;
        private GameObject helpPanel;
        private TextMeshProUGUI briefing;
        private TextMeshProUGUI missionLegend;
        private GameObject simulationRow;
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
        }

        private void BuildFieldPanel(Transform parent)
        {
            FieldPanel = CreatePanel("FieldPanel", parent, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fieldStatus = CreateText("FieldStatus", FieldPanel.transform, 24f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(.68f, 1f), new Vector2(24f, -190f), new Vector2(-8f, -20f));

            Texture2D crosshair = Resources.Load<Texture2D>("BlindProtocol/UI/crosshair-001");
            if (crosshair != null)
            {
                GameObject imageObject = new("Crosshair", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.RawImage));
                imageObject.transform.SetParent(FieldPanel.transform, false);
                RectTransform rect = imageObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(22f, 22f);
                UnityEngine.UI.RawImage image = imageObject.GetComponent<UnityEngine.UI.RawImage>();
                image.texture = crosshair;
                image.color = Color.white;
                image.raycastTarget = false;
            }
            else
            {
                CreateText("Crosshair", FieldPanel.transform, 34f, TextAlignmentOptions.Center,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-25f, -25f), new Vector2(25f, 25f)).text = "+";
            }
            flashlightStatus = CreateText("FlashlightStatus", FieldPanel.transform, 22f, TextAlignmentOptions.TopRight,
                new Vector2(.72f, 1f), Vector2.one, new Vector2(0f, -55f), new Vector2(-24f, -20f));
            prompt = CreateText("InteractionPrompt", FieldPanel.transform, 26f, TextAlignmentOptions.Center,
                new Vector2(.24f, .44f), new Vector2(.76f, .5f), Vector2.zero, Vector2.zero);
            prompt.fontStyle = FontStyles.Bold;
            prompt.outlineWidth = .18f;
            prompt.outlineColor = new Color(.01f, .03f, .04f, 1f);
            roleText = CreateText("RoleBanner", FieldPanel.transform, 21f, TextAlignmentOptions.MidlineLeft,
                new Vector2(.02f, .115f), new Vector2(.36f, .16f), Vector2.zero, Vector2.zero);
            CreateButton("SwitchRole", FieldPanel.transform,
                LocalRoleRules.RoleHint(false), () => manager.SetHackerView(true),
                new Vector2(.02f, .02f), new Vector2(.3f, .09f)).Label.fontSize = 17f;
            CreateButton("RestartMission", FieldPanel.transform, "F9: RESTART SHORT MISSION", () => manager.RestartShortMission(),
                new Vector2(.31f, .02f), new Vector2(.48f, .09f)).Label.fontSize = 16f;
            helpPanel = CreatePanel("MissionBriefing", FieldPanel.transform, new Color(.015f,.035f,.05f,.94f),
                new Vector2(.71f,.1f),new Vector2(.98f,.84f),Vector2.zero,Vector2.zero);
            briefing = CreateText("Briefing",helpPanel.transform,22,TextAlignmentOptions.TopLeft,Vector2.zero,Vector2.one,new Vector2(18,18),new Vector2(-18,-18));
            briefing.text =
                "BLIND PROTOCOL // FIELD BRIEFING\n\n1. Request three terminal hacks with E. The Hacker processes the queue.\n\n2. Request synthesis at Analysis and Bioprocess. The Hacker reads the recipe.\n\n3. Enter reagents: 1 Alpha, 2 Beta, 3 Gamma. Wrong input resets the sequence.\n\n4. Carry each container to Dispatch. WALK. Sprinting, hard impacts and G destroy it.\n\n5. Two distinct Agents activate containment consoles within 8 seconds. Synthesize the special reagent.\n\n6. Finish all objectives and extract during Red Alert.\n\nWASD move / Shift sprint / Ctrl or C crouch / F light / E interact\n\nTab: offline Hacker tools\nF8: experimental multiplayer\nF1: hide/show briefing";
        }

        private void BuildHackerPanel(Transform parent)
        {
            HackerPanel = CreatePanel("HackerPanel", parent, new Color(.015f, .035f, .05f, .98f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hackerHeader = CreateText("Header", HackerPanel.transform, 30f, TextAlignmentOptions.MidlineLeft,
                new Vector2(.02f, .93f), new Vector2(.7f, .99f), Vector2.zero, Vector2.zero);
            CreateButton("BackToAgent", HackerPanel.transform, "TAB: FIELD AGENT", () => manager.SetHackerView(false),
                new Vector2(.71f, .935f), new Vector2(.84f, .99f)).Label.fontSize = 16f;
            CreateButton("HackerRestart", HackerPanel.transform, "F9: RESTART", () => manager.RestartShortMission(),
                new Vector2(.855f, .935f), new Vector2(.98f, .99f)).Label.fontSize = 16f;

            GameObject mapPanel = CreatePanel("TacticalMap", HackerPanel.transform, new Color(.03f, .08f, .1f, 1f),
                new Vector2(.02f, .35f), new Vector2(.66f, .92f), Vector2.zero, Vector2.zero);
            GameObject mapObject = new("LiveMap", typeof(RectTransform), typeof(CanvasRenderer), typeof(HackerMapGraphic));
            mapObject.transform.SetParent(mapPanel.transform, false);
            SetRect(mapObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mapGraphic = mapObject.GetComponent<HackerMapGraphic>();
            mapGraphic.Initialize(manager);
            UnityEngine.UI.AspectRatioFitter mapAspect = mapObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            mapAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            mapAspect.aspectRatio = (manager.Layout.Maximum.x-manager.Layout.Minimum.x)/(manager.Layout.Maximum.y-manager.Layout.Minimum.y);
            foreach (LaboratoryRoomDefinition room in manager.Layout.Rooms)
            {
                Vector2 point = manager.Layout.Normalize(room.Center + Vector3.forward * 7f);
                TextMeshProUGUI label = CreateText(room.Name,mapObject.transform,17,TextAlignmentOptions.Center,point,point,new Vector2(-105,-14),new Vector2(105,14));
                label.color = Color.Lerp(room.Accent,Color.white,.4f);
            }

            GameObject cameraPanel = CreatePanel("CameraPanel", HackerPanel.transform, new Color(.02f, .06f, .08f, 1f),
                new Vector2(.02f, .03f), new Vector2(.4f, .32f), Vector2.zero, Vector2.zero);
            cameraImage = CreateRawImage("CameraFeed", cameraPanel.transform, new Vector2(.02f, .12f), new Vector2(.78f, .96f));
            cameraStatus = CreateText("CameraStatus", cameraPanel.transform, 18f, TextAlignmentOptions.TopLeft,
                new Vector2(.8f, .48f), new Vector2(.99f, .96f), Vector2.zero, Vector2.zero);
            CreateButton("PreviousCamera", cameraPanel.transform, "< CAMERA", SelectPreviousCamera,
                new Vector2(.8f, .25f), new Vector2(.99f, .43f));
            CreateButton("NextCamera", cameraPanel.transform, "CAMERA >", SelectNextCamera,
                new Vector2(.8f, .04f), new Vector2(.99f, .22f));

            GameObject controlsRoot = CreatePanel("Controls", HackerPanel.transform, new Color(.025f, .055f, .075f, .98f),
                new Vector2(.68f, .03f), new Vector2(.98f, .92f), Vector2.zero, Vector2.zero);
            UnityEngine.UI.ScrollRect scroll = controlsRoot.AddComponent<UnityEngine.UI.ScrollRect>();
            GameObject viewport = CreatePanel("Viewport",controlsRoot.transform,Color.white,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            viewport.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            GameObject controls = CreatePanel("ControlContent",viewport.transform,Color.clear,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);
            RectTransform contentRect = controls.GetComponent<RectTransform>();
            contentRect.pivot = new Vector2(.5f,1);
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

            objectiveStatus = CreateLayoutText("Objectives", controls.transform, 20f, 76f);
            guardStatus = CreateLayoutText("Guards", controls.transform, 17f, 92f);
            CreateLayoutText("DoorHeading", controls.transform, 18f, 24f).text = "REMOTE DOORS";
            foreach (PrototypeDoor door in manager.Doors)
                doorButtons.Add(door, CreateLayoutButton(door.DisplayName, controls.transform, () => manager.ControlDoorFromHacker(door), 34f));

            CreateLayoutText("HackHeading", controls.transform, 18f, 24f).text = "HACK QUEUE";
            foreach (PrototypeComputer computer in manager.Computers)
            {
                GameObject row = CreateLayoutRow(computer.Id + "Row", controls.transform, 34f);
                computerButtons.Add(computer, CreateStretchButton(computer.Id + "Action", row.transform, computer.DisplayName, () => HandleComputer(computer), 0f, .76f));
                priorityButtons.Add(computer, CreateStretchButton(computer.Id + "Priority", row.transform, "TOP", () => manager.PrioritizeHack(computer), .78f, 1f));
            }

            CreateLayoutText("ChemistryHeading", controls.transform, 18f, 24f).text = "CHEMISTRY";
            foreach (PrototypeChemicalStation station in manager.Stations)
                chemicalButtons.Add(station, CreateLayoutButton(station.DisplayName, controls.transform, () => manager.ConfirmChemical(station), 34f));

            simulationRow = CreateLayoutRow("SimulationRow", controls.transform, 34f);
            CreateStretchButton("Agent2Left", simulationRow.transform, "SIM A2: CONSOLE A", () => manager.SimulateSecondAgentConsole(true), 0f, .49f);
            CreateStretchButton("Agent2Right", simulationRow.transform, "SIM A2: CONSOLE B", () => manager.SimulateSecondAgentConsole(false), .51f, 1f);

            missionLegend = CreateText("Legend", HackerPanel.transform, 16f, TextAlignmentOptions.BottomLeft,
                new Vector2(.41f, .03f), new Vector2(.67f, .32f), Vector2.zero, Vector2.zero);
            missionLegend.color = new Color(.72f, .84f, .9f);
        }

        private void Refresh()
        {
            FieldPanel.SetActive(!manager.HackerView);
            HackerPanel.SetActive(manager.HackerView);
            simulationRow.SetActive(manager.Plan.RequiresTwoAgents && MultiplayerSessionController.Instance?.HasSession != true);
            roleText.text = LocalRoleRules.RoleLabel(manager.HackerView) + " // OFFLINE DUAL ROLE";
            roleText.color = manager.HackerView ? new Color(.4f, .9f, 1f) : new Color(.45f, 1f, .6f);
            if (manager.HackerView) RefreshHacker(); else RefreshField();
        }

        private void RefreshField()
        {
            string interactKey = GameplayInput.Label(GameplayControl.Interact);
            briefing.text = $"FIELD BRIEFING // CURRENT KEYS\n\n1. Request three terminal hacks with {interactKey}. The Hacker processes them.\n\n2. Request synthesis at Analysis and Bioprocess. The Hacker authorizes and reads the recipe.\n\n3. Enter reagents: {GameplayInput.Label(GameplayControl.Alpha)} Alpha / {GameplayInput.Label(GameplayControl.Beta)} Beta / {GameplayInput.Label(GameplayControl.Gamma)} Gamma. Wrong input resets progress.\n\n4. Carry containers to Dispatch. WALK. Sprint, impacts and {GameplayInput.Label(GameplayControl.DropContainer)} break them.\n\n5. Two distinct Agents synchronize the containment consoles, then synthesize the special reagent.\n\n6. Finish objectives and extract during Red Alert.\n\nMove: {GameplayInput.Label(GameplayControl.Forward)}/{GameplayInput.Label(GameplayControl.Left)}/{GameplayInput.Label(GameplayControl.Backward)}/{GameplayInput.Label(GameplayControl.Right)}\nSprint: {GameplayInput.Label(GameplayControl.Sprint)} / Crouch: {GameplayInput.Label(GameplayControl.Crouch)} or {GameplayInput.Label(GameplayControl.AlternateCrouch)}\nFlashlight: {GameplayInput.Label(GameplayControl.Flashlight)}\nTab: offline Hacker / F8: sessions\nF10: settings and key bindings / F1: briefing";
            string escape = manager.EscapeActive && !manager.EscapeComplete ? "\nRED ALERT: finish objectives and reach extraction." : string.Empty;
            if (!manager.Plan.RequiresTwoAgents)
                briefing.text = $"SHORT MISSION // ONE PLAYER, BOTH ROLES\n\n1. Visit Intake and Archive terminals. Press {interactKey} to request each hack.\n\n2. Press Tab for the Hacker tools. Press START on a queued terminal and wait for completion.\n\n3. At Analysis, request synthesis with {interactKey}. Authorize it in Hacker view and read the recipe.\n\n4. Back as the Field Agent, enter the reagents: {GameplayInput.Label(GameplayControl.Alpha)} Alpha / {GameplayInput.Label(GameplayControl.Beta)} Beta / {GameplayInput.Label(GameplayControl.Gamma)} Gamma.\n\n5. Pick up the container with {interactKey}. Walk it to Dispatch; sprinting and impacts break it. Deliver with {interactKey}.\n\n6. Finish both hacks and the delivery. Red Alert begins. Interact at Dispatch again to extract.\n\nNot in this mission: Bioprocess, the containment reagent and the two-Agent biometric switch. They need the full mission.\n\nTab: Field Agent / Hacker     F9: restart short mission\nF10: settings and keys / F8: sessions / F1: hide briefing";
            if (manager.EscapeComplete) escape = "\nESCAPE COMPLETE";
            string cargo = manager.CarryingChemical ? $"\nFRAGILE CARGO // WALK. Sprint, impact or {GameplayInput.Label(GameplayControl.DropContainer)} destroys it." : string.Empty;
            string security = manager.RedAlert ? "RED ALERT" : manager.Alert >= 65 ? "ACTIVE SEARCH" : manager.Alert >= 30 ? "SUSPICIOUS" : "QUIET";
            fieldStatus.text = $"FIELD AGENT // {manager.CurrentArea} // {manager.DifficultyName} // SECURITY: {security}\n" + manager.FieldMessage + cargo + escape + "\nF1 briefing / Tab Hacker tools / F9 restart / F10 settings";
            flashlightStatus.text = flashlight != null && flashlight.IsOn ? "FLASHLIGHT ON" : "FLASHLIGHT OFF";
            prompt.text = interaction != null ? interaction.CurrentPrompt : string.Empty;
            prompt.color = PromptColor();
        }

        private Color PromptColor()
        {
            PrototypeInteractable target = interaction != null ? interaction.CurrentTarget : null;
            if (target == null) return new Color(.7f, .8f, .86f);
            switch (target)
            {
                case PrototypeComputer computer:
                    return manager.GetTerminalPhase(computer) switch
                    {
                        TerminalPhase.Complete => new Color(.45f, 1f, .6f),
                        TerminalPhase.Processing => new Color(.4f, .9f, 1f),
                        TerminalPhase.Requested => new Color(1f, .82f, .35f),
                        TerminalPhase.NotRequired => new Color(.6f, .66f, .7f),
                        _ => Color.white
                    };
                case PrototypeChemicalStation station:
                    if (station.Completed) return new Color(.45f, 1f, .6f);
                    if (station.ReadyToCarry || station.Unlocked) return new Color(1f, .82f, .35f);
                    return new Color(.6f, .66f, .7f);
                case PrototypeDoor:
                    return new Color(1f, .82f, .35f);
                case PrototypeExtraction:
                    return manager.CarryingChemical || manager.MissionComplete ? new Color(.45f, 1f, .6f) : new Color(.6f, .66f, .7f);
                default:
                    return new Color(.7f, .8f, .86f);
            }
        }

        private void RefreshHacker()
        {
            missionLegend.text = $"{manager.Plan.Variant.ToString().ToUpperInvariant()} MISSION: {manager.RequiredPcs} terminals, {manager.RequiredChemicals} reagents, then extraction.\n\nAgent: square + facing / guard: diamond + facing\nTerminal: square / synthesis: diamond / camera: bar / extraction: cross\nHollow door: open / hollow objective: complete\n\n{(manager.Plan.RequiresTwoAgents ? "Two distinct Field Agents synchronize biometrics." : "Short mission: no biometric switch. Bioprocess and containment are inactive.")}\n\nTab: Field Agent / F9: restart / F10: settings";
            hackerHeader.text = manager.EscapeComplete ? "HACKER // ESCAPE COMPLETE"
                : manager.EscapeActive ? "HACKER // RED ALERT ESCAPE // GUIDE AGENTS TO EXTRACTION"
                : "HACKER TACTICAL INTERFACE // Tab: Field Agent";
            hackerHeader.color = manager.RedAlert ? new Color(1f, .25f, .2f) : new Color(.4f, .9f, 1f);
            objectiveStatus.text = $"ALERT {manager.Alert:0}% | PCs {manager.CompletedPcs}/{manager.RequiredPcs} | CHEM {manager.CompletedChemicals}/{manager.RequiredChemicals}\nSWITCH {manager.SwitchStatus} | BREAKS {manager.ChemicalBreakageCount}/3 | ESCAPE {(manager.EscapeComplete ? "COMPLETE" : manager.EscapeActive ? "ACTIVE" : "LOCKED")}";
            guardStatus.text = BuildGuardStatus();

            foreach ((PrototypeDoor door, ButtonBinding binding) in doorButtons)
            {
                float wait = manager.GetDoorControlWait(door);
                binding.Label.text = $"{door.DisplayName}: {(door.IsOpen ? "OPEN" : "CLOSED")}" + (wait > 0f ? $" [{wait:0.0}s]" : string.Empty);
                binding.Button.interactable = wait <= 0 && !manager.EscapeComplete;
            }

                        foreach ((PrototypeComputer computer, ButtonBinding binding) in computerButtons)
            {
                TerminalPhase phase = manager.GetTerminalPhase(computer);
                binding.Button.interactable = phase == TerminalPhase.Requested || phase == TerminalPhase.Processing;
                binding.Label.text = phase switch
                {
                    TerminalPhase.NotRequired => computer.DisplayName + " // NOT REQUIRED",
                    TerminalPhase.Complete => computer.DisplayName + " // HACKED",
                    TerminalPhase.Processing => $"CANCEL {computer.DisplayName} // {manager.ActiveHackProgress * 100f:0}% RISK {manager.ActiveHackRisk:0}",
                    TerminalPhase.Requested => $"START {computer.DisplayName} // QUEUED {QueuePosition(computer.Id)}",
                    _ => computer.DisplayName + " // WAITING FOR FIELD AGENT"
                };
                binding.Label.color = phase switch
                {
                    TerminalPhase.Complete => new Color(.45f, 1f, .6f),
                    TerminalPhase.Processing => new Color(.4f, .9f, 1f),
                    TerminalPhase.Requested => new Color(1f, .82f, .35f),
                    _ => new Color(.62f, .7f, .76f)
                };
                priorityButtons[computer].Button.interactable = phase == TerminalPhase.Requested;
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
                binding.Label.color = station.Completed ? new Color(.45f, 1f, .6f)
                    : station.WaitingForHacker ? new Color(1f, .82f, .35f)
                    : new Color(.62f, .7f, .76f);
            }

            RefreshCamera();
            mapGraphic.SetVerticesDirty();
        }

        private void RefreshCamera()
        {
            PrototypeCamera camera = manager.Cameras[selectedCamera];
            CameraAvailability availability = manager.GetCameraAvailability(selectedCamera);
            cameraImage.texture = availability.Operational ? camera.Feed : null;
            cameraImage.color = availability.Operational ? Color.white : new Color(.2f, .05f, .05f, 1f);
            cameraStatus.text = availability.Operational ? camera.Id + "\nONLINE" : $"{camera.Id}\nOFFLINE\n{availability.RemainingSeconds:0.0}s";
            cameraStatus.color = availability.Operational ? Color.green : Color.red;
        }

        private string BuildGuardStatus()
        {
            System.Text.StringBuilder builder = new("GUARDS");
            foreach (PrototypeGuard guard in manager.Guards)
                builder.Append('\n').Append(guard.DisplayName).Append(" [").Append(guard.Role).Append("] ").Append(guard.State);
            return builder.ToString();
        }

        private HackingRequest FindPending(string computerId)
        {
            foreach (HackingRequest request in manager.PendingHacks) if (request.ComputerId == computerId) return request;
            return null;
        }

        private int QueuePosition(string computerId)
        {
            for (int index=0; index<manager.PendingHacks.Count; index++) if (manager.PendingHacks[index].ComputerId==computerId) return index+1;
            return 0;
        }

        private void HandleComputer(PrototypeComputer computer)
        {
            if (manager.ActiveHack == computer) manager.CancelActiveHack(true);
            else manager.SelectHack(computer);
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

        private GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject panel = new(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(parent, false);
            SetRect(panel.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.Image image = panel.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = color.a > 0f;
            return panel;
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
            text.color = Color.white;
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
            image.color = new Color(.08f, .24f, .3f, 1f);
            UnityEngine.UI.Button button = buttonObject.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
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
            Rect rect = rectTransform.rect;
            foreach (LaboratoryRoomDefinition room in manager.Layout.Rooms)
                AddQuad(vertexHelper,ToMap(rect,room.Center),new Vector2(rect.width*24/(manager.Layout.Maximum.x-manager.Layout.Minimum.x),rect.height*22/(manager.Layout.Maximum.y-manager.Layout.Minimum.y)),new Color(.05f,.13f,.16f));
            foreach (LaboratoryBlockDefinition block in manager.Layout.Blocks)
            {
                if (!block.DrawOnMap) continue;
                AddQuad(vertexHelper,ToMap(rect,block.Position),new Vector2(Mathf.Max(2,rect.width*block.Size.x/(manager.Layout.Maximum.x-manager.Layout.Minimum.x)),Mathf.Max(2,rect.height*block.Size.z/(manager.Layout.Maximum.y-manager.Layout.Minimum.y))),HighContrast ? Color.white : new Color(.36f,.47f,.5f));
            }
            AddLine(vertexHelper, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), 3f, new Color(.2f, .8f, .9f));
            AddLine(vertexHelper, new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax, rect.yMax), 3f, new Color(.2f, .8f, .9f));
            AddLine(vertexHelper, new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), 3f, new Color(.2f, .8f, .9f));
            AddLine(vertexHelper, new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMin, rect.yMin), 3f, new Color(.2f, .8f, .9f));

            foreach (PrototypeGuard guard in manager.Guards)
            {
                for (int index = 0; index < guard.PatrolPath.Length; index++)
                    AddLine(vertexHelper, ToMap(rect, guard.PatrolPath[index]), ToMap(rect, guard.PatrolPath[(index + 1) % guard.PatrolPath.Length]), 1.5f, new Color(.3f, .35f, .4f));
                Color guardColor = guard.State == GuardState.RedAlert || guard.State == GuardState.Chasing ? Color.red
                    : guard.State == GuardState.Investigating ? new Color(1f, .55f, 0f) : Color.yellow;
                AddFacingMarker(vertexHelper, rect, guard.transform, HighContrast ? new Color(1f,.65f,0f) : guardColor, 7f, true);
            }

            foreach (AgentController agent in manager.ActiveAgents) AddFacingMarker(vertexHelper,rect,agent.transform,HighContrast ? Color.cyan : Color.green,8f);
            foreach (PrototypeDoor door in manager.Doors)
            {
                Vector2 center = ToMap(rect, door.transform.position);
                AddQuad(vertexHelper, center, new Vector2(12f, 7f), door.IsOpen ? Color.green : Color.red);
                if (door.IsOpen) AddQuad(vertexHelper, center, new Vector2(8f, 3f), Color.black);
            }
            foreach (PrototypeComputer computer in manager.Computers)
            {
                if (!manager.IsRequiredComputer(computer.Id)) continue;
                Vector2 center = ToMap(rect, computer.transform.position);
                AddQuad(vertexHelper, center, Vector2.one * 10f, computer.Completed ? Color.gray : Color.cyan);
                if (computer.Completed) AddQuad(vertexHelper, center, Vector2.one * 5f, Color.black);
            }
            foreach (PrototypeChemicalStation station in manager.Stations)
            {
                if (!manager.IsRequiredChemical(station.Id)) continue;
                Vector2 center = ToMap(rect, station.transform.position);
                AddQuad(vertexHelper, center, Vector2.one * 10f, station.Completed ? Color.gray : Color.magenta, 45f);
                if (station.Completed) AddQuad(vertexHelper, center, Vector2.one * 5f, Color.black, 45f);
            }
            for (int index = 0; index < manager.Cameras.Count; index++)
                AddQuad(vertexHelper, ToMap(rect, manager.Cameras[index].transform.position), new Vector2(4f, 12f),
                    manager.GetCameraAvailability(index).Operational ? new Color(.2f, .5f, 1f) : Color.gray);
            AddQuad(vertexHelper, ToMap(rect, manager.ExtractionPosition), new Vector2(14f, 4f), new Color(.2f, 1f, .4f));
            AddQuad(vertexHelper, ToMap(rect, manager.ExtractionPosition), new Vector2(4f, 14f), new Color(.2f, 1f, .4f));
        }

        private void AddFacingMarker(VertexHelper helper, Rect rect, Transform target, Color markerColor, float size, bool diamond = false)
        {
            Vector2 center = ToMap(rect, target.position);
            AddQuad(helper, center, Vector2.one * size, markerColor, diamond ? 45f : 0f);
            Vector3 facing = target.forward;
            AddLine(helper, center, center + new Vector2(facing.x, facing.z).normalized * 18f, 2f, markerColor);
        }

        private Vector2 ToMap(Rect rect, Vector3 world)
        {
            Vector2 normalized = manager.Layout.Normalize(world);
            return new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, normalized.x), Mathf.Lerp(rect.yMin, rect.yMax, normalized.y));
        }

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
            Vector2 normal = new(-direction.y, direction.x);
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
}
