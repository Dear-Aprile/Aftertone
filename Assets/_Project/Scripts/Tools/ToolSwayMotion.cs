using UnityEngine;
using UnityEngine.InputSystem;
using Aftertone.Core;
using Aftertone.Player;

namespace Aftertone.Tools
{
    public class ToolSwayMotion : MonoBehaviour
    {
        [Header("기본 들기 자세 (Hip Pose)")]
        [SerializeField] private Vector3 hipLocalPosition = new Vector3(0.22f, -0.18f, 0.40f);
        [SerializeField] private Vector3 hipLocalEuler = new Vector3(4f, -8f, 0f);

        [Header("자세 전환 & 꺼내기 모션")]
        [SerializeField] private float poseLerpSpeed = 10f;
        [SerializeField] private Vector3 equipStartOffset = new Vector3(0.02f, -0.15f, -0.04f);
        [SerializeField] private Vector3 equipStartEulerOffset = new Vector3(26f, 0f, -8f);

        [Header("마우스 관성 (Sway)")]
        [SerializeField] private float swayPosAmount = 0.008f;
        [SerializeField] private float swayRotAmount = 2.4f;
        [SerializeField] private float swaySmooth = 9f;

        [Header("호흡 & 이동 흔들림 (Bob)")]
        [SerializeField] private float breathAmount = 0.0022f;
        [SerializeField] private float breathSpeed = 1.6f;
        [SerializeField] private float walkBobAmount = 0.009f;
        [SerializeField] private float walkBobSpeed = 8.5f;

        private FirstPersonController _playerController;

        private Vector3 _targetBasePos;
        private Vector3 _targetBaseEuler;
        private Vector3 _currentBasePos;
        private Quaternion _currentBaseRot;
        private Vector3 _swayPosOffset;
        private Quaternion _swayRotOffset = Quaternion.identity;
        private float _swayScale = 1f;
        private float _walkBobTimer;
        private Vector3 _jitterOffset;

        private void Awake()
        {
            _playerController = GetComponentInParent<FirstPersonController>();
            _targetBasePos = hipLocalPosition;
            _targetBaseEuler = hipLocalEuler;
            _currentBasePos = hipLocalPosition;
            _currentBaseRot = Quaternion.Euler(hipLocalEuler);
        }

        private void OnEnable()
        {
            ResetToHipPose();
            TriggerEquipLift();
        }

        private void Update()
        {
            Quaternion targetRot = Quaternion.Euler(_targetBaseEuler);
            _currentBasePos = Vector3.Lerp(_currentBasePos, _targetBasePos, Time.deltaTime * poseLerpSpeed);
            _currentBaseRot = Quaternion.Slerp(_currentBaseRot, targetRot, Time.deltaTime * poseLerpSpeed);

            // 1. 마우스 관성 Sway
            Vector2 mouseDelta = (Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                ? Mouse.current.delta.ReadValue()
                : Vector2.zero;

            Vector3 desiredSwayPos = new Vector3(
                Mathf.Clamp(-mouseDelta.x * 0.0004f, -swayPosAmount, swayPosAmount),
                Mathf.Clamp(-mouseDelta.y * 0.0004f, -swayPosAmount, swayPosAmount),
                0f) * _swayScale;

            Quaternion desiredSwayRot = Quaternion.Euler(
                Mathf.Clamp(mouseDelta.y * 0.08f, -swayRotAmount, swayRotAmount) * _swayScale,
                Mathf.Clamp(-mouseDelta.x * 0.08f, -swayRotAmount, swayRotAmount) * _swayScale,
                Mathf.Clamp(-mouseDelta.x * 0.05f, -swayRotAmount, swayRotAmount) * _swayScale);

            _swayPosOffset = Vector3.Lerp(_swayPosOffset, desiredSwayPos, Time.deltaTime * swaySmooth);
            _swayRotOffset = Quaternion.Slerp(_swayRotOffset, desiredSwayRot, Time.deltaTime * swaySmooth);

            // 2. 호흡 & 이동 Bob (환경 설정의 카메라 흔들림 배율 반영)
            float settingsBobScale = GameSettingsManager.Instance != null
                ? GameSettingsManager.Instance.HeadBobIntensity
                : 0.6f;

            float breathY = Mathf.Sin(Time.time * breathSpeed) * breathAmount * _swayScale;
            Vector3 moveBob = Vector3.zero;

            if (_playerController != null && _playerController.IsMoving && settingsBobScale > 0.01f)
            {
                float speedMul = _playerController.IsSprinting ? 1.45f : (_playerController.IsCrouching ? 0.65f : 1f);
                _walkBobTimer += Time.deltaTime * walkBobSpeed * speedMul;
                float amp = walkBobAmount * speedMul * _swayScale * settingsBobScale;
                moveBob = new Vector3(Mathf.Cos(_walkBobTimer * 0.5f) * amp * 0.7f, Mathf.Abs(Mathf.Sin(_walkBobTimer)) * amp, 0f);
            }
            else
            {
                _walkBobTimer = 0f;
            }

            transform.localPosition = _currentBasePos + _swayPosOffset + moveBob + new Vector3(0f, breathY, 0f) + _jitterOffset;
            transform.localRotation = _currentBaseRot * _swayRotOffset;
            _jitterOffset = Vector3.zero;
        }

        public void SetTargetPose(Vector3 localPos, Vector3 localEuler, float swayScale = 1f)
        {
            _targetBasePos = localPos;
            _targetBaseEuler = localEuler;
            _swayScale = Mathf.Clamp(swayScale, 0.1f, 1.5f);
        }

        public void ResetToHipPose()
        {
            _targetBasePos = hipLocalPosition;
            _targetBaseEuler = hipLocalEuler;
            _swayScale = 1f;
        }

        public void TriggerEquipLift()
        {
            _currentBasePos = hipLocalPosition + equipStartOffset;
            _currentBaseRot = Quaternion.Euler(hipLocalEuler + equipStartEulerOffset);
            _swayPosOffset = Vector3.zero;
            _swayRotOffset = Quaternion.identity;

            transform.localPosition = _currentBasePos;
            transform.localRotation = _currentBaseRot;
        }

        public void AddMicroJitter(Vector3 offset)
        {
            _jitterOffset = offset;
        }
    }
}