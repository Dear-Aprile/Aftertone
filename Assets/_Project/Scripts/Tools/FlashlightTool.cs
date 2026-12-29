using UnityEngine;
using Aftertone.Core;

namespace Aftertone.Tools
{
    public class FlashlightTool : MonoBehaviour, ITool
    {
        [Header("조명 & 사운드")]
        [SerializeField] private Light spotLight;
        [SerializeField] private AudioClip toggleClip;

        [Header("배터리 & 밝기 설정")]
        [SerializeField] private float baseIntensity = 18f;
        [SerializeField] private float maxBattery = 100f;
        [SerializeField] private float drainPerSecond = 0.8f;
        [SerializeField] private float lowBatteryThreshold = 20f;

        private float _currentBattery;
        private bool _isEquipped;
        private bool _isLightOn;

        public string ToolId => "flashlight";
        public string DisplayName => "손전등";
        public int SlotIndex => 0;
        public bool IsEquipped => _isEquipped;
        public bool IsLightOn => _isEquipped && _isLightOn && _currentBattery > 0f;
        public float NormalizedBattery => maxBattery > 0f ? _currentBattery / maxBattery : 0f;

        private void Awake()
        {
            _currentBattery = maxBattery;
            if (spotLight != null)
            {
                spotLight.intensity = baseIntensity;
                spotLight.enabled = false;
            }
        }

        private void Update()
        {
            if (!_isEquipped || !_isLightOn || spotLight == null) return;

            _currentBattery = Mathf.Max(0f, _currentBattery - drainPerSecond * Time.deltaTime);

            if (_currentBattery <= 0f)
            {
                SetLightState(false, playSound: false);
                return;
            }

            // 배터리 잔량 부족 시 미세한 전압 점멸 연출
            if (_currentBattery <= lowBatteryThreshold)
            {
                float noise = Mathf.PerlinNoise(Time.time * 16f, 0.37f);
                spotLight.intensity = baseIntensity * Mathf.Lerp(0.35f, 1.0f, noise);
            }
            else
            {
                spotLight.intensity = baseIntensity;
            }
        }

        public void OnEquip()
        {
            _isEquipped = true;
            // 손전등을 꺼낼 때 배터리가 있으면 자동으로 점등
            SetLightState(_currentBattery > 0f, playSound: true);
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            SetLightState(false, playSound: false);
        }

        public void OnPrimaryUse()
        {
            if (_currentBattery <= 0f) return;
            SetLightState(!_isLightOn, playSound: true);
        }

        public void OnSecondaryUse()
        {
            // 추후 손전등 집중 조사(강광 모드) 확장 예약 슬롯
        }

        public void Recharge(float amount)
        {
            _currentBattery = Mathf.Clamp(_currentBattery + amount, 0f, maxBattery);
        }

        private void SetLightState(bool on, bool playSound)
        {
            _isLightOn = on;
            if (spotLight != null)
            {
                spotLight.enabled = _isLightOn;
                if (_isLightOn) spotLight.intensity = baseIntensity;
            }

            if (playSound && toggleClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX3D(toggleClip, transform.position, 0.65f);
            }
        }
    }
}