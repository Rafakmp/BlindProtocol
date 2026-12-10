using System;
using System.Collections.Generic;
using BlindProtocol.Player;
using UnityEngine;
using UnityEngine.AI;

namespace BlindProtocol.Core
{
    public enum GuardRole { Chaser, Ambusher, Flanker, PatrolSpecialist }
    public enum GuardPerceptionSource { Sight, Flashlight, Noise }

    public sealed class GuardStateModel
    {
        // BP-06: bounded search around the last known position, then a return to the patrol route.
        public const float SearchSeconds = 12f;
        public const float ReturnSeconds = 3f;
        public const float SearchRadius = 3.5f;
        public const int SearchPointCount = 4;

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
            if (State == GuardState.RedAlert) return;
            if (Suspicion >= 55f) SetState(GuardState.Chasing);
        }

        public void ObserveFlashlight(Vector3 position, float deltaTime)
        {
            Observe(position, GuardPerceptionSource.Flashlight, 38f * Math.Max(0f, deltaTime));
            // Never downgrade an active pursuit because the flashlight is still on.
            if (State == GuardState.RedAlert || State == GuardState.Chasing) return;
            if (Suspicion >= 80f) SetState(GuardState.Chasing);
            else if (Suspicion >= 35f) SetState(GuardState.Investigating);
        }

        public void HearNoise(Vector3 position, float strength)
        {
            Observe(position, GuardPerceptionSource.Noise, Math.Clamp(strength, 0f, 1f) * 45f);
            if (State == GuardState.Chasing || State == GuardState.RedAlert || State == GuardState.Searching) return;
            SetState(GuardState.Investigating);
        }

        public void TickWithoutContact(float deltaTime)
        {
            if (State == GuardState.RedAlert || deltaTime <= 0f) return;
            timeWithoutContact += deltaTime;
            Suspicion = Math.Max(0f, Suspicion - deltaTime * 5f);
            switch (State)
            {
                case GuardState.Chasing:
                    if (timeWithoutContact >= 2f) SetState(GuardState.Searching);
                    break;
                case GuardState.Investigating:
                    if (timeWithoutContact >= 7f) SetState(GuardState.Searching);
                    break;
                case GuardState.Suspicious:
                    // Low suspicion never sends a guard into a room; it resumes the route.
                    if (timeWithoutContact >= 7f) { HasLastKnownPosition = false; SetState(GuardState.Patrol); }
                    break;
                case GuardState.Searching:
                    if (timeWithoutContact >= SearchSeconds) SetState(GuardState.ReturningToPatrol);
                    break;
                case GuardState.ReturningToPatrol:
                    if (timeWithoutContact >= ReturnSeconds) { HasLastKnownPosition = false; SetState(GuardState.Patrol); }
                    break;
            }
        }

        // Four inspection points around the last known position, used in order.
        public Vector3 SearchPoint(int index)
        {
            float angle = (index % SearchPointCount) * (360f / SearchPointCount) + 45f;
            return LastKnownPosition + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * SearchRadius;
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
            // Each phase times itself, so no transition inherits the previous timer.
            timeWithoutContact = 0f;
            if (state == GuardState.Patrol) Suspicion = 0f;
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
            if (direction.sqrMagnitude > flashlight.DetectionRange * flashlight.DetectionRange || Vector3.Angle(flashlight.Direction, direction) > 24f) return false;
            return Physics.Raycast(flashlight.Origin, direction.normalized, out RaycastHit hit, flashlight.DetectionRange, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform.root == transform.root;
        }
    }

    public sealed class GuardDecision : MonoBehaviour
    {
        public GuardRole Role { get; private set; }
        public GuardStateModel Model { get; private set; } = new();
        public int SearchStep { get; private set; }
        public void AdvanceSearch() => SearchStep = (SearchStep + 1) % GuardStateModel.SearchPointCount;
        public void ResetSearch() => SearchStep = 0;
        public void ResetDecision()
        {
            Model = new GuardStateModel(); HasVisualContact = false; hasEscapeTarget = false; SearchStep = 0;
        }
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

            if (Model.State == GuardState.Searching && Model.HasLastKnownPosition) return Model.SearchPoint(SearchStep);
            if (Model.State == GuardState.ReturningToPatrol) return ClosestWaypoint(transform.position, patrolPath);
            // A suspicious guard holds position and looks; it does not walk into a room on low suspicion.
            if (Model.State == GuardState.Suspicious) return transform.position;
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

    // BP-09 (user-authorized visual exception): a low-poly humanoid guard built from primitives.
    // The capsule root, its collider, the NavMeshAgent and every AI field stay untouched.
    public static class GuardVisual
    {
        private static readonly Dictionary<(Color, bool), Material> materials = new();

        private static Material Material(Color color, bool emissive)
        {
            if (materials.TryGetValue((color, emissive), out Material cached)) return cached;
            Material material = new(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .3f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.4f);
            }
            materials[(color, emissive)] = material;
            return material;
        }

        private static void Part(Transform root, string name, Vector3 localPosition, Vector3 size, Color color, bool emissive = false)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = size;
            UnityEngine.Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = Material(color, emissive);
        }

