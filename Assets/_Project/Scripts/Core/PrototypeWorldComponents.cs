using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using BlindProtocol.Player;

namespace BlindProtocol.Core
{
    public enum GuardState { Patrol, Suspicious, Investigating, Chasing, RedAlert, Searching, ReturningToPatrol }
    public enum PrototypeKind { Door, Computer, ChemicalStation, Extraction, BiometricConsole, ExitDoor }

    public class PrototypeInteractable : MonoBehaviour
    {
        public string Id;
        public string DisplayName;
        public PrototypeKind Kind;
        protected static string InteractKey => GameplayInput.Label(GameplayControl.Interact);
        public virtual string Prompt => InteractKey + ": " + DisplayName;
        private MaterialPropertyBlock highlight;
        public void SetFocused(bool focused)
        {
            highlight ??= new MaterialPropertyBlock();
            foreach (Renderer visual in GetComponentsInChildren<Renderer>(true))
            {
                if (visual == null || !visual.enabled) continue;
                highlight.Clear();
                if (focused)
                {
                    Color baseColor = visual.sharedMaterial != null ? visual.sharedMaterial.color : Color.white;
                    highlight.SetColor("_BaseColor", Color.Lerp(baseColor, Color.white, .4f));
                    highlight.SetColor("_Color", Color.Lerp(baseColor, Color.white, .4f));
                }
                visual.SetPropertyBlock(highlight);
            }
        }

        public virtual void Interact()
        {
        }
    }

    public sealed class PrototypeDoor : PrototypeInteractable
    {
        public bool IsOpen { get; private set; }
        public Vector3 ClosedScale { get; set; }
        private Transform panel;
        private Renderer stateLamp;
        private AudioSource doorAudio;
        private AudioClip openClip;
        private AudioClip closeClip;

        private static readonly System.Collections.Generic.Dictionary<(Color, bool), Material> doorMaterials = new();

        // BP-09: the door is built from primitives at the real doorway size, so no oversized greybox
        // cube shows around the model. The gameplay collider and the NavMesh obstacle stay untouched.
        private static Material DoorMaterial(Color color, bool emissive)
        {
            if (doorMaterials.TryGetValue((color, emissive), out Material cached)) return cached;
            Material material = new(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .48f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.6f);
            }
            doorMaterials[(color, emissive)] = material;
            return material;
        }

        private GameObject DoorPart(string name, Vector3 worldOffset, Vector3 worldSize, Color color, bool emissive)
        {
            Vector3 scale = transform.lossyScale;
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = new Vector3(worldOffset.x / Mathf.Max(.01f, scale.x),
                worldOffset.y / Mathf.Max(.01f, scale.y), worldOffset.z / Mathf.Max(.01f, scale.z));
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = new Vector3(worldSize.x / Mathf.Max(.01f, scale.x),
                worldSize.y / Mathf.Max(.01f, scale.y), worldSize.z / Mathf.Max(.01f, scale.z));
            Collider partCollider = part.GetComponent<Collider>();
            if (partCollider != null) Object.Destroy(partCollider);
            part.GetComponent<Renderer>().sharedMaterial = DoorMaterial(color, emissive);
            return part;
        }

        private void Awake()
        {
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            Color steel = new(.3f, .36f, .4f);
            Color dark = new(.11f, .15f, .17f);
            DoorPart("Door jamb left", new Vector3(-1.52f, 0f, 0f), new Vector3(.18f, 3.3f, .42f), steel, false);
            DoorPart("Door jamb right", new Vector3(1.52f, 0f, 0f), new Vector3(.18f, 3.3f, .42f), steel, false);
            DoorPart("Door header", new Vector3(0f, 1.56f, 0f), new Vector3(3.24f, .18f, .42f), steel, false);
            DoorPart("Door threshold", new Vector3(0f, -1.6f, 0f), new Vector3(3f, .08f, .42f), dark, false);
            GameObject leaf = DoorPart("Sliding Panel", new Vector3(0f, -.02f, 0f), new Vector3(2.84f, 3.06f, .1f), dark, false);
            panel = leaf.transform;
            // Vertical seam and an edge strip make the leaf read as a powered sliding door.
            GameObject seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seam.name = "Panel seam";
            seam.transform.SetParent(leaf.transform, false);
            seam.transform.localPosition = Vector3.zero;
            seam.transform.localScale = new Vector3(.02f, .92f, 1.25f);
            Object.Destroy(seam.GetComponent<Collider>());
            seam.GetComponent<Renderer>().sharedMaterial = DoorMaterial(steel, false);
            DoorPart("Door sill light", new Vector3(0f, -1.5f, 0f), new Vector3(2.7f, .04f, .3f), new Color(.3f, .8f, 1f), true);
            stateLamp = DoorPart("Door state lamp", new Vector3(1.24f, 1.44f, .24f), new Vector3(.26f, .09f, .06f),
                new Color(.9f, .3f, .25f), true).GetComponent<Renderer>();
            GameObject sensor=new("Door interaction volume",typeof(BoxCollider));
            sensor.transform.SetParent(transform,false);
            sensor.GetComponent<BoxCollider>().isTrigger=true;
            doorAudio = gameObject.AddComponent<AudioSource>();
            doorAudio.playOnAwake = false;
            doorAudio.spatialBlend = .8f;
            doorAudio.maxDistance = 18f;
            openClip = Resources.Load<AudioClip>("BlindProtocol/Audio/doorOpen_000");
            closeClip = Resources.Load<AudioClip>("BlindProtocol/Audio/doorClose_000");
        }
        private void Update() => panel.localPosition=Vector3.MoveTowards(panel.localPosition,IsOpen?Vector3.right*1.05f:Vector3.zero,Time.deltaTime*2f);
        public override string Prompt => InteractKey + ": " + (IsOpen ? "Close " : "Open ") + DisplayName;
        public override void Interact() => PrototypeGameManager.Instance.ToggleDoorFromAgent(this);

