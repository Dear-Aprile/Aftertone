using UnityEngine;

namespace Aftertone.Core
{
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(AudioLowPassFilter))]
    public class SpatialAudioOcclusion : MonoBehaviour
    {
        [Header("차음 주파수 설정 (Hz)")]
        [SerializeField] private float openCutoff = 22000f;
        [SerializeField] private float occludedCutoff = 900f;
        [SerializeField] private float transitionSpeed = 8f;
        [SerializeField] private float checkInterval = 0.15f;
        [SerializeField] private LayerMask occlusionMask = ~0;

        private AudioSource _source;
        private AudioLowPassFilter _lowPass;
        private Camera _mainCamera;
        private float _checkTimer;
        private float _targetCutoff;
        private int _safeMask;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _lowPass = GetComponent<AudioLowPassFilter>();
            _targetCutoff = openCutoff;
            _lowPass.cutoffFrequency = openCutoff;

            int playerLayer = LayerMask.NameToLayer("Player");
            _safeMask = playerLayer >= 0 ? (occlusionMask & ~(1 << playerLayer)) : occlusionMask;
        }

        private void Start()
        {
            _mainCamera = Camera.main;
        }

        private void Update()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null || _source == null) return;

            _checkTimer += Time.deltaTime;
            if (_checkTimer >= checkInterval)
            {
                _checkTimer = 0f;
                Vector3 toCam = _mainCamera.transform.position - transform.position;
                float dist = toCam.magnitude;

                if (dist > _source.maxDistance)
                {
                    _targetCutoff = occludedCutoff;
                }
                else
                {
                    bool blocked = Physics.Raycast(
                        transform.position,
                        toCam.normalized,
                        dist - 0.15f,
                        _safeMask,
                        QueryTriggerInteraction.Ignore);

                    _targetCutoff = blocked ? occludedCutoff : openCutoff;
                }
            }

            _lowPass.cutoffFrequency = Mathf.Lerp(_lowPass.cutoffFrequency, _targetCutoff, Time.deltaTime * transitionSpeed);
        }
    }
}