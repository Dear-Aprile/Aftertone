using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Aftertone.AI;
using Aftertone.Core;
using Aftertone.Rendering;

namespace Aftertone.Tools
{
    public class PhoneTool : MonoBehaviour, ITool
    {
        public enum PhoneApp { Camera, Messages }

        [Header("렌즈 카메라 & 머티리얼")]
        [SerializeField] private ManualRenderCamera lensCamera;
        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private Material cameraFeedMaterial;
        [SerializeField] private Material appBackgroundMaterial;
        [SerializeField] private Material standbyMaterial;
        [SerializeField] private Light screenGlowLight;

        [Header("오른손 포즈 (ToolSwayMotion 연동)")]
        [SerializeField] private Vector3 hipLocalPosition = new Vector3(0.21f, -0.17f, 0.42f);
        [SerializeField] private Vector3 hipLocalEuler = new Vector3(14f, -22f, 8f);
        [SerializeField] private Vector3 inspectLocalPosition = new Vector3(0.04f, -0.02f, 0.30f);
        [SerializeField] private Vector3 inspectLocalEuler = new Vector3(2f, -4f, 1f);

        [Header("디지털 줌 (카메라 앱에서 R 키)")]
        [SerializeField] private float normalLensFov = 62f;
        [SerializeField] private float zoomedLensFov = 32f;
        [SerializeField] private float zoomLerpSpeed = 10f;

        [Header("귀신 근접 전파 간섭")]
        [SerializeField] private float interferenceStartDistance = 14f;
        [SerializeField] private float interferenceMaxDistance = 3.2f;
        [SerializeField] private float maxJitterAmount = 0.0022f;

        [Header("다이제틱 액정 UI 참조")]
        [SerializeField] private GameObject screenCanvasRoot;
        [SerializeField] private GameObject cameraOverlayGroup;
        [SerializeField] private GameObject messagesAppGroup;
        [SerializeField] private Image interferenceOverlay;
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private TMP_Text signalText;
        [SerializeField] private TMP_Text batteryText;
        [SerializeField] private TMP_Text liveBadgeText;
        [SerializeField] private TMP_Text messagesBodyText;

        [Header("사운드 (선택)")]
        [SerializeField] private AudioClip toggleClip;

        private ToolSwayMotion _swayMotion;
        private InputAction _switchAppAction;
        private InputAction _zoomAction;

        private LensOnlyEntity[] _trackedEntities;
        private float _interferenceCheckTimer;
        private float _currentInterference;

        private bool _isEquipped;
        private bool _isScreenOn = true;
        private bool _isInspecting;
        private bool _isZoomed;
        private PhoneApp _currentApp = PhoneApp.Camera;

        private float _elapsedMinutes;
        private float _batteryPercent = 84f;

        public string ToolId => "phone";
        public string DisplayName => "스마트폰";
        public int SlotIndex => 1;
        public bool IsEquipped => _isEquipped;
        public bool IsLensActive => _isEquipped && _isScreenOn && _currentApp == PhoneApp.Camera;
        public Camera LensCamera => lensCamera != null ? lensCamera.TargetCamera : null;

        private void Awake()
        {
            _swayMotion = GetComponent<ToolSwayMotion>();

            _switchAppAction = new InputAction("PhoneSwitchApp", InputActionType.Button, "<Keyboard>/q");
            _switchAppAction.AddBinding("<Keyboard>/tab");

            _zoomAction = new InputAction("PhoneZoom", InputActionType.Button, "<Keyboard>/r");

            ApplyVisualState();
        }

        private void OnEnable()
        {
            _switchAppAction?.Enable();
            _zoomAction?.Enable();
        }

        private void OnDisable()
        {
            _switchAppAction?.Disable();
            _zoomAction?.Disable();
        }

        private void OnDestroy()
        {
            _switchAppAction?.Dispose();
            _zoomAction?.Dispose();
        }

        private void Start()
        {
            _trackedEntities = FindObjectsByType<LensOnlyEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (!_isEquipped) return;

            bool canReadInput = Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked;
            if (canReadInput)
            {
                if (_switchAppAction.WasPressedThisFrame())
                {
                    SwitchApp();
                }

                if (_currentApp == PhoneApp.Camera && _isScreenOn && _zoomAction.WasPressedThisFrame())
                {
                    _isZoomed = !_isZoomed;
                    UpdateCameraBadges();
                    PlayToggleSound();
                }
            }

            UpdateLensZoom();
            UpdateStatusBar();
            UpdateSignalInterference();
        }

        public void OnEquip()
        {
            _isEquipped = true;
            _isInspecting = false;
            _trackedEntities = FindObjectsByType<LensOnlyEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (_swayMotion != null)
            {
                _swayMotion.SetTargetPose(hipLocalPosition, hipLocalEuler, 1f);
                _swayMotion.TriggerEquipLift();
            }

            ApplyVisualState();
            PlayToggleSound();
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            _isInspecting = false;
            _isZoomed = false;
            _currentInterference = 0f;
            ApplyVisualState();
        }

        public void OnPrimaryUse()
        {
            _isScreenOn = !_isScreenOn;
            ApplyVisualState();
            PlayToggleSound();
        }

        public void OnSecondaryUse()
        {
            _isInspecting = !_isInspecting;
            if (_swayMotion != null)
            {
                if (_isInspecting)
                    _swayMotion.SetTargetPose(inspectLocalPosition, inspectLocalEuler, 0.38f);
                else
                    _swayMotion.SetTargetPose(hipLocalPosition, hipLocalEuler, 1f);
            }
        }

        public void AppendMessage(string sender, string content)
        {
            if (messagesBodyText == null) return;
            messagesBodyText.text += $"\n\n<color=#8FA6C0>[{sender}]</color>\n{content}";
        }

