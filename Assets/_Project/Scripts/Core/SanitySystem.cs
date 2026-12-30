using System;
using UnityEngine;
using Aftertone.AI;
using Aftertone.Tools;

namespace Aftertone.Core
{
    public class SanitySystem : MonoBehaviour
    {
        [Header("정신력 기본 수치")]
        [SerializeField] private float maxSanity = 100f;
        [SerializeField] private float safeRecoveryCap = 75f;
        [SerializeField] private float safeRecoveryPerSec = 3.5f;
        [SerializeField] private float darknessDrainPerSec = 2.6f;
        [SerializeField] private float dimPhoneDrainPerSec = 0.7f;

        [Header("귀신 근접 정신력 압박")]
        [SerializeField] private float ghostDrainRadius = 8.0f;
        [SerializeField] private float ghostMaxDrainPerSec = 6.0f;

        [Header("조명 판정 & 심박 오디오")]
        [SerializeField] private LayerMask lightOcclusionMask = ~0;
        [SerializeField] private AudioClip heartbeatLoopClip;
        [SerializeField] private AudioSource heartbeatSource;

        private FlashlightTool _flashlight;
        private PhoneTool _phone;
        private Light[] _sceneLights;
        private LensOnlyEntity[] _lensEntities;

        private float _currentSanity;
        private float _envCheckTimer;
        private bool _isInSafeLight;
        private float _currentGhostPressure;
        private int _safeMask;

        public float CurrentSanity => _currentSanity;
        public float MaxSanity => maxSanity;
        public float NormalizedSanity => maxSanity > 0f ? _currentSanity / maxSanity : 0f;
        public bool IsInSafeLight => _isInSafeLight;
        public bool IsLowSanity => _currentSanity <= 35f;

        public event Action<float, float> OnSanityChanged;

        private void Awake()
        {
            _currentSanity = maxSanity;
            int playerLayer = LayerMask.NameToLayer("Player");
            _safeMask = playerLayer >= 0 ? (lightOcclusionMask & ~(1 << playerLayer)) : lightOcclusionMask;

            if (heartbeatSource == null)
            {
                heartbeatSource = gameObject.AddComponent<AudioSource>();
                heartbeatSource.loop = true;
                heartbeatSource.playOnAwake = false;
                heartbeatSource.spatialBlend = 0f;
                heartbeatSource.volume = 0f;
            }
        }

        private void Start()
        {
            _flashlight = GetComponentInChildren<FlashlightTool>(true);
            _phone = GetComponentInChildren<PhoneTool>(true);
            RefreshSceneReferences();

            if (heartbeatLoopClip != null && heartbeatSource != null)
            {
                heartbeatSource.clip = heartbeatLoopClip;
                heartbeatSource.Play();
            }

            OnSanityChanged?.Invoke(_currentSanity, maxSanity);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            _envCheckTimer += Time.deltaTime;
            if (_envCheckTimer >= 0.25f)
            {
                _envCheckTimer = 0f;
                EvaluateEnvironment();
            }

            float delta = 0f;

            if (_currentGhostPressure > 0.01f)
            {
                delta -= _currentGhostPressure * ghostMaxDrainPerSec;
            }
            else if (_isInSafeLight)
            {
                if (_currentSanity < safeRecoveryCap)
                {
                    delta += safeRecoveryPerSec;
                }
            }
            else
            {
                bool hasFlashlight = _flashlight != null && _flashlight.IsLightOn;
                bool hasPhone = _phone != null && _phone.IsLensActive;

                if (!hasFlashlight)
                {
                    delta -= hasPhone ? dimPhoneDrainPerSec : darknessDrainPerSec;
                }
            }

            if (Mathf.Abs(delta) > 0.0001f)
            {
                float next = Mathf.Clamp(_currentSanity + delta * Time.deltaTime, 0f, maxSanity);
                if (delta > 0f && _currentSanity < safeRecoveryCap)
                {
                    next = Mathf.Min(next, safeRecoveryCap);
                }
                SetSanity(next);
            }

            UpdateHeartbeatAudio();
        }

        public void RefreshSceneReferences()
        {
            _sceneLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _lensEntities = FindObjectsByType<LensOnlyEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        public void ApplySanityDamage(float amount)
        {
            if (amount <= 0f) return;
            SetSanity(Mathf.Clamp(_currentSanity - amount, 0f, maxSanity));
        }

        public void RestoreSanity(float amount)
        {
            if (amount <= 0f) return;
            SetSanity(Mathf.Clamp(_currentSanity + amount, 0f, maxSanity));
        }

        public string GetConditionLabel()
        {
            if (_currentSanity > 65f) return "안정";
            if (_currentSanity > 35f) return "불안";
            return "위험";
        }

        private void SetSanity(float value)
        {
            if (Mathf.Approximately(_currentSanity, value)) return;
            _currentSanity = value;
            OnSanityChanged?.Invoke(_currentSanity, maxSanity);
        }

        private void EvaluateEnvironment()
        {
            Vector3 eyePos = transform.position + Vector3.up * 1.45f;

            // 1. 안전한 실내 조명 아래인지 물리 레이캐스트로 판별
            _isInSafeLight = false;
            if (_sceneLights != null)
            {
                foreach (Light l in _sceneLights)
                {
                    if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
                    if (l.transform.IsChildOf(transform)) continue;
                    if (l.type == LightType.Directional || l.intensity < 1.0f) continue;

                    // 붉은 비상등은 안전 광원에서 제외
                    if (l.color.r > 0.7f && l.color.g < 0.35f && l.color.b < 0.35f) continue;

                    Vector3 toPlayer = eyePos - l.transform.position;
                    float dist = toPlayer.magnitude;
                    if (dist > l.range * 0.75f) continue;

                    if (l.type == LightType.Spot)
                    {
                        float angle = Vector3.Angle(l.transform.forward, toPlayer.normalized);
                        if (angle > l.spotAngle * 0.55f) continue;
                    }

                    bool blocked = Physics.Raycast(
                        l.transform.position,
                        toPlayer.normalized,
                        dist - 0.2f,
                        _safeMask,
                        QueryTriggerInteraction.Ignore);

                    if (!blocked)
                    {
                        _isInSafeLight = true;
                        break;
                    }
                }
            }

            // 2. 활성화된 렌즈 귀신 근접 압박 계산
            _currentGhostPressure = 0f;
            if (_lensEntities != null)
            {
                foreach (LensOnlyEntity entity in _lensEntities)
                {
                    if (entity == null || !entity.gameObject.activeInHierarchy) continue;
                    Renderer r = entity.GetComponentInChildren<Renderer>(false);
                    if (r == null || !r.enabled) continue;

                    float dist = Vector3.Distance(transform.position, entity.transform.position);
                    if (dist < ghostDrainRadius)
                    {
                        float pressure = Mathf.InverseLerp(ghostDrainRadius, 1.5f, dist);
                        if (pressure > _currentGhostPressure) _currentGhostPressure = pressure;
                    }
                }
            }
        }

        private void UpdateHeartbeatAudio()
        {
            if (heartbeatSource == null || heartbeatSource.clip == null) return;

            float stress = Mathf.InverseLerp(60f, 15f, _currentSanity);
            float targetVol = stress * 0.55f;
            float targetPitch = Mathf.Lerp(0.95f, 1.38f, stress);

            heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume, targetVol, Time.deltaTime * 4f);
            heartbeatSource.pitch = Mathf.Lerp(heartbeatSource.pitch, targetPitch, Time.deltaTime * 4f);
        }
    }
}