using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.AI
{
    public class LensOnlyEntity : MonoBehaviour
    {
        [Header("관측 감지 설정")]
        [SerializeField] private float maxDetectDistance = 16f;
        [SerializeField] private float gazeDurationToVanish = 1.8f;
        [SerializeField] private Vector3 chestOffset = new Vector3(0f, 1.35f, 0f);
        [SerializeField] private LayerMask occlusionMask = ~0;

        [Header("소멸 연출")]
        [SerializeField] private bool vanishOnGaze = true;
        [SerializeField] private AudioClip vanishClip;
        [SerializeField] private bool triggerSilenceDrop = true;

        private Renderer[] _renderers;
        private PhoneTool _phoneTool;
        private float _gazeTimer;
        private bool _hasVanished;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            EnforceLensOnlyLayer();
        }

        private void Start()
        {
            _phoneTool = FindFirstObjectByType<PhoneTool>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            if (_hasVanished || !vanishOnGaze || _phoneTool == null) return;
            if (!_phoneTool.IsLensActive || _phoneTool.LensCamera == null)
            {
                _gazeTimer = Mathf.Max(0f, _gazeTimer - Time.deltaTime);
                return;
            }

            if (IsSeenByCamera(_phoneTool.LensCamera))
            {
                _gazeTimer += Time.deltaTime;
                if (_gazeTimer >= gazeDurationToVanish)
                {
                    Vanish();
                }
            }
            else
            {
                _gazeTimer = Mathf.Max(0f, _gazeTimer - Time.deltaTime * 0.5f);
            }
        }

        private bool IsSeenByCamera(Camera cam)
        {
            Vector3 targetPoint = transform.position + chestOffset;
            Vector3 toTarget = targetPoint - cam.transform.position;
            float dist = toTarget.magnitude;
            if (dist > maxDetectDistance) return false;

            Vector3 viewport = cam.WorldToViewportPoint(targetPoint);
            bool inView = viewport.z > 0f && viewport.x >= 0.15f && viewport.x <= 0.85f &&
                          viewport.y >= 0.15f && viewport.y <= 0.85f;
            if (!inView) return false;

            int playerLayer = LayerMask.NameToLayer("Player");
            int safeMask = playerLayer >= 0 ? (occlusionMask & ~(1 << playerLayer)) : occlusionMask;

            if (Physics.Raycast(cam.transform.position, toTarget.normalized, out RaycastHit hit, dist - 0.15f, safeMask, QueryTriggerInteraction.Ignore))
            {
                // 자기 자신(자식 콜라이더 포함)이 아닌 벽에 막혔으면 관측 실패
                if (!hit.transform.IsChildOf(transform)) return false;
            }

            return true;
        }

        private void Vanish()
        {
            _hasVanished = true;
            SetRenderersVisible(false);

            if (AudioManager.Instance != null)
            {
                if (triggerSilenceDrop) AudioManager.Instance.TriggerSilenceDrop(1.5f, 1.0f);
                if (vanishClip != null) AudioManager.Instance.PlaySFX3D(vanishClip, transform.position + chestOffset, 0.9f);
            }

            Debug.Log($"[연출 발동] {gameObject.name} — 렌즈 관측으로 소멸했습니다.");
        }

        public void SetRenderersVisible(bool visible)
        {
            if (_renderers == null) return;
            foreach (Renderer r in _renderers)
            {
                if (r != null) r.enabled = visible;
            }
        }

        private void EnforceLensOnlyLayer()
        {
            int lensLayer = LayerMask.NameToLayer("LensOnly");
            if (lensLayer < 0)
            {
                Debug.LogWarning("[LensOnlyEntity] 'LensOnly' 레이어가 등록되어 있지 않습니다.");
                return;
            }

            gameObject.layer = lensLayer;
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = lensLayer;
            }
        }
    }
}