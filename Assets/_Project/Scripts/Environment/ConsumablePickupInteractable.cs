using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class ConsumablePickupInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private ConsumableType consumableType = ConsumableType.Battery;
        [SerializeField] private int amount = 1;
        [SerializeField] private string displayName = "배터리";
        [SerializeField] private AudioClip pickupClip;

        private bool _isPickedUp;

        public string InteractionPrompt => $"{displayName} 줍기";
        public bool CanInteract => !_isPickedUp;

        public void Interact(GameObject interactor)
        {
            if (_isPickedUp || interactor == null) return;

            ConsumableInventory inventory = interactor.GetComponentInParent<ConsumableInventory>();
            if (inventory == null)
            {
                Debug.LogWarning("[ConsumablePickup] 플레이어에 ConsumableInventory가 없습니다.");
                return;
            }

            _isPickedUp = true;
            inventory.AddItem(consumableType, amount);

            if (pickupClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(pickupClip, transform.position, 0.75f);
            }

            gameObject.SetActive(false);
        }
    }
}