using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Aftertone.Core;
using Aftertone.Player;

namespace Aftertone.UI
{
    public class InteractionPromptUI : MonoBehaviour
    {
        [Header("연결 참조")]
        [SerializeField] private InteractionDetector detector;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private Image crosshairDot;

        [Header("표시 설정")]
        [SerializeField] private string interactKeyLabel = "E";
        [SerializeField] private Color idleDotColor = new Color(1f, 1f, 1f, 0.45f);
        [SerializeField] private Color activeDotColor = new Color(1f, 0.92f, 0.72f, 0.95f);

        private void Awake()
        {
            if (detector == null)
            {
                detector = FindFirstObjectByType<InteractionDetector>();
            }
        }

        private void OnEnable()
        {
            if (detector != null)
            {
                detector.OnTargetChanged += UpdatePrompt;
                UpdatePrompt(detector.CurrentTarget);
            }
            else
            {
                UpdatePrompt(null);
            }
        }

        private void OnDisable()
        {
            if (detector != null)
            {
                detector.OnTargetChanged -= UpdatePrompt;
            }
        }

        private void UpdatePrompt(IInteractable target)
        {
            bool hasTarget = target != null && target.CanInteract;

            if (promptRoot != null)
            {
                promptRoot.SetActive(hasTarget);
            }

            if (promptText != null)
            {
                promptText.text = hasTarget ? $"[{interactKeyLabel}] {target.InteractionPrompt}" : string.Empty;
            }

            if (crosshairDot != null)
            {
                crosshairDot.color = hasTarget ? activeDotColor : idleDotColor;
            }
        }
    }
}