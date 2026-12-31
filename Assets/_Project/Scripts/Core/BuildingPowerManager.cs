using System;
using System.Collections.Generic;
using UnityEngine;
using Aftertone.Rendering;
using Aftertone.Tools;

namespace Aftertone.Core
{
    public class BuildingPowerManager : MonoBehaviour
    {
        public static BuildingPowerManager Instance { get; private set; }

        [Header("조명 컨테이너 & 퓨즈 목표")]
        [SerializeField] private Transform localLightsRoot;
        [SerializeField] private int requiredFuseCount = 2;

        [Header("사운드 (선택)")]
        [SerializeField] private AudioClip powerDownClip;
        [SerializeField] private AudioClip powerUpClip;

        private readonly List<Light> _normalLights = new();
        private readonly List<Light> _emergencyLights = new();
        private readonly Dictionary<Light, float> _emergencyBaseIntensity = new();

        public bool IsPowerOn { get; private set; } = true;
        public bool HasOutageOccurred { get; private set; }
        public bool IsPowerRestored { get; private set; }
        public int CollectedFuses { get; private set; }
        public int RequiredFuseCount => requiredFuseCount;

        public event Action<bool> OnPowerStateChanged;
        public event Action<int, int> OnFuseCountChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            CollectLights();
        }

        public void CollectLights()
        {
            _normalLights.Clear();
            _emergencyLights.Clear();
            _emergencyBaseIntensity.Clear();

            if (localLightsRoot == null) return;

            foreach (Light l in localLightsRoot.GetComponentsInChildren<Light>(true))
            {
                if (l == null || l.type == LightType.Directional) continue;

                // 붉은 비상등은 정전 시에도 유지하고 강조
                bool isRedEmergency = l.color.r > 0.65f && l.color.g < 0.35f && l.color.b < 0.35f;
                if (isRedEmergency)
                {
                    _emergencyLights.Add(l);
                    _emergencyBaseIntensity[l] = l.intensity;
                }
                else
                {
                    _normalLights.Add(l);
                }
            }
        }

        public void TriggerBlackout()
        {
            if (!IsPowerOn || HasOutageOccurred) return;

            HasOutageOccurred = true;
            IsPowerOn = false;

            foreach (Light l in _normalLights)
            {
                if (l != null) l.enabled = false;
            }

            foreach (Light l in _emergencyLights)
            {
                if (l != null && _emergencyBaseIntensity.TryGetValue(l, out float baseVal))
                {
                    l.enabled = true;
                    l.intensity = baseVal * 1.35f;
                }
            }

            if (SanityPostProcessController.Instance != null)
            {
                SanityPostProcessController.Instance.TriggerGlitchSpike(0.95f, 0.45f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.TriggerSilenceDrop(1.6f, 1.2f);
                if (powerDownClip != null) AudioManager.Instance.PlayUISound(powerDownClip, 0.9f);
            }

            PhoneTool phone = FindFirstObjectByType<PhoneTool>(FindObjectsInactive.Include);
            if (phone != null)
            {
                phone.AppendMessage("강 대리인", "방금 건물 전력이 통째로 끊겼나요? 1층 서쪽 철문으로 내려가 지하 기계실 발전기부터 올려야 할 것 같습니다.");
            }

            OnPowerStateChanged?.Invoke(false);
            Debug.Log("<color=#F87171>[전력 차단] 세화관 전체 정전 발생! 지하 기계실(B1)에서 퓨즈 2개를 찾아 발전기를 복구하세요.</color>");
        }

        public void AddFuse(int amount = 1)
        {
            if (amount <= 0) return;
            CollectedFuses += amount;
            OnFuseCountChanged?.Invoke(CollectedFuses, requiredFuseCount);
            Debug.Log($"<color=#FBBF24>[퓨즈 획득] 현재 보유 퓨즈: {CollectedFuses} / {requiredFuseCount}</color>");
        }

        public bool TryRestorePower(Vector3 generatorPos)
        {
            if (IsPowerOn || CollectedFuses < requiredFuseCount) return false;

            CollectedFuses -= requiredFuseCount;
            IsPowerOn = true;
            IsPowerRestored = true;

            foreach (Light l in _normalLights)
            {
                if (l != null) l.enabled = true;
            }

            foreach (Light l in _emergencyLights)
            {
                if (l != null && _emergencyBaseIntensity.TryGetValue(l, out float baseVal))
                {
                    l.intensity = baseVal;
                }
            }

            if (AudioManager.Instance != null && powerUpClip != null)
            {
                AudioManager.Instance.PlaySFX3D(powerUpClip, generatorPos, 0.95f, 1.0f, 24f);
            }

            // 발전기 가동 대형 소음 전파 (AI 경계 유발)
            NoiseBus.Emit(generatorPos, 26f, "GeneratorStart");

            PhoneTool phone = FindFirstObjectByType<PhoneTool>(FindObjectsInactive.Include);
            if (phone != null)
            {
                phone.AppendMessage("강 대리인", "전력이 돌아왔군요. 관리실 보안 시스템도 다시 올라왔을 겁니다.");
            }

            OnFuseCountChanged?.Invoke(CollectedFuses, requiredFuseCount);
            OnPowerStateChanged?.Invoke(true);
            Debug.Log("<color=#6EE7B7>[전력 복구] 세화관 메인 전력이 복구되었습니다!</color>");
            return true;
        }
    }
}