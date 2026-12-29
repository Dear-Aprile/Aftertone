using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.Environment
{
    public class ToolPickupInteractable : MonoBehaviour, IInteractable
    {
        [Header("습득 장비 설정")]
        [SerializeField] private string toolId = "flashlight";
        [SerializeField] private string itemDisplayName = "손전등";
        [SerializeField] private bool autoEquipOnPickup = true;
        [SerializeField] private AudioClip pickupClip;

        private bool _isPickedUp;

        public string InteractionPrompt => $"{itemDisplayName} 줍기";
        public bool CanInteract => !_isPickedUp;

        public void Interact(GameObject interactor)
        {
            if (_isPickedUp || interactor == null) return;

            ToolManager manager = interactor.GetComponentInParent<ToolManager>();
            if (manager == null)
            {
                Debug.LogWarning("[ToolPickup] 플레이어에 ToolManager가 없습니다.");
                return;
            }

            if (manager.UnlockTool(toolId, autoEquipOnPickup))
            {
                _isPickedUp = true;
                if (pickupClip != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX3D(pickupClip, transform.position, 0.8f);
                }
                gameObject.SetActive(false);
            }
        }
    }
}