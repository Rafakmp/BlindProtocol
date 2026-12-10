using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlindProtocol.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class AgentController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 4.5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 7f;
        [SerializeField, Min(0f)] private float crouchSpeed = 2.25f;
        [SerializeField, Min(0f)] private float gravity = 20f;
        [SerializeField, Min(1f)] private float acceleration = 30f;
        [SerializeField, Range(0.5f, 2f)] private float standingHeight = 1.8f;
        [SerializeField, Range(0.5f, 2f)] private float crouchingHeight = 1.1f;
        [Header("Look")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Range(0f, 89f)] private float verticalLookLimit = 80f;

        private CharacterController characterController;
        private Transform view;
        private float verticalVelocity;
        private float pitch;
        private bool cursorLocked;
        private float movementMultiplier = 1f;
        private Vector3 lastPlanarMovement;
        private Vector3 planarVelocity;
        private bool inputBlocked;

        public bool IsSprinting { get; private set; }
        public float CurrentPlanarSpeed { get; private set; }
        public float WalkSpeed => walkSpeed;
        public bool IsCrouching { get; private set; }
        public bool InputBlocked => inputBlocked;
        public event Action HardCollision;

        public void ApplyLookSettings(float sensitivity, bool invertY)
        {
            mouseSensitivity = Mathf.Clamp(sensitivity, .03f, .4f);
            invertLook = invertY;
        }

        private bool invertLook;
        public void ApplyAuthoritativeCorrection(Vector3 position)
        {
            bool bodyEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.position = position;
            characterController.enabled = bodyEnabled;
            verticalVelocity = 0; planarVelocity = Vector3.zero; lastPlanarMovement = Vector3.zero;
            IsSprinting = false; CurrentPlanarSpeed = 0;
        }

        public void SetMovementMultiplier(float value) => movementMultiplier = Mathf.Clamp01(value);

        public void SetInputBlocked(bool blocked)
        {
            // Called on every network snapshot: staying unblocked must not stop a moving Agent.
            if (!blocked && !inputBlocked) return;
            inputBlocked = blocked;
            planarVelocity = Vector3.zero;
            CurrentPlanarSpeed = 0f;
            IsSprinting = false;
            SetCursorLocked(!blocked);
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            view = GetComponentInChildren<Camera>().transform;
        }

        private void Start() => SetCursorLocked(!inputBlocked);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (inputBlocked) return;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }
            else if (!cursorLocked && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }

            if (!cursorLocked)
            {
                CurrentPlanarSpeed = 0f;
                IsSprinting = false;
                return;
            }

            UpdateLook(mouse);
            UpdateMovement(keyboard);
        }

        private void UpdateLook(Mouse mouse)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue() * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - (invertLook ? -mouseDelta.y : mouseDelta.y), -verticalLookLimit, verticalLookLimit);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.Rotate(Vector3.up * mouseDelta.x);
        }

        private void UpdateMovement(Keyboard keyboard)
        {
            bool crouching = GameplayInput.Held(GameplayControl.Crouch) || GameplayInput.Held(GameplayControl.AlternateCrouch);
            if (!crouching && IsCrouching)
            {
                Vector3 origin = transform.position + Vector3.up * (crouchingHeight - characterController.radius);
                crouching = Physics.SphereCast(origin, characterController.radius * .95f, Vector3.up,
                    out _, standingHeight - crouchingHeight, ~0, QueryTriggerInteraction.Ignore);
            }
            IsCrouching = crouching;
            characterController.height = crouching ? crouchingHeight : standingHeight;
            characterController.center = Vector3.up * characterController.height * 0.5f;
            Vector3 eye = view.localPosition;
            eye.y = Mathf.MoveTowards(eye.y, characterController.height - .2f, Time.deltaTime * 4f);
            view.localPosition = eye;

            Vector2 input = new Vector2(
                (GameplayInput.Held(GameplayControl.Right) ? 1f : 0f) - (GameplayInput.Held(GameplayControl.Left) ? 1f : 0f),
                (GameplayInput.Held(GameplayControl.Forward) ? 1f : 0f) - (GameplayInput.Held(GameplayControl.Backward) ? 1f : 0f)).normalized;
            IsSprinting = !crouching && GameplayInput.Held(GameplayControl.Sprint) && input.sqrMagnitude > 0f;
            float speed = (crouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed) * movementMultiplier;
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, acceleration * Time.deltaTime);
            lastPlanarMovement = planarVelocity;

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity -= gravity * Time.deltaTime;
            Vector3 before = transform.position;
            characterController.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            Vector3 displacement = transform.position - before;
            displacement.y = 0f;
            CurrentPlanarSpeed = displacement.magnitude / Mathf.Max(.0001f, Time.deltaTime);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (IsSprinting && lastPlanarMovement.sqrMagnitude > 0f && Vector3.Dot(lastPlanarMovement.normalized, hit.normal) < -0.65f)
            {
                HardCollision?.Invoke();
            }
        }

        private void SetCursorLocked(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
