using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Aftertone.Core;

namespace Aftertone.Rendering
{
    [RequireComponent(typeof(Volume))]
    public class SanityPostProcessController : MonoBehaviour
    {
        public static SanityPostProcessController Instance { get; private set; }

        [Header("풀스크린 글리치 오버레이 (Canvas_HUD의 Img_SanityGlitch)")]
        [SerializeField] private Graphic glitchOverlayGraphic;

        [Header("평소 기본 그래픽 효과 강도 (100% 정신력에서도 유지)")]
        [SerializeField, Range(0f, 1f)] private float ambientFilmGrain = 0.28f;
        [SerializeField, Range(0f, 1f)] private float ambientChromatic = 0.08f;
        [SerializeField, Range(0f, 1f)] private float ambientScanline = 0.16f;
        [SerializeField, Range(0f, 1f)] private float ambientNoise = 0.12f;

        [Header("저정신력 최대 그래픽 왜곡 수치")]
        [SerializeField] private float maxExtraVignette = 0.44f;
        [SerializeField] private float maxChromaticAberration = 0.95f;
        [SerializeField] private float maxLensDistortion = -0.38f;
        [SerializeField] private float maxFilmGrain = 0.88f;
        [SerializeField] private float maxExtraBloom = 0.45f;
        [SerializeField] private float maxExtraContrast = 24f;
        [SerializeField] private float maxExtraDesaturation = -68f;
        [SerializeField] private Color lowSanityColorFilter = new Color(0.76f, 0.84f, 0.94f, 1f);
        [SerializeField] private float pulseSpeed = 4.2f;

        private Volume _volume;
        private SanitySystem _sanity;
        private Material _runtimeGlitchMat;

        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private LensDistortion _lensDistortion;
        private FilmGrain _filmGrain;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;

        private float _baseVignette;
        private float _baseBloom;
        private float _baseContrast;
        private float _baseSaturation;
        private float _baseExposure;

        private float _currentStress;
        private float _spikeIntensity;
        private float _spikeDecayRate = 3f;
        private float _randomGlitchTimer = 4f;

