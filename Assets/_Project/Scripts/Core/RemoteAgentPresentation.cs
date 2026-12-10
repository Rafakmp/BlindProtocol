using UnityEngine;

namespace BlindProtocol.Core
{
    /// <summary>Render-only smoothing for host-authored remote Agent snapshots.</summary>
    public sealed class RemoteAgentPresentation : MonoBehaviour
    {
        [SerializeField, Min(.02f)] private float positionSmoothTime = .09f;
        [SerializeField, Min(0f)] private float rotationSharpness = 14f;
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private Vector3 positionVelocity;
        private bool initialized;

        public void SetSnapshot(Vector3 position, float yaw)
        {
            targetPosition = position;
            targetRotation = Quaternion.Euler(0f, yaw, 0f);
            // A rematch or respawn is a jump, not movement to glide through walls.
            if (initialized && (transform.position - targetPosition).sqrMagnitude < 16f) return;
            positionVelocity = Vector3.zero;
            transform.SetPositionAndRotation(targetPosition, targetRotation);
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity,
                positionSmoothTime, Mathf.Infinity, Time.deltaTime);
            float blend = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, blend);
        }
    }
}
