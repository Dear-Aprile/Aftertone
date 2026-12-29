using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Environment
{
    public class SimpleLampInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private string promptWhenOff = "조명 켜기";
        [SerializeField] private string promptWhenOn = "조명 끄기";

        public string InteractionPrompt => (targetLight != null && targetLight.enabled) ? promptWhenOn : promptWhenOff;
        public bool CanInteract => targetLight != null;

        public void Interact(GameObject interactor)
        {
            if (targetLight == null) return;
            targetLight.enabled = !targetLight.enabled;
            Debug.Log($"[상호작용 확인] {gameObject.name} → {(targetLight.enabled ? "켜짐" : "꺼짐")}");
        }
    }
}