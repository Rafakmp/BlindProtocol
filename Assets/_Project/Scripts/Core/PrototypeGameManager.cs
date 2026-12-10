using System;
using System.Collections.Generic;
using System.Linq;
using BlindProtocol.Multiplayer;
using BlindProtocol.Player;
using BlindProtocol.UI;
using UnityEngine;
using TMPro;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.InputSystem;

namespace BlindProtocol.Core
{
    public sealed class PrototypeGameManager : MonoBehaviour
    {
        public static PrototypeGameManager Instance { get; private set; }
        public float Alert => UseRemoteState ? remoteSnapshot.Alert : alertDirector.Value;
        public bool RedAlert => UseRemoteState ? remoteSnapshot.RedAlert : alertDirector.IsRedAlert;
        public int CompletedPcs => UseRemoteState ? remoteSnapshot.CompletedPcs : objectiveState.CompletedComputers;
        public int CompletedChemicals => UseRemoteState ? remoteSnapshot.CompletedChemicals : objectiveState.CompletedChemicals;
        public int RequiredPcs => UseRemoteState ? remoteSnapshot.RequiredPcs : objectiveState.RequiredComputers;
        public int RequiredChemicals => UseRemoteState ? remoteSnapshot.RequiredChemicals : objectiveState.RequiredChemicals;
        public bool MissionComplete => UseRemoteState ? remoteSnapshot.MissionComplete : objectiveState.IsComplete;
        public readonly List<PrototypeDoor> Doors = new();
        public readonly List<PrototypeComputer> Computers = new();
        public readonly List<PrototypeGuard> Guards = new();
        public readonly List<PrototypeChemicalStation> Stations = new();
        public PrototypeComputer ActiveHack { get; private set; }
        public IReadOnlyList<HackingRequest> PendingHacks => hackingQueueState.Pending;
        public IReadOnlyList<PrototypeCamera> Cameras => cameras;
        public string FieldMessage => UseRemoteState ? remoteSnapshot.FieldMessage : fieldMessage;
        public LaboratoryLayout Layout { get; private set; }
        public DifficultyProfile Difficulty { get; private set; } = new();
        public string DifficultyName => UseRemoteState ? remoteSnapshot.DifficultyName : Difficulty.difficulty.ToString();
        private LaboratoryContent content;
        private MissionPlan plan = MissionPlan.Short;
        public MissionPlan Plan => UseRemoteState ? remoteSnapshot.Variant == MissionVariant.Full ? MissionPlan.Full : MissionPlan.Short : plan;
        public bool IsRequiredComputer(string id) => Plan.Computers.Contains(id);
        public bool IsRequiredChemical(string id) => Plan.Chemicals.Contains(id);
        private bool onlineRoleAssigned;
        private ChemicalRecipe[] missionRecipes;
        private MissionConfiguration missionConfiguration;
        private bool ownsMissionConfiguration;
        public AgentController Agent { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool SimulationAuthority => MultiplayerSessionController.Instance == null
            || (!MultiplayerSessionController.Instance.HasSession && !MultiplayerSessionController.Instance.IsBusy)
            || (MultiplayerSessionController.Instance.IsHost && MultiplayerSessionController.Instance.MatchRunning);
        public bool FieldInputAllowed => !HackerView && !MenuOpen && !EscapeComplete && !MissionFailed
            && (MultiplayerSessionController.Instance == null || (!MultiplayerSessionController.Instance.HasSession && !MultiplayerSessionController.Instance.IsBusy)
                || MultiplayerSessionController.Instance.MatchRunning);
        public string AgentId => "agent-local-01";
        public bool HackerView { get; private set; }
        public int SelectedCameraIndex { get; set; }
        public string CurrentArea
        {
            get
            {
                if (Agent.transform.position.y > 2f) return "OBSERVATION DECK +3m";
                foreach (LaboratoryRoomDefinition room in Layout.Rooms)
                    if (Mathf.Abs(Agent.transform.position.x-room.Center.x)<12 && Mathf.Abs(Agent.transform.position.z-room.Center.z)<11) return room.Name;
                return "SERVICE CONCOURSE";
            }
        }
        public bool CarryingChemical => CarryingId != null;
        public string CarryingId => UseRemoteState ? remoteSnapshot.CarryingId : chemicalState.GetCarried(commandAgentId ?? AgentId);
        public bool LeftConsoleActive { get; private set; }
        public bool RightConsoleActive { get; private set; }
        public bool SwitchComplete => UseRemoteState ? remoteSnapshot.SwitchComplete : twoManSwitchState.IsComplete;
        public int ChemicalBreakageCount => UseRemoteState ? remoteSnapshot.ChemicalBreakageCount : chemicalState.BreakageCount;
        public string SwitchStatus => !Plan.RequiresTwoAgents ? "NOT REQUIRED" : SwitchComplete ? "COMPLETE"
            : twoManSwitchState.FirstConsoleId == null ? "WAITING"
            : $"{twoManSwitchState.FirstConsoleId} // {Mathf.Max(0,(float)(twoManSwitchState.Deadline-Time.timeAsDouble)):0.0}s remaining";
        public float ActiveHackProgress { get; private set; }
        public float ActiveHackRisk { get; private set; }
        public bool RedAlertFeedbackActive => redAlertFeedback != null && redAlertFeedback.Active;
        public bool EscapeActive => UseRemoteState ? remoteSnapshot.EscapeActive : escapeState.Active;
        public bool EscapeComplete => UseRemoteState ? remoteSnapshot.EscapeComplete : escapeState.Complete;
        // BP-04: the host runs the countdown; clients read the synchronized value.
        public bool MissionFailed => UseRemoteState ? remoteSnapshot.MissionFailed : escapeState.Failed;
        public string FailureReason => UseRemoteState ? remoteSnapshot.FailureReason ?? string.Empty : escapeState.FailureReason;
        public float EscapeRemainingSeconds => UseRemoteState ? remoteSnapshot.EscapeRemaining : escapeState.RemainingSeconds(Time.timeAsDouble);
        // Containers are delivered at the Dispatch pad.
        public Vector3 ExtractionPosition => extraction != null ? extraction.transform.position : Vector3.zero;
        // BP-05: extraction means walking through the exit airlock beside that pad.
        private Vector3 dispatchCentre;
        public Vector3 ExitPosition => ExitAirlockRules.ChamberPosition(dispatchCentre);
        public PrototypeExitDoor ExitDoor { get; private set; }
        public bool IsThroughExit(Vector3 position) => ExitAirlockRules.IsThrough(dispatchCentre, position);
        public bool AgentThroughExit => IsThroughExit(Agent.transform.position);
        private readonly List<PrototypeCamera> cameras = new();
        private readonly Dictionary<Color, Material> generatedMaterials = new();
        public event Action<string> Feedback;
        public event Action MissionRestarted;
        public bool OfflineLocalTools => MultiplayerSessionController.Instance == null
            || (!MultiplayerSessionController.Instance.HasSession && !MultiplayerSessionController.Instance.IsBusy);
        private string message = "Request the Intake terminal. Coordinate with the Hacker. F1: mission briefing.";
        private string fieldMessage
        {
            get => message;
            set { if(message==value)return; message=value; Feedback?.Invoke(value); }
        }
        public void Announce(string text) => fieldMessage = text ?? string.Empty;
        private readonly AlertDirector alertDirector = new();
        private readonly EscapeState escapeState = new();
        private ObjectiveState objectiveState = new(MissionPlan.Short.Computers, MissionPlan.Short.Chemicals);
        private HackingQueueState hackingQueueState = new(MissionPlan.Short.Computers);
        private ChemicalLifecycleState chemicalState = new(
            new[] { "chemical-a", "chemical-b" },
            "chemical-special",
            new[]
            {
                new ChemicalRecipe("chemical-a", ChemicalReagent.Alpha, ChemicalReagent.Beta, ChemicalReagent.Gamma),
                new ChemicalRecipe("chemical-b", ChemicalReagent.Gamma, ChemicalReagent.Alpha, ChemicalReagent.Beta),
                new ChemicalRecipe("chemical-special", ChemicalReagent.Beta, ChemicalReagent.Gamma, ChemicalReagent.Alpha, ChemicalReagent.Gamma)
            });
        private TwoManSwitchState twoManSwitchState = new(8f);
        private float HackingDuration => Difficulty.hackingSeconds;
        private float noiseTimer;
        private RedAlertFeedback redAlertFeedback;
        private PrototypeExtraction extraction;
        private GameplaySnapshot remoteSnapshot;
        private readonly CampaignState campaign = new(CampaignState.ConfiguredMissions);
        private double missionStartedAt;
        private float finishedMissionSeconds;
        public bool CampaignComplete => UseRemoteState ? remoteSnapshot.CampaignComplete : campaign.Complete;
        public int CampaignMissionCount => campaign.Total;
        public float MissionSeconds => UseRemoteState ? remoteSnapshot.MissionSeconds
            : escapeState.Complete ? finishedMissionSeconds : (float)(Time.timeAsDouble - missionStartedAt);

        // Offline replays at once. Online, only the host may bring the squad back to the lobby.
        public bool ReplayCampaign()
        {
            MultiplayerSessionController online = MultiplayerSessionController.Instance;
            if (online != null && online.HasSession)
            {
                if (!online.CanReturnToLobby) return false;
                online.ReturnToLobby();
                return true;
            }
            campaign.Reset();
            return RestartShortMission();
        }

        private string commandAgentId;
        private readonly Dictionary<string, float> captureCooldowns = new(StringComparer.Ordinal);
        public IEnumerable<AgentController> ActiveAgents
        {
            get
            {
                if (MultiplayerSessionController.Instance?.HasSession != true) yield return Agent;
                else foreach (GameObject proxy in remoteAgents.Values)
                    if (proxy != null && proxy.TryGetComponent(out AgentController actor)) yield return actor;
            }
        }
        public string GetCarriedChemical(string agentId) => chemicalState.GetCarried(agentId);
        public void ExecuteAsAgent(string agentId, Action action)
        {
            if (commandAgentId != null) throw new InvalidOperationException("Agent command scopes cannot be nested.");
            commandAgentId = agentId;
            try { action(); }
            finally { commandAgentId = null; }
        }

        public void ShareGuardSighting(PrototypeGuard source, Vector3 position)
        {
            foreach (PrototypeGuard guard in Guards)
                if (guard != source && (guard.transform.position - source.transform.position).sqrMagnitude <= 18f * 18f)
                    guard.HearNoise(position, .8f);
        }

        public void HandleGuardIntercept(AgentController target)
        {
            if (EscapeComplete) return;
            bool online = MultiplayerSessionController.Instance?.HasSession == true;
            string id = online ? remoteAgents.FirstOrDefault(entry => entry.Value == target.gameObject).Key : AgentId;
            if (id == null || (captureCooldowns.TryGetValue(id, out float until) && Time.time < until)) return;
            if (online)
            {
                if (MultiplayerSessionController.Instance.CaptureAgent(id))
                {
                    captureCooldowns[id] = Time.time + 8f;
                    fieldMessage = "INTERCEPTED: Agent returned to Intake. Carried container lost; resynthesis remains available.";
                }
                return;
            }
            captureCooldowns[id] = Time.time + 8f;
            BreakCarriedChemical();
            ReportIncident(AlertIncidentType.SecurityFailure, 2);
            CharacterController controller = target.GetComponent<CharacterController>();
            controller.enabled = false;
            target.transform.position = Layout.AgentSpawn;
            controller.enabled = true;
            fieldMessage = "INTERCEPTED: returned to Intake. Your container was lost. Use cover and coordinate with the Hacker.";
        }
        private readonly Dictionary<string, GameObject> remoteAgents = new(StringComparer.Ordinal);
        private bool UseRemoteState => remoteSnapshot != null && MultiplayerSessionController.Instance != null
            && MultiplayerSessionController.Instance.HasSession && !MultiplayerSessionController.Instance.IsHost;

        private void Awake()
        {
            Instance = this;
            alertDirector.RedAlertActivated += HandleRedAlertActivated;
        }

        private void BindMissionEvents()
        {
            chemicalState.ChemicalBroken += _ => ReportIncident(AlertIncidentType.ChemicalBreakage);
            chemicalState.BreakageLimitReached += () => alertDirector.AddRaw(AlertState.Maximum);
            twoManSwitchState.Completed += HandleTwoManSwitchCompleted;
            twoManSwitchState.ResetOccurred += HandleTwoManSwitchReset;
        }

        public void Initialize(AgentController agent, LaboratoryLayout layout = null, Action prepareNavigation = null,
            LaboratoryContent configuredContent = null, MissionConfiguration configuration = null)
        {
            if (Agent != null)
            {
                throw new InvalidOperationException("Prototype game manager is already initialized.");
            }

            Agent = agent != null ? agent : throw new ArgumentNullException(nameof(agent));
            content = configuredContent;
            bool ownsConfiguration = configuration == null;
            configuration ??= ScriptableObject.CreateInstance<MissionConfiguration>();
            missionConfiguration = configuration;
            ownsMissionConfiguration = ownsConfiguration;
            Difficulty = configuration.GetProfile(MissionConfiguration.Selected);
            missionRecipes = configuration.CreateRecipes();
            chemicalState = new ChemicalLifecycleState(new[] { "chemical-a", "chemical-b" }, "chemical-special", missionRecipes);
            twoManSwitchState = new TwoManSwitchState(Difficulty.synchronizationSeconds);
            alertDirector.SetIncidentMultiplier(Difficulty.alertMultiplier);
            BindMissionEvents();
            Layout = layout ?? LaboratoryLayout.CreateDefault();
            Agent.gameObject.AddComponent<AgentInteraction>();
            Agent.HardCollision += BreakCarriedChemical;
            CreateLayoutObjects();
            prepareNavigation?.Invoke();
            CreateGuards();
            missionStartedAt = Time.timeAsDouble;
            redAlertFeedback = gameObject.AddComponent<RedAlertFeedback>();
            redAlertFeedback.Initialize();
            gameObject.AddComponent<PrototypeFeedback>().Initialize(this);
            gameObject.AddComponent<PrototypeHudPresenter>().Initialize(this);
            gameObject.AddComponent<Phase5SettingsOverlay>().Initialize(this);
        }

        // Select once at match start; disconnects never reduce objective requirements.
        public void ConfigureMission(int fieldAgentCount)
        {
            plan = MissionPlan.ForAgents(fieldAgentCount);
            Difficulty = missionConfiguration.GetProfile(MissionConfiguration.Selected);
            missionRecipes = missionConfiguration.CreateRecipes();
            alertDirector.SetIncidentMultiplier(Difficulty.alertMultiplier);
            remoteSnapshot = null;
            objectiveState = new ObjectiveState(plan.Computers, plan.Chemicals);
            hackingQueueState = new HackingQueueState(plan.Computers);
            chemicalState = new ChemicalLifecycleState(new[] { "chemical-a", "chemical-b" }, "chemical-special", missionRecipes);
            twoManSwitchState = new TwoManSwitchState(Difficulty.synchronizationSeconds);
            BindMissionEvents();
            escapeState.Reset(); alertDirector.Reset(); redAlertFeedback.ResetFeedback();
            ActiveHack = null; ActiveHackProgress = 0; ActiveHackRisk = 0;
            Puzzle.Reset();
            // Starting a mission after the campaign is finished starts a new campaign.
            if (campaign.Complete) campaign.Reset();
            missionStartedAt = Time.timeAsDouble;
            finishedMissionSeconds = 0f;
            LeftConsoleActive = false; RightConsoleActive = false; noiseTimer = 0; captureCooldowns.Clear();
            Agent.SetMovementMultiplier(1f);
            foreach (PrototypeComputer computer in Computers) { computer.Completed = false; computer.Queued = false; }
            foreach (PrototypeChemicalStation station in Stations)
            {
                station.Unlocked = station.Id != "chemical-special" && IsRequiredChemical(station.Id);
                station.Completed = false; station.ReadyToCarry = false; station.InTransit = false;
                station.WaitingForHacker = false; station.AwaitingInput = false;
            }
            foreach (PrototypeDoor door in Doors) door.SetOpen(false);
            foreach (PrototypeGuard guard in Guards) guard.ResetMission();
            fieldMessage = plan.RequiresTwoAgents ? "FULL MISSION: 3 terminals, 3 reagents, two-Agent biometric synchronization."
                : "SHORT MISSION: Intake and Archive terminals, Analysis reagent, then extract at Dispatch. No biometric switch.";
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            bool online = MultiplayerSessionController.Instance?.IsOnline == true;
            if (keyboard != null && !MissionFailed && LocalRoleRules.CanToggleHackerView(online, MenuOpen) && keyboard.tabKey.wasPressedThisFrame)
            {
                ToggleHackerView();
            }
            if (keyboard != null && OfflineLocalTools && !MenuOpen && !GameplayInput.Capturing
                && BlindProtocol.Player.GameplayInput.SuppressShortcuts == false && keyboard.f9Key.wasPressedThisFrame)
            {
                RestartShortMission();
            }
            if (keyboard != null && CarryingChemical && GameplayInput.Pressed(GameplayControl.DropContainer))
            {
                if (FieldInputAllowed) BreakCarriedChemical();
            }
            if (!SimulationAuthority || EscapeComplete) return;
            if (escapeState.Expire(Time.timeAsDouble))
            {
                HandleMissionFailure();
                return;
            }
            if (escapeState.Failed) return;
            if (escapeState.Active && MissionComplete && EveryAgentThroughExit && TryCompleteEscape()) return;
            ReadPuzzleKeys(keyboard);
            UpdateHackPuzzle(Time.deltaTime);
            UpdateActiveHack(Time.deltaTime);
            UpdateAgentNoise(Time.deltaTime);
            UpdateCameraAvailability();
            if (twoManSwitchState.Expire(Time.timeAsDouble))
            {
                fieldMessage = "Biometric synchronization failed.";
            }
        }

        public void AddAlert(float amount)
        {
            if (!SimulationAuthority) return;
            alertDirector.AddRaw(amount);
        }

        public void ReportIncident(AlertIncidentType type, float severity = 1f)
        {
            if (SimulationAuthority) alertDirector.Report(type, severity);
        }

        public void ToggleHackerView()
        {
            if (MultiplayerSessionController.Instance?.HasSession == true)
            {
                fieldMessage = "Online roles are fixed. Only offline short missions switch roles.";
                return;
            }
            SetHackerView(!HackerView);
        }

        public void SetHackerView(bool hacker)
        {
            if (MultiplayerSessionController.Instance?.HasSession == true) return;
            HackerView = hacker;
            fieldMessage = hacker
                ? "HACKER MODE // Press Tab to return to the Field Agent."
                : "FIELD AGENT MODE // Press Tab to open the Hacker tools.";
            RefreshInputOwnership();
        }

        public TerminalPhase GetTerminalPhase(PrototypeComputer computer)
        {
            if (computer == null) return TerminalPhase.NotRequired;
            // Clients have no local queue: they read the host's request and processing state.
            bool requested = UseRemoteState ? computer.Queued : GetQueuePosition(computer.Id) > 0;
            return TerminalStateRules.Phase(IsRequiredComputer(computer.Id), computer.Completed, ActiveHackId == computer.Id, requested);
        }

        public string ActiveHackId => UseRemoteState ? remoteSnapshot.ActiveHackId : ActiveHack != null ? ActiveHack.Id : null;

        public int GetQueuePosition(string computerId)
        {
            if (UseRemoteState) return Array.IndexOf(remoteSnapshot.PendingHackIds ?? Array.Empty<string>(), computerId) + 1;
            for (int index = 0; index < hackingQueueState.Pending.Count; index++)
                if (hackingQueueState.Pending[index].ComputerId == computerId) return index + 1;
            return 0;
        }

        // One phase drives the agent prompt, the HUD, the interaction result and the tutorial text.
        public ContainerPhase GetContainerPhase(PrototypeChemicalStation station) => ContainerStateRules.Phase(
            IsRequiredChemical(station.Id), station.Completed, station.InTransit, station.ReadyToCarry,
            station.AwaitingInput, station.WaitingForHacker, !station.Unlocked);

        public string DescribeChemicalStation(PrototypeChemicalStation station)
        {
            if (station == null) return string.Empty;
            ContainerPhase phase = GetContainerPhase(station);
            if (phase == ContainerPhase.NotRequired && Plan.Variant == MissionVariant.Short)
                return station.DisplayName + " // FULL MISSION ONLY";
            return ContainerStateRules.Prompt(phase, station.DisplayName,
                BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Interact),
                chemicalState.GetInputProgress(station.Id), chemicalState.GetRecipe(station.Id).Count, ReagentKeyHint());
        }

