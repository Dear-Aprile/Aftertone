using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class KeyPickupInteractable : MonoBehaviour, IInteractable
    {
        [Header("열쇠 설정")]
        [SerializeField] private string keyId = "key_202";
        [SerializeField] private string keyDisplayName = "202호 열쇠";
        [SerializeField] private AudioClip pickupClip;

        private bool _isPickedUp;

        public string InteractionPrompt => $"{keyDisplayName} 줍기";
        public bool CanInteract => !_isPickedUp;

        public void Interact(GameObject interactor)
        {
            if (_isPickedUp || interactor == null) return;

            KeyInventory keyInv = interactor.GetComponentInParent<KeyInventory>();
            if (keyInv == null)
            {
                Debug.LogWarning("[KeyPickup] 플레이어에 KeyInventory 컴포넌트가 없습니다.");
                return;
            }

            if (keyInv.AddKey(keyId, keyDisplayName))
            {
                _isPickedUp = true;
                if (pickupClip != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX3D(pickupClip, transform.position, 0.75f);
                }
                gameObject.SetActive(false);
            }
        }
    }
}