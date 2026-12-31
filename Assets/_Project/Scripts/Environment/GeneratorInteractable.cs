using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Environment
{
    [RequireComponent(typeof(AudioSource))]
    public class GeneratorInteractable : MonoBehaviour, IInteractable
    {
        [Header("시각 표시 & 사운드")]
        [SerializeField] private Renderer statusLedRenderer;
        [SerializeField] private AudioClip runningHumLoopClip;
        [SerializeField] private AudioClip failClickClip;

        private AudioSource _humSource;
        private Material _ledRuntimeMat;
        private bool _isRunning;
        private float _feedbackTimer;

        public string InteractionPrompt
        {
            get
            {
                if (_isRunning) return "발전기 정상 가동 중";
                if (BuildingPowerManager.Instance == null) return "비상 발전기";

                if (BuildingPowerManager.Instance.IsPowerOn)
                {
                    return "비상 발전기 (대기 중)";
                }

                int have = BuildingPowerManager.Instance.CollectedFuses;
                int need = BuildingPowerManager.Instance.RequiredFuseCount;

                if (_feedbackTimer > 0f && have < need)
                {
                    return $"고압 퓨즈 부족 ({have}/{need})";
                }

                return have >= need
                    ? $"퓨즈 장착 및 발전기 가동 ({have}/{need})"
                    : $"비상 발전기 점검 (퓨즈 {have}/{need})";
            }
        }

        public bool CanInteract => !_isRunning;

        private void Awake()
        {
            _humSource = GetComponent<AudioSource>();
            _humSource.loop = true;
            _humSource.playOnAwake = false;
            _humSource.spatialBlend = 1f;
            _humSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _humSource.minDistance = 2.0f;
            _humSource.maxDistance = 20.0f;
            _humSource.volume = 0.45f;

            if (GetComponent<AudioLowPassFilter>() == null) gameObject.AddComponent<AudioLowPassFilter>();
            if (GetComponent<SpatialAudioOcclusion>() == null) gameObject.AddComponent<SpatialAudioOcclusion>();

            if (statusLedRenderer != null)
            {
                _ledRuntimeMat = statusLedRenderer.material;
            }
            UpdateLedColor(new Color(0.92f, 0.22f, 0.18f));
        }

        private void OnDestroy()
        {
            if (_ledRuntimeMat != null) Destroy(_ledRuntimeMat);
        }

        private void Update()
        {
            if (_feedbackTimer > 0f) _feedbackTimer -= Time.deltaTime;
        }

        public void Interact(GameObject interactor)
        {
            if (_isRunning || BuildingPowerManager.Instance == null) return;

            if (BuildingPowerManager.Instance.TryRestorePower(transform.position))
            {
                _isRunning = true;
                UpdateLedColor(new Color(0.18f, 0.95f, 0.42f));

                if (runningHumLoopClip != null)
                {
                    _humSource.clip = runningHumLoopClip;
                    _humSource.Play();
                }
            }
            else
            {
                _feedbackTimer = 1.8f;
                if (failClickClip != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX3D(failClickClip, transform.position, 0.7f);
                }
            }
        }

        private void UpdateLedColor(Color c)
        {
            if (_ledRuntimeMat == null) return;
            _ledRuntimeMat.SetColor("_BaseColor", c);
            _ledRuntimeMat.EnableKeyword("_EMISSION");
            _ledRuntimeMat.SetColor("_EmissionColor", c * 2.0f);
        }
    }
}