        // The single entry point for a container interaction. Every state answers the player.
        public void InteractWithContainer(PrototypeChemicalStation station)
        {
            if (station == null) return;
            ContainerPhase phase = GetContainerPhase(station);
            if (phase == ContainerPhase.ReadyToCarry) { PickUpChemical(station); return; }
            if (phase == ContainerPhase.Available) { StartChemical(station); return; }
            string rejection = ContainerStateRules.Rejection(phase, station.DisplayName);
            if (!string.IsNullOrEmpty(rejection)) fieldMessage = rejection;
        }

        private static string ReagentKeyHint() =>
            BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Alpha) + " "
            + BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Beta) + " "
            + BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Gamma);

        // Developer reset for the offline short mission. Online matches keep their state.
        public bool RestartShortMission()
        {
            if (!OfflineLocalTools)
            {
                fieldMessage = "Mission restart is offline only. Leave the online session first.";
                return false;
            }
            CharacterController body = Agent.GetComponent<CharacterController>();
            body.enabled = false;
            Agent.transform.position = Layout.AgentSpawn;
            Agent.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            body.enabled = true;
            Agent.ApplyAuthoritativeCorrection(Layout.AgentSpawn);
            ConfigureMission(1);
            HackerView = false;
            SelectedCameraIndex = 0;
            RefreshInputOwnership();
            fieldMessage = "SHORT MISSION RESTARTED // Request the Intake hack. Tab opens the Hacker tools.";
            MissionRestarted?.Invoke();
            return true;
        }

        private readonly HashSet<object> menuOwners = new();
        public void SetMenuOpen(bool open, object owner = null)
        {
            owner ??= this;
            if (open) menuOwners.Add(owner); else menuOwners.Remove(owner);
            MenuOpen = menuOwners.Count > 0;
            RefreshInputOwnership();
        }
        public void RefreshInputOwnership() => Agent.SetInputBlocked(!FieldInputAllowed);

        public void SetMultiplayerRole(MultiplayerRole role, bool online)
        {
            if (!online)
            {
                onlineRoleAssigned = false;
                remoteSnapshot = null;
                HackerView = false;
                Agent.enabled = true;
                foreach (PrototypeGuard guard in Guards)
                {
                    if (guard.TryGetComponent(out RemoteAgentPresentation smoothing)) DestroyImmediate(smoothing);
                    guard.enabled = true; guard.Locomotion.Agent.enabled = true;
                }
                RefreshInputOwnership();
                return;
            }

            if (!onlineRoleAssigned)
            {
                CharacterController body = Agent.GetComponent<CharacterController>();
                body.enabled = false;
                Agent.transform.position = Layout.AgentSpawn;
                body.enabled = true;
                onlineRoleAssigned = true;
            }
            HackerView = role == MultiplayerRole.Hacker;
            Agent.enabled = true;
            RefreshInputOwnership();
            fieldMessage = HackerView ? "Online Hacker authority." : "Online Field Agent.";
        }

        // BP-05: one failure transition. It stops input, guards and hacking, and never overwrites a completed escape.
        private void HandleMissionFailure()
        {
            if (escapeState.Complete) return;
            Puzzle.Cancel();
            ActiveHack = null;
            ActiveHackProgress = 0f;
            ActiveHackRisk = 0f;
            Agent.SetMovementMultiplier(1f);
            foreach (PrototypeGuard guard in Guards)
                if (guard.Locomotion.Agent.isOnNavMesh) guard.Locomotion.Agent.isStopped = true;
            RefreshInputOwnership();
            fieldMessage = "MISSION FAILED // " + escapeState.FailureReason + " Restart with F9 or return to the menu.";
        }

        private void HandleRedAlertActivated()
        {
            foreach (PrototypeGuard guard in Guards) guard.ActivateRedAlert();
            escapeState.Begin(Time.timeAsDouble);
            foreach (PrototypeGuard guard in Guards) guard.SetEscapeTarget(ExtractionPosition);
            redAlertFeedback.Activate();
            fieldMessage = "RED ALERT: complete objectives and reach extraction.";
        }

        private void UpdateCameraAvailability()
        {
            for (int index = 0; index < cameras.Count; index++)
                cameras[index].FeedCamera.enabled = HackerView && index==SelectedCameraIndex
                    && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null
                    && escapeState.GetCameraAvailability(index, cameras.Count, Time.timeAsDouble).Operational;
        }

        public CameraAvailability GetCameraAvailability(int index) => escapeState.GetCameraAvailability(index, cameras.Count, Time.timeAsDouble);

        public DoorControlResult ControlDoorFromHacker(PrototypeDoor door)
        {
            DoorControlResult result = escapeState.TryControlDoor(door.Id, Time.timeAsDouble);
            if (result == DoorControlResult.Success)
            {
                if (!door.Toggle()) { fieldMessage=door.DisplayName+" blocked by an actor in the doorway."; return DoorControlResult.Occupied; }
                fieldMessage = door.DisplayName + " remote control accepted.";
            }
            else
            {
                fieldMessage = result == DoorControlResult.Cooldown
                    ? $"{door.DisplayName} control cooling down."
                    : $"{door.DisplayName} control temporarily failed.";
            }
            return result;
        }

        public void ToggleDoorFromAgent(PrototypeDoor door)
        {
            if (door == null) return;
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.ToggleDoor, door.Id) == true) return;
            if (!door.Toggle()) { fieldMessage=door.DisplayName+" blocked by an actor in the doorway."; return; }
            fieldMessage = door.DisplayName + (door.IsOpen ? " opened." : " closed.");
        }

        public float GetDoorControlWait(PrototypeDoor door) => escapeState.GetDoorWait(door.Id, Time.timeAsDouble);

        // Online, the host judges the Agents' synchronized positions; its own Agent object is the Hacker's.
        private bool EveryAgentThroughExit => MultiplayerSessionController.Instance?.HasSession == true
            ? MultiplayerSessionController.Instance.AreAgentsThroughExit : AgentThroughExit;

        public bool TryCompleteEscape()
        {
            if (EscapeComplete || MissionFailed) return false;
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.CompleteEscape) == true) return false;
            if (!MissionComplete)
            {
                fieldMessage = "Extraction locked until all objectives are complete.";
                return false;
            }
            if (!EveryAgentThroughExit)
            {
                fieldMessage = MultiplayerSessionController.Instance?.HasSession != true
                    ? "Walk through the open exit airlock in Dispatch."
                    : Plan.RequiresTwoAgents ? "Full extraction needs at least two Field Agents, all through the exit airlock."
                    : "The Field Agent must walk through the exit airlock.";
                return false;
            }
            float seconds = (float)(Time.timeAsDouble - missionStartedAt);
            if (!escapeState.TryComplete(true)) return false;

            finishedMissionSeconds = seconds;
            campaign.RegisterMissionSuccess(campaign.CurrentMission);
            Puzzle.Cancel();
            fieldMessage = "ESCAPE COMPLETE";
            RefreshInputOwnership();
            foreach (PrototypeGuard guard in Guards)
                if (guard.Locomotion.Agent.isOnNavMesh) guard.Locomotion.Agent.isStopped = true;
            return true;
        }

        public void SimulateSecondAgentConsole(bool left)
        {
            if (MultiplayerSessionController.Instance?.HasSession != true) ActivateConsole(left, "agent-local-02");
        }

        private void UpdateAgentNoise(float deltaTime)
        {
            if (HackerView || MenuOpen) return;
            if (!Agent.IsSprinting || Agent.CurrentPlanarSpeed <= 0f)
            {
                noiseTimer = 0f;
                return;
            }

            if (CarryingChemical) BreakCarriedChemical();

            noiseTimer += deltaTime;
            if (noiseTimer < .75f) return;
            noiseTimer = 0f;
            ReportNoise(Agent.transform.position, CarryingChemical ? 1f : .65f);
        }

        public void ReportNoise(Vector3 position, float strength)
        {
            ReportIncident(AlertIncidentType.Noise, strength);
            foreach (PrototypeGuard guard in Guards)
            {
                float distance = Vector3.Distance(guard.transform.position, position);
                if (distance <= 14f * Mathf.Clamp01(strength)) guard.HearNoise(position, strength);
            }
        }

        public void RequestHack(PrototypeComputer computer, string agentId = null)
        {
            if (computer == null) return;
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.RequestHack, computer.Id) == true) return;
            TerminalPhase phase = GetTerminalPhase(computer);
            if (!TerminalStateRules.CanRequest(phase))
            {
                fieldMessage = TerminalStateRules.Rejection(phase, computer.DisplayName);
                return;
            }
            if (!hackingQueueState.Request(computer.Id, agentId ?? AgentId))
            {
                fieldMessage = TerminalStateRules.Rejection(phase, computer.DisplayName);
                if (string.IsNullOrWhiteSpace(fieldMessage))
                {
                    fieldMessage = computer.DisplayName + " request was not accepted by the hack queue.";
                }
                return;
            }
            computer.Queued = true;
            fieldMessage = computer.DisplayName + " request queued. Tab to Hacker view and press START on it.";
        }

        public void PrioritizeHack(PrototypeComputer computer)
        {
            if (hackingQueueState.Prioritize(computer.Id)) fieldMessage = computer.DisplayName + " moved to the top of the queue.";
            else fieldMessage = computer.DisplayName + " has no pending request to prioritize.";
        }

        public void CancelPendingHack(PrototypeComputer computer)
        {
            if (!hackingQueueState.CancelPending(computer.Id)) return;
            if (Puzzle.TargetId == computer.Id) Puzzle.Cancel();
            computer.Queued = false;
            fieldMessage = computer.DisplayName + " request cancelled.";
        }

        // The authority path behind a solved sequence lock. The Hacker UI reaches it through BeginHackPuzzle.
        public void SelectHack(PrototypeComputer computer)
        {
            if (computer == null || !hackingQueueState.Activate(computer.Id)) return;
            ActiveHack = computer;
            ActiveHackProgress = 0f;
            ActiveHackRisk = 0f;
            computer.Queued = false;
            fieldMessage = "Hacker processing " + computer.DisplayName + ".";
        }

        public void CancelActiveHack(bool requeue)
        {
            if (ActiveHack == null || !hackingQueueState.CancelActive(requeue)) return;
            ActiveHack.Queued = requeue;
            fieldMessage = ActiveHack.DisplayName + (requeue ? " returned to queue." : " cancelled.");
            ActiveHack = null;
            ActiveHackProgress = 0f;
            ActiveHackRisk = 0f;
        }

        public void CompleteActiveHack()
        {
            if (ActiveHack == null) return;
            string completedId = hackingQueueState.CompleteActive();
            if (completedId != ActiveHack.Id) throw new InvalidOperationException("Active hacking request and world computer are out of sync.");
            Puzzle.ClearFailures(completedId);
            ActiveHack.Completed = true;
            objectiveState.CompleteComputer(ActiveHack.Id);
            string completedName = ActiveHack.DisplayName;
            ActiveHack = null;
            ActiveHackProgress = 0f;
            ActiveHackRisk = 0f;
            fieldMessage = completedName + " complete.";
            BeginEscapeWhenReady();
        }

        private void UpdateActiveHack(float deltaTime)
        {
            if (ActiveHack == null || deltaTime <= 0f) return;
            ActiveHackProgress = Mathf.Clamp01(ActiveHackProgress + deltaTime / HackingDuration);
            ActiveHackRisk = Mathf.Clamp(ActiveHackRisk + deltaTime * 2f, 0f, 100f);
            ReportIncident(AlertIncidentType.SecurityFailure, deltaTime * .25f);
            if (ActiveHackProgress >= 1f) CompleteActiveHack();
        }

        public void StartChemical(PrototypeChemicalStation station)
        {
            if (station == null) return;
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.StartChemical, station.Id) == true) return;
            if (!IsRequiredChemical(station.Id))
            {
                fieldMessage = station.DisplayName + " is not a target in this mission.";
                return;
            }
            if (station.Completed) { fieldMessage = station.DisplayName + " is already delivered."; return; }
            if (station.InTransit) { fieldMessage = station.DisplayName + " container is already in transit."; return; }
            if (station.ReadyToCarry) { fieldMessage = station.DisplayName + " is ready. Interact to carry it."; return; }
            if (station.AwaitingInput) { fieldMessage = station.DisplayName + " is authorized. Enter the reagent sequence."; return; }
            if (station.WaitingForHacker) { fieldMessage = station.DisplayName + " request is already pending."; return; }
            if (!station.Unlocked)
            {
                fieldMessage = station.DisplayName + " is locked. The special reagent needs the two-Agent switch.";
                return;
            }
            if (!chemicalState.RequestSynthesis(station.Id))
            {
                fieldMessage = station.DisplayName + " synthesis request was not accepted.";
                return;
            }
            station.WaitingForHacker = true;
            fieldMessage = station.DisplayName + " request sent. Tab to Hacker view and authorize it.";
        }

        public int GetChemicalInputProgress(string id) => UseRemoteState
            ? remoteSnapshot.Stations?.FirstOrDefault(item=>item.Id==id)?.Progress ?? 0 : chemicalState.GetInputProgress(id);

        private void BeginEscapeWhenReady()
        {
            if (MissionComplete && !RedAlert) alertDirector.AddRaw(AlertState.Maximum);
        }

        public void ConfirmChemical(PrototypeChemicalStation station)
        {
            if (station == null || !IsRequiredChemical(station.Id)) return;
            if (!chemicalState.AuthorizeSynthesis(station.Id)) return;
            station.WaitingForHacker = false;
            station.AwaitingInput = true;
            fieldMessage = station.DisplayName + " authorized. Read the sequence, then enter the reagents as the Field Agent.";
        }


        public IReadOnlyList<ChemicalReagent> GetRecipeForHacker(PrototypeChemicalStation station) => HackerView
            ? chemicalState.GetRecipe(station.Id)
            : Array.Empty<ChemicalReagent>();

        // Offline training shows the sequence; online keeps the Hacker-only asymmetry.
        public IReadOnlyList<ChemicalReagent> GetRecipeForTraining(PrototypeChemicalStation station) => station == null || !OfflineLocalTools
            ? Array.Empty<ChemicalReagent>()
            : chemicalState.GetRecipe(station.Id);

        // BP-11: a terminal request is accepted by solving a short sequence lock. Only the authority
        // (offline, or the online host who is the Hacker) can open, answer or expire it. Chemistry
        // authorization stays a separate, direct path.
        public HackingPuzzleState Puzzle { get; } = new();
        private readonly System.Random puzzleCodes = new();
        public string PuzzleComputerId => UseRemoteState ? remoteSnapshot.PuzzleComputerId : Puzzle.TargetId;

        public bool BeginHackPuzzle(PrototypeComputer computer)
        {
            if (computer == null || !SimulationAuthority || MissionFailed || EscapeComplete) return false;
            if (GetQueuePosition(computer.Id) == 0)
            {
                fieldMessage = computer.DisplayName + " has no pending request.";
                return false;
            }
            if (ActiveHack != null)
            {
                fieldMessage = "Another hack is still processing. " + computer.DisplayName + " stays queued.";
                return false;
            }
            if (!Puzzle.Begin(computer.Id, puzzleCodes.Next()))
            {
                fieldMessage = "Finish or abort the open sequence lock first.";
                return false;
            }
            fieldMessage = "SEQUENCE LOCK // " + computer.DisplayName + ": the Hacker is entering the code.";
            return true;
        }

        public PuzzleResult SubmitPuzzleSymbol(PuzzleSymbol symbol)
        {
            if (!SimulationAuthority || !Puzzle.Active) return PuzzleResult.Rejected;
            PrototypeComputer computer = Computers.Find(item => item.Id == Puzzle.TargetId);
            PuzzleResult result = Puzzle.Submit(symbol);
            if (result == PuzzleResult.Wrong)
                fieldMessage = $"SEQUENCE LOCK // wrong symbol rejected, entry reset. Mistakes {Puzzle.Mistakes}/{HackingPuzzleState.MaxMistakes}.";
            else if (result == PuzzleResult.Failed) FailHackPuzzle(computer, "too many wrong symbols");
            else if (result == PuzzleResult.Solved) SelectHack(computer);
            return result;
        }

        public void CancelHackPuzzle()
        {
            if (!SimulationAuthority || !Puzzle.Active) return;
            Puzzle.Cancel();
            fieldMessage = "SEQUENCE LOCK // aborted. The request stays queued.";
        }

        private void UpdateHackPuzzle(float deltaTime)
        {
            string targetId = Puzzle.TargetId;
            if (Puzzle.Tick(deltaTime)) FailHackPuzzle(Computers.Find(item => item.Id == targetId), "timed out");
        }

        // A failed lock costs alert. The request drops to the back of the queue, and after
        // MaxFailedLocks it is removed, so a request can never loop forever.
        private void FailHackPuzzle(PrototypeComputer computer, string reason)
        {
            if (computer == null) return;
            if (Puzzle.RegisterFailure(computer.Id) >= HackingPuzzleState.MaxFailedLocks)
            {
                hackingQueueState.CancelPending(computer.Id);
                computer.Queued = false;
                Puzzle.ClearFailures(computer.Id);
                fieldMessage = $"SEQUENCE LOCK failed ({reason}). {computer.DisplayName} request dropped: request it again at the terminal.";
            }
            else
            {
                hackingQueueState.MoveToBack(computer.Id);
                fieldMessage = $"SEQUENCE LOCK failed ({reason}). {computer.DisplayName} moved to the back of the queue.";
            }
            ReportIncident(AlertIncidentType.SecurityFailure);
        }

        private void ReadPuzzleKeys(Keyboard keyboard)
        {
            if (keyboard == null || !HackerView || MenuOpen || !Puzzle.Active) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SubmitPuzzleSymbol(PuzzleSymbol.Circle);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SubmitPuzzleSymbol(PuzzleSymbol.Triangle);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SubmitPuzzleSymbol(PuzzleSymbol.Square);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) SubmitPuzzleSymbol(PuzzleSymbol.Cross);
        }

        public void SubmitChemicalInput(PrototypeChemicalStation station, ChemicalReagent reagent)
        {
            if (station == null || !IsRequiredChemical(station.Id)) return;
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.SubmitChemical, station.Id, (int)reagent) == true) return;
            ChemicalInputResult result = chemicalState.SubmitInput(station.Id, reagent);
            if (result == ChemicalInputResult.Rejected) return;
            if (result == ChemicalInputResult.Failed)
            {
                ReportIncident(AlertIncidentType.ChemistryFailure);
                fieldMessage = station.DisplayName + " rejected the sequence; progress reset.";
                return;
            }

            if (result == ChemicalInputResult.Completed)
            {
                station.AwaitingInput = false;
                station.ReadyToCarry = true;
                fieldMessage = station.DisplayName + " synthesized. Interact to carry.";
                return;
            }

            fieldMessage = station.DisplayName + " accepted reagent.";
        }

        public void PickUpChemical(PrototypeChemicalStation station)
        {
            if (station == null || !IsRequiredChemical(station.Id)) return;
            if (CarryingChemical)
            {
                fieldMessage = "You already carry a container. Deliver it at Dispatch first.";
                return;
            }
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.PickUpChemical, station.Id) == true) return;
            if (!chemicalState.PickUp(station.Id, commandAgentId ?? AgentId))
            {
                fieldMessage = station.DisplayName + " is not ready to carry.";
                return;
            }
            station.ReadyToCarry = false;
            station.InTransit = true;
            if (commandAgentId == null) Agent.SetMovementMultiplier(0.45f);
            fieldMessage = "Carrying " + station.DisplayName + ". Deliver to extraction.";
        }

        public void DeliverChemical()
        {
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.DeliverChemical) == true) return;
            if (!CarryingChemical) return;
            string deliveredId = chemicalState.DeliverCarried(commandAgentId ?? AgentId);
            PrototypeChemicalStation station = Stations.Find(s => s.Id == deliveredId);
            station.Completed = true;
            station.InTransit = false;
            station.ReadyToCarry = false;
            objectiveState.CompleteChemical(station.Id);
            BeginEscapeWhenReady();
            Agent.SetMovementMultiplier(1f);
            fieldMessage = "Chemical delivered.";
        }

        public void ActivateConsole(bool left, string agentId = "agent-local-01")
        {
            if (!Plan.RequiresTwoAgents) { fieldMessage = "Biometric consoles are not required in the short mission."; return; }
            string consoleId = left ? "console-left" : "console-right";
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.ActivateConsole, consoleId) == true) return;
            if (!twoManSwitchState.Activate(consoleId, agentId, Time.timeAsDouble))
            {
                fieldMessage = $"Two-Man Switch requires different Agents and consoles within {Difficulty.synchronizationSeconds:0.#} seconds.";
                return;
            }

            if (left) LeftConsoleActive = true; else RightConsoleActive = true;
        }

        public void BreakCarriedChemical()
        {
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.BreakChemical) == true) return;
            string brokenId = chemicalState.BreakCarried(commandAgentId ?? AgentId);
            if (brokenId == null) return;
            PrototypeChemicalStation station = Stations.Find(item => item.Id == brokenId);
            station.ReadyToCarry = false;
            station.InTransit = false;
            station.AwaitingInput = false;
            station.WaitingForHacker = false;
            Agent.SetMovementMultiplier(1f);
            Vector3 origin = commandAgentId != null && remoteAgents.TryGetValue(commandAgentId, out GameObject carrier)
                ? carrier.transform.position : Agent.transform.position;
            ReportNoise(origin, 1f);
            fieldMessage = station.DisplayName + " broke during transport.";
        }

        private void HandleTwoManSwitchCompleted()
        {
            fieldMessage = "Two-Man Switch complete. Maximum-purity station unlocked.";
            chemicalState.Unlock("chemical-special");
            Stations.Find(s => s.Id == "chemical-special").Unlocked = true;
        }

        private void HandleTwoManSwitchReset()
        {
            LeftConsoleActive = false;
            RightConsoleActive = false;
        }

        private void CreateLayoutObjects()
        {
            foreach (LaboratoryItemDefinition item in Layout.Items)
            {
                switch (item.Kind)
                {
                    case LaboratoryItemKind.Door: CreateDoor(item); break;
                    case LaboratoryItemKind.Computer: CreateComputer(item); break;
                    case LaboratoryItemKind.ChemicalStation: CreateStation(item); break;
                    case LaboratoryItemKind.Extraction: CreateExtraction(item); break;
                    case LaboratoryItemKind.BiometricConsole: CreateConsole(item); break;
                    case LaboratoryItemKind.SecurityCamera: CreateCamera(item); break;
                }
            }
            CreateExitAirlock();
        }

        // BP-05: walls, roof and a two-leaf door in the Dispatch corner. Built before the NavMesh,
        // so guards never path into the chamber. The room's own walls close the other two sides.
        private void CreateExitAirlock()
        {
            LaboratoryRoomDefinition dispatch = Layout.Rooms.FirstOrDefault(room => room.Purpose == LaboratoryRoomPurpose.Dispatch);
            dispatchCentre = dispatch != null ? dispatch.Center : ExtractionPosition;
            Vector3 c = dispatchCentre;
            Color wall = new(.24f, .29f, .33f);
            float west = ExitAirlockRules.WestOffset, east = ExitAirlockRules.EastOffset;
            float doorZ = ExitAirlockRules.DoorOffsetZ, south = ExitAirlockRules.SouthOffset;
            float half = ExitAirlockRules.DoorWidth * .5f;
            Vector3 door = ExitAirlockRules.DoorPosition(c);
            float doorX = door.x - c.x;

            CreateAirlockSolid("Exit airlock side wall", c + new Vector3(west, 1.6f, (doorZ + south) * .5f), new Vector3(.25f, 3.2f, doorZ - south), wall);
            CreateAirlockSolid("Exit airlock front left", c + new Vector3((west + doorX - half) * .5f, 1.6f, doorZ), new Vector3(doorX - half - west, 3.2f, .25f), wall);
            CreateAirlockSolid("Exit airlock front right", c + new Vector3((doorX + half + east) * .5f, 1.6f, doorZ), new Vector3(east - doorX - half, 3.2f, .25f), wall);
            CreateAirlockSolid("Exit airlock header", c + new Vector3(doorX, 3f, doorZ), new Vector3(ExitAirlockRules.DoorWidth, .4f, .25f), wall);
            CreateAirlockSolid("Exit airlock roof", c + new Vector3((west + east) * .5f, 3.28f, (doorZ + south) * .5f),
                new Vector3(east - west + .25f, .16f, doorZ - south + .25f), new Color(.14f, .17f, .19f))
                .AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            GameObject root = CreateAirlockSolid("Dispatch exit airlock", door + Vector3.up * 1.4f,
                new Vector3(ExitAirlockRules.DoorWidth, 2.8f, .18f), wall);
            root.GetComponent<Renderer>().enabled = false;
            Color leaf = new(.12f, .17f, .2f);
            Transform left = CreatePart(root, "Exit leaf left", new Vector3(-half * .5f, 0f, 0f), new Vector3(half - .02f, 2.78f, .12f), leaf).transform;
            Transform right = CreatePart(root, "Exit leaf right", new Vector3(half * .5f, 0f, 0f), new Vector3(half - .02f, 2.78f, .12f), leaf).transform;
            Color locked = new(.94f, .31f, .27f), open = new(.45f, .89f, .6f);
            Renderer lamp = CreatePart(root, "Exit state lamp", new Vector3(0f, 1.52f, .16f), new Vector3(1.6f, .1f, .06f), locked, true);
            CreatePart(root, "Exit floor strip", new Vector3(0f, -1.37f, .5f), new Vector3(2.2f, .03f, .14f), open, true);

            GameObject sign = new("Exit airlock sign", typeof(TextMeshPro));
            sign.transform.SetPositionAndRotation(door + new Vector3(0f, 3.55f, .16f), Quaternion.LookRotation(Vector3.back));
            TextMeshPro text = sign.GetComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 3f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(4f, .7f);

            ExitDoor = root.AddComponent<PrototypeExitDoor>();
            ExitDoor.Id = "exit-airlock"; ExitDoor.DisplayName = "Exit airlock"; ExitDoor.Kind = PrototypeKind.ExitDoor;
            ExitDoor.Configure(left, right, lamp, PartMaterial(locked, true), PartMaterial(open, true), text);
        }

        private static GameObject CreateAirlockSolid(string name, Vector3 position, Vector3 size, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = PartMaterial(color, false);
            return go;
        }

        private void CreateGuards()
        {
            LaboratoryContent fallback = null;
            if (content == null) { fallback = ScriptableObject.CreateInstance<LaboratoryContent>(); fallback.InitializeDefault(); }
            foreach (GuardRoute route in (content != null ? content : fallback).Guards)
                CreateGuard(route.id, route.displayName, route.role, (Vector3[])route.waypoints.Clone(), route.color);
            if (fallback != null) Destroy(fallback);
        }

        private void CreateDoor(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.yellow);
            RuntimeModelVisual.TryAdd(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Platforms/Door_Frame_Square", "Door Frame", .96f, true);
            PrototypeDoor door = go.AddComponent<PrototypeDoor>(); door.Id = item.Id; door.DisplayName = item.DisplayName; door.Kind = PrototypeKind.Door; door.ClosedScale = item.Scale; Doors.Add(door);
            NavMeshModifier modifier = go.AddComponent<NavMeshModifier>(); modifier.ignoreFromBuild = true;
            NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box; obstacle.size = Vector3.one; obstacle.carving = true; obstacle.carveOnlyStationary = true;
        }
        private void CreateComputer(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.cyan);
            go.GetComponent<Renderer>().enabled = false;
            Renderer screen = BuildWorkstation(go);
            PrototypeComputer pc = go.AddComponent<PrototypeComputer>(); pc.Id = item.Id; pc.DisplayName = item.DisplayName; pc.Kind = PrototypeKind.Computer; pc.Screen = screen; Computers.Add(pc);
        }

        // BP-09: a real workstation at the terminal instead of a recoloured cube.
        // The gameplay collider on the root stays as the interaction target.
        private Renderer BuildWorkstation(GameObject root)
        {
            Color shell = new(.16f, .2f, .22f);
            Color trim = new(.28f, .34f, .37f);
            CreatePart(root, "Desk top", new Vector3(0f, -.26f, 0f), new Vector3(1.3f, .07f, .72f), shell);
            CreatePart(root, "Desk leg left", new Vector3(-.56f, -.54f, 0f), new Vector3(.08f, .56f, .62f), shell);
            CreatePart(root, "Desk leg right", new Vector3(.56f, -.54f, 0f), new Vector3(.08f, .56f, .62f), shell);
            CreatePart(root, "Desk modesty panel", new Vector3(0f, -.42f, .34f), new Vector3(1.2f, .34f, .04f), trim);
            CreatePart(root, "Monitor stand", new Vector3(0f, -.04f, -.18f), new Vector3(.09f, .32f, .07f), trim);
            CreatePart(root, "Monitor body", new Vector3(0f, .24f, -.18f), new Vector3(.72f, .46f, .06f), new Color(.08f, .1f, .11f));
            Renderer screen = CreatePart(root, "Terminal screen", new Vector3(0f, .24f, -.14f), new Vector3(.64f, .38f, .02f),
                new Color(.18f, .55f, .65f), true);
            CreatePart(root, "Keyboard", new Vector3(0f, -.21f, .12f), new Vector3(.6f, .03f, .22f), new Color(.1f, .12f, .13f));
            CreatePart(root, "Tower", new Vector3(-.52f, -.2f, -.2f), new Vector3(.22f, .6f, .42f), shell);
            CreatePart(root, "Tower light", new Vector3(-.52f, .04f, .02f), new Vector3(.06f, .05f, .03f), new Color(.3f, .85f, 1f), true);
            return screen;
        }

        // One shared material cache for all procedural lab and equipment parts.
        private static readonly Dictionary<(Color, bool), Material> partMaterials = new();

        private static Material PartMaterial(Color color, bool emissive)
        {
            if (partMaterials.TryGetValue((color, emissive), out Material cached)) return cached;
            Material material = new(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .38f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.3f);
            }
            partMaterials[(color, emissive)] = material;
            return material;
        }

        private static Renderer CreatePart(GameObject root, string name, Vector3 worldOffset, Vector3 worldSize, Color color, bool emissive = false)
        {
            Vector3 scale = root.transform.lossyScale;
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = new Vector3(worldOffset.x / Mathf.Max(.01f, scale.x),
                worldOffset.y / Mathf.Max(.01f, scale.y), worldOffset.z / Mathf.Max(.01f, scale.z));
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = new Vector3(worldSize.x / Mathf.Max(.01f, scale.x),
                worldSize.y / Mathf.Max(.01f, scale.y), worldSize.z / Mathf.Max(.01f, scale.z));
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = PartMaterial(color, emissive);
            return renderer;
        }
        private void CreateStation(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, new Color(.7f,.2f,1f));
            go.GetComponent<Renderer>().enabled = false;
            RuntimeModelVisual.TryApply(go, "SourcePacks/KenneyFactory/Models/FBX format/machine");
            // Housing, hazard base and status bar make the container readable as equipment.
            CreatePart(go, "Station base", new Vector3(0f, -.68f, 0f), new Vector3(1.5f, .16f, 1.5f), new Color(.18f, .21f, .23f));
            CreatePart(go, "Station base stripe", new Vector3(0f, -.58f, .76f), new Vector3(1.4f, .05f, .04f), new Color(.85f, .6f, .2f), true);
            CreatePart(go, "Station hood", new Vector3(0f, .74f, 0f), new Vector3(1.2f, .09f, 1.2f), new Color(.2f, .24f, .27f));
            CreatePart(go, "Station status bar", new Vector3(0f, .84f, .58f), new Vector3(.7f, .04f, .05f), new Color(.65f, .4f, 1f), true);
            PrototypeChemicalStation station = go.AddComponent<PrototypeChemicalStation>(); station.Id=item.Id; station.DisplayName=item.DisplayName; station.Kind = PrototypeKind.ChemicalStation; station.Unlocked=item.InitiallyAvailable; Stations.Add(station);
            CreateContainerSign(item);
        }

        // World label so a container is recognizable from the doorway, not only when aimed at.
        private static void CreateContainerSign(LaboratoryItemDefinition item)
        {
            GameObject sign = new(item.DisplayName + " container label", typeof(TextMeshPro));
            Vector3 position = item.Position + Vector3.up * 2.05f;
            Vector3 facing = new Vector3(0f, 0f, item.Position.z > 0f ? -1f : 1f);
            sign.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
            TextMeshPro text = sign.GetComponent<TextMeshPro>();
            text.text = "CONTAINER // " + item.DisplayName.ToUpperInvariant();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = .42f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.color = new Color(.86f, .62f, 1f);
            text.rectTransform.sizeDelta = new Vector2(6f, .8f);
        }
        private void CreateExtraction(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.green);
            go.GetComponent<Renderer>().enabled = false;
            RuntimeModelVisual.TryApply(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Crate3");
            // BP-05 / BP-09: a marked pad, two beacons and a gantry read as an extraction point.
            CreatePart(go, "Extraction pad", new Vector3(0f, -.68f, 0f), new Vector3(2.6f, .06f, 2.6f), new Color(.16f, .3f, .22f));
            CreatePart(go, "Pad marker north", new Vector3(0f, -.64f, 1.2f), new Vector3(2.4f, .03f, .1f), new Color(.35f, 1f, .5f), true);
            CreatePart(go, "Pad marker south", new Vector3(0f, -.64f, -1.2f), new Vector3(2.4f, .03f, .1f), new Color(.35f, 1f, .5f), true);
            CreatePart(go, "Beacon left", new Vector3(-1.3f, .3f, 1.3f), new Vector3(.16f, 1.9f, .16f), new Color(.22f, .26f, .28f));
            CreatePart(go, "Beacon right", new Vector3(1.3f, .3f, 1.3f), new Vector3(.16f, 1.9f, .16f), new Color(.22f, .26f, .28f));
            CreatePart(go, "Beacon lamp left", new Vector3(-1.3f, 1.26f, 1.3f), new Vector3(.2f, .18f, .2f), new Color(.35f, 1f, .5f), true);
            CreatePart(go, "Beacon lamp right", new Vector3(1.3f, 1.26f, 1.3f), new Vector3(.2f, .18f, .2f), new Color(.35f, 1f, .5f), true);
            CreatePart(go, "Gantry beam", new Vector3(0f, 2.1f, 1.3f), new Vector3(2.8f, .14f, .18f), new Color(.24f, .28f, .3f));
            extraction = go.AddComponent<PrototypeExtraction>(); extraction.Id = item.Id; extraction.DisplayName = item.DisplayName; extraction.Kind = PrototypeKind.Extraction;
        }
        private void CreateConsole(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.blue);
            go.GetComponent<Renderer>().enabled = false;
            // BP-09: a biometric console with a screen and a hand scanner.
            CreatePart(go, "Console body", new Vector3(0f, -.42f, 0f), new Vector3(1.3f, .8f, .9f), new Color(.18f, .22f, .25f));
            CreatePart(go, "Console screen", new Vector3(0f, .18f, -.28f), new Vector3(.9f, .48f, .05f), new Color(.25f, .6f, .95f), true);
            CreatePart(go, "Console hand plate", new Vector3(0f, -.02f, .42f), new Vector3(.42f, .05f, .32f), new Color(.15f, .4f, .5f));
            CreatePart(go, "Console scanner light", new Vector3(0f, .02f, .42f), new Vector3(.32f, .02f, .2f), new Color(.4f, .9f, 1f), true);
            PrototypeBiometricConsole console = go.AddComponent<PrototypeBiometricConsole>(); console.Id = item.Id; console.DisplayName = item.DisplayName; console.Kind = PrototypeKind.BiometricConsole; console.IsLeft = item.Id == "console-left";
        }
        private void CreateGuard(string id, string name, GuardRole role, Vector3[] path, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.name=name; go.transform.position=path[0]+Vector3.up; Paint(go.GetComponent<Renderer>(), color);
            // BP-09: visible humanoid guard child objects. The capsule collider, root, NavMeshAgent
            // and every AI/network field stay exactly as they are.
            GuardVisual.Build(go, color);
            PrototypeGuard guard=go.AddComponent<PrototypeGuard>(); guard.Configure(id, name, role, path, Agent); Guards.Add(guard);
        }
        private void CreateCamera(LaboratoryItemDefinition item)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=item.DisplayName; go.transform.SetPositionAndRotation(item.Position,item.Rotation); go.transform.localScale=item.Scale; Paint(go.GetComponent<Renderer>(), Color.white);
            go.GetComponent<Renderer>().enabled = false;
            CreatePart(go, "Camera housing", Vector3.zero, new Vector3(1.4f, .8f, 1.1f), new Color(.2f, .24f, .26f));
            CreatePart(go, "Camera hood", new Vector3(0f, .5f, .2f), new Vector3(1.5f, .1f, 1.3f), new Color(.14f, .17f, .19f));
            CreatePart(go, "Camera lens", new Vector3(0f, 0f, .62f), new Vector3(.5f, .5f, .08f), new Color(.6f, .85f, 1f), true);
            CreatePart(go, "Camera mount", new Vector3(0f, .8f, -.2f), new Vector3(.2f, .7f, .2f), new Color(.24f, .28f, .3f));
            Camera feedCamera=go.AddComponent<Camera>(); feedCamera.fieldOfView=70f; feedCamera.enabled=false;
            // Clip past the camera's own housing and lens, or the lens fills the Hacker's feed.
            feedCamera.nearClipPlane = .9f; // the parts above are sized in metres and reach 0.85 m ahead
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                feedCamera.targetTexture=new RenderTexture(256,144,16);
            else
                feedCamera.enabled=false;
            PrototypeCamera camera=go.AddComponent<PrototypeCamera>(); camera.Id=item.Id; camera.Feed=feedCamera.targetTexture; camera.FeedCamera=feedCamera; cameras.Add(camera);
        }
        private GameObject CreateVisual(LaboratoryItemDefinition item, Color color)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=item.DisplayName; go.transform.SetPositionAndRotation(item.Position, item.Rotation); go.transform.localScale=item.Scale; Paint(go.GetComponent<Renderer>(), color); return go;
        }

        private void Paint(Renderer renderer, Color color)
        {
            if (!generatedMaterials.TryGetValue(color, out Material material))
            {
                Material template = Resources.Load<Material>("BlindProtocol/GreyboxLit");
                material = new Material(template != null ? template : renderer.sharedMaterial) { color = color };
                generatedMaterials.Add(color, material);
            }
            renderer.sharedMaterial = material;
        }

        public GameplaySnapshot CaptureGameplaySnapshot(ulong revision, MultiplayerAuthoritySnapshot authority, TransformSnapshot[] agents)
        {
            return new GameplaySnapshot
            {
                Revision = revision,
                DifficultyName = DifficultyName,
                Variant = plan.Variant,
                Alert = alertDirector.Value,
                RedAlert = alertDirector.IsRedAlert,
                CompletedPcs = objectiveState.CompletedComputers,
                CompletedChemicals = objectiveState.CompletedChemicals,
                RequiredPcs = objectiveState.RequiredComputers,
                RequiredChemicals = objectiveState.RequiredChemicals,
                MissionComplete = objectiveState.IsComplete,
                FieldMessage = fieldMessage,
                ActiveHackId = ActiveHack?.Id,
                PendingHackIds = hackingQueueState.Pending.Select(item => item.ComputerId).ToArray(),
                PuzzleComputerId = Puzzle.TargetId,
                ActiveHackProgress = ActiveHackProgress,
                ActiveHackRisk = ActiveHackRisk,
                CarryingChemical = chemicalState.CarriedChemicalId != null,
                CarryingId = chemicalState.CarriedChemicalId,
                ChemicalBreakageCount = chemicalState.BreakageCount,
                LeftConsoleActive = LeftConsoleActive,
                RightConsoleActive = RightConsoleActive,
                SwitchComplete = twoManSwitchState.IsComplete,
                EscapeActive = escapeState.Active,
                EscapeComplete = escapeState.Complete,
                EscapeRemaining = escapeState.RemainingSeconds(Time.timeAsDouble),
                MissionFailed = escapeState.Failed,
                FailureReason = escapeState.FailureReason,
                CampaignComplete = campaign.Complete,
                MissionSeconds = MissionSeconds,
                Doors = Doors.Select(item => new WorldObjectSnapshot { Id = item.Id, A = item.IsOpen }).ToArray(),
                Computers = Computers.Select(item => new WorldObjectSnapshot { Id = item.Id, A = item.Queued, B = item.Completed }).ToArray(),
                Stations = Stations.Select(item => new WorldObjectSnapshot { Id = item.Id, A = item.Unlocked, B = item.WaitingForHacker, C = item.ReadyToCarry, D = item.Completed, E = item.AwaitingInput, F = item.InTransit, Progress=chemicalState.GetInputProgress(item.Id) }).ToArray(),
                Guards = Guards.Select(item => new TransformSnapshot { Id = item.Id, Position = item.transform.position, Yaw = item.transform.eulerAngles.y, State = (int)item.State }).ToArray(),
                Agents = agents ?? Array.Empty<TransformSnapshot>(),
                Authority = authority
            };
        }

        public void ApplyGameplaySnapshot(GameplaySnapshot snapshot)
        {
            if (snapshot == null || (remoteSnapshot != null && snapshot.Revision <= remoteSnapshot.Revision)) return;
            remoteSnapshot = snapshot;
            if (snapshot.RedAlert) redAlertFeedback.Activate();
            else if (redAlertFeedback.Active) redAlertFeedback.ResetFeedback();
            Agent.SetMovementMultiplier(snapshot.CarryingChemical ? .45f : 1f);
            ActiveHackProgress = snapshot.ActiveHackProgress;
            ActiveHackRisk = snapshot.ActiveHackRisk;
            LeftConsoleActive = snapshot.LeftConsoleActive;
            RightConsoleActive = snapshot.RightConsoleActive;
            foreach (WorldObjectSnapshot state in snapshot.Doors ?? Array.Empty<WorldObjectSnapshot>())
            {
                PrototypeDoor item = Doors.Find(candidate => candidate.Id == state.Id);
                item?.SetOpen(state.A);
            }
            foreach (WorldObjectSnapshot state in snapshot.Computers ?? Array.Empty<WorldObjectSnapshot>())
            {
                PrototypeComputer item = Computers.Find(candidate => candidate.Id == state.Id);
                if (item == null) continue;
                item.Queued = state.A;
                item.Completed = state.B;
            }
            foreach (WorldObjectSnapshot state in snapshot.Stations ?? Array.Empty<WorldObjectSnapshot>())
            {
                PrototypeChemicalStation item = Stations.Find(candidate => candidate.Id == state.Id);
                if (item == null) continue;
                item.Unlocked = state.A;
                item.WaitingForHacker = state.B;
                item.ReadyToCarry = state.C;
                item.Completed = state.D;
                item.AwaitingInput = state.E;
                item.InTransit = state.F;
            }
            foreach (TransformSnapshot state in snapshot.Guards ?? Array.Empty<TransformSnapshot>())
            {
                PrototypeGuard guard = Guards.Find(candidate => candidate.Id == state.Id);
                if (guard == null) continue;
                guard.enabled = false;
                guard.Locomotion.Agent.enabled = false;
                if (!guard.TryGetComponent(out RemoteAgentPresentation smoothing)) smoothing = guard.gameObject.AddComponent<RemoteAgentPresentation>();
                smoothing.SetSnapshot(state.Position, state.Yaw);
                guard.ApplyRemoteState((GuardState)state.State);
            }
            ApplyRemoteAgentRepresentations(snapshot.Agents);
        }

        public void ApplyRemoteAgentRepresentations(TransformSnapshot[] agents)
        {
            HashSet<string> active = new(StringComparer.Ordinal);
            string localId = MultiplayerSessionController.Instance?.LocalPlayerId;
            foreach (TransformSnapshot state in agents ?? Array.Empty<TransformSnapshot>())
            {
                if (state.Id == localId) continue;
                active.Add(state.Id);
                if (!remoteAgents.TryGetValue(state.Id, out GameObject visual))
                {
                    visual = new GameObject("Remote Agent");
                    visual.name = "Remote Agent " + state.Id;
                    visual.AddComponent<RemoteAgentPresentation>();
                    CharacterController body = visual.AddComponent<CharacterController>();
                    body.height = 1.8f; body.radius = .35f; body.center = Vector3.up * .9f;
                    GameObject model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    model.transform.SetParent(visual.transform, false);
                    model.transform.localPosition = Vector3.up * .9f;
                    model.transform.localScale = new Vector3(.65f,.9f,.65f);
                    model.GetComponent<Collider>().enabled = false;
                    Paint(model.GetComponent<Renderer>(), new Color(.2f,.7f,1f));
                    GameObject view = new("Proxy Vision");
                    view.transform.SetParent(visual.transform,false);
                    view.transform.localPosition = Vector3.up * 1.6f;
                    view.AddComponent<Camera>().enabled = false;
                    view.AddComponent<Light>();
                    view.AddComponent<AgentFlashlight>().enabled = false;
                    visual.AddComponent<AgentController>().enabled = false;
                    remoteAgents.Add(state.Id, visual);
                }
                visual.GetComponent<RemoteAgentPresentation>().SetSnapshot(state.Position, state.Yaw);
                CharacterController proxyBody = visual.GetComponent<CharacterController>();
                proxyBody.height = state.Crouching ? 1.1f : 1.8f;
                proxyBody.center = Vector3.up * proxyBody.height * .5f;
                visual.GetComponentInChildren<AgentFlashlight>().SetState(state.Flashlight);
            }
            foreach (string id in remoteAgents.Keys.Where(id => !active.Contains(id)).ToArray())
            {
                Destroy(remoteAgents[id]);
                remoteAgents.Remove(id);
            }
        }

        private void OnDestroy()
        {
            if (Agent != null) Agent.HardCollision -= BreakCarriedChemical;
            foreach (Material material in generatedMaterials.Values) if (material != null) Destroy(material);
            generatedMaterials.Clear();
            if (ownsMissionConfiguration && missionConfiguration != null) Destroy(missionConfiguration);
            if (Instance == this) Instance = null;
        }

    }
}
