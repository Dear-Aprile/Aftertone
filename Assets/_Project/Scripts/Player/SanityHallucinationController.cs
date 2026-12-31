using System.Collections;
using UnityEngine;
using Aftertone.Core;
using Aftertone.Environment;

namespace Aftertone.Player
{
    [RequireComponent(typeof(SanitySystem))]
    public class SanityHallucinationController : MonoBehaviour
    {
        [Header("환각 발동 기준 정신력")]
        [SerializeField] private float audioHallucinationThreshold = 55f;
        [SerializeField] private float visualHallucinationThreshold = 35f;

        [Header("환각 사운드 & 머티리얼")]
        [SerializeField] private AudioClip[] hallucinationAudioClips;
        [SerializeField] private Material phantomMaterial;

        [Header("주기 설정 (초)")]
        [SerializeField] private float minAudioInterval = 9f;
        [SerializeField] private float maxAudioInterval = 18f;
        [SerializeField] private float minVisualInterval = 11f;
        [SerializeField] private float maxVisualInterval = 20f;

        private SanitySystem _sanity;
        private PlayerCatchSequence _catchSequence;
        private Camera _mainCamera;

        private float _audioTimer = 10f;
        private float _visualTimer = 12f;
        private int _worldCheckMask;
        private bool _isShowingPhantom;

        private void Awake()
        {
            _sanity = GetComponent<SanitySystem>();
            _catchSequence = GetComponent<PlayerCatchSequence>();

            int playerLayer = LayerMask.NameToLayer("Player");
            int lensLayer = LayerMask.NameToLayer("LensOnly");
            _worldCheckMask = ~0;
            if (playerLayer >= 0) _worldCheckMask &= ~(1 << playerLayer);
            if (lensLayer >= 0) _worldCheckMask &= ~(1 << lensLayer);
        }

        private void Start()
        {
            _mainCamera = Camera.main;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || _sanity == null) return;
            if (_catchSequence != null && _catchSequence.IsSequencePlaying) return;

            float current = _sanity.CurrentSanity;

            // 1. 청각 환각 (등 뒤/측면 3D 가짜 소리)
            if (current <= audioHallucinationThreshold)
            {
                _audioTimer -= Time.deltaTime;
                if (_audioTimer <= 0f)
                {
                    TriggerAuditoryHallucination();
                    float severity = Mathf.InverseLerp(audioHallucinationThreshold, 10f, current);
                    _audioTimer = Mathf.Lerp(maxAudioInterval, minAudioInterval, severity) * Random.Range(0.8f, 1.2f);
                }
            }

            // 2. 시각 환각 (전방 시야 끝자락에 그림자 환영 잠깐 등장 후 소멸)
            if (current <= visualHallucinationThreshold && !_isShowingPhantom && !HidingSpotInteractable.IsPlayerHiding)
            {
                _visualTimer -= Time.deltaTime;
                if (_visualTimer <= 0f)
                {
                    TryTriggerVisualPhantom();
                    float severity = Mathf.InverseLerp(visualHallucinationThreshold, 5f, current);
                    _visualTimer = Mathf.Lerp(maxVisualInterval, minVisualInterval, severity) * Random.Range(0.8f, 1.2f);
                }
            }
        }

        private void TriggerAuditoryHallucination()
        {
            if (hallucinationAudioClips == null || hallucinationAudioClips.Length == 0 || AudioManager.Instance == null) return;

            AudioClip clip = hallucinationAudioClips[Random.Range(0, hallucinationAudioClips.Length)];
            if (clip == null) return;

            // 플레이어 뒤쪽 또는 좌우 측면 3.5~7.5m 지점에서 재생
            float angleDeg = Random.Range(100f, 260f);
            Vector3 offset = Quaternion.Euler(0f, angleDeg, 0f) * transform.forward * Random.Range(3.5f, 7.5f);
            Vector3 soundPos = transform.position + offset + Vector3.up * 1.4f;

            AudioManager.Instance.PlaySFX3D(clip, soundPos, Random.Range(0.45f, 0.72f), Random.Range(0.72f, 0.95f), 16f);
        }

        private void TryTriggerVisualPhantom()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            float userNoiseScale = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.ScreenNoiseIntensity : 0.8f;
            if (userNoiseScale < 0.05f) return;

            // 전방 약간 좌/우 4.5~8.5m 사이 빈 바닥 탐색 (벽 뚫기 방지)
            float sideAngle = Random.Range(-18f, 18f);
            Vector3 dir = Quaternion.Euler(0f, sideAngle, 0f) * _mainCamera.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            dir.Normalize();

            float desiredDist = Random.Range(4.5f, 8.5f);
            Vector3 origin = transform.position + Vector3.up * 1.3f;

            if (Physics.Raycast(origin, dir, out RaycastHit wallHit, desiredDist, _worldCheckMask, QueryTriggerInteraction.Ignore))
            {
                if (wallHit.distance < 3.4f) return;
                desiredDist = wallHit.distance - 0.8f;
            }

            Vector3 probePos = transform.position + dir * desiredDist + Vector3.up * 1.2f;
            if (!Physics.Raycast(probePos, Vector3.down, out RaycastHit floorHit, 2.6f, _worldCheckMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            StartCoroutine(PhantomFlashRoutine(floorHit.point));
        }

        private IEnumerator PhantomFlashRoutine(Vector3 groundPos)
        {
            _isShowingPhantom = true;

            GameObject phantom = new GameObject("Hallucination_Phantom");
            phantom.transform.position = groundPos;
            Vector3 look = transform.position - groundPos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) phantom.transform.rotation = Quaternion.LookRotation(look.normalized);

            CreatePhantomPart(PrimitiveType.Capsule, phantom.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.46f, 0.88f, 0.28f));
            CreatePhantomPart(PrimitiveType.Sphere, phantom.transform, new Vector3(0f, 1.94f, 0f), new Vector3(0.28f, 0.34f, 0.28f));

            if (hallucinationAudioClips != null && hallucinationAudioClips.Length > 0 && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(hallucinationAudioClips[0], groundPos + Vector3.up * 1.4f, 0.45f, 0.78f, 14f);
            }

            yield return new WaitForSeconds(Random.Range(0.45f, 0.85f));

            Destroy(phantom);
            _isShowingPhantom = false;
        }

        private void CreatePhantomPart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (phantomMaterial != null) mr.sharedMaterial = phantomMaterial;
            }
        }
    }
}