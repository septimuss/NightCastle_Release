using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using static UnityEngine.InputSystem.InputActionRebindingExtensions;

[Serializable]
public struct ActionLinks
{
    [Tooltip("소유 액션 풀경로: 'Map/Action' 형식 (예: Player/Attack)")]
    public string ownerFullPath;

    [Tooltip("이 소유 액션과 묶인(함께 리바인드될) 액션들")]
    public List<string> linkedFullPaths;
}

public class RebindUI : MonoBehaviour
{
    // ====== 공개 API ======
    public enum DeviceFilter { Unknown = 0, Keyboard = 1, Gamepad = 2 }

    [Header("Input Actions")]
    [Tooltip("PlayerInput에 연결된 InputActionAsset, 또는 리바인드 대상 Asset")]
    public InputActionAsset actions;

    private IReadOnlyList<string> _currentLinkedPaths;

    /// <summary>
    /// 액션 풀네임( "MapName/ActionName" )을 받아 그 액션의 링크드 액션 경로 리스트를 돌려주는 훅.
    /// 필요 없다면 null 유지.
    /// </summary>
    public Func<string, IReadOnlyList<string>> LinkedResolver;

    [Header("Linked Action Registry (Inspector)")]
    [SerializeField] private List<ActionLinks> _linkedTable = new List<ActionLinks>();

    // 런타임 조회용 맵
    private Dictionary<string, List<string>> _linkMap;

    [Header("UI")]
    [SerializeField] private CanvasGroup waitingOverlay;
    [SerializeField] private float waitingPulseMin = 0.25f;
    [SerializeField] private float waitingPulseMax = 1.0f;
    [SerializeField] private float waitingPulseSpeed = 2.0f;

    [Tooltip("리바인드 완료/취소 시 액션 경로를 알립니다. (UI 라벨 갱신 등에 사용)")]
    public event Action<string> OnBindingChanged;

    public static event Action<RebindUI, string> OnAnyBindingChanged;
    public static event Action<RebindUI, bool> OnAnyRebindStateChanged;

    public bool IsRebinding => _rebindingInProgress;

    [Header("Auto Refresh")]
    [Tooltip("리바인드 완료/취소 시 하위의 모든 BindingButton 라벨을 자동으로 갱신합니다.")]
    [SerializeField] private bool autoRefreshAll = true;
    [Tooltip("자동 갱신의 루트(비우면 RebindUI 오브젝트를 루트로 사용).")]
    [SerializeField] public Transform autoRefreshRoot;

    [Header("Uniqueness")]
    [Tooltip("같은 장치 범위(Keyboard 또는 Gamepad)에서 키의 고유성을 강제합니다. 충돌 시 기존 키와 서로 스왑합니다.")]
    [SerializeField] private bool enforceUniquePerFilter = true;

    [Tooltip("linkedActionPaths(같은 버튼 묶음)는 충돌 검사에서 제외합니다.")]
    [SerializeField] private bool excludeLinkedFromUniqueness = true;

    // ====== 내부 상태 ======
    private Coroutine _waitingPulseCo;
    private bool _rebindingInProgress;
    private bool _isShuttingDown;

    private string _prevBindingPath;
    private RebindingOperation _rebindOp;

    private readonly List<InputDevice> _tempDisabledDevices = new List<InputDevice>();
    private string _currentActionPath;
    private DeviceFilter _currentFilter;
    private int _rebindStartFrame = -1;
    private int _suppressRebindUntilFrame = -1;
    private bool _navigationSuspended;
    private bool _prevSendNavigationEvents = true;
    private GameObject _selectedBeforeRebind;
    private Coroutine _restoreNavigationCo;

    private void Start()
    {
        if (actions == null)
            actions = InputManager.Instance.playerInput.actions;

        // 매핑 빌드
        BuildLinkMap();

        // TrySwapInsideSameMap에서 사용할 조회 훅 연결
        LinkedResolver = ResolveLinksFromMap;
    }

    private void OnDisable() { SafeAbortRebind("OnDisable"); }
    private void OnDestroy() { SafeAbortRebind("OnDestroy"); }