        private static readonly int NoiseProp = Shader.PropertyToID("_NoiseIntensity");
        private static readonly int ScanlineProp = Shader.PropertyToID("_ScanlineIntensity");
        private static readonly int GlitchProp = Shader.PropertyToID("_GlitchIntensity");
        private static readonly int VignetteProp = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int SpikeProp = Shader.PropertyToID("_SpikeFlash");

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_runtimeGlitchMat != null) Destroy(_runtimeGlitchMat);
        }

        private void Start()
        {
            _volume = GetComponent<Volume>();
            _sanity = FindFirstObjectByType<SanitySystem>();

            InitVolumeOverrides();
            InitGlitchOverlayMaterial();
        }

        private void InitVolumeOverrides()
        {
            if (_volume == null || _volume.profile == null) return;
            VolumeProfile profile = _volume.profile;

            if (!profile.TryGet(out _vignette)) _vignette = profile.Add<Vignette>(true);
            if (!profile.TryGet(out _chromatic)) _chromatic = profile.Add<ChromaticAberration>(true);
            if (!profile.TryGet(out _lensDistortion)) _lensDistortion = profile.Add<LensDistortion>(true);
            if (!profile.TryGet(out _filmGrain)) _filmGrain = profile.Add<FilmGrain>(true);
            if (!profile.TryGet(out _bloom)) _bloom = profile.Add<Bloom>(true);
            if (!profile.TryGet(out _colorAdjustments)) _colorAdjustments = profile.Add<ColorAdjustments>(true);

            _baseVignette = _vignette.intensity.value;
            _baseBloom = _bloom.intensity.value;
            _baseContrast = _colorAdjustments.contrast.value;
            _baseSaturation = _colorAdjustments.saturation.value;
            _baseExposure = _colorAdjustments.postExposure.value;

            _vignette.intensity.overrideState = true;
            _chromatic.intensity.overrideState = true;
            _lensDistortion.intensity.overrideState = true;
            _filmGrain.type.overrideState = true;
            _filmGrain.type.value = FilmGrainLookup.Large01;
            _filmGrain.intensity.overrideState = true;
            _filmGrain.response.overrideState = true;
            _filmGrain.response.value = 0.7f;
            _bloom.intensity.overrideState = true;
            _colorAdjustments.contrast.overrideState = true;
            _colorAdjustments.saturation.overrideState = true;
            _colorAdjustments.colorFilter.overrideState = true;
            _colorAdjustments.postExposure.overrideState = true;
        }

        private void InitGlitchOverlayMaterial()
        {
            if (glitchOverlayGraphic == null) return;

            Shader shader = Shader.Find("Aftertone/URP/SanityGlitchOverlay");
            if (shader == null) return;

            _runtimeGlitchMat = new Material(shader);
            glitchOverlayGraphic.material = _runtimeGlitchMat;
            glitchOverlayGraphic.color = Color.white;
        }

        public void TriggerGlitchSpike(float strength = 0.85f, float duration = 0.28f)
        {
            _spikeIntensity = Mathf.Max(_spikeIntensity, Mathf.Clamp01(strength));
            _spikeDecayRate = 1f / Mathf.Max(0.08f, duration);
        }

        private void Update()
        {
            if (_sanity == null)
            {
                _sanity = FindFirstObjectByType<SanitySystem>();
                if (_sanity == null) return;
            }

            // 80% 아래부터 점진적으로 시작해 10%에서 최대치 도달
            float targetStress = Mathf.InverseLerp(80f, 10f, _sanity.CurrentSanity);
            _currentStress = Mathf.Lerp(_currentStress, targetStress, Time.deltaTime * 3.5f);

            // 저정신력 시 간헐적 랜덤 글리치 스파이크
            if (_currentStress > 0.42f && Time.timeScale > 0f)
            {
                _randomGlitchTimer -= Time.deltaTime;
                if (_randomGlitchTimer <= 0f)
                {
                    TriggerGlitchSpike(Mathf.Lerp(0.30f, 0.85f, _currentStress), Random.Range(0.14f, 0.28f));
                    _randomGlitchTimer = Mathf.Lerp(7.5f, 2.2f, _currentStress) * Random.Range(0.75f, 1.3f);
                }
            }

            if (_spikeIntensity > 0f)
            {
                _spikeIntensity = Mathf.Max(0f, _spikeIntensity - Time.deltaTime * _spikeDecayRate);
            }

            float userScale = GameSettingsManager.Instance != null
                ? Mathf.Lerp(0.25f, 1.0f, GameSettingsManager.Instance.ScreenNoiseIntensity)
                : 0.85f;

            float pulse = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f) * _currentStress;
            float combinedSpike = _spikeIntensity * userScale;

            // 1. URP Global Volume 업데이트
            if (_vignette != null)
            {
                _vignette.intensity.value = Mathf.Clamp01(_baseVignette + (maxExtraVignette * _currentStress + pulse * 0.08f + combinedSpike * 0.14f) * userScale);
            }

            if (_chromatic != null)
            {
                float cVal = Mathf.Lerp(ambientChromatic, maxChromaticAberration, _currentStress) + combinedSpike * 0.65f;
                _chromatic.intensity.value = Mathf.Clamp01(cVal * userScale);
            }

            if (_lensDistortion != null)
            {
                float lVal = maxLensDistortion * (_currentStress * 0.68f + pulse * 0.32f) - combinedSpike * 0.18f;
                _lensDistortion.intensity.value = Mathf.Clamp(lVal * userScale, -0.55f, 0f);
            }

            if (_filmGrain != null)
            {
                float gVal = Mathf.Lerp(ambientFilmGrain, maxFilmGrain, _currentStress) + combinedSpike * 0.25f;
                _filmGrain.intensity.value = Mathf.Clamp01(gVal * userScale);
            }

            if (_bloom != null)
            {
                _bloom.intensity.value = _baseBloom + maxExtraBloom * _currentStress + combinedSpike * 0.35f;
            }

            if (_colorAdjustments != null)
            {
                _colorAdjustments.contrast.value = _baseContrast + maxExtraContrast * _currentStress;
                _colorAdjustments.saturation.value = _baseSaturation + maxExtraDesaturation * _currentStress;
                _colorAdjustments.colorFilter.value = Color.Lerp(Color.white, lowSanityColorFilter, _currentStress * 0.85f);

                float flicker = _currentStress > 0.65f
                    ? (Mathf.PerlinNoise(Time.time * 18f, 0.7f) - 0.5f) * 0.35f * _currentStress
                    : 0f;
                _colorAdjustments.postExposure.value = _baseExposure + flicker;
            }

            // 2. 풀스크린 글리치 셰이더 오버레이 업데이트
            if (_runtimeGlitchMat != null)
            {
                float noiseVal = Mathf.Lerp(ambientNoise, 0.92f, _currentStress) * userScale;
                float scanVal = Mathf.Lerp(ambientScanline, 0.85f, _currentStress) * userScale;
                float glitchBars = Mathf.Clamp01((_currentStress > 0.30f ? (_currentStress - 0.30f) * 1.35f : 0f) + combinedSpike) * userScale;
                float vigOverlay = Mathf.Clamp01((_currentStress > 0.25f ? (_currentStress - 0.25f) * 1.25f : 0f) + combinedSpike * 0.5f) * userScale;

                _runtimeGlitchMat.SetFloat(NoiseProp, noiseVal);
                _runtimeGlitchMat.SetFloat(ScanlineProp, scanVal);
                _runtimeGlitchMat.SetFloat(GlitchProp, glitchBars);
                _runtimeGlitchMat.SetFloat(VignetteProp, vigOverlay);
                _runtimeGlitchMat.SetFloat(SpikeProp, combinedSpike);
            }
        }
    }
}