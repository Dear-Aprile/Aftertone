using UnityEngine;

namespace Aftertone.AI
{
    public class SupernaturalAnomalySource : MonoBehaviour
    {
        [Header("EMF & 냉기(열감지) 수치")]
        [SerializeField, Range(1, 5)] private int peakEmfLevel = 5;
        [SerializeField] private float detectRadius = 9.5f;
        [SerializeField] private float centerTemperatureC = -4.2f;
        [SerializeField] private bool isActiveAnomaly = true;

        public int PeakEmfLevel => peakEmfLevel;
        public float DetectRadius => detectRadius;
        public float CenterTemperatureC => centerTemperatureC;
        public bool IsActiveAnomaly => isActiveAnomaly && gameObject.activeInHierarchy;

        public void SetAnomalyActive(bool active)
        {
            isActiveAnomaly = active;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.25f, 0.85f, 1.0f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, detectRadius);
        }
    }
}