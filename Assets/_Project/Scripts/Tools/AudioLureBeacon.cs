using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Tools
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioLureBeacon : MonoBehaviour, IInteractable
    {
        private AudioRecorderTool _ownerTool;
        private AudioSource _audioSource;
        private float _noiseRadius = 14f;
        private float _emitInterval = 1.4f;
        private float _emitTimer;

        public string InteractionPrompt => "오디오 레코더 회수";
        public bool CanInteract => true;

        public void Initialize(AudioRecorderTool owner, AudioClip loopClip, float noiseRadius, float emitInterval)
        {
            _ownerTool = owner;
            _noiseRadius = noiseRadius;
            _emitInterval = Mathf.Max(0.4f, emitInterval);

            _audioSource = GetComponent<AudioSource>();
            _audioSource.clip = loopClip;
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f;
            _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _audioSource.minDistance = 1.4f;
            _audioSource.maxDistance = Mathf.Max(14f, _noiseRadius);
            _audioSource.volume = 0.55f;

            if (GetComponent<AudioLowPassFilter>() == null) gameObject.AddComponent<AudioLowPassFilter>();
            if (GetComponent<SpatialAudioOcclusion>() == null) gameObject.AddComponent<SpatialAudioOcclusion>();

            if (loopClip != null) _audioSource.Play();
            NoiseBus.Emit(transform.position, _noiseRadius, "AudioLure");
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            _emitTimer += Time.deltaTime;
            if (_emitTimer >= _emitInterval)
            {
                _emitTimer = 0f;
                NoiseBus.Emit(transform.position, _noiseRadius, "AudioLure");
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_ownerTool != null)
            {
                _ownerTool.OnBeaconRetrieved();
            }
            Destroy(gameObject);
        }
    }
}