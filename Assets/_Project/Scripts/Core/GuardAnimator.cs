using UnityEngine;

namespace BlindProtocol.Core
{
    // Joint angles for one instant of the gait, in degrees about each joint's local X axis.
    // Negative swings a limb forward; a positive knee folds the shin back.
    public readonly struct GaitPose
    {
        public readonly float LeftHip, LeftKnee, RightHip, RightKnee, LeftArm, RightArm, Elbow, Lean;

        public GaitPose(float leftHip, float leftKnee, float rightHip, float rightKnee, float leftArm, float rightArm, float elbow, float lean)
        {
            LeftHip = leftHip; LeftKnee = leftKnee; RightHip = rightHip; RightKnee = rightKnee;
            LeftArm = leftArm; RightArm = rightArm; Elbow = elbow; Lean = lean;
        }
    }

    // Procedural walk and run. Stride length follows the swing angle, so planted feet do not slide.
    public static class GuardGait
    {
        public const float ThighLength = .45f;
        public const float ShinLength = .48f;

        // A fraction of the difficulty's guard speed. Pursuit keeps the full value.
        public static float SpeedFactor(GuardState state) => state switch
        {
            GuardState.Chasing => 1f,
            GuardState.RedAlert => 1f,
            GuardState.Investigating => .75f,
            GuardState.Searching => .7f,
            _ => .55f
        };

        public static float RunBlend(float speed) => Mathf.InverseLerp(2.4f, 3.6f, speed);

        public static float Swing(float speed) => Mathf.Lerp(24f, 44f, RunBlend(speed)) * Mathf.Clamp01(speed);

        // Ground covered by one full cycle (two steps).
        public static float CycleLength(float speed) =>
            4f * (ThighLength + ShinLength) * Mathf.Sin(Mathf.Max(8f, Swing(speed)) * Mathf.Deg2Rad);

        public static GaitPose Evaluate(float phase, float speed)
        {
            float moving = Mathf.Clamp01(speed);
            float run = RunBlend(speed);
            float swing = Swing(speed);
            float fold = Mathf.Lerp(45f, 90f, run) * moving;
            float arm = Mathf.Lerp(22f, 48f, run) * moving;
            float sine = Mathf.Sin(phase);
            float cosine = Mathf.Cos(phase);
            return new GaitPose(
                -swing * sine, fold * Mathf.Max(0f, cosine),
                swing * sine, fold * Mathf.Max(0f, -cosine),
                arm * sine, -arm * sine,
                -Mathf.Lerp(12f, 80f, run * moving),
                Mathf.Lerp(3f, 14f, run) * moving);
        }

        // Height of a foot's sole relative to its hip.
        public static float FootDrop(float hip, float knee) =>
            -(ThighLength * Mathf.Cos(hip * Mathf.Deg2Rad) + ShinLength * Mathf.Cos((hip + knee) * Mathf.Deg2Rad));
    }

    // Visual only: reads how the guard actually moves, so it works for the host and for clients.
    public sealed class GuardAnimator : MonoBehaviour
    {
        private const float HipHeight = -.1f;

        private Transform rig, upper, head, leftHip, leftKnee, rightHip, rightKnee, leftArm, leftElbow, rightArm, rightElbow;
        private PrototypeGuard guard;
        private Vector3 previous;
        private float phase;
        private float headYaw;
        private float ground = -1f;

        public float Speed { get; private set; }

        public void Configure(Transform body, Transform torso, Transform skull, Transform hipL, Transform kneeL, Transform hipR,
            Transform kneeR, Transform armL, Transform elbowL, Transform armR, Transform elbowR)
        {
            rig = body; upper = torso; head = skull; leftHip = hipL; leftKnee = kneeL; rightHip = hipR; rightKnee = kneeR;
            leftArm = armL; leftElbow = elbowL; rightArm = armR; rightElbow = elbowR;
            previous = transform.position;
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;
            if (rig == null || delta <= 0f) return;
            if (guard == null) guard = GetComponent<PrototypeGuard>();
            Vector3 moved = transform.position - previous;
            previous = transform.position;
            moved.y = 0f;
            // Warps and rematches are not running.
            float instant = moved.magnitude > 2f ? 0f : moved.magnitude / delta;
            Speed = Mathf.Lerp(Speed, Mathf.Min(instant, 8f), 1f - Mathf.Exp(-8f * delta));
            float speed = Speed < .08f ? 0f : Speed;
            phase = Mathf.Repeat(phase + speed * delta / GuardGait.CycleLength(speed) * Mathf.PI * 2f, Mathf.PI * 2f);

            GaitPose pose = GuardGait.Evaluate(phase, speed);
            leftHip.localRotation = Quaternion.Euler(pose.LeftHip, 0f, 0f);
            leftKnee.localRotation = Quaternion.Euler(pose.LeftKnee, 0f, 0f);
            rightHip.localRotation = Quaternion.Euler(pose.RightHip, 0f, 0f);
            rightKnee.localRotation = Quaternion.Euler(pose.RightKnee, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(pose.LeftArm, 0f, -4f);
            rightArm.localRotation = Quaternion.Euler(pose.RightArm, 0f, 4f);
            leftElbow.localRotation = rightElbow.localRotation = Quaternion.Euler(pose.Elbow, 0f, 0f);

            GuardState state = guard != null ? guard.State : GuardState.Patrol;
            bool looking = state is GuardState.Suspicious or GuardState.Searching or GuardState.Investigating;
            float scan = looking ? Mathf.Sin(Time.time * 1.8f) * (speed > 0f ? 30f : 60f) : 0f;
            headYaw = Mathf.MoveTowards(headYaw, scan, 160f * delta);
            head.localRotation = Quaternion.Euler(looking ? 8f : 0f, headYaw, 0f);
            float breathe = speed > 0f ? 0f : Mathf.Sin(Time.time * 2f) * 1.2f;
            upper.localRotation = Quaternion.Euler(pose.Lean + breathe, headYaw * .25f, 0f);

            // The root rides the NavMesh, slightly above the floor: lower the body until a sole touches it.
            if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                ground = Mathf.Lerp(ground, -Mathf.Clamp(hit.distance, .85f, 1.25f), 1f - Mathf.Exp(-12f * delta));
            float lowest = HipHeight + Mathf.Min(GuardGait.FootDrop(pose.LeftHip, pose.LeftKnee),
                GuardGait.FootDrop(pose.RightHip, pose.RightKnee));
            rig.localPosition = new Vector3(0f, ground - lowest, 0f);
        }
    }
}
