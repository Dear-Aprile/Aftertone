using System.Collections;
using UnityEngine;

namespace Aftertone.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("2D 채널 (UI / 환경음)")]
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioSource ambienceSource;

        [Header("3D 공간 음향 기본 거리")]
        [SerializeField] private float defaultMinDistance = 1.2f;
        [SerializeField] private float defaultMaxDistance = 18f;

        private Coroutine _silenceDropCoroutine;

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

            EnsureAudioSources();
        }

        private void EnsureAudioSources()
        {
            if (uiSource == null)
            {
                uiSource = gameObject.AddComponent<AudioSource>();
                uiSource.spatialBlend = 0f;
                uiSource.playOnAwake = false;
            }

            if (ambienceSource == null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
                ambienceSource.spatialBlend = 0f;
                ambienceSource.loop = true;
                ambienceSource.playOnAwake = false;
            }
        }

        public void PlayUISound(AudioClip clip, float volume = 0.8f)
        {
            if (clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void PlayAmbience(AudioClip clip, float volume = 0.45f)
        {
            if (ambienceSource == null) return;
            if (ambienceSource.clip == clip && ambienceSource.isPlaying) return;

            ambienceSource.clip = clip;
            ambienceSource.volume = Mathf.Clamp01(volume);
            if (clip != null) ambienceSource.Play();
        }

        /// <summary>
        /// 특정 월드 좌표에서 3D 공간 음향(spatialBlend = 1f)으로 효과음을 재생합니다.
        /// </summary>
        public void PlaySFX3D(AudioClip clip, Vector3 worldPos, float volume = 1f, float pitch = 1f, float maxDistance = -1f)
        {
            if (clip == null) return;

            GameObject tempObj = new GameObject($"SFX3D_{clip.name}");
            tempObj.transform.position = worldPos;

            AudioSource src = tempObj.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = defaultMinDistance;
            src.maxDistance = maxDistance > 0f ? maxDistance : defaultMaxDistance;
            src.Play();

            float destroyDelay = (clip.length / Mathf.Max(0.1f, src.pitch)) + 0.1f;
            Destroy(tempObj, destroyDelay);
        }

        /// <summary>
        /// 공포 연출 직전 배경음을 순간적으로 끊는 침묵(Silence Drop) 연출.
        /// </summary>
        public void TriggerSilenceDrop(float duration = 1.5f, float recoverSeconds = 1.2f)
        {
            if (ambienceSource == null || !ambienceSource.isPlaying) return;
            if (_silenceDropCoroutine != null) StopCoroutine(_silenceDropCoroutine);
            _silenceDropCoroutine = StartCoroutine(SilenceDropRoutine(duration, recoverSeconds));
        }

        private IEnumerator SilenceDropRoutine(float duration, float recoverSeconds)
        {
            float originalVol = ambienceSource.volume;
            ambienceSource.volume = 0f;

            yield return new WaitForSeconds(Mathf.Max(0.1f, duration));

            float elapsed = 0f;
            float recover = Mathf.Max(0.1f, recoverSeconds);
            while (elapsed < recover)
            {
                elapsed += Time.deltaTime;
                ambienceSource.volume = Mathf.Lerp(0f, originalVol, elapsed / recover);
                yield return null;
            }

            ambienceSource.volume = originalVol;
            _silenceDropCoroutine = null;
        }
    }
}