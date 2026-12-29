using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aftertone.Tools
{
    public class ToolManager : MonoBehaviour
    {
        [Header("장비 마운트 기준점")]
        [SerializeField] private Transform toolHolder;

        [Header("초기 보유 장비 ID (비워두면 맨손 시작)")]
        [SerializeField] private List<string> startingToolIds = new();

        private readonly Dictionary<string, ITool> _toolsById = new();
        private readonly Dictionary<int, ITool> _toolsBySlot = new();
        private readonly HashSet<string> _unlockedIds = new();

        private ITool _currentTool;

        private InputAction _primaryUseAction;
        private InputAction _secondaryUseAction;
        private InputAction _scrollAction;
        private InputAction[] _slotActions;

        public ITool CurrentTool => _currentTool;
        public event Action<ITool> OnToolEquipped;
        public event Action<ITool> OnToolUnlocked;

        private void Awake()
        {
            RegisterChildTools();
            SetupInputActions();
        }

        private void Start()
        {
            foreach (string id in startingToolIds)
            {
                UnlockTool(id, autoEquip: false);
            }
        }

        private void OnEnable()
        {
            _primaryUseAction?.Enable();
            _secondaryUseAction?.Enable();
            _scrollAction?.Enable();
            if (_slotActions != null)
            {
                foreach (InputAction action in _slotActions) action?.Enable();
            }
        }

        private void OnDisable()
        {
            _primaryUseAction?.Disable();
            _secondaryUseAction?.Disable();
            _scrollAction?.Disable();
            if (_slotActions != null)
            {
                foreach (InputAction action in _slotActions) action?.Disable();
            }
        }

        private void OnDestroy()
        {
            _primaryUseAction?.Dispose();
            _secondaryUseAction?.Dispose();
            _scrollAction?.Dispose();
            if (_slotActions != null)
            {
                foreach (InputAction action in _slotActions) action?.Dispose();
            }
        }

        private void Update()
        {
            // 일시정지 또는 UI 조작 중 장비 입력 차단
            if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked) return;

            for (int i = 0; i < _slotActions.Length; i++)
            {
                if (_slotActions[i].WasPressedThisFrame())
                {
                    ToggleOrEquipSlot(i);
                    return;
                }
            }

            float scrollY = _scrollAction.ReadValue<float>();
            if (Mathf.Abs(scrollY) > 0.1f)
            {
                CycleUnlockedTool(scrollY > 0f ? 1 : -1);
            }

            if (_currentTool != null)
            {
                if (_primaryUseAction.WasPressedThisFrame()) _currentTool.OnPrimaryUse();
                if (_secondaryUseAction.WasPressedThisFrame()) _currentTool.OnSecondaryUse();
            }
        }

        private void RegisterChildTools()
        {
            if (toolHolder == null) return;

            MonoBehaviour[] components = toolHolder.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour mb in components)
            {
                if (mb is ITool tool)
                {
                    if (!_toolsById.ContainsKey(tool.ToolId))
                    {
                        _toolsById.Add(tool.ToolId, tool);
                        _toolsBySlot[tool.SlotIndex] = tool;
                    }
                    mb.gameObject.SetActive(false);
                }
            }
        }

        private void SetupInputActions()
        {
            _primaryUseAction = new InputAction("ToolPrimary", InputActionType.Button, "<Mouse>/leftButton");
            _primaryUseAction.AddBinding("<Keyboard>/f");

            _secondaryUseAction = new InputAction("ToolSecondary", InputActionType.Button, "<Mouse>/rightButton");
            _scrollAction = new InputAction("ToolScroll", InputActionType.Value, "<Mouse>/scroll/y");

            _slotActions = new InputAction[5];
            for (int i = 0; i < 5; i++)
            {
                int keyNum = i + 1;
                _slotActions[i] = new InputAction($"Slot_{keyNum}", InputActionType.Button, $"<Keyboard>/{keyNum}");
                _slotActions[i].AddBinding($"<Keyboard>/numpad{keyNum}");
            }
        }

        public bool UnlockTool(string toolId, bool autoEquip = true)
        {
            if (string.IsNullOrEmpty(toolId) || !_toolsById.TryGetValue(toolId, out ITool tool))
            {
                Debug.LogWarning($"[ToolManager] 등록되지 않은 장비 ID입니다: {toolId}");
                return false;
            }

            if (_unlockedIds.Add(toolId))
            {
                OnToolUnlocked?.Invoke(tool);
                Debug.Log($"[장비 획득] {tool.DisplayName} (슬롯 {tool.SlotIndex + 1})");
            }

            if (autoEquip)
            {
                EquipTool(tool);
            }
            return true;
        }

        public bool HasTool(string toolId) => _unlockedIds.Contains(toolId);

        public void ToggleOrEquipSlot(int slotIndex)
        {
            if (!_toolsBySlot.TryGetValue(slotIndex, out ITool target)) return;
            if (!_unlockedIds.Contains(target.ToolId)) return;

            // 이미 들고 있는 슬롯을 다시 누르면 집어넣기(맨손)
            if (ReferenceEquals(_currentTool, target))
            {
                UnequipCurrent();
            }
            else
            {
                EquipTool(target);
            }
        }

        public void EquipTool(ITool nextTool)
        {
            if (nextTool == null || !_unlockedIds.Contains(nextTool.ToolId)) return;
            if (ReferenceEquals(_currentTool, nextTool)) return;

            UnequipCurrent();

            _currentTool = nextTool;
            if (_currentTool is MonoBehaviour mb) mb.gameObject.SetActive(true);
            _currentTool.OnEquip();

            OnToolEquipped?.Invoke(_currentTool);
        }

        public void UnequipCurrent()
        {
            if (_currentTool == null) return;

            _currentTool.OnUnequip();
            if (_currentTool is MonoBehaviour mb) mb.gameObject.SetActive(false);
            _currentTool = null;

            OnToolEquipped?.Invoke(null);
        }

        private void CycleUnlockedTool(int direction)
        {
            List<ITool> unlockedList = new();
            for (int i = 0; i < 5; i++)
            {
                if (_toolsBySlot.TryGetValue(i, out ITool t) && _unlockedIds.Contains(t.ToolId))
                {
                    unlockedList.Add(t);
                }
            }

            if (unlockedList.Count == 0) return;

            int currentIdx = unlockedList.IndexOf(_currentTool);
            if (currentIdx < 0)
            {
                EquipTool(unlockedList[0]);
                return;
            }

            int nextIdx = (currentIdx + direction + unlockedList.Count) % unlockedList.Count;
            EquipTool(unlockedList[nextIdx]);
        }
    }
}