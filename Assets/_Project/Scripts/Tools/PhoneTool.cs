using UnityEngine;
using Aftertone.Core;
using Aftertone.Rendering;

namespace Aftertone.Tools
{
    public class PhoneTool : MonoBehaviour, ITool
    {
        [Header("렌즈 카메라 & 화면")]
        [SerializeField] private ManualRenderCamera lensCamera;
        [SerializeField] private Renderer screenRenderer;
        [SerializeField] private Material cameraFeedMaterial;
        [SerializeField] private Material standbyMaterial;
        [SerializeField] private Light screenGlowLight;

        [Header("들기 / 자세히 보기(우클릭) 위치 보간")]
        [SerializeField] private Vector3 hipLocalPosition = new Vector3(-0.20f, -0.18f, 0.36f);
        [SerializeField] private Vector3 inspectLocalPosition = new Vector3(0.0f, -0.05f, 0.25f);
        [SerializeField] private float moveLerpSpeed = 10f;

        [Header("사운드 (선택)")]
        [SerializeField] private AudioClip toggleClip;

        private bool _isEquipped;
        private bool _isCameraOn = true;
        private bool _isInspecting;

        public string ToolId => "phone";
        public string DisplayName => "스마트폰";
        public int SlotIndex => 1;
        public bool IsEquipped => _isEquipped;
        public bool IsLensActive => _isEquipped && _isCameraOn;
        public Camera LensCamera => lensCamera != null ? lensCamera.TargetCamera : null;

        private void Awake()
        {
            transform.localPosition = hipLocalPosition;
            ApplyVisualState(false);
        }

        private void Update()
        {
            if (!_isEquipped) return;

            Vector3 targetPos = _isInspecting ? inspectLocalPosition : hipLocalPosition;
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * moveLerpSpeed);
        }

        public void OnEquip()
        {
            _isEquipped = true;
            _isInspecting = false;
            transform.localPosition = hipLocalPosition;
            ApplyVisualState(_isCameraOn);
            PlayToggleSound();
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            _isInspecting = false;
            ApplyVisualState(false);
        }

        public void OnPrimaryUse()
        {
            _isCameraOn = !_isCameraOn;
            ApplyVisualState(_isCameraOn);
            PlayToggleSound();
        }

        public void OnSecondaryUse()
        {
            _isInspecting = !_isInspecting;
        }

        private void ApplyVisualState(bool feedActive)
        {
            if (lensCamera != null)
            {
                lensCamera.SetRenderingActive(feedActive, renderImmediately: true);
            }

            if (screenRenderer != null)
            {
                Material targetMat = feedActive ? cameraFeedMaterial : standbyMaterial;
                if (targetMat != null) screenRenderer.sharedMaterial = targetMat;
            }

            if (screenGlowLight != null)
            {
                screenGlowLight.enabled = _isEquipped && feedActive;
            }
        }

        private void PlayToggleSound()
        {
            if (toggleClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(toggleClip, transform.position, 0.5f);
            }
        }
    }
}