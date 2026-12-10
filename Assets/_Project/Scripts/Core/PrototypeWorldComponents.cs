using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using BlindProtocol.Player;

namespace BlindProtocol.Core
{
    public enum GuardState { Patrol, Suspicious, Investigating, Chasing, RedAlert }
    public enum PrototypeKind { Door, Computer, ChemicalStation, Extraction, BiometricConsole }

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
        private AudioSource doorAudio;
        private AudioClip openClip;
        private AudioClip closeClip;
        private void Awake()
        {
            bool modelPanel = RuntimeModelVisual.TryAdd(gameObject,
                "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Platforms/Door_Simple",
                "Sliding Panel", .78f, false);
            if (modelPanel)
            {
                Renderer rootRenderer = GetComponent<Renderer>();
                if (rootRenderer != null) rootRenderer.enabled = false;
                panel = transform.Find("Sliding Panel");
            }
            else
            {
                GameObject movingPanel = new("Sliding Panel", typeof(MeshFilter),typeof(MeshRenderer));
                movingPanel.transform.SetParent(transform,false);
                movingPanel.GetComponent<MeshFilter>().sharedMesh=GetComponent<MeshFilter>().sharedMesh;
                movingPanel.GetComponent<Renderer>().sharedMaterial=GetComponent<Renderer>().sharedMaterial;
                GetComponent<Renderer>().enabled=false;
                panel=movingPanel.transform;
            }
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
        // The prompt follows the real request state, so it never asks again after a request.
        public override string Prompt
        {
            get
            {
                PrototypeGameManager manager = PrototypeGameManager.Instance;
                TerminalPhase phase = manager.GetTerminalPhase(this);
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
        public override string Prompt => PrototypeGameManager.Instance.DescribeChemicalStation(this);
        public override void Interact()
        {
            if (ReadyToCarry) PrototypeGameManager.Instance.PickUpChemical(this);
            else if (Unlocked && !WaitingForHacker && !AwaitingInput && !InTransit && !Completed) PrototypeGameManager.Instance.StartChemical(this);
        }
    }

    public sealed class PrototypeExtraction : PrototypeInteractable
    {
        public override string Prompt
        {
            get
            {
                PrototypeGameManager manager = PrototypeGameManager.Instance;
                if (manager.CarryingChemical) return "[" + InteractKey + "] DELIVER CONTAINER // " + DisplayName;
                if (manager.MissionComplete && !manager.EscapeComplete) return "[" + InteractKey + "] EXTRACT // OBJECTIVES COMPLETE";
                if (manager.EscapeComplete) return DisplayName + " // EXTRACTION COMPLETE";
                return DisplayName + " // EXTRACTION LOCKED // FINISH OBJECTIVES FIRST";
            }
        }
        public override void Interact()
        {
            if (PrototypeGameManager.Instance.CarryingChemical) PrototypeGameManager.Instance.DeliverChemical();
            else PrototypeGameManager.Instance.TryCompleteEscape();
        }
    }

    public sealed class PrototypeBiometricConsole : PrototypeInteractable
    {
        public bool IsLeft { get; set; }
        public bool IsActive => IsLeft ? PrototypeGameManager.Instance.LeftConsoleActive : PrototypeGameManager.Instance.RightConsoleActive;
        public override string Prompt => !PrototypeGameManager.Instance.Plan.RequiresTwoAgents ? "BIOMETRIC CONSOLE // FULL MISSION ONLY"
            : IsActive ? DisplayName + " // ACTIVE // SECOND CONSOLE NEEDED WITHIN 8s" : "[" + InteractKey + "] ACTIVATE // " + DisplayName;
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
        private Camera agentCamera;
        private PrototypeInteractable focused;
        public string CurrentPrompt { get; private set; } = string.Empty;
        public PrototypeInteractable CurrentTarget => focused;

        private void Awake() => agentCamera = GetComponentInChildren<Camera>();

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            PrototypeInteractable target = null;
            bool hasTarget = PrototypeGameManager.Instance.FieldInputAllowed && Cursor.lockState == CursorLockMode.Locked && TryGetTarget(out target);
            if (focused != target)
            {
                if (focused != null) focused.SetFocused(false);
                focused = target;
                if (focused != null) focused.SetFocused(true);
            }
            CurrentPrompt = hasTarget ? target.Prompt : string.Empty;
            if (keyboard == null || !hasTarget) return;
            if (GameplayInput.Pressed(GameplayControl.Interact)) target.Interact();
            if (target is not PrototypeChemicalStation station || !station.AwaitingInput) return;
            if (GameplayInput.Pressed(GameplayControl.Alpha)) PrototypeGameManager.Instance.SubmitChemicalInput(station, ChemicalReagent.Alpha);
            else if (GameplayInput.Pressed(GameplayControl.Beta)) PrototypeGameManager.Instance.SubmitChemicalInput(station, ChemicalReagent.Beta);
            else if (GameplayInput.Pressed(GameplayControl.Gamma)) PrototypeGameManager.Instance.SubmitChemicalInput(station, ChemicalReagent.Gamma);
        }

        private bool TryGetTarget(out PrototypeInteractable target)
        {
            target = null;
            return Physics.Raycast(agentCamera.transform.position, agentCamera.transform.forward, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Collide)
                && (target = hit.collider.GetComponentInParent<PrototypeInteractable>()) != null;
        }
    }
}
