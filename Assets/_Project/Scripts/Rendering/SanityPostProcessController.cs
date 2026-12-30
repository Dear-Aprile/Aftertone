using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aftertone.Core;

namespace Aftertone.Rendering
{
    [RequireComponent(typeof(Volume))]
    public class SanityPostProcessController : MonoBehaviour
    {
        [Header("최대 저이성 왜곡 수치")]
        [SerializeField] private float maxExtraVignette = 0.24f;
        [SerializeField] private float maxChromaticAberration = 0.55f;
        [SerializeField] private float maxLensDistortion = -0.26f;
        [SerializeField] private float maxExtraDesaturation = -28f;
        [SerializeField] private float pulseSpeed = 3.2f;

        private Volume _volume;
        private SanitySystem _sanity;

        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private LensDistortion _lensDistortion;
        private ColorAdjustments _colorAdjustments;

        private float _baseVignette;
        private float _baseSaturation;
        private float _currentStress;

        private void Start()
        {
            _volume = GetComponent<Volume>();
            _sanity = FindFirstObjectByType<SanitySystem>();

            if (_volume == null || _volume.profile == null) return;

            // 런타임 복사본 프로파일에서 Override 확보 (원본 에셋 미훼손)
            VolumeProfile profile = _volume.profile;

            if (!profile.TryGet(out _vignette)) _vignette = profile.Add<Vignette>(true);
            if (!profile.TryGet(out _chromatic)) _chromatic = profile.Add<ChromaticAberration>(true);
            if (!profile.TryGet(out _lensDistortion)) _lensDistortion = profile.Add<LensDistortion>(true);
            if (!profile.TryGet(out _colorAdjustments)) _colorAdjustments = profile.Add<ColorAdjustments>(true);

            _baseVignette = _vignette.intensity.value;
            _baseSaturation = _colorAdjustments.saturation.value;

            _vignette.intensity.overrideState = true;
            _chromatic.intensity.overrideState = true;
            _lensDistortion.intensity.overrideState = true;
            _colorAdjustments.saturation.overrideState = true;
        }

        private void Update()
        {
            if (_sanity == null)
            {
                _sanity = FindFirstObjectByType<SanitySystem>();
                if (_sanity == null) return;
            }

            float targetStress = Mathf.InverseLerp(65f, 10f, _sanity.CurrentSanity);
            _currentStress = Mathf.Lerp(_currentStress, targetStress, Time.deltaTime * 4f);

            float userScale = GameSettingsManager.Instance != null
                ? Mathf.Lerp(0.35f, 1f, GameSettingsManager.Instance.ScreenNoiseIntensity)
                : 0.8f;

            float pulse = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f) * _currentStress;

            if (_vignette != null)
            {
                _vignette.intensity.value = Mathf.Clamp01(_baseVignette + (maxExtraVignette * _currentStress + pulse * 0.06f) * userScale);
            }

            if (_chromatic != null)
            {
                _chromatic.intensity.value = Mathf.Clamp01(maxChromaticAberration * _currentStress * userScale);
            }

            if (_lensDistortion != null)
            {
                _lensDistortion.intensity.value = maxLensDistortion * (_currentStress * 0.7f + pulse * 0.3f) * userScale;
            }

            if (_colorAdjustments != null)
            {
                _colorAdjustments.saturation.value = _baseSaturation + (maxExtraDesaturation * _currentStress);
            }
        }
    }
}