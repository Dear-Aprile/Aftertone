using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Aftertone.Core;
using Aftertone.Environment;
using Aftertone.Tools;

namespace Aftertone.Player
{
    public class PlayerCatchSequence : MonoBehaviour
    {
        [Header("오버레이 UI 참조 (Canvas_HUD 하위)")]
        [SerializeField] private Image blackFadeImage;
        [SerializeField] private Image jumpscareFlashImage;
        [SerializeField] private TMP_Text respawnStatusText;

        [Header("연출 시간 & 사운드")]
        [SerializeField] private float jumpscareDuration = 0.62f;
        [SerializeField] private float collapseDuration = 0.85f;
        [SerializeField] private float blackoutHoldDuration = 0.85f;
        [SerializeField] private float fadeInDuration = 0.75f;
        [SerializeField] private float minimumRespawnSanity = 55f;
        [SerializeField] private AudioClip jumpscareClip;

        private FirstPersonController _fpsController;
        private CharacterController _charController;
        private InteractionDetector _interactionDetector;
        private ToolManager _toolManager;
        private SanitySystem _sanity;
        private Camera _mainCamera;

        public bool IsSequencePlaying { get; private set; }

        private void Awake()
        {
            _fpsController = GetComponent<FirstPersonController>();
            _charController = GetComponent<CharacterController>();
            _interactionDetector = GetComponent<InteractionDetector>();
            _toolManager = GetComponent<ToolManager>();
            _sanity = GetComponent<SanitySystem>();

            SetImageAlpha(blackFadeImage, 0f);
            SetImageAlpha(jumpscareFlashImage, 0f);
            if (respawnStatusText != null) respawnStatusText.gameObject.SetActive(false);
        }

        private void Start()
        {
            _mainCamera = Camera.main;
        }

        public void PlayCatchAndRespawn(Vector3 ghostFaceWorldPos, Action onBeforeWakeUp = null)
        {
            if (IsSequencePlaying) return;
            StartCoroutine(CatchRoutine(ghostFaceWorldPos, onBeforeWakeUp));
        }

        private IEnumerator CatchRoutine(Vector3 ghostFacePos, Action onBeforeWakeUp)
        {
            IsSequencePlaying = true;
            if (_mainCamera == null) _mainCamera = Camera.main;

            // 1. 입력·장비·은신 해제
            if (HidingSpotInteractable.CurrentSpot != null)
            {
                HidingSpotInteractable.CurrentSpot.ForceExitFromCatch();
            }
            if (_toolManager != null) _toolManager.UnequipCurrent();
            if (_fpsController != null) _fpsController.SetInputEnabled(false);
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TriggerSilenceDrop(2.4f, 1.4f);
                if (jumpscareClip != null) AudioManager.Instance.PlayUISound(jumpscareClip, 1f);
            }

            float originalFov = _mainCamera != null ? _mainCamera.fieldOfView : 65f;
            Vector3 originalCamLocalPos = _mainCamera != null ? _mainCamera.transform.localPosition : Vector3.zero;

            // 2. 점프스케어 단계 (귀신 얼굴 강제 응시 + 강한 흔들림 + 붉은 플래시)
            float t = 0f;
            while (t < jumpscareDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / jumpscareDuration);

                if (_mainCamera != null)
                {
                    Vector3 lookDir = ghostFacePos - _mainCamera.transform.position;
                    if (lookDir.sqrMagnitude > 0.001f)
                    {
                        Quaternion targetLook = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                        _mainCamera.transform.rotation = Quaternion.Slerp(_mainCamera.transform.rotation, targetLook, Time.deltaTime * 22f);
                    }

                    float shakeAmp = Mathf.Lerp(0.055f, 0.015f, p);
                    _mainCamera.transform.localPosition = originalCamLocalPos + new Vector3(
                        UnityEngine.Random.Range(-shakeAmp, shakeAmp),
                        UnityEngine.Random.Range(-shakeAmp, shakeAmp),
                        0f);

                    _mainCamera.fieldOfView = Mathf.Lerp(originalFov, originalFov - 14f, Mathf.Sin(p * Mathf.PI));
                }