        private static Transform Joint(Transform parent, string name, Vector3 localPosition)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = localPosition;
            return joint;
        }

        public static void Build(GameObject root, Color accent)
        {
            Renderer capsule = root.GetComponent<Renderer>();
            if (capsule != null) capsule.enabled = false;
            Color uniform = new(.13f, .16f, .18f);
            Color armor = new(.27f, .32f, .35f);
            Color dark = new(.07f, .09f, .1f);

            Transform rig = Joint(root.transform, "Guard rig", Vector3.zero);
            Part(rig, "Guard pelvis", new Vector3(0f, -.08f, 0f), new Vector3(.44f, .2f, .26f), uniform);
            Part(rig, "Guard belt", new Vector3(0f, .03f, 0f), new Vector3(.48f, .08f, .29f), dark);
            Part(rig, "Guard belt pouch", new Vector3(.2f, .01f, .13f), new Vector3(.12f, .12f, .08f), armor);
            Part(rig, "Guard sidearm", new Vector3(.26f, -.12f, .04f), new Vector3(.07f, .18f, .08f), dark);

            Transform[] hips = new Transform[2], knees = new Transform[2], arms = new Transform[2], elbows = new Transform[2];
            Transform upper = Joint(rig, "Guard upper body", Vector3.zero);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -1f : 1f;
                string suffix = side == 0 ? " L" : " R";
                hips[side] = Joint(rig, "Guard hip" + suffix, new Vector3(x * .12f, -.1f, 0f));
                Part(hips[side], "Guard leg" + suffix, new Vector3(0f, -.23f, 0f), new Vector3(.17f, .47f, .2f), uniform);
                knees[side] = Joint(hips[side], "Guard knee" + suffix, new Vector3(0f, -GuardGait.ThighLength, 0f));
                Part(knees[side], "Guard shin" + suffix, new Vector3(0f, -.21f, 0f), new Vector3(.15f, .43f, .18f), uniform);
                Part(knees[side], "Guard knee pad" + suffix, new Vector3(0f, -.03f, .1f), new Vector3(.16f, .18f, .04f), armor);
                Part(knees[side], "Guard boot" + suffix, new Vector3(0f, -.42f, .05f), new Vector3(.19f, .12f, .3f), dark);

                Part(upper, "Guard shoulder" + suffix, new Vector3(x * .34f, .6f, 0f), new Vector3(.2f, .16f, .3f), armor);
                arms[side] = Joint(upper, "Guard shoulder joint" + suffix, new Vector3(x * .36f, .56f, 0f));
                Part(arms[side], "Guard arm" + suffix, new Vector3(0f, -.15f, 0f), new Vector3(.13f, .3f, .15f), uniform);
                elbows[side] = Joint(arms[side], "Guard elbow" + suffix, new Vector3(0f, -.29f, 0f));
                Part(elbows[side], "Guard forearm" + suffix, new Vector3(0f, -.11f, 0f), new Vector3(.12f, .25f, .14f), uniform);
                Part(elbows[side], "Guard glove" + suffix, new Vector3(0f, -.28f, 0f), new Vector3(.14f, .14f, .17f), dark);
            }

            Part(upper, "Guard torso", new Vector3(0f, .34f, 0f), new Vector3(.5f, .6f, .3f), uniform);
            Part(upper, "Guard chest plate", new Vector3(0f, .46f, .03f), new Vector3(.54f, .32f, .3f), armor);
            Part(upper, "Guard neck", new Vector3(0f, .68f, 0f), new Vector3(.14f, .08f, .14f), dark);
            Part(upper, "Guard backpack", new Vector3(0f, .38f, -.21f), new Vector3(.32f, .34f, .16f), dark);
            Part(upper, "Guard radio", new Vector3(.12f, .58f, -.16f), new Vector3(.06f, .14f, .06f), armor);
            Part(upper, "Guard chest light", new Vector3(0f, .52f, .2f), new Vector3(.07f, .07f, .03f), accent, true);

            Transform head = Joint(upper, "Guard head joint", new Vector3(0f, .7f, 0f));
            Part(head, "Guard head", new Vector3(0f, .12f, 0f), new Vector3(.24f, .24f, .24f), new Color(.34f, .3f, .28f));
            Part(head, "Guard helmet", new Vector3(0f, .22f, 0f), new Vector3(.29f, .15f, .3f), armor);
            Part(head, "Guard visor", new Vector3(0f, .13f, .13f), new Vector3(.22f, .06f, .03f), accent, true);

            root.AddComponent<GuardAnimator>().Configure(rig, upper, head, hips[0], knees[0], hips[1], knees[1],
                arms[0], elbows[0], arms[1], elbows[1]);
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
        private GuardState lastState = GuardState.Patrol;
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
            if (!PrototypeGameManager.Instance.SimulationAuthority || PrototypeGameManager.Instance.EscapeComplete
                || PrototypeGameManager.Instance.MissionFailed)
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

            if (State != lastState)
            {
                lastState = State;
                if (State == GuardState.Searching) decision.ResetSearch();
            }

            Vector3 destination = decision.ChooseDestination(agent, PatrolPath, patrolIndex);
            if (State == GuardState.Patrol && Time.time < pauseUntil) return;
            if (State == GuardState.Suspicious) return;
            locomotion.Agent.speed = PrototypeGameManager.Instance.Difficulty.guardSpeed * GuardGait.SpeedFactor(State);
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
            else if (State == GuardState.Searching && (!reachable || planar.sqrMagnitude < .8f * .8f))
            {
                // Walk the inspection points in order; an unreachable point is skipped, never retried forever.
                decision.AdvanceSearch();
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
