using TMPro;
using UnityEngine;
using Aftertone.AI;
using Aftertone.Core;

namespace Aftertone.Tools
{
    public class EmfDetectorTool : MonoBehaviour, ITool
    {
        public enum DetectorMode { EMF, Thermal }

        [Header("5단계 LED 렌더러 (순서: 1단계 녹색 → 5단계 빨강)")]
        [SerializeField] private Renderer[] ledRenderers = new Renderer[5];
        [SerializeField] private TMP_Text readoutText;

        [Header("감지 거리 & 온도 기준")]
        [SerializeField] private float ghostDetectRadius = 12.5f;
        [SerializeField] private float ambientTemperatureC = 18.5f;
        [SerializeField] private float ghostColdTempC = -3.8f;

        [Header("사운드 (비프음 비워두면 자동 합성)")]
        [SerializeField] private AudioClip toggleClip;
        [SerializeField] private AudioClip beepClip;

        private static readonly Color[] LedColors =
        {
            new Color(0.18f, 0.92f, 0.35f), // Lv1 녹색
            new Color(0.55f, 0.95f, 0.20f), // Lv2 연두
            new Color(0.96f, 0.85f, 0.16f), // Lv3 노랑
            new Color(0.98f, 0.46f, 0.12f), // Lv4 주황
            new Color(0.98f, 0.14f, 0.14f)  // Lv5 빨강
        };

        private static readonly Color LedOffColor = new Color(0.06f, 0.07f, 0.08f);

        private ToolSwayMotion _swayMotion;
        private AudioSource _beepSource;
        private AudioClip _generatedBeep;
        private Material[] _ledMaterials;

        private LensOnlyEntity[] _lensEntities;
        private StalkerGhostAI[] _stalkers;
        private SupernaturalAnomalySource[] _anomalies;

        private bool _isEquipped;
        private bool _isPowerOn = true;
        private DetectorMode _mode = DetectorMode.EMF;

        private float _scanTimer;
        private float _beepTimer;
        private int _currentEmfLevel = 1;
        private float _currentTempC = 18.5f;

        public string ToolId => "emf";
        public string DisplayName => "EMF/열감지기";
        public int SlotIndex => 3;
        public bool IsEquipped => _isEquipped;

        private void Awake()
        {
            _swayMotion = GetComponent<ToolSwayMotion>();

            _beepSource = gameObject.AddComponent<AudioSource>();
            _beepSource.playOnAwake = false;
            _beepSource.spatialBlend = 0f;

            if (beepClip == null)
            {
                _generatedBeep = CreateShortBeepClip();
                beepClip = _generatedBeep;
            }

            if (ledRenderers != null && ledRenderers.Length > 0)
            {
                _ledMaterials = new Material[ledRenderers.Length];
                for (int i = 0; i < ledRenderers.Length; i++)
                {
                    if (ledRenderers[i] != null) _ledMaterials[i] = ledRenderers[i].material;
                }
            }

            UpdateVisuals();
        }

        private void OnDestroy()
        {
            if (_generatedBeep != null) Destroy(_generatedBeep);
            if (_ledMaterials != null)
            {
                foreach (Material m in _ledMaterials)
                {
                    if (m != null) Destroy(m);
                }
            }
        }

        private void Start()
        {
            RefreshTargets();
        }

        private void Update()
        {
            if (!_isEquipped || !_isPowerOn || Time.timeScale <= 0f) return;

            _scanTimer += Time.deltaTime;
            if (_scanTimer >= 0.14f)
            {
                _scanTimer = 0f;
                EvaluateReadings();
                UpdateVisuals();
            }

            UpdateBeepAndJitter();
        }

        public void OnEquip()
        {
            _isEquipped = true;
            RefreshTargets();
            if (_swayMotion != null) _swayMotion.TriggerEquipLift();
            UpdateVisuals();
            PlayToggleSound();
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            UpdateVisuals();
        }

        public void OnPrimaryUse()
        {
            _isPowerOn = !_isPowerOn;
            UpdateVisuals();
            PlayToggleSound();
        }

        public void OnSecondaryUse()
        {
            if (!_isPowerOn) _isPowerOn = true;
            _mode = (_mode == DetectorMode.EMF) ? DetectorMode.Thermal : DetectorMode.EMF;
            UpdateVisuals();
            PlayToggleSound();
        }

