using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Aftertone.Core;

namespace Aftertone.Tools
{
    public enum ConsumableType
    {
        Battery,
        Sedative,
        CameraFilm
    }

    public class ConsumableInventory : MonoBehaviour
    {
        [Header("초기 소지 수량")]
        [SerializeField] private int startingBatteries = 0;
        [SerializeField] private int startingSedatives = 0;
        [SerializeField] private int startingFilms = 0;

        [Header("회복 수치")]
        [SerializeField] private float batteryRestoreAmount = 65f;
        [SerializeField] private float sedativeRestoreAmount = 45f;

        [Header("사운드 (선택)")]
        [SerializeField] private AudioClip consumeClip;

        private SanitySystem _sanity;
        private FlashlightTool _flashlight;
        private ToolManager _toolManager;

        private InputAction _useBatteryAction;
        private InputAction _useSedativeAction;

        public int Batteries { get; private set; }
        public int Sedatives { get; private set; }
        public int CameraFilms { get; private set; }

        public event Action OnInventoryChanged;
        public event Action<string> OnStatusToast;

        private void Awake()
        {
            Batteries = Mathf.Max(0, startingBatteries);
            Sedatives = Mathf.Max(0, startingSedatives);
            CameraFilms = Mathf.Max(0, startingFilms);

            _sanity = GetComponent<SanitySystem>();
            _toolManager = GetComponent<ToolManager>();

            _useBatteryAction = new InputAction("UseBattery", InputActionType.Button, "<Keyboard>/b");
            _useSedativeAction = new InputAction("UseSedative", InputActionType.Button, "<Keyboard>/h");
        }

        private void Start()
        {
            _flashlight = GetComponentInChildren<FlashlightTool>(true);
            OnInventoryChanged?.Invoke();
        }

        private void OnEnable()
        {
            _useBatteryAction?.Enable();
            _useSedativeAction?.Enable();
        }

        private void OnDisable()
        {
            _useBatteryAction?.Disable();
            _useSedativeAction?.Disable();
        }

        private void OnDestroy()
        {
            _useBatteryAction?.Dispose();
            _useSedativeAction?.Dispose();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked) return;

            if (_useBatteryAction.WasPressedThisFrame())
            {
                TryUseBattery();
            }
            else if (_useSedativeAction.WasPressedThisFrame())
            {
                TryUseSedative();
            }
        }

        public void AddItem(ConsumableType type, int amount = 1)
        {
            if (amount <= 0) return;

            switch (type)
            {
                case ConsumableType.Battery:
                    Batteries += amount;
                    OnStatusToast?.Invoke($"배터리 획득 (보유 {Batteries})");
                    break;
                case ConsumableType.Sedative:
                    Sedatives += amount;
                    OnStatusToast?.Invoke($"진정제 획득 (보유 {Sedatives})");
                    break;
                case ConsumableType.CameraFilm:
                    CameraFilms += amount;
                    OnStatusToast?.Invoke($"필름 획득 (보유 {CameraFilms})");
                    break;
            }

            OnInventoryChanged?.Invoke();
        }

        public bool TryConsumeFilm()
        {
            if (CameraFilms <= 0) return false;
            CameraFilms--;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void TryUseBattery()
        {
            if (Batteries <= 0)
            {
                OnStatusToast?.Invoke("보유한 배터리가 없습니다.");
                return;
            }

            if (_toolManager != null && !_toolManager.HasTool("flashlight"))
            {
                OnStatusToast?.Invoke("배터리를 넣을 손전등이 없습니다.");
                return;
            }

            if (_flashlight == null) _flashlight = GetComponentInChildren<FlashlightTool>(true);
            if (_flashlight == null) return;

            if (_flashlight.NormalizedBattery >= 0.95f)
            {
                OnStatusToast?.Invoke("손전등 배터리가 충분합니다.");
                return;
            }

            Batteries--;
            _flashlight.Recharge(batteryRestoreAmount);
            PlayConsumeSound();
            OnInventoryChanged?.Invoke();
            OnStatusToast?.Invoke("손전등 배터리를 교체했습니다.");
        }

        public void TryUseSedative()
        {
            if (Sedatives <= 0)
            {
                OnStatusToast?.Invoke("보유한 진정제가 없습니다.");
                return;
            }

            if (_sanity == null) _sanity = GetComponent<SanitySystem>();
            if (_sanity == null) return;

            if (_sanity.CurrentSanity >= _sanity.MaxSanity - 4f)
            {
                OnStatusToast?.Invoke("지금은 진정제가 필요하지 않습니다.");
                return;
            }

            Sedatives--;
            _sanity.RestoreSanity(sedativeRestoreAmount);
            PlayConsumeSound();
            OnInventoryChanged?.Invoke();
            OnStatusToast?.Invoke("진정제를 복용해 호흡을 가다듬었습니다.");
        }

        private void PlayConsumeSound()
        {
            if (consumeClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUISound(consumeClip, 0.7f);
            }
        }
    }
}