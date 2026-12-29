using UnityEngine;
using UnityEngine.InputSystem;

namespace Aftertone.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("카메라 & 이동 속도")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.2f;
        [SerializeField] private float crouchSpeed = 1.8f;
        [SerializeField] private float gravity = -18f;

        [Header("앉기 (은신) & 천장 감지")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.15f;
        [SerializeField] private float standingEyeY = 1.6f;
        [SerializeField] private float crouchEyeY = 0.98f;
        [SerializeField] private float crouchTransitionSpeed = 10f;
        [SerializeField] private LayerMask ceilingCheckMask = ~0;

        [Header("시점 (마우스)")]
        [SerializeField] private float mouseSensitivity = 1.5f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("스태미나")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainPerSec = 22f;
        [SerializeField] private float staminaRecoverPerSec = 16f;
        [SerializeField] private float staminaRecoverDelay = 1.2f;

        [Header("헤드밥 (옵션 연동용)")]
        [SerializeField, Range(0f, 1f)] private float headBobIntensity = 0.6f;
        [SerializeField] private float walkBobFrequency = 8.5f;
        [SerializeField] private float walkBobAmplitude = 0.035f;

        private CharacterController _controller;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;

        private float _pitch;
        private float _verticalVelocity;
        private float _currentEyeY;
        private float _currentStamina;
        private float _recoverTimer;
        private float _bobTimer;
        private bool _isCrouching;
        private bool _inputEnabled = true;

        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching => _isCrouching;
        public float NormalizedStamina => maxStamina > 0f ? _currentStamina / maxStamina : 0f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _currentStamina = maxStamina;
            _currentEyeY = standingEyeY;

            if (cameraRoot != null)
            {
                Vector3 pos = cameraRoot.localPosition;
                pos.y = standingEyeY;
                cameraRoot.localPosition = pos;
            }

            SetupInputActions();
        }

        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");

            _crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            _crouchAction.AddBinding("<Keyboard>/c");
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _sprintAction?.Enable();
            _crouchAction?.Enable();
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _sprintAction?.Disable();
            _crouchAction?.Disable();
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _sprintAction?.Dispose();
            _crouchAction?.Dispose();
        }

        private void Update()
        {
            if (!_inputEnabled)
            {
                IsMoving = false;
                IsSprinting = false;
                return;
            }

            HandleLook();
            HandleCrouch();
            HandleMovement();
            HandleHeadBob();
        }

        private void HandleLook()
        {
            if (cameraRoot == null) return;

            Vector2 delta = _lookAction.ReadValue<Vector2>();
            float yaw = delta.x * mouseSensitivity * 0.1f;
            float pitchDelta = delta.y * mouseSensitivity * 0.1f;

            transform.Rotate(Vector3.up * yaw);
            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);
            cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void HandleCrouch()
        {
            bool wantsCrouch = _crouchAction.IsPressed();

            if (wantsCrouch)
            {
                _isCrouching = true;
            }
            else if (_isCrouching && CanStandUp())
            {
                _isCrouching = false;
            }

            float targetHeight = _isCrouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

            Vector3 center = _controller.center;
            center.y = _controller.height * 0.5f;
            _controller.center = center;

            float targetEyeY = _isCrouching ? crouchEyeY : standingEyeY;
            _currentEyeY = Mathf.Lerp(_currentEyeY, targetEyeY, Time.deltaTime * crouchTransitionSpeed);
        }

        private bool CanStandUp()
        {
            float radius = _controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (_controller.height - radius);
            float checkDistance = standingHeight - _controller.height + 0.08f;
            if (checkDistance <= 0f) return true;

            int safeMask = ceilingCheckMask & ~(1 << gameObject.layer);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, checkDistance, safeMask, QueryTriggerInteraction.Ignore);
        }

        private void HandleMovement()
        {
            Vector2 input = _moveAction.ReadValue<Vector2>();
            Vector3 moveDir = (transform.right * input.x + transform.forward * input.y);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            IsMoving = moveDir.sqrMagnitude > 0.01f;

            bool wantsSprint = _sprintAction.IsPressed() && IsMoving && !_isCrouching && input.y > 0.1f;
            if (wantsSprint && _currentStamina > 1f)
            {
                IsSprinting = true;
                _currentStamina = Mathf.Max(0f, _currentStamina - staminaDrainPerSec * Time.deltaTime);
                _recoverTimer = staminaRecoverDelay;
            }
            else
            {
                IsSprinting = false;
                if (_recoverTimer > 0f)
                {
                    _recoverTimer -= Time.deltaTime;
                }
                else
                {
                    _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRecoverPerSec * Time.deltaTime);
                }
            }

            float speed = _isCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void HandleHeadBob()
        {
            if (cameraRoot == null) return;

            float bobOffset = 0f;
            if (IsMoving && _controller.isGrounded && headBobIntensity > 0.001f)
            {
                float speedFactor = IsSprinting ? 1.45f : (_isCrouching ? 0.65f : 1f);
                _bobTimer += Time.deltaTime * walkBobFrequency * speedFactor;
                bobOffset = Mathf.Sin(_bobTimer) * walkBobAmplitude * speedFactor * headBobIntensity;
            }
            else
            {
                _bobTimer = 0f;
            }

            Vector3 pos = cameraRoot.localPosition;
            pos.y = Mathf.Lerp(pos.y, _currentEyeY + bobOffset, Time.deltaTime * 12f);
            cameraRoot.localPosition = pos;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetMouseSensitivity(float value) => mouseSensitivity = Mathf.Clamp(value, 0.2f, 5f);
        public void SetHeadBobIntensity(float value) => headBobIntensity = Mathf.Clamp01(value);
    }
}