        private void RefreshTargets()
        {
            _lensEntities = FindObjectsByType<LensOnlyEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _stalkers = FindObjectsByType<StalkerGhostAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _anomalies = FindObjectsByType<SupernaturalAnomalySource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void EvaluateReadings()
        {
            float maxIntensity = 0f;
            int highestLevel = 1;
            float lowestTemp = ambientTemperatureC + Random.Range(-0.25f, 0.25f);

            // 1. 전용 이상현상/냉기 원천 검사
            if (_anomalies != null)
            {
                foreach (SupernaturalAnomalySource src in _anomalies)
                {
                    if (src == null || !src.IsActiveAnomaly) continue;
                    float dist = Vector3.Distance(transform.position, src.transform.position);
                    if (dist < src.DetectRadius)
                    {
                        float strength = Mathf.InverseLerp(src.DetectRadius, 1.8f, dist);
                        if (strength > maxIntensity) maxIntensity = strength;
                        int lv = Mathf.RoundToInt(Mathf.Lerp(1f, src.PeakEmfLevel, strength));
                        if (lv > highestLevel) highestLevel = lv;

                        float t = Mathf.Lerp(ambientTemperatureC, src.CenterTemperatureC, strength);
                        if (t < lowestTemp) lowestTemp = t;
                    }
                }
            }

            // 2. 배회자(Stalker) 감지
            if (_stalkers != null)
            {
                foreach (StalkerGhostAI stalker in _stalkers)
                {
                    if (stalker == null || !stalker.gameObject.activeInHierarchy) continue;
                    float dist = Vector3.Distance(transform.position, stalker.transform.position);
                    if (dist < ghostDetectRadius)
                    {
                        float strength = Mathf.InverseLerp(ghostDetectRadius, 2.0f, dist);
                        if (strength > maxIntensity) maxIntensity = strength;
                        int lv = Mathf.RoundToInt(Mathf.Lerp(1f, 5f, strength));
                        if (lv > highestLevel) highestLevel = lv;

                        float t = Mathf.Lerp(ambientTemperatureC, ghostColdTempC, strength);
                        if (t < lowestTemp) lowestTemp = t;
                    }
                }
            }

            // 3. 비가시 개체(LensOnlyEntity) 감지
            if (_lensEntities != null)
            {
                foreach (LensOnlyEntity ghost in _lensEntities)
                {
                    if (ghost == null || !ghost.gameObject.activeInHierarchy) continue;
                    Renderer r = ghost.GetComponentInChildren<Renderer>(false);
                    if (r == null || !r.enabled) continue;

                    float dist = Vector3.Distance(transform.position, ghost.transform.position);
                    if (dist < ghostDetectRadius)
                    {
                        float strength = Mathf.InverseLerp(ghostDetectRadius, 2.0f, dist);
                        if (strength > maxIntensity) maxIntensity = strength;
                        int lv = Mathf.RoundToInt(Mathf.Lerp(1f, 5f, strength));
                        if (lv > highestLevel) highestLevel = lv;

                        float t = Mathf.Lerp(ambientTemperatureC, ghostColdTempC + 1.5f, strength);
                        if (t < lowestTemp) lowestTemp = t;
                    }
                }
            }

            _currentEmfLevel = Mathf.Clamp(highestLevel, 1, 5);
            _currentTempC = Mathf.Lerp(_currentTempC, lowestTemp, 0.55f);
        }

        private void UpdateVisuals()
        {
            bool active = _isEquipped && _isPowerOn;

            if (_ledMaterials != null)
            {
                int litCount = 0;
                if (active)
                {
                    if (_mode == DetectorMode.EMF)
                    {
                        litCount = _currentEmfLevel;
                    }
                    else
                    {
                        // 열감지 모드: 온도가 낮을수록 LED 점등 증가
                        float coldRatio = Mathf.InverseLerp(16f, -2f, _currentTempC);
                        litCount = Mathf.Clamp(1 + Mathf.RoundToInt(coldRatio * 4f), 1, 5);
                    }
                }

                for (int i = 0; i < _ledMaterials.Length; i++)
                {
                    Material mat = _ledMaterials[i];
                    if (mat == null) continue;

                    bool isOn = i < litCount;
                    Color c = isOn ? LedColors[Mathf.Min(i, LedColors.Length - 1)] : LedOffColor;
                    mat.SetColor("_BaseColor", c);
                    if (isOn)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", c * 2.2f);
                    }
                    else
                    {
                        mat.DisableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.black);
                    }
                }
            }

            if (readoutText != null)
            {
                if (!active)
                {
                    readoutText.text = "OFF";
                }
                else if (_mode == DetectorMode.EMF)
                {
                    readoutText.text = $"EMF  LV.{_currentEmfLevel}";
                }
                else
                {
                    readoutText.text = $"TEMP {_currentTempC:0.0}°C";
                }
            }
        }

        private void UpdateBeepAndJitter()
        {
            int level = _mode == DetectorMode.EMF
                ? _currentEmfLevel
                : Mathf.Clamp(1 + Mathf.RoundToInt(Mathf.InverseLerp(16f, -2f, _currentTempC) * 4f), 1, 5);

            if (level <= 1)
            {
                _beepTimer = 0.2f;
                return;
            }

            float interval = level switch
            {
                2 => 0.72f,
                3 => 0.42f,
                4 => 0.22f,
                _ => 0.11f
            };

            _beepTimer -= Time.deltaTime;
            if (_beepTimer <= 0f && beepClip != null)
            {
                _beepTimer = interval;
                _beepSource.pitch = 0.85f + (level - 1) * 0.14f;
                _beepSource.PlayOneShot(beepClip, 0.18f + (level - 1) * 0.08f);
            }

            if (level >= 5 && _swayMotion != null)
            {
                _swayMotion.AddMicroJitter(new Vector3(Random.Range(-0.0018f, 0.0018f), Random.Range(-0.0018f, 0.0018f), 0f));
            }
        }

        private void PlayToggleSound()
        {
            if (toggleClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(toggleClip, transform.position, 0.55f);
            }
        }

        private static AudioClip CreateShortBeepClip()
        {
            const int sr = 22050;
            int len = sr / 20; // 0.05초 짧은 비프
            float[] samples = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 45f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * 1480f * t) * env * 0.65f;
            }
            AudioClip clip = AudioClip.Create("EMF_Beep_Synth", len, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}