                float flashAlpha = Mathf.Sin(p * Mathf.PI) * 0.58f;
                SetImageAlpha(jumpscareFlashImage, flashAlpha);
                yield return null;
            }
            SetImageAlpha(jumpscareFlashImage, 0f);

            // 3. 바닥으로 쓰러짐 + 암전
            Quaternion startCollapseRot = _mainCamera != null ? _mainCamera.transform.localRotation : Quaternion.identity;
            Quaternion fallenRot = Quaternion.Euler(-12f, 0f, 70f);
            Vector3 fallenLocalPos = originalCamLocalPos + new Vector3(0f, -1.18f, 0f);

            t = 0f;
            while (t < collapseDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / collapseDuration);
                float ease = p * p;

                if (_mainCamera != null)
                {
                    _mainCamera.transform.localPosition = Vector3.Lerp(originalCamLocalPos, fallenLocalPos, ease);
                    _mainCamera.transform.localRotation = Quaternion.Slerp(startCollapseRot, fallenRot, ease);
                    _mainCamera.fieldOfView = Mathf.Lerp(_mainCamera.fieldOfView, originalFov, Time.deltaTime * 8f);
                }

                SetImageAlpha(blackFadeImage, p);
                yield return null;
            }

            SetImageAlpha(blackFadeImage, 1f);

            // 4. 암전 유지 & 세이브포인트 부활 처리
            string pointName = SavePointManager.Instance != null ? SavePointManager.Instance.ActivePointName : "1층 로비";
            if (respawnStatusText != null)
            {
                respawnStatusText.text = $"의식을 잃었습니다...\n{pointName}에서 다시 깨어납니다";
                respawnStatusText.gameObject.SetActive(true);
            }

            yield return new WaitForSeconds(blackoutHoldDuration);

            Vector3 spawnPos = SavePointManager.Instance != null
                ? SavePointManager.Instance.RespawnPosition
                : new Vector3(0f, 0.05f, 0f);
            Quaternion spawnRot = SavePointManager.Instance != null
                ? SavePointManager.Instance.RespawnRotation
                : Quaternion.identity;

            if (_charController != null)
            {
                _charController.enabled = false;
                transform.position = spawnPos;
                transform.rotation = spawnRot;
                _charController.enabled = true;
            }

            if (_mainCamera != null)
            {
                _mainCamera.transform.localPosition = Vector3.zero;
                _mainCamera.transform.localRotation = Quaternion.identity;
                _mainCamera.fieldOfView = originalFov;
            }

            // 부활 직후 정신력 소프트락 방지 (최소 안전선만 보장)
            if (_sanity != null && _sanity.CurrentSanity < minimumRespawnSanity)
            {
                _sanity.RestoreSanity(minimumRespawnSanity - _sanity.CurrentSanity);
            }

            onBeforeWakeUp?.Invoke();

            if (respawnStatusText != null) respawnStatusText.gameObject.SetActive(false);

            // 5. 페이드인 & 조작 복구
            t = 0f;
            while (t < fadeInDuration)
            {
                t += Time.deltaTime;
                SetImageAlpha(blackFadeImage, 1f - Mathf.Clamp01(t / fadeInDuration));
                yield return null;
            }
            SetImageAlpha(blackFadeImage, 0f);

            if (_fpsController != null)
            {
                _fpsController.SetInputEnabled(true);
                _fpsController.SetCursorLocked(true);
            }
            if (_interactionDetector != null) _interactionDetector.SetDetectionEnabled(true);

            IsSequencePlaying = false;
        }

        private static void SetImageAlpha(Image img, float a)
        {
            if (img == null) return;
            Color c = img.color;
            c.a = Mathf.Clamp01(a);
            img.color = c;
        }
    }
}