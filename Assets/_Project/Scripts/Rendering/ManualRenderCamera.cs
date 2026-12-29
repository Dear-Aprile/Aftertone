using UnityEngine;

namespace Aftertone.Rendering
{
    [RequireComponent(typeof(Camera))]
    public class ManualRenderCamera : MonoBehaviour
    {
        [Header("수동 렌더링 설정")]
        [SerializeField] private RenderTexture sharedTargetTexture;
        [SerializeField, Range(5f, 30f)] private float targetFps = 18f;
        [SerializeField] private bool renderOnStart = false;

        private Camera _cam;
        private float _renderTimer;
        private bool _isRenderingActive;

        public Camera TargetCamera => _cam;
        public bool IsRenderingActive => _isRenderingActive;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            // 매 프레임 자동 렌더링 차단 (수동 cam.Render() 전용)
            _cam.enabled = false;

            if (sharedTargetTexture != null)
            {
                _cam.targetTexture = sharedTargetTexture;
            }

            _isRenderingActive = renderOnStart;
        }

        private void Update()
        {
            if (!_isRenderingActive || _cam == null || _cam.targetTexture == null) return;

            _renderTimer += Time.deltaTime;
            float interval = 1f / Mathf.Max(1f, targetFps);
            if (_renderTimer >= interval)
            {
                _renderTimer = 0f;
                _cam.Render();
            }
        }

        public void SetRenderingActive(bool active, bool renderImmediately = true)
        {
            _isRenderingActive = active;
            _renderTimer = 0f;

            if (_isRenderingActive && renderImmediately && _cam != null && _cam.targetTexture != null)
            {
                _cam.Render();
            }
        }

        public void AssignTargetTexture(RenderTexture rt)
        {
            sharedTargetTexture = rt;
            if (_cam != null) _cam.targetTexture = rt;
        }
    }
}