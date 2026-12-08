using UnityEngine;
using UnityEngine.InputSystem;

namespace BlindProtocol.Player
{
    [RequireComponent(typeof(Light))]
    public sealed class AgentFlashlight : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float range = 18f;
        [SerializeField, Min(0f)] private float intensity = 8f;
        [SerializeField, Range(1f, 179f)] private float spotAngle = 42f;
        [SerializeField] private bool startsEnabled = true;

        private Light beam;
        private AgentController owner;

        public bool IsOn => beam != null && beam.enabled;
        public Vector3 Origin => transform.position;
        public Vector3 Direction => transform.forward;
        public float Range => range;
        public float Intensity => intensity;
        public void SetState(bool enabledState) { if (beam != null) beam.enabled = enabledState; }

        private void Awake()
        {
            beam = GetComponent<Light>();
            owner = GetComponentInParent<AgentController>();
            beam.type = LightType.Spot;
            beam.range = range;
            beam.intensity = intensity;
            beam.spotAngle = spotAngle;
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
        }

        private void Start() => owner = GetComponentInParent<AgentController>();
    }
}
