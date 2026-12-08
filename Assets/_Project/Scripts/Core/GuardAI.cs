using System;
using BlindProtocol.Player;
using UnityEngine;
using UnityEngine.AI;

namespace BlindProtocol.Core
{
    public enum GuardRole { Chaser, Ambusher, Flanker, PatrolSpecialist }
    public enum GuardPerceptionSource { Sight, Flashlight, Noise }

    public sealed class GuardStateModel
    {
        public GuardState State { get; private set; } = GuardState.Patrol;
        public float Suspicion { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public GuardPerceptionSource LastSource { get; private set; }
        public bool HasLastKnownPosition { get; private set; }

        private float timeWithoutContact;

        public event Action<GuardState> StateChanged;

        public void ObserveSight(Vector3 position, float deltaTime)
        {
            Observe(position, GuardPerceptionSource.Sight, 65f * Math.Max(0f, deltaTime));
            if (Suspicion >= 55f && State != GuardState.RedAlert) SetState(GuardState.Chasing);
        }

        public void ObserveFlashlight(Vector3 position, float deltaTime)
        {
            Observe(position, GuardPerceptionSource.Flashlight, 38f * Math.Max(0f, deltaTime));
            if (Suspicion >= 35f && State != GuardState.RedAlert) SetState(GuardState.Investigating);
            if (Suspicion >= 80f && State != GuardState.RedAlert) SetState(GuardState.Chasing);
        }

        public void HearNoise(Vector3 position, float strength)
        {
            Observe(position, GuardPerceptionSource.Noise, Math.Clamp(strength, 0f, 1f) * 45f);
            if (State != GuardState.Chasing && State != GuardState.RedAlert) SetState(GuardState.Investigating);
        }

        public void TickWithoutContact(float deltaTime)
        {
            if (State == GuardState.RedAlert || deltaTime <= 0f) return;
            timeWithoutContact += deltaTime;
            Suspicion = Math.Max(0f, Suspicion - deltaTime * 5f);
            if (State == GuardState.Chasing && timeWithoutContact >= 2f) SetState(GuardState.Investigating);
            if ((State == GuardState.Investigating || State == GuardState.Suspicious) && timeWithoutContact >= 7f)
            {
                HasLastKnownPosition = false;
                SetState(GuardState.Patrol);
            }
        }

        public void ActivateRedAlert() => SetState(GuardState.RedAlert);

        public void ApplyRemoteState(GuardState state) => SetState(state);

        private void Observe(Vector3 position, GuardPerceptionSource source, float suspicion)
        {
            LastKnownPosition = position;
            LastSource = source;
            HasLastKnownPosition = true;
            timeWithoutContact = 0f;
            Suspicion = Math.Clamp(Suspicion + suspicion, 0f, 100f);
            if (State == GuardState.Patrol) SetState(GuardState.Suspicious);
        }

        private void SetState(GuardState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }

    public sealed class GuardPerception : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float sightRange = 12f;
        [SerializeField, Range(1f, 179f)] private float fieldOfView = 95f;

        private AgentController agent;
        private AgentFlashlight flashlight;

        public void Configure(AgentController targetAgent)
        {
            agent = targetAgent;
            flashlight = targetAgent.GetComponentInChildren<AgentFlashlight>();
        }

        public bool CanSeeAgent()
        {
            Vector3 origin = transform.position + Vector3.up * .6f;
            Vector3 target = agent.transform.position + Vector3.up * (agent.GetComponent<CharacterController>().height - .2f);
            Vector3 direction = target - origin;
            if (direction.sqrMagnitude > sightRange * sightRange || Vector3.Angle(transform.forward, direction) > fieldOfView * .5f) return false;
            return Physics.Raycast(origin, direction.normalized, out RaycastHit hit, sightRange, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform.root == agent.transform;
        }

        public bool IsExposedToFlashlight()
        {
            if (flashlight == null || !flashlight.IsOn) return false;
            Vector3 direction = transform.position + Vector3.up * .5f - flashlight.Origin;
            if (direction.sqrMagnitude > flashlight.Range * flashlight.Range || Vector3.Angle(flashlight.Direction, direction) > 24f) return false;
            return Physics.Raycast(flashlight.Origin, direction.normalized, out RaycastHit hit, flashlight.Range, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform.root == transform.root;
        }
    }

    public sealed class GuardDecision : MonoBehaviour
    {
        public GuardRole Role { get; private set; }
        public GuardStateModel Model { get; private set; } = new();
        public void ResetDecision() { Model = new GuardStateModel(); HasVisualContact = false; hasEscapeTarget = false; }
        public bool HasVisualContact { get; set; }
        private Vector3 escapeTarget;
        private bool hasEscapeTarget;

        public void Configure(GuardRole role) => Role = role;
        public void SetEscapeTarget(Vector3 target) { escapeTarget = target; hasEscapeTarget = true; }

        public Vector3 ChooseDestination(AgentController agent, Vector3[] patrolPath, int patrolIndex)
        {
            if (Model.State == GuardState.Chasing || Model.State == GuardState.RedAlert)
            {
                if (!HasVisualContact)
                    return Model.HasLastKnownPosition ? Model.LastKnownPosition
                        : hasEscapeTarget ? escapeTarget : patrolPath[patrolIndex % patrolPath.Length];
                return Role switch
                {
                    GuardRole.Chaser => agent.transform.position,
                    GuardRole.Ambusher => agent.transform.position + agent.transform.forward * 4f,
                    GuardRole.Flanker => agent.transform.position + agent.transform.right * 4f,
                    GuardRole.PatrolSpecialist => hasEscapeTarget ? escapeTarget : ClosestWaypoint(agent.transform.position, patrolPath),
                    _ => agent.transform.position
                };
            }

            if (Model.HasLastKnownPosition && Model.State != GuardState.Patrol) return Model.LastKnownPosition;
            return patrolPath[patrolIndex % patrolPath.Length];
        }

        private static Vector3 ClosestWaypoint(Vector3 position, Vector3[] path)
        {
            Vector3 closest = path[0];
            float distance = (closest - position).sqrMagnitude;
            foreach (Vector3 waypoint in path)
            {
                float candidate = (waypoint - position).sqrMagnitude;
                if (candidate < distance) { closest = waypoint; distance = candidate; }
            }
            return closest;
        }
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GuardLocomotion : MonoBehaviour
    {
        private NavMeshAgent agent;
        private float nextRepath;
        private Vector3 previousDestination = new(float.PositiveInfinity,0,0);
        private NavMeshPath path;

        public NavMeshAgent Agent => agent;

        private void Awake() => agent = GetComponent<NavMeshAgent>();

        public void Configure()
        {
            agent.speed = PrototypeGameManager.Instance != null ? PrototypeGameManager.Instance.Difficulty.guardSpeed : 3.8f;
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.radius = .35f;
            agent.height = 1.8f;
            agent.baseOffset = 1f;
            agent.stoppingDistance = .35f;
            agent.autoBraking = true;
        }

        public bool MoveTo(Vector3 destination)
        {
            if (!agent.isOnNavMesh || !NavMesh.SamplePosition(destination, out NavMeshHit hit, 1.5f, agent.areaMask)) return false;
            if (Time.time < nextRepath && (previousDestination - hit.position).sqrMagnitude < 1f) return true;
            nextRepath = Time.time + .25f;
            path ??= new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            previousDestination = hit.position;
            return agent.SetPath(path);
        }
    }

    public sealed class PrototypeGuard : MonoBehaviour
    {
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public Vector3[] PatrolPath { get; private set; }
        public GuardState State => decision.Model.State;

        public void ApplyRemoteState(GuardState state) => decision.Model.ApplyRemoteState(state);
        public GuardRole Role => decision.Role;
        public GuardPerception Perception => perception;
        public GuardLocomotion Locomotion => locomotion;

        private GuardPerception perception;
        private GuardDecision decision;
        private GuardLocomotion locomotion;
        private AgentController agent;
        private int patrolIndex;
        private float pauseUntil;
        private float nextRadioAt;
        public void ResetMission()
        {
            decision.ResetDecision();
            patrolIndex = 0; pauseUntil = 0; nextRadioAt = 0;
            locomotion.Agent.enabled = true;
            locomotion.Agent.speed = PrototypeGameManager.Instance.Difficulty.guardSpeed;
            if (locomotion.Agent.isOnNavMesh)
            {
                locomotion.Agent.ResetPath();
                locomotion.Agent.Warp(PatrolPath[0]);
                locomotion.Agent.isStopped = false;
            }
            enabled = true;
        }

        public void Configure(string id, string displayName, GuardRole role, Vector3[] patrolPath, AgentController targetAgent)
        {
            Id = id;
            DisplayName = displayName;
            PatrolPath = patrolPath ?? throw new ArgumentNullException(nameof(patrolPath));
            agent = targetAgent;
            perception = gameObject.AddComponent<GuardPerception>();
            decision = gameObject.AddComponent<GuardDecision>();
            locomotion = gameObject.AddComponent<GuardLocomotion>();
            perception.Configure(agent);
            decision.Configure(role);
            locomotion.Configure();
        }

        private void Update()
        {
            if (PrototypeGameManager.Instance == null) return;
            if (Time.deltaTime <= 0f) return;
            if (agent == null) agent = PrototypeGameManager.Instance.Agent;
            if (agent == null) return;
            if (!PrototypeGameManager.Instance.SimulationAuthority || PrototypeGameManager.Instance.EscapeComplete)
            {
                if (locomotion.Agent.isOnNavMesh) locomotion.Agent.isStopped = true;
                return;
            }
            if (locomotion.Agent.isOnNavMesh) locomotion.Agent.isStopped = false;
            AgentController visible = null;
            float nearest = float.PositiveInfinity;
            foreach (AgentController candidate in PrototypeGameManager.Instance.ActiveAgents)
            {
                perception.Configure(candidate);
                if (!perception.CanSeeAgent()) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance < nearest) { nearest = distance; visible = candidate; }
            }
            decision.HasVisualContact = visible != null;
            if (visible != null)
            {
                agent = visible;
                perception.Configure(agent);
                decision.Model.ObserveSight(agent.transform.position, Time.deltaTime);
                PrototypeGameManager.Instance.ReportIncident(AlertIncidentType.Sight, Time.deltaTime);
                if (State == GuardState.Chasing && Time.time >= nextRadioAt)
                {
                    nextRadioAt = Time.time + 4f;
                    PrototypeGameManager.Instance.ShareGuardSighting(this, agent.transform.position);
                }
                Vector3 separation = agent.transform.position - transform.position;
                separation.y = 0;
                if (separation.sqrMagnitude < 1.1f * 1.1f) PrototypeGameManager.Instance.HandleGuardIntercept(agent);
            }
            else if (FindFlashlightExposure())
            {
                decision.Model.ObserveFlashlight(agent.transform.position, Time.deltaTime);
                PrototypeGameManager.Instance.ReportIncident(AlertIncidentType.FlashlightExposure, Time.deltaTime);
            }
            else
            {
                decision.Model.TickWithoutContact(Time.deltaTime);
            }

            Vector3 destination = decision.ChooseDestination(agent, PatrolPath, patrolIndex);
            if (State == GuardState.Patrol && Time.time < pauseUntil) return;
            bool reachable = locomotion.MoveTo(destination);
            if (!reachable && decision.HasVisualContact) locomotion.MoveTo(agent.transform.position);
            Vector3 planar = transform.position - destination;
            planar.y = 0;
            if (State == GuardState.Patrol && (!reachable || planar.sqrMagnitude < .6f * .6f))
            {
                patrolIndex = (patrolIndex + 1) % PatrolPath.Length;
                pauseUntil = Time.time + (Role == GuardRole.PatrolSpecialist ? .3f : 1f);
                if (locomotion.Agent.isOnNavMesh) locomotion.Agent.ResetPath();
            }
        }

        private bool FindFlashlightExposure()
        {
            foreach (AgentController candidate in PrototypeGameManager.Instance.ActiveAgents)
            {
                perception.Configure(candidate);
                if (!perception.IsExposedToFlashlight()) continue;
                agent = candidate;
                return true;
            }
            perception.Configure(agent);
            return false;
        }

        public void HearNoise(Vector3 position, float strength) => decision.Model.HearNoise(position, strength);
        public void ActivateRedAlert() => decision.Model.ActivateRedAlert();
        public void SetEscapeTarget(Vector3 target) => decision.SetEscapeTarget(target);
        public Vector3 PreviewDestination() => decision.ChooseDestination(agent, PatrolPath, patrolIndex);
    }
}
