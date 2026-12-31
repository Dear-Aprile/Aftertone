using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Environment
{
    public class SavePointInteractable : MonoBehaviour, IInteractable
    {
        [Header("세이브포인트 설정")]
        [SerializeField] private string pointDisplayName = "1층 중앙 관리실";
        [SerializeField] private Transform respawnAnchor;
        [SerializeField] private AudioClip saveClip;

        private float _savedFeedbackTimer;

        public string InteractionPrompt => _savedFeedbackTimer > 0f
            ? $"거점 기록 완료 ({pointDisplayName})"
            : $"거점 기록 ({pointDisplayName})";

        public bool CanInteract => true;

        private void Update()
        {
            if (_savedFeedbackTimer > 0f)
            {
                _savedFeedbackTimer -= Time.deltaTime;
            }
        }

        public void Interact(GameObject interactor)
        {
            if (SavePointManager.Instance == null)
            {
                Debug.LogWarning("[SavePoint] 씬의 00_MANAGERS에 SavePointManager가 없습니다.");
                return;
            }

            Vector3 spawnPos = respawnAnchor != null ? respawnAnchor.position : transform.position + transform.forward * 0.9f;
            Quaternion spawnRot = respawnAnchor != null ? respawnAnchor.rotation : Quaternion.identity;

            SavePointManager.Instance.SetCheckpoint(spawnPos, spawnRot, pointDisplayName);
            _savedFeedbackTimer = 2.0f;

            if (saveClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUISound(saveClip, 0.7f);
            }
        }
    }
}