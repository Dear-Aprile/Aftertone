using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Aftertone.Core;
using Aftertone.Player;
using Aftertone.Rendering;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class CCTVConsoleInteractable : MonoBehaviour, IInteractable
    {
        [Serializable]
        public class CctvChannel
        {
            public string channelCode = "CAM-01";
            public string locationLabel = "1층 로비";
            public ManualRenderCamera cameraController;
        }

        [Header("공유 RenderTexture & 채널 목록")]
        [SerializeField] private RenderTexture sharedCctvTexture;
        [SerializeField] private Material cctvScreenMaterial;
        [SerializeField] private CctvChannel[] channels;

        [Header("모니터 시점 고정 & UI")]
        [SerializeField] private Transform viewAnchor;
        [SerializeField] private TMP_Text channelHeaderText;
        [SerializeField] private TMP_Text timestampText;
        [SerializeField] private TMP_Text controlHintText;
        [SerializeField] private float cameraLerpSpeed = 10f;
        [SerializeField] private float idlePreviewDistance = 6.5f;

        [Header("사운드 (선택)")]
        [SerializeField] private AudioClip switchChannelClip;

        private FirstPersonController _playerController;
        private InteractionDetector _interactionDetector;
        private ToolManager _toolManager;
        private Camera _mainCamera;

        private InputAction _prevChannelAction;
        private InputAction _nextChannelAction;
        private InputAction _exitAction;

        private int _currentChannelIndex;
        private bool _isViewing;
        private float _reenterCooldown;
        private float _elapsedSeconds;

        private static readonly int NoiseStrengthProp = Shader.PropertyToID("_NoiseStrength");
        private static readonly int ScanlineStrengthProp = Shader.PropertyToID("_ScanlineStrength");

        public string InteractionPrompt => "보안 모니터 확인";
        public bool CanInteract => !_isViewing && _reenterCooldown <= 0f && channels != null && channels.Length > 0;

        private void Awake()
        {
            _prevChannelAction = new InputAction("CCTVPrev", InputActionType.Button, "<Keyboard>/a");
            _prevChannelAction.AddBinding("<Keyboard>/leftArrow");

            _nextChannelAction = new InputAction("CCTVNext", InputActionType.Button, "<Keyboard>/d");
            _nextChannelAction.AddBinding("<Keyboard>/rightArrow");

            _exitAction = new InputAction("CCTVExit", InputActionType.Button, "<Keyboard>/e");
            _exitAction.AddBinding("<Mouse>/rightButton");
        }

        private void OnEnable()
        {
            _prevChannelAction?.Enable();
            _nextChannelAction?.Enable();
            _exitAction?.Enable();

            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnScreenNoiseChanged += ApplyNoiseSetting;
            }
        }

        private void OnDisable()
        {
            _prevChannelAction?.Disable();
            _nextChannelAction?.Disable();
            _exitAction?.Disable();

            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnScreenNoiseChanged -= ApplyNoiseSetting;
            }
        }

        private void OnDestroy()
        {
            _prevChannelAction?.Dispose();
            _nextChannelAction?.Dispose();
            _exitAction?.Dispose();
        }

        private void Start()
        {
            _playerController = FindFirstObjectByType<FirstPersonController>();
            _interactionDetector = FindFirstObjectByType<InteractionDetector>();
            _toolManager = FindFirstObjectByType<ToolManager>();
            _mainCamera = Camera.main;

            if (channels != null)
            {
                foreach (CctvChannel ch in channels)
                {
                    if (ch != null && ch.cameraController != null && sharedCctvTexture != null)
                    {
                        ch.cameraController.AssignTargetTexture(sharedCctvTexture);
                        ch.cameraController.SetRenderingActive(false, false);
                    }
                }
            }

            if (GameSettingsManager.Instance != null)
            {
                ApplyNoiseSetting(GameSettingsManager.Instance.ScreenNoiseIntensity);
            }

            SelectChannel(0, playSound: false);
            UpdateControlHint(false);
        }

        private void Update()
        {
            if (_reenterCooldown > 0f)
            {
                _reenterCooldown -= Time.deltaTime;
            }

            UpdateTimestamp();
            UpdateIdlePreviewRendering();

            if (!_isViewing) return;

            // 일시정지 중에는 입력 무시
            if (Time.timeScale <= 0f) return;

            // 일시정지 복귀 시 플레이어 이동이 풀리지 않게 잠금 유지
            if (_playerController != null) _playerController.SetInputEnabled(false);
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(false);

            if (_exitAction.WasPressedThisFrame())
            {
                ExitView();
                return;
            }

            if (_prevChannelAction.WasPressedThisFrame())
            {
                SelectChannel((_currentChannelIndex - 1 + channels.Length) % channels.Length, playSound: true);
            }
            else if (_nextChannelAction.WasPressedThisFrame())
            {
                SelectChannel((_currentChannelIndex + 1) % channels.Length, playSound: true);
            }
        }

        private void LateUpdate()
        {
            if (!_isViewing || _mainCamera == null || viewAnchor == null) return;

            _mainCamera.transform.position = Vector3.Lerp(_mainCamera.transform.position, viewAnchor.position, Time.deltaTime * cameraLerpSpeed);
            _mainCamera.transform.rotation = Quaternion.Slerp(_mainCamera.transform.rotation, viewAnchor.rotation, Time.deltaTime * cameraLerpSpeed);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;

            if (_playerController == null && interactor != null)
                _playerController = interactor.GetComponentInParent<FirstPersonController>();
            if (_interactionDetector == null && interactor != null)
                _interactionDetector = interactor.GetComponentInParent<InteractionDetector>();
            if (_toolManager == null && interactor != null)
                _toolManager = interactor.GetComponentInParent<ToolManager>();
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            EnterView();
        }

        private void EnterView()
        {
            _isViewing = true;

            if (_toolManager != null) _toolManager.UnequipCurrent();
            if (_playerController != null) _playerController.SetInputEnabled(false);
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(false);

            SelectChannel(_currentChannelIndex, playSound: true);
            UpdateControlHint(true);
        }

        private void ExitView()
        {
            _isViewing = false;
            _reenterCooldown = 0.28f;

            if (_mainCamera != null)
            {
                _mainCamera.transform.localPosition = Vector3.zero;
                _mainCamera.transform.localRotation = Quaternion.identity;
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

            UpdateControlHint(false);
        }

        private void SelectChannel(int index, bool playSound)
        {
            if (channels == null || channels.Length == 0) return;
            _currentChannelIndex = Mathf.Clamp(index, 0, channels.Length - 1);

            for (int i = 0; i < channels.Length; i++)
            {
                ManualRenderCamera cam = channels[i]?.cameraController;
                if (cam == null) continue;

                bool isSelected = (i == _currentChannelIndex);
                cam.SetRenderingActive(isSelected && (_isViewing || IsPlayerNearby()), renderImmediately: isSelected);
            }

            CctvChannel active = channels[_currentChannelIndex];
            if (channelHeaderText != null && active != null)
            {
                channelHeaderText.text = $"● REC  {active.channelCode}  ·  {active.locationLabel}  ({_currentChannelIndex + 1}/{channels.Length})";
            }

            if (playSound && switchChannelClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(switchChannelClip, transform.position, 0.55f);
            }
        }

        private void UpdateIdlePreviewRendering()
        {
            if (channels == null || channels.Length == 0) return;

            ManualRenderCamera activeCam = channels[_currentChannelIndex]?.cameraController;
            if (activeCam == null) return;

            bool shouldRender = _isViewing || IsPlayerNearby();
            if (activeCam.IsRenderingActive != shouldRender)
            {
                activeCam.SetRenderingActive(shouldRender, renderImmediately: shouldRender);
            }
        }

        private bool IsPlayerNearby()
        {
            if (_playerController == null) return false;
            return Vector3.Distance(_playerController.transform.position, transform.position) <= idlePreviewDistance;
        }

        private void UpdateTimestamp()
        {
            if (timestampText == null) return;
            _elapsedSeconds += Time.deltaTime;
            int totalSeconds = 2 * 3600 + 14 * 60 + Mathf.FloorToInt(_elapsedSeconds);
            int hh = (totalSeconds / 3600) % 24;
            int mm = (totalSeconds / 60) % 60;
            int ss = totalSeconds % 60;
            timestampText.text = $"2024-11-03  {hh:00}:{mm:00}:{ss:00}";
        }

        private void UpdateControlHint(bool viewing)
        {
            if (controlHintText == null) return;
            controlHintText.text = viewing
                ? "A / D 채널 전환   ·   E 또는 우클릭 종료"
                : "보안 관제 시스템 대기 중";
        }

        private void ApplyNoiseSetting(float intensity)
        {
            if (cctvScreenMaterial == null) return;
            cctvScreenMaterial.SetFloat(NoiseStrengthProp, Mathf.Lerp(0.02f, 0.22f, intensity));
            cctvScreenMaterial.SetFloat(ScanlineStrengthProp, Mathf.Lerp(0.04f, 0.24f, intensity));
        }
    }
}