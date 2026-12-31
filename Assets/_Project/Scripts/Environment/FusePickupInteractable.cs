using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Environment
{
    public class FusePickupInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string fuseLabel = "고압 퓨즈";
        [SerializeField] private AudioClip pickupClip;

        private bool _isPickedUp;

        public string InteractionPrompt => $"{fuseLabel} 줍기";
        public bool CanInteract => !_isPickedUp;

        public void Interact(GameObject interactor)
        {
            if (_isPickedUp) return;

            if (BuildingPowerManager.Instance == null)
            {
                Debug.LogWarning("[FusePickup] 씬의 00_MANAGERS에 BuildingPowerManager가 없습니다.");
                return;
            }

            _isPickedUp = true;
            BuildingPowerManager.Instance.AddFuse(1);

            if (pickupClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(pickupClip, transform.position, 0.75f);
            }

            gameObject.SetActive(false);
        }
    }
}