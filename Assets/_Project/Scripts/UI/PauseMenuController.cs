using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aftertone.Core;
using Aftertone.Player;

namespace Aftertone.UI
{
    public class PauseMenuController : MonoBehaviour
    {
        [Header("플레이어 참조")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private InteractionDetector interactionDetector;

        [Header("패널 & 탭")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject mainTabPanel;
        [SerializeField] private GameObject optionsTabPanel;

        [Header("옵션 슬라이더 & 수치(Val_) 텍스트")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text valVolumeText;

        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text valSensitivityText;

        [SerializeField] private Slider fovSlider;
        [SerializeField] private TMP_Text valFovText;

        [SerializeField] private Slider headBobSlider;
        [SerializeField] private TMP_Text valHeadBobText;

        [SerializeField] private Slider noiseSlider;
        [SerializeField] private TMP_Text valNoiseText;

        [Header("씬 이동 설정")]
        [SerializeField] private string titleSceneName = "00_Title";

        private InputAction _pauseAction;
        private bool _isPaused;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (interactionDetector == null) interactionDetector = FindFirstObjectByType<InteractionDetector>();

            _pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable() => _pauseAction?.Enable();
        private void OnDisable() => _pauseAction?.Disable();

        private void Start()
        {
            BindSliders();
            SyncSlidersFromSettings();

            if (pauseRoot != null) pauseRoot.SetActive(false);
            ShowMainTab();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            _pauseAction?.Dispose();
        }

        private void Update()
        {
            if (_pauseAction != null && _pauseAction.WasPressedThisFrame())
            {
                if (_isPaused) ResumeGame();
                else PauseGame();
            }
        }

        public void PauseGame()
        {
            _isPaused = true;
            Time.timeScale = 0f;

            if (pauseRoot != null) pauseRoot.SetActive(true);
            ShowMainTab();
            SyncSlidersFromSettings();

            if (playerController != null)
            {
                playerController.SetInputEnabled(false);
                playerController.SetCursorLocked(false);
            }
            if (interactionDetector != null) interactionDetector.SetDetectionEnabled(false);
        }

        public void ResumeGame()
        {
            _isPaused = false;
            Time.timeScale = 1f;

            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.SaveSettings();
            }

            if (pauseRoot != null) pauseRoot.SetActive(false);

            if (playerController != null)
            {
                playerController.SetInputEnabled(true);
                playerController.SetCursorLocked(true);
            }
            if (interactionDetector != null) interactionDetector.SetDetectionEnabled(true);
        }

        public void ShowMainTab()
        {
            if (mainTabPanel != null) mainTabPanel.SetActive(true);
            if (optionsTabPanel != null) optionsTabPanel.SetActive(false);
        }

        public void ShowOptionsTab()
        {
            if (mainTabPanel != null) mainTabPanel.SetActive(false);
            if (optionsTabPanel != null) optionsTabPanel.SetActive(true);
            SyncSlidersFromSettings();
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            if (GameSettingsManager.Instance != null) GameSettingsManager.Instance.SaveSettings();

            if (Application.CanStreamedLevelBeLoaded(titleSceneName))
            {
                SceneManager.LoadScene(titleSceneName);
            }
            else
            {
                Debug.LogWarning($"[PauseMenu] '{titleSceneName}' 씬이 아직 Build Settings에 등록되지 않았습니다.");
            }
        }

        private void BindSliders()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            if (fovSlider != null) fovSlider.onValueChanged.AddListener(OnFovChanged);
            if (headBobSlider != null) headBobSlider.onValueChanged.AddListener(OnHeadBobChanged);
            if (noiseSlider != null) noiseSlider.onValueChanged.AddListener(OnNoiseChanged);
        }

        private void SyncSlidersFromSettings()
        {
            GameSettingsManager settings = GameSettingsManager.Instance;
            if (settings == null) return;

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(settings.MasterVolume);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(settings.MouseSensitivity);
            if (fovSlider != null) fovSlider.SetValueWithoutNotify(settings.CameraFov);
            if (headBobSlider != null) headBobSlider.SetValueWithoutNotify(settings.HeadBobIntensity);
            if (noiseSlider != null) noiseSlider.SetValueWithoutNotify(settings.ScreenNoiseIntensity);

            RefreshValueLabels(settings);
        }

        private void RefreshValueLabels(GameSettingsManager settings)
        {
            if (valVolumeText != null) valVolumeText.text = $"{Mathf.RoundToInt(settings.MasterVolume * 100f)}%";
            if (valSensitivityText != null) valSensitivityText.text = $"{settings.MouseSensitivity:F1}";
            if (valFovText != null) valFovText.text = $"{Mathf.RoundToInt(settings.CameraFov)}";
            if (valHeadBobText != null) valHeadBobText.text = $"{Mathf.RoundToInt(settings.HeadBobIntensity * 100f)}%";
            if (valNoiseText != null) valNoiseText.text = $"{Mathf.RoundToInt(settings.ScreenNoiseIntensity * 100f)}%";
        }

        private void OnVolumeChanged(float v)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetMasterVolume(v);
            RefreshValueLabels(GameSettingsManager.Instance);
        }

        private void OnSensitivityChanged(float v)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetMouseSensitivity(v);
            RefreshValueLabels(GameSettingsManager.Instance);
        }

        private void OnFovChanged(float v)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetCameraFov(v);
            RefreshValueLabels(GameSettingsManager.Instance);
        }

        private void OnHeadBobChanged(float v)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetHeadBobIntensity(v);
            RefreshValueLabels(GameSettingsManager.Instance);
        }

        private void OnNoiseChanged(float v)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetScreenNoiseIntensity(v);
            RefreshValueLabels(GameSettingsManager.Instance);
        }
    }
}