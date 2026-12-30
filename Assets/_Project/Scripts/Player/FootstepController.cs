using System;
using UnityEngine;
using Aftertone.Player;

namespace Aftertone.Player
{
    [RequireComponent(typeof(FirstPersonController))]
    [RequireComponent(typeof(CharacterController))]
    public class FootstepController : MonoBehaviour
    {
        public static event Action<Vector3, float> OnNoiseEmitted;

        [Header("발소리 클립 & 오디오 소스")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private AudioSource footstepSource;

        [Header("이동 상태별 발걸음 간격 (초)")]
        [SerializeField] private float walkInterval = 0.56f;
        [SerializeField] private float sprintInterval = 0.36f;
        [SerializeField] private float crouchInterval = 0.78f;

        [Header("이동 상태별 볼륨 & AI 청각 소음 반경 (m)")]
        [SerializeField] private float walkVolume = 0.42f;
        [SerializeField] private float sprintVolume = 0.72f;
        [SerializeField] private float crouchVolume = 0.18f;
        [SerializeField] private float walkNoiseRadius = 5.5f;
        [SerializeField] private float sprintNoiseRadius = 12.0f;
        [SerializeField] private float crouchNoiseRadius = 1.8f;

        private FirstPersonController _fpsController;
        private CharacterController _charController;
        private float _stepTimer;

        private void Awake()
        {
            _fpsController = GetComponent<FirstPersonController>();
            _charController = GetComponent<CharacterController>();

            if (footstepSource == null)
            {
                footstepSource = gameObject.AddComponent<AudioSource>();
                footstepSource.playOnAwake = false;
                footstepSource.spatialBlend = 0f;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || footstepClips == null || footstepClips.Length == 0) return;

            if (!_fpsController.IsMoving || !_charController.isGrounded)
            {
                _stepTimer = 0.18f;
                return;
            }

            float interval = _fpsController.IsCrouching
                ? crouchInterval
                : (_fpsController.IsSprinting ? sprintInterval : walkInterval);

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                PlayStep();
                _stepTimer = interval;
            }
        }

        private void PlayStep()
        {
            AudioClip clip = footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)];
            if (clip == null) return;

            float vol = _fpsController.IsCrouching
                ? crouchVolume
                : (_fpsController.IsSprinting ? sprintVolume : walkVolume);

            float noiseRadius = _fpsController.IsCrouching
                ? crouchNoiseRadius
                : (_fpsController.IsSprinting ? sprintNoiseRadius : walkNoiseRadius);

            footstepSource.pitch = UnityEngine.Random.Range(0.90f, 1.12f);
            footstepSource.PlayOneShot(clip, vol);

            OnNoiseEmitted?.Invoke(transform.position, noiseRadius);
        }
    }
}