    private void Update()
    {
        if (!_rebindingInProgress || _isShuttingDown || _rebindOp == null)
            return;

        if (_currentFilter != DeviceFilter.Gamepad)
            return;

        // 버튼을 Submit(Enter/Space 등)으로 눌러 StartRebind를 시작한 동일 프레임의 입력은 무시한다.
        if (Time.frameCount <= _rebindStartFrame)
            return;

        if (HasAnyKeyboardKeyPressedThisFrame())
        {
            CancelRebind();
        }
    }

    private static bool HasAnyKeyboardKeyPressedThisFrame()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.enabled)
            return false;

        var allKeys = keyboard.allKeys;
        for (int i = 0; i < allKeys.Count; i++)
        {
            var key = allKeys[i];
            if (key != null && key.wasPressedThisFrame)
                return true;
        }

        return false;
    }

    public void StartRebind(string actionPath, DeviceFilter deviceFilter, int bindingIndex = -1, IReadOnlyList<string> linkedActionPaths = null)
    {
        if (_rebindingInProgress || Time.frameCount <= _suppressRebindUntilFrame)
            return;

        _isShuttingDown = false; // 새 시도 시작이므로 리셋

        if (actions == null)
            return;

        var action = actions.FindAction(actionPath, throwIfNotFound: false);
        if (action == null)
            return;

        int index = (bindingIndex >= 0) ? bindingIndex : FindFirstBindingIndexByFilter(action, deviceFilter);
        if (index < 0)
            return;

        _prevBindingPath = action.bindings[index].effectivePath;
        _rebindStartFrame = Time.frameCount;
        SuspendEventSystemNavigation();
        SetRebindingState(true);
        StartWaitingOverlay();

        DisableOppositeDevicesFor(deviceFilter);

        _currentActionPath = actionPath;
        _currentFilter = deviceFilter;
        _currentLinkedPaths = linkedActionPaths;

        _rebindOp = action.PerformInteractiveRebinding(index);

        ApplyPositiveFilter(_rebindOp, deviceFilter);

        _rebindOp.WithControlsExcluding("<Pointer>/position")
                 .WithControlsExcluding("<Pointer>/delta")
                 .WithControlsExcluding("<Mouse>/position")
                 .WithControlsExcluding("<Mouse>/delta");

        if (deviceFilter == DeviceFilter.Keyboard)
        {
            _rebindOp.WithCancelingThrough("<Keyboard>/escape");
        }

        _rebindOp.OnComplete(op =>
        {
            // 파괴/중단 중이면 즉시 정리하고 리턴
            if (this == null || _isShuttingDown)
            {
                try { op.Dispose(); } catch { }
                _rebindOp = null;
                RestoreTempDisabledDevices();
                RestoreEventSystemNavigation(immediate: true);
                SetRebindingState(false);
                return;
            }

            var selected = op.selectedControl;
            try { op.Dispose(); } catch { }
            _rebindOp = null;

            RestoreTempDisabledDevices();

            if (selected != null)
            {
                TryApplyLinkedOverrides(
                    selectedPath: selected.path,
                    sourceBindingWasComposite: action.bindings[index].isComposite
                );

                if (enforceUniquePerFilter && !action.bindings[index].isComposite)
                {
                    TrySwapInsideSameMap(
                        ownerAction: action,
                        ownerBindingIndex: index,
                        selectedPath: selected.path,
                        previousPathOfOwner: _prevBindingPath,
                        filter: _currentFilter,
                        linkedPathsToExclude: _currentLinkedPaths,
                        excludeLinked: excludeLinkedFromUniqueness
                    );
                }
            }

            if (this != null && !_isShuttingDown)
            {
                if (autoRefreshAll) RefreshAllUnder(autoRefreshRoot);
                NotifyBindingChanged(_currentActionPath);
            }

            _currentActionPath = null;
            _currentFilter = DeviceFilter.Unknown;
            _currentLinkedPaths = null;

            _suppressRebindUntilFrame = Time.frameCount + 1;
            SetRebindingState(false);
            StopWaitingOverlay(hide: true);
            RestoreEventSystemNavigation(immediate: false);
        })
        .OnCancel(op =>
        {
            // 파괴/중단 중이면 즉시 정리
            if (this == null || _isShuttingDown)
            {
                try { op.Dispose(); } catch { }
                _rebindOp = null;
                RestoreTempDisabledDevices();
                RestoreEventSystemNavigation(immediate: true);
                SetRebindingState(false);
                return;
            }

            try { op.Dispose(); } catch { }
            _rebindOp = null;

            RestoreTempDisabledDevices();

            if (this != null && !_isShuttingDown)
            {
                if (autoRefreshAll) RefreshAllUnder(autoRefreshRoot);
                NotifyBindingChanged(_currentActionPath);
            }

            _currentActionPath = null;
            _currentFilter = DeviceFilter.Unknown;
            _currentLinkedPaths = null;

            _suppressRebindUntilFrame = Time.frameCount + 1;
            SetRebindingState(false);
            StopWaitingOverlay(hide: true);
            RestoreEventSystemNavigation(immediate: false);
        })
        .Start();
    }

    private void TryApplyLinkedOverrides(string selectedPath, bool sourceBindingWasComposite)
    {
        if (_currentLinkedPaths == null || _currentLinkedPaths.Count == 0) return;
        if (sourceBindingWasComposite) return;

        foreach (var linkedPath in _currentLinkedPaths)
        {
            if (string.IsNullOrEmpty(linkedPath)) continue;

            var linkedAction = actions.FindAction(linkedPath, throwIfNotFound: false);
            if (linkedAction == null) continue;

            int linkedIndex = FindFirstBindingIndexByFilter(linkedAction, _currentFilter);
            if (linkedIndex < 0) continue;

            try
            {
                linkedAction.ApplyBindingOverride(linkedIndex, selectedPath);
                NotifyBindingChanged(linkedPath);
            }
            catch { }
        }
    }

    private void TrySwapInsideSameMap(
        InputAction ownerAction,
        int ownerBindingIndex,
        string selectedPath,
        string previousPathOfOwner,
        DeviceFilter filter,
        IReadOnlyList<string> linkedPathsToExclude,
        bool excludeLinked
    )
    {
        if (ownerAction == null || ownerAction.actionMap == null) return;
        if (string.IsNullOrEmpty(selectedPath)) return;
        if (string.IsNullOrEmpty(previousPathOfOwner)) return;

        var map = ownerAction.actionMap;
        var selCanon = CanonicalizePath(selectedPath);

        foreach (var other in map.actions)
        {
            if (other == ownerAction) continue;

            if (excludeLinked && linkedPathsToExclude != null)
            {
                var otherPathKey = $"{map.name}/{other.name}";
                for (int i = 0; i < linkedPathsToExclude.Count; i++)
                {
                    if (string.Equals(linkedPathsToExclude[i], otherPathKey, StringComparison.OrdinalIgnoreCase))
                        goto CONTINUE_LOOP;
                }
            }

            int otherIdx = FindFirstBindingIndexByFilter(other, filter);
            if (otherIdx < 0) goto CONTINUE_LOOP;

            var otherBinding = other.bindings[otherIdx];
            if (otherBinding.isComposite) goto CONTINUE_LOOP;

            var otherEffectivePath = otherBinding.effectivePath;
            if (string.IsNullOrEmpty(otherEffectivePath)) goto CONTINUE_LOOP;

            var otherCanon = CanonicalizePath(otherEffectivePath);
            bool isMatch = string.Equals(otherCanon, selCanon, StringComparison.OrdinalIgnoreCase);

            if (isMatch)
            {
                try
                {
                    other.ApplyBindingOverride(otherIdx, previousPathOfOwner);
                    NotifyBindingChanged($"{map.name}/{other.name}");

                    IReadOnlyList<string> otherLinked =
                        LinkedResolver != null ? LinkedResolver($"{map.name}/{other.name}") : null;

                    ApplyLinkedOverridesForSet(
                        linkedSet: otherLinked,
                        newPath: previousPathOfOwner,
                        filter: filter,
                        ownerFullPath: $"{map.name}/{other.name}"
                    );
                }
                catch { }
                return;
            }

        CONTINUE_LOOP:
            continue;
        }
    }

    private void SafeAbortRebind(string reason)
    {
        _isShuttingDown = true;
        SetRebindingState(false);

        // 진행 중인 리바인드 안전 취소/Dispose
        if (_rebindOp != null)
        {
            try { _rebindOp.Cancel(); } catch { }
            try { _rebindOp.Dispose(); } catch { }
            _rebindOp = null;
        }

        RestoreTempDisabledDevices();
        RestoreEventSystemNavigation(immediate: true);

        // 파괴/비활성 상태면 MonoBehaviour API 호출 금지
        if (this != null && isActiveAndEnabled && gameObject.activeInHierarchy)
            StopWaitingOverlay(hide: true);
    }

    public void CancelRebind()
    {
        if (_rebindOp == null) return;
        _rebindOp.Cancel(); // OnCancel 쪽에서 나머지 정리
    }

    // ====== Waiting Overlay ======
    private void StartWaitingOverlay()
    {
        if (waitingOverlay == null) return;
        if (this == null || !isActiveAndEnabled || !gameObject.activeInHierarchy) return;

        waitingOverlay.gameObject.SetActive(true);
        waitingOverlay.blocksRaycasts = true;
        waitingOverlay.interactable = false;

        if (_waitingPulseCo != null)
        {
            StopCoroutine(_waitingPulseCo);
            _waitingPulseCo = null;
        }

        _waitingPulseCo = StartCoroutine(PulseCanvasGroup(waitingOverlay, waitingPulseMin, waitingPulseMax, waitingPulseSpeed));
    }

    private void StopWaitingOverlay(bool hide = true)
    {
        // 파괴/비활성 상태면 아무 것도 하지 않음
        if (this == null || _isShuttingDown) return;

        if (_waitingPulseCo != null)
        {
            try { StopCoroutine(_waitingPulseCo); } catch { }
            _waitingPulseCo = null;
        }

        if (waitingOverlay == null) return;

        waitingOverlay.alpha = hide ? 0f : 1f;
        waitingOverlay.blocksRaycasts = false;
        waitingOverlay.interactable = false;
        if (waitingOverlay.gameObject != null)
            waitingOverlay.gameObject.SetActive(!hide);
    }

    private IEnumerator PulseCanvasGroup(CanvasGroup cg, float min, float max, float speed)
    {
        while (_rebindingInProgress && !_isShuttingDown && this != null && cg != null)
        {
            float t = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
            if (cg != null) cg.alpha = Mathf.Lerp(min, max, t);
            yield return null;
        }
    }

    // ====== EventSystem Navigation ======
    private void SuspendEventSystemNavigation()
    {
        if (_restoreNavigationCo != null)
        {
            try { StopCoroutine(_restoreNavigationCo); } catch { }
            _restoreNavigationCo = null;
        }

        var es = EventSystem.current;
        if (es == null) return;

        _selectedBeforeRebind = es.currentSelectedGameObject;
        if (!_navigationSuspended)
        {
            _prevSendNavigationEvents = es.sendNavigationEvents;
            _navigationSuspended = true;
        }
        es.sendNavigationEvents = false;
    }

    private void RestoreEventSystemNavigation(bool immediate)
    {
        if (!_navigationSuspended) return;

        if (immediate || this == null || _isShuttingDown || !isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            if (_restoreNavigationCo != null)
            {
                try { StopCoroutine(_restoreNavigationCo); } catch { }
                _restoreNavigationCo = null;
            }
            ApplyEventSystemNavigationRestore();
            return;
        }

        if (_restoreNavigationCo != null)
        {
            try { StopCoroutine(_restoreNavigationCo); } catch { }
        }
        _restoreNavigationCo = StartCoroutine(RestoreEventSystemNavigationNextFrame());
    }

    private IEnumerator RestoreEventSystemNavigationNextFrame()
    {
        yield return null;
        _restoreNavigationCo = null;
        ApplyEventSystemNavigationRestore();
    }

    private void ApplyEventSystemNavigationRestore()
    {
        if (!_navigationSuspended) return;
        _navigationSuspended = false;

        var es = EventSystem.current;
        if (es != null)
        {
            es.sendNavigationEvents = _prevSendNavigationEvents;
            if (es.currentSelectedGameObject == null &&
                _selectedBeforeRebind != null &&
                _selectedBeforeRebind.activeInHierarchy)
            {
                es.SetSelectedGameObject(_selectedBeforeRebind);
            }
        }
        _selectedBeforeRebind = null;
    }

    // ====== Filters / Devices ======
    private void ApplyPositiveFilter(RebindingOperation op, DeviceFilter filter)
    {
        switch (filter)
        {
            case DeviceFilter.Keyboard:
                op.WithControlsHavingToMatchPath("<Keyboard>/*")
                  .WithControlsHavingToMatchPath("<Mouse>/*");
                break;
            case DeviceFilter.Gamepad:
                op.WithControlsHavingToMatchPath("<Gamepad>/*");
                break;
        }
    }

    private void DisableOppositeDevicesFor(DeviceFilter filter)
    {
        RestoreTempDisabledDevices();

        switch (filter)
        {
            case DeviceFilter.Keyboard:
                foreach (var pad in Gamepad.all)
                {
                    if (pad != null && pad.enabled)
                    {
                        InputSystem.DisableDevice(pad);
                        _tempDisabledDevices.Add(pad);
                    }
                }
                break;

            case DeviceFilter.Gamepad:
                // 키보드 입력으로 대기를 취소할 수 있도록 Keyboard.current는 비활성화하지 않는다.
                if (Mouse.current != null && Mouse.current.enabled)
                {
                    InputSystem.DisableDevice(Mouse.current);
                    _tempDisabledDevices.Add(Mouse.current);
                }
                break;
        }
    }

    private void RestoreTempDisabledDevices()
    {
        for (int i = 0; i < _tempDisabledDevices.Count; i++)
        {
            var dev = _tempDisabledDevices[i];
            if (dev != null && !dev.enabled)
                InputSystem.EnableDevice(dev);
        }
        _tempDisabledDevices.Clear();
    }

    // ====== Binding index helpers ======
    private int FindFirstBindingIndexByFilter(InputAction action, DeviceFilter filter)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            var b = action.bindings[i];
            if (b.isPartOfComposite) continue;
            if (IsMatchGroupForFilter(b.groups, filter))
                return i;
        }
        return -1;
    }

    private static bool IsMatchGroupForFilter(string groups, DeviceFilter filter)
    {
        if (string.IsNullOrEmpty(groups)) return false;

        var tokens = groups.Split(new[] { ';', ',', '|' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in tokens)
        {
            var g = raw.Replace(" ", "").Replace("&", "").ToLowerInvariant();
            switch (filter)
            {
                case DeviceFilter.Keyboard:
                    if (g.Contains("keyboard")) return true;
                    break;
                case DeviceFilter.Gamepad:
                    if (g.Contains("gamepad")) return true;
                    break;
            }
        }
        return false;
    }

    // ====== Path canonicalization ======
    private static string CanonicalizePath(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;

        if (path.StartsWith("<", StringComparison.Ordinal))
        {
            path = Regex.Replace(path,
                @"^<(?:(?:XInputController(?:Windows|Linux|OSX)?)|(?:DualShock.*)|(?:DualSense.*)|(?:SwitchPro.*)|(?:.*Gamepad.*))>/",
                "<Gamepad>/",
                RegexOptions.IgnoreCase);
            return path;
        }

        if (path.StartsWith("/Keyboard/", StringComparison.OrdinalIgnoreCase))
            return "<Keyboard>/" + path.Substring("/Keyboard/".Length);
        if (path.StartsWith("/Mouse/", StringComparison.OrdinalIgnoreCase))
            return "<Mouse>/" + path.Substring("/Mouse/".Length);
        if (path.StartsWith("/Pen/", StringComparison.OrdinalIgnoreCase))
            return "<Pen>/" + path.Substring("/Pen/".Length);

        var m = Regex.Match(path, @"^/([^/]+)/(.+)$");
        if (m.Success)
        {
            var dev = m.Groups[1].Value;
            var rest = m.Groups[2].Value;

            if (dev.Equals("Gamepad", StringComparison.OrdinalIgnoreCase))
                return "<Gamepad>/" + rest;

            if (dev.IndexOf("gamepad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                Regex.IsMatch(dev, @"^(XInputController(?:Windows|Linux|OSX)?)$", RegexOptions.IgnoreCase) ||
                Regex.IsMatch(dev, @"^(DualShock.*|DualSense.*|SwitchPro.*)$", RegexOptions.IgnoreCase))
            {
                return "<Gamepad>/" + rest;
            }
        }
        return path;
    }

    private void ApplyLinkedOverridesForSet(
        IReadOnlyList<string> linkedSet,
        string newPath,
        DeviceFilter filter,
        string ownerFullPath // "Map/Action" (자기 자신 걸러내기용)
    )
    {
        if (linkedSet == null || linkedSet.Count == 0 || string.IsNullOrEmpty(newPath))
            return;

        for (int i = 0; i < linkedSet.Count; i++)
        {
            var link = linkedSet[i];
            if (string.IsNullOrEmpty(link))
                continue;

            // 자기 자신은 스킵 (안전)
            if (!string.IsNullOrEmpty(ownerFullPath) &&
                string.Equals(ownerFullPath, link, StringComparison.OrdinalIgnoreCase))
                continue;

            var act = actions?.FindAction(link, throwIfNotFound: false);
            if (act == null)
                continue;

            int idx = FindFirstBindingIndexByFilter(act, filter);
            if (idx < 0)
                continue;

            if (act.bindings[idx].isComposite)
                continue;

            try
            {
                act.ApplyBindingOverride(idx, newPath);
                NotifyBindingChanged(link);
            }
            catch { }
        }
    }

    private void BuildLinkMap()
    {
        _linkMap = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in _linkedTable)
        {
            if (string.IsNullOrWhiteSpace(row.ownerFullPath))
                continue;

            var key = NormalizeFullActionPath(row.ownerFullPath); // "Map/Action"로 정규화
            if (!_linkMap.TryGetValue(key, out var list))
            {
                list = new List<string>();
                _linkMap[key] = list;
            }

            if (row.linkedFullPaths != null)
            {
                foreach (var l in row.linkedFullPaths)
                {
                    var norm = NormalizeFullActionPath(l);
                    if (!string.IsNullOrWhiteSpace(norm))
                        list.Add(norm);
                }
            }
        }
    }

    private string NormalizeFullActionPath(string full)
    {
        if (string.IsNullOrWhiteSpace(full)) return null;
        full = full.Trim();
        return full;
    }

    private IReadOnlyList<string> ResolveLinksFromMap(string ownerFullPath)
    {
        if (string.IsNullOrWhiteSpace(ownerFullPath)) return null;
        var key = NormalizeFullActionPath(ownerFullPath);
        if (key == null) return null;

        return _linkMap != null && _linkMap.TryGetValue(key, out var list)
            ? list
            : null;
    }

    public void RefreshAllUnder(Transform root = null)
    {
        var t = root != null ? root : transform;
        var buttons = t.GetComponentsInChildren<BindingButton>(true);
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].RefreshLabel();
    }
    public void ResetAllBindings(bool refreshUI = true)
    {
        // 리바인드 중이었다면 안전하게 중단
        SafeAbortRebind("ResetAllBindings");

        if (actions == null) return;

        // 모든 액션맵의 오버라이드 제거 → 에셋에 정의된 기본 바인딩으로 복귀
        foreach (var map in actions.actionMaps)
            map.RemoveAllBindingOverrides();

        // UI 갱신
        if (refreshUI)
            RefreshAllUnder(autoRefreshRoot);

        // 변경 알림(각 액션 풀경로로 이벤트 발행)
        if (OnBindingChanged != null || OnAnyBindingChanged != null)
        {
            foreach (var map in actions.actionMaps)
                foreach (var act in map.actions)
                    NotifyBindingChanged($"{map.name}/{act.name}");
        }
    }

    private void SetRebindingState(bool isActive)
    {
        bool changed = _rebindingInProgress != isActive;
        _rebindingInProgress = isActive;
        if (changed || !isActive)
        {
            OnAnyRebindStateChanged?.Invoke(this, isActive);
        }
    }

    private void NotifyBindingChanged(string changedActionPath)
    {
        OnBindingChanged?.Invoke(changedActionPath);
        OnAnyBindingChanged?.Invoke(this, changedActionPath);
    }
    public void ResetAllBindingsAndClearSaved(Func<Option> loadOption, Action<Option> saveOption, bool refreshUI = true)
    {
        ResetAllBindings(refreshUI);

        if (loadOption != null && saveOption != null)
        {
            var opt = loadOption() ?? new Option();
            opt.bindingsJson = null; // 저장된 리바인드 JSON 제거
            saveOption(opt);
        }
    }
}
