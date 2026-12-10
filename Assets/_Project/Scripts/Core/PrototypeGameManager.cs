using System;
using System.Collections.Generic;
using System.Linq;
using BlindProtocol.Multiplayer;
using BlindProtocol.Player;
using BlindProtocol.UI;
using UnityEngine;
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
        public bool FieldInputAllowed => !HackerView && !MenuOpen && !EscapeComplete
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
        public Vector3 ExtractionPosition => extraction != null ? extraction.transform.position : Vector3.zero;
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
            if (keyboard != null && LocalRoleRules.CanToggleHackerView(online, MenuOpen) && keyboard.tabKey.wasPressedThisFrame)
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
            bool requested = hackingQueueState.Pending.Any(request => request.ComputerId == computer.Id);
            return TerminalStateRules.Phase(IsRequiredComputer(computer.Id), computer.Completed, ActiveHack == computer, requested);
        }

        public int GetQueuePosition(string computerId)
        {
            for (int index = 0; index < hackingQueueState.Pending.Count; index++)
                if (hackingQueueState.Pending[index].ComputerId == computerId) return index + 1;
            return 0;
        }

        // One description drives the agent prompt, the HUD and the tutorial text.
        public string DescribeChemicalStation(PrototypeChemicalStation station)
        {
            if (station == null) return string.Empty;
            if (!IsRequiredChemical(station.Id))
                return station.DisplayName + (Plan.Variant == MissionVariant.Short ? " // FULL MISSION ONLY" : " // NOT REQUIRED IN THIS MISSION");
            if (station.Completed) return station.DisplayName + " // DELIVERED // OBJECTIVE COMPLETE";
            if (station.InTransit) return station.DisplayName + " // CONTAINER IN TRANSIT // DELIVER AT DISPATCH";
            if (station.ReadyToCarry) return "[" + BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Interact) + "] CARRY CONTAINER // " + station.DisplayName;
            if (station.AwaitingInput)
                return station.DisplayName + " // AUTHORIZED // " + chemicalState.GetInputProgress(station.Id) + " OF " + chemicalState.GetRecipe(station.Id).Count + " REAGENTS ENTERED";
            if (station.WaitingForHacker) return station.DisplayName + " // SYNTHESIS REQUEST PENDING // HACKER MUST AUTHORIZE";
            if (!station.Unlocked) return station.DisplayName + " // LOCKED // SPECIAL REAGENT NEEDS THE TWO-AGENT SWITCH";
            return "[" + BlindProtocol.Player.GameplayInput.Label(BlindProtocol.Player.GameplayControl.Interact) + "] REQUEST SYNTHESIS // " + station.DisplayName;
        }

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
                foreach (PrototypeGuard guard in Guards) { guard.enabled = true; guard.Locomotion.Agent.enabled = true; }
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

        public bool TryCompleteEscape()
        {
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.CompleteEscape) == true) return false;
            if (MultiplayerSessionController.Instance?.HasSession == true && !MultiplayerSessionController.Instance.AreAgentsAtExtraction)
            { fieldMessage=Plan.RequiresTwoAgents ? "Full extraction requires at least two Field Agents and everyone at Dispatch. Reconnect missing players or start a new mission."
                : "Extraction requires the Field Agent at Dispatch."; return false; }
            if (!escapeState.TryComplete(MissionComplete))
            {
                if (escapeState.Active) fieldMessage = "Extraction locked until all objectives are complete.";
                return false;
            }

            fieldMessage = "ESCAPE COMPLETE";
            RefreshInputOwnership();
            foreach (PrototypeGuard guard in Guards) guard.Locomotion.Agent.isStopped = true;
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
            computer.Queued = false;
            fieldMessage = computer.DisplayName + " request cancelled.";
        }

        public void SelectHack(PrototypeComputer computer)
        {
            if (!hackingQueueState.Activate(computer.Id)) return;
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
            ActiveHack.Completed = true;
            objectiveState.CompleteComputer(ActiveHack.Id);
            BeginEscapeWhenReady();
            fieldMessage = ActiveHack.DisplayName + " complete.";
            ActiveHack = null;
            ActiveHackProgress = 0f;
            ActiveHackRisk = 0f;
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

        public void Announce(string text) => fieldMessage = text ?? string.Empty;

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
            if (MultiplayerSessionController.Instance?.TryRouteAgentCommand(MultiplayerCommandType.PickUpChemical, station.Id) == true) return;
            if (!chemicalState.PickUp(station.Id, commandAgentId ?? AgentId)) return;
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
            RuntimeModelVisual.TryApply(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Computer");
            PrototypeComputer pc = go.AddComponent<PrototypeComputer>(); pc.Id = item.Id; pc.DisplayName = item.DisplayName; pc.Kind = PrototypeKind.Computer; Computers.Add(pc);
        }
        private void CreateStation(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, new Color(.7f,.2f,1f));
            RuntimeModelVisual.TryApply(go, "SourcePacks/KenneyFactory/Models/FBX format/machine");
            PrototypeChemicalStation station = go.AddComponent<PrototypeChemicalStation>(); station.Id=item.Id; station.DisplayName=item.DisplayName; station.Kind = PrototypeKind.ChemicalStation; station.Unlocked=item.InitiallyAvailable; Stations.Add(station);
        }
        private void CreateExtraction(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.green);
            RuntimeModelVisual.TryApply(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Crate3");
            extraction = go.AddComponent<PrototypeExtraction>(); extraction.Id = item.Id; extraction.DisplayName = item.DisplayName; extraction.Kind = PrototypeKind.Extraction;
        }
        private void CreateConsole(LaboratoryItemDefinition item)
        {
            GameObject go = CreateVisual(item, Color.blue);
            RuntimeModelVisual.TryApply(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Computer");
            PrototypeBiometricConsole console = go.AddComponent<PrototypeBiometricConsole>(); console.Id = item.Id; console.DisplayName = item.DisplayName; console.Kind = PrototypeKind.BiometricConsole; console.IsLeft = item.Id == "console-left";
        }
        private void CreateGuard(string id, string name, GuardRole role, Vector3[] path, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.name=name; go.transform.position=path[0]+Vector3.up; Paint(go.GetComponent<Renderer>(), color);
            PrototypeGuard guard=go.AddComponent<PrototypeGuard>(); guard.Configure(id, name, role, path, Agent); Guards.Add(guard);
        }
        private void CreateCamera(LaboratoryItemDefinition item)
        {
            GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=item.DisplayName; go.transform.SetPositionAndRotation(item.Position,item.Rotation); go.transform.localScale=item.Scale; Paint(go.GetComponent<Renderer>(), Color.white);
            RuntimeModelVisual.TryApply(go, "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Light_Floor");
            Camera feedCamera=go.AddComponent<Camera>(); feedCamera.fieldOfView=70f; feedCamera.enabled=false;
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
                guard.transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0, state.Yaw, 0));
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
