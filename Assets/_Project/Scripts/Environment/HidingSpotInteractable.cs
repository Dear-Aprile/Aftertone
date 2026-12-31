using UnityEngine;
using UnityEngine.InputSystem;
using Aftertone.Core;
using Aftertone.Player;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class HidingSpotInteractable : MonoBehaviour, IInteractable
    {
        public static bool IsPlayerHiding { get; private set; }
        public static HidingSpotInteractable CurrentSpot { get; private set; }
        public static float LastEnteredTime { get; private set; }

        [Header("은신 기준점 & 라벨")]
        [SerializeField] private string spotLabel = "옷장";
        [SerializeField] private Transform hideAnchor;
        [SerializeField] private Transform exitAnchor;

        [Header("문틈 엿보기 각도 제한")]
        [SerializeField] private float maxPeekYaw = 26f;
        [SerializeField] private float maxPeekPitch = 14f;
        [SerializeField] private float peekSensitivity = 0.08f;

        [Header("사운드 & 소음")]
        [SerializeField] private AudioClip enterClip;
        [SerializeField] private AudioClip exitClip;
        [SerializeField] private float exitNoiseRadius = 3.0f;

        private FirstPersonController _playerController;
        private CharacterController _charController;
        private InteractionDetector _interactionDetector;
        private ToolManager _toolManager;
        private Camera _mainCamera;

        private InputAction _exitAction;
        private bool _isOccupied;
        private float _inputLockTimer;
        private float _reenterCooldown;
        private float _peekYaw;
        private float _peekPitch;

        public string InteractionPrompt => $"{spotLabel}에 숨기";
        public bool CanInteract => !IsPlayerHiding && !_isOccupied && _reenterCooldown <= 0f;

        private void Awake()
        {
            _exitAction = new InputAction("ExitHide", InputActionType.Button, "<Keyboard>/e");
            _exitAction.AddBinding("<Mouse>/rightButton");
        }

        private void OnEnable() => _exitAction?.Enable();
        private void OnDisable() => _exitAction?.Disable();

        private void OnDestroy()
        {
            if (CurrentSpot == this)
            {
                IsPlayerHiding = false;
                CurrentSpot = null;
            }
            _exitAction?.Dispose();
        }

        private void Update()
        {
            if (_reenterCooldown > 0f) _reenterCooldown -= Time.deltaTime;
            if (!_isOccupied) return;
            if (Time.timeScale <= 0f) return;

            // 일시정지 복귀 시에도 은신 잠금 유지
            if (_playerController != null) _playerController.SetInputEnabled(false);
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(false);

            if (_inputLockTimer > 0f)
            {
                _inputLockTimer -= Time.deltaTime;
            }
            else if (_exitAction.WasPressedThisFrame())
            {
                ExitHiding();
                return;
            }

            UpdatePeekLook();
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract || interactor == null) return;

            _playerController = interactor.GetComponentInParent<FirstPersonController>();
            _charController = interactor.GetComponentInParent<CharacterController>();
            _interactionDetector = interactor.GetComponentInParent<InteractionDetector>();
            _toolManager = interactor.GetComponentInParent<ToolManager>();
            _mainCamera = Camera.main;

            EnterHiding();
        }

        public void ForceExitFromCatch()
        {
            if (!_isOccupied) return;
            ExitHiding(emitExitNoise: false);
        }

        private void EnterHiding()
        {
            _isOccupied = true;
            IsPlayerHiding = true;
            CurrentSpot = this;
            LastEnteredTime = Time.time;
            _inputLockTimer = 0.28f;
            _peekYaw = 0f;
            _peekPitch = 0f;

            if (_toolManager != null) _toolManager.UnequipCurrent();
            if (_playerController != null) _playerController.SetInputEnabled(false);
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(false);

            if (_charController != null && hideAnchor != null)
            {
                _charController.enabled = false;
                _charController.transform.position = hideAnchor.position;
                _charController.transform.rotation = hideAnchor.rotation;
            }

            if (_mainCamera != null)
            {
                _mainCamera.transform.localRotation = Quaternion.identity;
            }

            PlayClip(enterClip, 0.65f);
            Debug.Log($"[은신] {spotLabel} 안에 숨었습니다. (E 또는 우클릭으로 나오기)");
        }

        private void ExitHiding(bool emitExitNoise = true)
        {
            _isOccupied = false;
            IsPlayerHiding = false;
            if (CurrentSpot == this) CurrentSpot = null;
            _reenterCooldown = 0.35f;

            if (_mainCamera != null)
            {
                _mainCamera.transform.localRotation = Quaternion.identity;
            }

            if (_charController != null)
            {
                if (exitAnchor != null)
                {
                    _charController.transform.position = exitAnchor.position;
                    _charController.transform.rotation = exitAnchor.rotation;
                }
                _charController.enabled = true;
            }

            if (_playerController != null)
            {
                _playerController.SetInputEnabled(true);
                _playerController.SetCursorLocked(true);
            }

            if (_interactionDetector != null)
            {
                _interactionDetector.SetDetectionEnabled(true);
            }

            PlayClip(exitClip != null ? exitClip : enterClip, 0.65f);
            if (emitExitNoise)
            {
                NoiseBus.Emit(transform.position, exitNoiseRadius, "HideExit");
            }
        }

        private void UpdatePeekLook()
        {
            if (_mainCamera == null || Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 delta = Mouse.current.delta.ReadValue();
            float sensMul = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.MouseSensitivity : 1f;

            _peekYaw = Mathf.Clamp(_peekYaw + delta.x * peekSensitivity * sensMul, -maxPeekYaw, maxPeekYaw);
            _peekPitch = Mathf.Clamp(_peekPitch - delta.y * peekSensitivity * sensMul, -maxPeekPitch, maxPeekPitch);

            _mainCamera.transform.localRotation = Quaternion.Euler(_peekPitch, _peekYaw, 0f);
        }

        private void PlayClip(AudioClip clip, float volume)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(clip, transform.position, volume);
            }
        }
    }
}