using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Environment
{
    [RequireComponent(typeof(Collider))]
    public class PowerOutageTrigger : MonoBehaviour
    {
        [SerializeField] private bool triggerOnce = true;

        private bool _triggered;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered && triggerOnce) return;
            if (other == null) return;

            bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<Aftertone.Player.FirstPersonController>() != null;
            if (!isPlayer) return;

            if (BuildingPowerManager.Instance != null)
            {
                _triggered = true;
                BuildingPowerManager.Instance.TriggerBlackout();
            }
        }
    }
}