        public bool Toggle(bool force = false)
        {
            if(IsOpen && !force)
                foreach(Collider collider in Physics.OverlapBox(transform.position,transform.lossyScale*.48f,transform.rotation,~0,QueryTriggerInteraction.Ignore))
                    if(collider is CharacterController || collider.GetComponentInParent<PrototypeGuard>()!=null)return false;
            IsOpen = !IsOpen;
            GetComponent<Collider>().enabled = !IsOpen;
            NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle != null) obstacle.enabled = !IsOpen;
            if (stateLamp != null)
                stateLamp.sharedMaterial = DoorMaterial(IsOpen ? new Color(.25f, .9f, .45f) : new Color(.9f, .3f, .25f), true);
            AudioClip clip = IsOpen ? openClip : closeClip;
            if (clip != null) doorAudio.PlayOneShot(clip);
            return true;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen != open) Toggle(true);
        }
    }

    public sealed class PrototypeComputer : PrototypeInteractable
    {
        public bool Queued;
        public bool Completed;

        // BP-09: the monitor follows the real terminal phase, so the state is visible in the world.
        public Renderer Screen { get; set; }
        private static readonly System.Collections.Generic.Dictionary<Color, Material> screenMaterials = new();
        private TerminalPhase lastScreenPhase = TerminalPhase.NotRequired;

        private static Material ScreenMaterial(Color color)
        {
            if (screenMaterials.TryGetValue(color, out Material cached)) return cached;
            Material material = new(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .65f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.4f);
            screenMaterials[color] = material;
            return material;
        }

        private void Update()
        {
            if (Screen == null || PrototypeGameManager.Instance == null) return;
            TerminalPhase phase = PrototypeGameManager.Instance.GetTerminalPhase(this);
            if (phase == lastScreenPhase) return;
            lastScreenPhase = phase;
            Screen.sharedMaterial = ScreenMaterial(phase switch
            {
                TerminalPhase.Complete => new Color(.25f, .85f, .45f),
                TerminalPhase.Processing => new Color(.2f, .85f, 1f),
                TerminalPhase.Requested => new Color(.95f, .7f, .25f),
                TerminalPhase.NotRequired => new Color(.35f, .4f, .43f),
                _ => new Color(.18f, .55f, .65f)
            });
        }
        // The prompt follows the real request state, so it never asks again after a request.
        public override string Prompt
        {
            get
            {
                PrototypeGameManager manager = PrototypeGameManager.Instance;
                TerminalPhase phase = manager.GetTerminalPhase(this);
                if (phase == TerminalPhase.Requested && manager.PuzzleComputerId == Id)
                    return DisplayName + " // HACKER IS SOLVING THE SEQUENCE LOCK";
                return TerminalStateRules.Prompt(phase, DisplayName, InteractKey, manager.GetQueuePosition(Id), manager.ActiveHackProgress * 100f);
            }
        }
        public override void Interact() => PrototypeGameManager.Instance.RequestHack(this);
    }

    public sealed class PrototypeChemicalStation : PrototypeInteractable
    {
        public bool Unlocked;
        public bool WaitingForHacker;
        public bool ReadyToCarry;
        public bool Completed;
        public bool AwaitingInput;
        public bool InTransit;
        public ContainerPhase Phase => PrototypeGameManager.Instance.GetContainerPhase(this);
        public override string Prompt => PrototypeGameManager.Instance.DescribeChemicalStation(this);
        // One entry point: the manager answers every state, so no press is silently ignored.
        public override void Interact() => PrototypeGameManager.Instance.InteractWithContainer(this);
    }

    public sealed class PrototypeExtraction : PrototypeInteractable
    {
        private Renderer[] visuals;
        private MaterialPropertyBlock tint;
        private bool? lastAvailable;

        // BP-05: the pad reads as available only when the mission can actually be extracted.
        public bool Available => PrototypeGameManager.Instance != null
            && PrototypeGameManager.Instance.MissionComplete && !PrototypeGameManager.Instance.EscapeComplete
            && !PrototypeGameManager.Instance.MissionFailed;

        private void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>(true);
            tint = new MaterialPropertyBlock();
        }

        private void Update()
        {
            bool available = Available;
            if (lastAvailable == available) return;
            lastAvailable = available;
            Color color = available ? new Color(.35f, 1f, .5f) : new Color(.12f, .32f, .2f);
            foreach (Renderer visual in visuals)
            {
                if (visual == null) continue;
                visual.GetPropertyBlock(tint);
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_Color", color);
                visual.SetPropertyBlock(tint);
            }
        }

        public override string Prompt
        {
            get
            {
                PrototypeGameManager manager = PrototypeGameManager.Instance;
                if (manager.MissionFailed) return DisplayName + " // MISSION FAILED // RESTART WITH F9";
                if (manager.CarryingChemical) return "[" + InteractKey + "] DELIVER CONTAINER // " + DisplayName;
                if (manager.EscapeComplete) return DisplayName + " // EXTRACTION COMPLETE";
                if (manager.MissionComplete) return DisplayName + " // OBJECTIVES COMPLETE // LEAVE THROUGH THE EXIT AIRLOCK";
                return DisplayName + " // DELIVER CONTAINERS HERE // EXIT AIRLOCK LOCKED";
            }
        }
        public override void Interact()
        {
            if (PrototypeGameManager.Instance.CarryingChemical) PrototypeGameManager.Instance.DeliverChemical();
            else PrototypeGameManager.Instance.TryCompleteEscape();
        }
    }

    // BP-05: the Dispatch exit airlock. Its state follows the synchronized objective state, so
    // clients need no extra message. The Agent extracts by walking through it.
    public sealed class PrototypeExitDoor : PrototypeInteractable
    {
        public bool IsOpen { get; private set; }
        private Transform leftLeaf, rightLeaf;
        private Renderer lamp;
        private Material lockedLamp, openLamp;
        private TMPro.TextMeshPro sign;
        private Vector3 leftClosed, rightClosed;

        public void Configure(Transform left, Transform right, Renderer stateLamp, Material locked, Material open, TMPro.TextMeshPro label)
        {
            leftLeaf = left; rightLeaf = right; lamp = stateLamp; lockedLamp = locked; openLamp = open; sign = label;
            leftClosed = left.localPosition; rightClosed = right.localPosition;
            Apply(false);
        }

        // Called every frame and directly by the manager, so the blocker never lags the mission state.
        public void Refresh()
        {
            PrototypeGameManager manager = PrototypeGameManager.Instance;
            if (manager == null || leftLeaf == null) return;
            bool open = manager.MissionComplete && !manager.MissionFailed;
            if (open != IsOpen) Apply(open);
        }

        private void Apply(bool open)
        {
            IsOpen = open;
            GetComponent<Collider>().enabled = !open;
            lamp.sharedMaterial = open ? openLamp : lockedLamp;
            sign.text = open ? "EXIT // OPEN" : "EXIT // LOCKED";
            sign.color = open ? new Color(.45f, .89f, .6f) : new Color(.94f, .31f, .27f);
        }

        private void Update()
        {
            Refresh();
            if (leftLeaf == null) return;
            // Each leaf slides sideways into its wall. Offsets are in the door root's local scale.
            float slide = IsOpen ? .48f : 0f;
            float step = Time.deltaTime * .6f;
            leftLeaf.localPosition = Vector3.MoveTowards(leftLeaf.localPosition, leftClosed + Vector3.left * slide, step);
            rightLeaf.localPosition = Vector3.MoveTowards(rightLeaf.localPosition, rightClosed + Vector3.right * slide, step);
        }

        public override string Prompt => IsOpen ? DisplayName + " // OPEN // WALK THROUGH TO EXTRACT"
            : DisplayName + " // LOCKED // FINISH ALL OBJECTIVES";
        public override void Interact() => PrototypeGameManager.Instance.TryCompleteEscape();
    }

    public sealed class PrototypeBiometricConsole : PrototypeInteractable
    {
        public bool IsLeft { get; set; }
        public bool IsActive => IsLeft ? PrototypeGameManager.Instance.LeftConsoleActive : PrototypeGameManager.Instance.RightConsoleActive;
        public override string Prompt => !PrototypeGameManager.Instance.Plan.RequiresTwoAgents ? "BIOMETRIC CONSOLE // FULL MISSION ONLY"
            : IsActive ? DisplayName + $" // ACTIVE // SECOND CONSOLE NEEDED WITHIN {PrototypeGameManager.Instance.Difficulty.synchronizationSeconds:0.#}s" : "[" + InteractKey + "] ACTIVATE // " + DisplayName;
        public override void Interact() => PrototypeGameManager.Instance.ActivateConsole(IsLeft);
    }

    public sealed class PrototypeCamera : MonoBehaviour
    {
        public string Id;
        public RenderTexture Feed;
        public Camera FeedCamera;
        private void OnDestroy()
        {
            if (Feed != null) { Feed.Release(); Destroy(Feed); }
        }
    }

    public sealed class AgentInteraction : MonoBehaviour
    {
        private const float InteractionRange = 3f;
        // A thin ray needs pixel-accurate aim; the sphere cast accepts a near miss.
        private const float AimAssistRadius = .45f;
        private const float InteractionCooldown = .25f;
        private const float NearbyContainerRange = 8f;
        private Camera agentCamera;
        private PrototypeInteractable focused;
        private float nextInteractionTime;
        public string CurrentPrompt { get; private set; } = string.Empty;
        public PrototypeInteractable CurrentTarget => focused;
        public PrototypeChemicalStation NearbyContainer { get; private set; }

        private void Awake() => agentCamera = GetComponentInChildren<Camera>();

        private void Update()
        {
            PrototypeGameManager manager = PrototypeGameManager.Instance;
            if (manager == null) return;
            Keyboard keyboard = Keyboard.current;
            PrototypeInteractable target = FindTarget();
            if (focused != target)
            {
                if (focused != null) focused.SetFocused(false);
                focused = target;
                if (focused != null) focused.SetFocused(true);
            }
            NearbyContainer = FindNearbyContainer(manager);

            bool inputAllowed = manager.FieldInputAllowed;
            CurrentPrompt = target == null ? string.Empty
                : inputAllowed ? target.Prompt
                : target.Prompt + " // CLICK TO RESUME CONTROL";
            if (keyboard == null || target == null || !inputAllowed) return;
            if (Time.time < nextInteractionTime) return;
            if (GameplayInput.Pressed(GameplayControl.Interact))
            {
                nextInteractionTime = Time.time + InteractionCooldown;
                target.Interact();
                return;
            }
            if (target is not PrototypeChemicalStation station || !station.AwaitingInput) return;
            if (GameplayInput.Pressed(GameplayControl.Alpha)) manager.SubmitChemicalInput(station, ChemicalReagent.Alpha);
            else if (GameplayInput.Pressed(GameplayControl.Beta)) manager.SubmitChemicalInput(station, ChemicalReagent.Beta);
            else if (GameplayInput.Pressed(GameplayControl.Gamma)) manager.SubmitChemicalInput(station, ChemicalReagent.Gamma);
        }

        private PrototypeInteractable FindTarget()
        {
            if (agentCamera == null) agentCamera = GetComponentInChildren<Camera>();
            if (agentCamera == null) return null;
            Transform view = agentCamera.transform;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, InteractionRange, ~0, QueryTriggerInteraction.Collide))
            {
                PrototypeInteractable direct = hit.collider.GetComponentInParent<PrototypeInteractable>();
                if (direct != null) return direct;
            }
            return Physics.SphereCast(view.position, AimAssistRadius, view.forward, out RaycastHit assist,
                InteractionRange, ~0, QueryTriggerInteraction.Collide)
                ? assist.collider.GetComponentInParent<PrototypeInteractable>()
                : null;
        }

        private PrototypeChemicalStation FindNearbyContainer(PrototypeGameManager manager)
        {
            PrototypeChemicalStation nearest = null;
            float best = NearbyContainerRange * NearbyContainerRange;
            foreach (PrototypeChemicalStation station in manager.Stations)
            {
                if (station == null || station.Completed || !manager.IsRequiredChemical(station.Id)) continue;
                float distance = (station.transform.position - transform.position).sqrMagnitude;
                if (distance <= best) { best = distance; nearest = station; }
            }
            return nearest;
        }
    }
}