        private void SwitchApp()
        {
            if (!_isScreenOn) _isScreenOn = true;

            _currentApp = (_currentApp == PhoneApp.Camera) ? PhoneApp.Messages : PhoneApp.Camera;
            if (_currentApp != PhoneApp.Camera) _isZoomed = false;

            ApplyVisualState();
            PlayToggleSound();
        }

        private void ApplyVisualState()
        {
            bool showScreen = _isEquipped && _isScreenOn;
            bool showCamera = showScreen && _currentApp == PhoneApp.Camera;
            bool showMessages = showScreen && _currentApp == PhoneApp.Messages;

            if (lensCamera != null)
            {
                lensCamera.SetRenderingActive(showCamera, renderImmediately: true);
            }

            if (screenRenderer != null)
            {
                Material targetMat = standbyMaterial;
                if (showCamera && cameraFeedMaterial != null) targetMat = cameraFeedMaterial;
                else if (showMessages && appBackgroundMaterial != null) targetMat = appBackgroundMaterial;

                if (targetMat != null) screenRenderer.sharedMaterial = targetMat;
            }

            if (screenCanvasRoot != null) screenCanvasRoot.SetActive(showScreen);
            if (cameraOverlayGroup != null) cameraOverlayGroup.SetActive(showCamera);
            if (messagesAppGroup != null) messagesAppGroup.SetActive(showMessages);

            if (screenGlowLight != null)
            {
                screenGlowLight.enabled = showScreen;
            }

            UpdateCameraBadges();
        }

        private void UpdateLensZoom()
        {
            if (LensCamera == null) return;
            float targetFov = (_isScreenOn && _currentApp == PhoneApp.Camera && _isZoomed) ? zoomedLensFov : normalLensFov;
            LensCamera.fieldOfView = Mathf.Lerp(LensCamera.fieldOfView, targetFov, Time.deltaTime * zoomLerpSpeed);
        }

        private void UpdateCameraBadges()
        {
            if (liveBadgeText == null) return;
            string zoomLabel = _isZoomed ? "2.0x" : "1.0x";
            liveBadgeText.text = $"● LIVE   {zoomLabel}";
        }

        private void UpdateStatusBar()
        {
            if (!_isScreenOn) return;

            _elapsedMinutes += Time.deltaTime * 0.25f;
            int totalMinutes = 2 * 60 + 14 + Mathf.FloorToInt(_elapsedMinutes);
            int hour = (totalMinutes / 60) % 24;
            int minute = totalMinutes % 60;

            if (clockText != null) clockText.text = $"{hour:00}:{minute:00}";

            _batteryPercent = Mathf.Max(5f, _batteryPercent - Time.deltaTime * 0.015f);
            if (batteryText != null) batteryText.text = $"{Mathf.RoundToInt(_batteryPercent)}%";
        }

        private void UpdateSignalInterference()
        {
            if (!_isScreenOn) return;

            _interferenceCheckTimer += Time.deltaTime;
            if (_interferenceCheckTimer >= 0.15f)
            {
                _interferenceCheckTimer = 0f;
                float nearest = float.MaxValue;

                if (_trackedEntities != null)
                {
                    foreach (LensOnlyEntity entity in _trackedEntities)
                    {
                        if (entity == null || !entity.gameObject.activeInHierarchy) continue;
                        Renderer r = entity.GetComponentInChildren<Renderer>(false);
                        if (r == null || !r.enabled) continue;

                        float dist = Vector3.Distance(transform.position, entity.transform.position);
                        if (dist < nearest) nearest = dist;
                    }
                }

                if (nearest < interferenceStartDistance)
                {
                    _currentInterference = Mathf.InverseLerp(interferenceStartDistance, interferenceMaxDistance, nearest);
                }
                else
                {
                    _currentInterference = 0f;
                }
            }

            // 신호 막대 텍스트 갱신
            if (signalText != null)
            {
                if (_currentInterference > 0.72f)
                {
                    signalText.text = "신호 없음";
                    signalText.color = new Color(0.92f, 0.34f, 0.34f, 1f);
                }
                else if (_currentInterference > 0.45f)
                {
                    signalText.text = "■□□□";
                    signalText.color = new Color(0.95f, 0.72f, 0.35f, 1f);
                }
                else if (_currentInterference > 0.18f)
                {
                    signalText.text = "■■□□";
                    signalText.color = new Color(0.85f, 0.88f, 0.92f, 1f);
                }
                else
                {
                    signalText.text = "■■■□";
                    signalText.color = new Color(0.82f, 0.88f, 0.95f, 1f);
                }
            }

            // 화면 노이즈 오버레이 & 미세 떨림 (옵션의 화면 노이즈 강도 반영)
            float userNoiseScale = GameSettingsManager.Instance != null
                ? GameSettingsManager.Instance.ScreenNoiseIntensity
                : 0.7f;

            if (interferenceOverlay != null)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 24f, 1.37f);
                float alpha = _currentInterference * (0.14f + flicker * 0.28f) * userNoiseScale;
                Color c = interferenceOverlay.color;
                c.a = alpha;
                interferenceOverlay.color = c;
            }

            if (_swayMotion != null && _currentInterference > 0.5f && userNoiseScale > 0.05f)
            {
                float j = (_currentInterference - 0.5f) * 2f * maxJitterAmount * userNoiseScale;
                _swayMotion.AddMicroJitter(new Vector3(Random.Range(-j, j), Random.Range(-j, j), 0f));
            }
        }

        private void PlayToggleSound()
        {
            if (toggleClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(toggleClip, transform.position, 0.5f);
            }
        }
    }
}