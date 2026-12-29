using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aftertone.Player;

namespace Aftertone.Core
{
    public class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance { get; private set; }

        private const string KeyVolume = "Settings_MasterVolume";
        private const string KeySensitivity = "Settings_MouseSensitivity";
        private const string KeyFov = "Settings_CameraFov";
        private const string KeyHeadBob = "Settings_HeadBob";
        private const string KeyNoise = "Settings_ScreenNoise";

        public float MasterVolume { get; private set; } = 0.8f;
        public float MouseSensitivity { get; private set; } = 1.5f;
        public float CameraFov { get; private set; } = 65f;
        public float HeadBobIntensity { get; private set; } = 0.6f;
        public float ScreenNoiseIntensity { get; private set; } = 0.7f;

        public event Action<float> OnScreenNoiseChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            LoadSettings();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            ApplyAllToCurrentScene();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyAllToCurrentScene();
        }

        private void LoadSettings()
        {
            MasterVolume = PlayerPrefs.GetFloat(KeyVolume, 0.8f);
            MouseSensitivity = PlayerPrefs.GetFloat(KeySensitivity, 1.5f);
            CameraFov = PlayerPrefs.GetFloat(KeyFov, 65f);
            HeadBobIntensity = PlayerPrefs.GetFloat(KeyHeadBob, 0.6f);
            ScreenNoiseIntensity = PlayerPrefs.GetFloat(KeyNoise, 0.7f);
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        }

        public void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.2f, 5f);
            PlayerPrefs.SetFloat(KeySensitivity, MouseSensitivity);
            ApplyPlayerSettings();
        }

        public void SetCameraFov(float value)
        {
            CameraFov = Mathf.Clamp(value, 55f, 95f);
            PlayerPrefs.SetFloat(KeyFov, CameraFov);
            ApplyCameraFov();
        }

        public void SetHeadBobIntensity(float value)
        {
            HeadBobIntensity = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyHeadBob, HeadBobIntensity);
            ApplyPlayerSettings();
        }

        public void SetScreenNoiseIntensity(float value)
        {
            ScreenNoiseIntensity = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyNoise, ScreenNoiseIntensity);
            OnScreenNoiseChanged?.Invoke(ScreenNoiseIntensity);
        }

        public void SaveSettings()
        {
            PlayerPrefs.Save();
        }

        public void ApplyAllToCurrentScene()
        {
            AudioListener.volume = MasterVolume;
            ApplyPlayerSettings();
            ApplyCameraFov();
            OnScreenNoiseChanged?.Invoke(ScreenNoiseIntensity);
        }

        private void ApplyPlayerSettings()
        {
            FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
            if (player == null) return;

            player.SetMouseSensitivity(MouseSensitivity);
            player.SetHeadBobIntensity(HeadBobIntensity);
        }

        private void ApplyCameraFov()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.fieldOfView = CameraFov;
            }
        }
    }
}