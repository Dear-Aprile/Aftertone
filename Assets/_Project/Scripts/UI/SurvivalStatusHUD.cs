using TMPro;
using UnityEngine;
using Aftertone.Core;
using Aftertone.Tools;

namespace Aftertone.UI
{
    public class SurvivalStatusHUD : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private SanitySystem sanitySystem;
        [SerializeField] private ConsumableInventory inventory;

        [Header("수치 슬롯 (Val_)")]
        [SerializeField] private TMP_Text valSanityText;
        [SerializeField] private TMP_Text valBatteryCountText;
        [SerializeField] private TMP_Text valSedativeCountText;

        [Header("상태 알림 토스트")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private float toastDuration = 2.4f;

        private float _toastTimer;

        private void Awake()
        {
            if (sanitySystem == null) sanitySystem = FindFirstObjectByType<SanitySystem>();
            if (inventory == null) inventory = FindFirstObjectByType<ConsumableInventory>();
        }

        private void OnEnable()
        {
            if (sanitySystem != null)
            {
                sanitySystem.OnSanityChanged += HandleSanityChanged;
            }

            if (inventory != null)
            {
                inventory.OnInventoryChanged += RefreshInventory;
                inventory.OnStatusToast += ShowToast;
            }

            RefreshAll();
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (sanitySystem != null) sanitySystem.OnSanityChanged -= HandleSanityChanged;
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= RefreshInventory;
                inventory.OnStatusToast -= ShowToast;
            }
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && toastRoot != null)
                {
                    toastRoot.SetActive(false);
                }
            }
        }

        private void RefreshAll()
        {
            if (sanitySystem != null)
            {
                HandleSanityChanged(sanitySystem.CurrentSanity, sanitySystem.MaxSanity);
            }
            RefreshInventory();
        }

        private void HandleSanityChanged(float current, float max)
        {
            if (valSanityText == null || sanitySystem == null) return;

            int percent = Mathf.RoundToInt((max > 0f ? current / max : 0f) * 100f);
            string cond = sanitySystem.GetConditionLabel();
            valSanityText.text = $"{cond} ({percent}%)";

            if (current > 65f) valSanityText.color = new Color(0.76f, 0.88f, 0.82f, 0.92f);
            else if (current > 35f) valSanityText.color = new Color(0.95f, 0.78f, 0.45f, 0.95f);
            else valSanityText.color = new Color(0.95f, 0.36f, 0.36f, 1f);
        }

        private void RefreshInventory()
        {
            if (inventory == null) return;

            if (valBatteryCountText != null) valBatteryCountText.text = $"{inventory.Batteries}";
            if (valSedativeCountText != null) valSedativeCountText.text = $"{inventory.Sedatives}";
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = message;
            toastRoot.SetActive(true);
            _toastTimer = toastDuration;
        }
    }
}