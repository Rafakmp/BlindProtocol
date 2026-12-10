using UnityEngine;
using UnityEngine.InputSystem;

namespace BlindProtocol.Player
{
    [RequireComponent(typeof(Light))]
    public sealed class AgentFlashlight : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float range = 28f;
        // How far guards notice the beam. Kept apart from the visual range so stealth balance is unchanged.
        [SerializeField, Min(0f)] private float detectionRange = 18f;
        [SerializeField, Min(0f)] private float intensity = 160f;
        [SerializeField, Range(1f, 179f)] private float spotAngle = 62f;
        [SerializeField, Range(0f, 179f)] private float innerSpotAngle = 22f;
        [SerializeField] private bool startsEnabled = true;

        private Light beam;
        private AgentController owner;

        public bool IsOn => beam != null && beam.enabled;
        public Vector3 Origin => transform.position;
        public Vector3 Direction => transform.forward;
        public float Range => range;
        public float DetectionRange => detectionRange;
        public float Intensity => intensity;
        public void SetState(bool enabledState) { if (beam != null) beam.enabled = enabledState; }

        private void Awake()
        {
            beam = GetComponent<Light>();
            owner = GetComponentInParent<AgentController>();
            beam.type = LightType.Spot;
            beam.range = range;
            beam.intensity = intensity * .5f;
            beam.spotAngle = spotAngle;
            beam.innerSpotAngle = innerSpotAngle;
            beam.color = new Color(.93f, .96f, 1f);
            beam.shadows = LightShadows.None;
            beam.enabled = startsEnabled;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if ((owner == null || !owner.InputBlocked) && keyboard != null && GameplayInput.Pressed(GameplayControl.Flashlight))
            {
                beam.enabled = !beam.enabled;
                Debug.Log($"Flashlight {(beam.enabled ? "on" : "off")}.", this);
            }
            AdaptToDistance();
        }

        // Eye adaptation on the cheap: a wall at arm's length must not turn solid white.
        private void AdaptToDistance()
        {
            if (!beam.enabled) return;
            const float Reach = 10f;
            // A thick probe, so something near but off-centre also dims the beam.
            float distance = Physics.SphereCast(transform.position, .6f, transform.forward, out RaycastHit hit, Reach, ~0,
                QueryTriggerInteraction.Ignore) ? hit.distance + .6f : Reach;
            // Light falls off with the square of distance, so the output follows it up to full power.
            float target = Mathf.Clamp(5.5f * distance * distance, 8f, intensity);
            beam.intensity = Mathf.Lerp(beam.intensity, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        private void Start() => owner = GetComponentInParent<AgentController>();
    }
}
