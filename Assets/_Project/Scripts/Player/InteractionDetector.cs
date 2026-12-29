using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Aftertone.Core;

namespace Aftertone.Player
{
    public class InteractionDetector : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactDistance = 2.6f;
        [SerializeField] private LayerMask detectionMask = ~0;

        private InputAction _interactAction;
        private IInteractable _currentTarget;
        private bool _detectionEnabled = true;

        public IInteractable CurrentTarget => _currentTarget;
        public event Action<IInteractable> OnTargetChanged;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            _interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => _interactAction?.Enable();
        private void OnDisable() => _interactAction?.Disable();
        private void OnDestroy() => _interactAction?.Dispose();

        private void Update()
        {
            if (!_detectionEnabled || playerCamera == null)
            {
                SetCurrentTarget(null);
                return;
            }

            DetectTarget();

            if (_currentTarget != null && _currentTarget.CanInteract && _interactAction.WasPressedThisFrame())
            {
                _currentTarget.Interact(gameObject);
                // 상태 변경(예: 전등 켜기 -> 끄기)을 UI에 즉시 반영
                OnTargetChanged?.Invoke(_currentTarget);
            }
        }

        private void DetectTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            int safeMask = detectionMask & ~(1 << gameObject.layer);

            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, safeMask, QueryTriggerInteraction.Ignore))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract)
                {
                    SetCurrentTarget(interactable);
                    return;
                }
            }

            SetCurrentTarget(null);
        }

        private void SetCurrentTarget(IInteractable newTarget)
        {
            if (ReferenceEquals(_currentTarget, newTarget)) return;

            _currentTarget = newTarget;
            OnTargetChanged?.Invoke(_currentTarget);
        }

        public void SetDetectionEnabled(bool enabled) => _detectionEnabled = enabled;
    }
}