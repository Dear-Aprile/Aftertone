using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [Header("문 동작 설정")]
        [SerializeField] private Transform doorPivot;
        [SerializeField] private string doorLabel = "문";
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private float openSpeed = 5.5f;
        [SerializeField] private bool startOpen = false;

        [Header("잠금 & 열쇠 설정")]
        [SerializeField] private bool isLocked = false;
        [SerializeField] private string requiredKeyId = "";
        [SerializeField] private string requiredKeyName = "열쇠";

        [Header("사운드 & AI 소음")]
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private float doorNoiseRadius = 8.5f;

        private Quaternion _closedRot;
        private Quaternion _openRot;
        private bool _isOpen;
        private float _lockedFeedbackTimer;

        public string InteractionPrompt
        {
            get
            {
                if (_lockedFeedbackTimer > 0f)
                {
                    return $"잠겨 있음 ({requiredKeyName} 필요)";
                }

                if (isLocked)
                {
                    return $"{doorLabel} 열기 (잠김)";
                }

                return _isOpen ? $"{doorLabel} 닫기" : $"{doorLabel} 열기";
            }
        }

        public bool CanInteract => true;

        private void Awake()
        {
            if (doorPivot == null) doorPivot = transform;
            _closedRot = doorPivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
            _isOpen = startOpen && !isLocked;
            doorPivot.localRotation = _isOpen ? _openRot : _closedRot;
        }

        private void Update()
        {
            if (_lockedFeedbackTimer > 0f)
            {
                _lockedFeedbackTimer -= Time.deltaTime;
            }

            if (doorPivot == null) return;

            Quaternion target = _isOpen ? _openRot : _closedRot;
            doorPivot.localRotation = Quaternion.Slerp(doorPivot.localRotation, target, Time.deltaTime * openSpeed);
        }

        public void Interact(GameObject interactor)
        {
            if (isLocked)
            {
                KeyInventory keyInv = interactor != null ? interactor.GetComponentInParent<KeyInventory>() : null;
                if (keyInv != null && keyInv.HasKey(requiredKeyId))
                {
                    isLocked = false;
                    _lockedFeedbackTimer = 0f;
                    PlayDoorSound(unlockClip != null ? unlockClip : openClip, 0.8f);
                    Debug.Log($"[잠금 해제] {doorLabel} ({requiredKeyName} 사용)");
                    ToggleDoor();
                }
                else
                {
                    _lockedFeedbackTimer = 1.6f;
                    PlayDoorSound(lockedClip, 0.7f);
                    NoiseBus.Emit(transform.position, 3.5f, "DoorRattle");
                }
                return;
            }

            ToggleDoor();
        }

        private void ToggleDoor()
        {
            _isOpen = !_isOpen;
            AudioClip clip = _isOpen ? openClip : (closeClip != null ? closeClip : openClip);
            PlayDoorSound(clip, 0.75f);
            NoiseBus.Emit(transform.position, doorNoiseRadius, _isOpen ? "DoorOpen" : "DoorClose");
        }

        private void PlayDoorSound(AudioClip clip, float volume)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(clip, transform.position, volume);
            }
        }
    }
}