using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using TMPro;

// RebindUI.DeviceFilter를 별칭으로 사용
using DF = RebindUI.DeviceFilter;

public class BindingButton : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RebindUI rebindUI;       // Rebind 수행 주체 (RebindUI 컴포넌트)
    [SerializeField] private string actionPath;        // e.g. "Player/Jump"

    [Header("Device Filter (per button)")]
    [SerializeField] private DF deviceFilter = DF.Keyboard;
    [Header("Linked Actions (optional)")]
    [Tooltip("같은 키로 함께 묶여야 하는 추가 액션 경로들 (예: 'MapUI/CloseMap')")]
    [SerializeField] private string[] linkedActionPaths;  // 추가
    [Header("Binding Index Override")]
    [Tooltip("특정 바인딩 인덱스를 고정하고 싶으면 0 이상. -1이면 deviceFilter에 맞는 첫 바인딩 자동 선택")]
    [SerializeField] private int bindingIndex = -1;

    [Header("UI")]
    [SerializeField] private Button clickButton;
    [SerializeField] private TextMeshProUGUI tmpText;  // TMP 텍스트 (선택)
    [SerializeField] private string emptyPlaceholder = "Unbound";

    private void Reset()
    {
        clickButton = GetComponent<Button>();
    }

    private void Awake()
    {
        if (clickButton == null) clickButton = GetComponent<Button>();
        if (clickButton != null)
        {
            clickButton.onClick.RemoveListener(OnClick);
            clickButton.onClick.AddListener(OnClick);
        }
    }

    private void OnEnable()
    {
        if (rebindUI != null)
            rebindUI.OnBindingChanged += HandleBindingChanged;

        RefreshLabel();
    }

    private void OnDisable()
    {
        if (rebindUI != null)
            rebindUI.OnBindingChanged -= HandleBindingChanged;
    }

    private void HandleBindingChanged(string changedActionPath)
    {
        // 이 버튼이 표시하는 액션이면 라벨 갱신
        if (!string.IsNullOrEmpty(changedActionPath) && changedActionPath == actionPath)
            RefreshLabel();
    }

    /// <summary>인스펙터/UGUI 버튼에서 클릭 시 호출</summary>
    public void OnClick()
    {
        if (rebindUI == null)
        {
            Debug.LogWarning("[BindingButton] RebindUI reference is missing.");
            return;
        }
        if (string.IsNullOrEmpty(actionPath))
        {
            Debug.LogWarning("[BindingButton] actionPath is empty.");
            return;
        }

        int index = (bindingIndex >= 0) ? bindingIndex : FindBindingIndexByFilter(deviceFilter);
        if (index < 0)
        {
            Debug.LogWarning($"[BindingButton] No binding found for {deviceFilter} in '{actionPath}'.");
            return;
        }

        rebindUI.StartRebind(actionPath, deviceFilter, index, linkedActionPaths);
    }

    /// <summary>호환용 엔트리 (예전 프리팹에서 이 메서드에 연결되어 있었을 경우)</summary>
    public void OnClickStartRebind() => OnClick();

    /// <summary>현재 바인딩 라벨 갱신(필터에 맞는 바인딩만 표시)</summary>
    public void RefreshLabel()
    {
        string label = BuildBindingLabel();
        SetLabelText(string.IsNullOrEmpty(label) ? emptyPlaceholder : label);
    }

    // ===== Helpers =====

    private void SetLabelText(string text)
    {
        if (tmpText != null) { tmpText.text = text; return; }
    }

    private string BuildBindingLabel()
    {
        var actions = rebindUI != null ? rebindUI.actions : null;
        if (actions == null) return emptyPlaceholder;

        var action = actions.FindAction(actionPath, throwIfNotFound: false);
        if (action == null) return emptyPlaceholder;

        int idx = (bindingIndex >= 0) ? bindingIndex : FindBindingIndexByFilter(deviceFilter);
        if (idx < 0 || idx >= action.bindings.Count) return emptyPlaceholder;

        var b = action.bindings[idx];
        if (b.isComposite)
        {
            // 컴포지트의 파트 키들을 합쳐서 표시
            var sb = new StringBuilder();
            for (int i = idx + 1; i < action.bindings.Count; i++)
            {
                var part = action.bindings[i];
                if (part.isComposite) break;            // 다음 컴포지트 시작
                if (!part.isPartOfComposite) break;     // 파트가 아니면 종료

                var human = ToHumanReadable(part.effectivePath);
                if (!string.IsNullOrEmpty(human))
                {
                    if (sb.Length > 0) sb.Append(" + ");
                    sb.Append(human);
                }
            }
            return sb.Length > 0 ? sb.ToString() : emptyPlaceholder;
        }
        else
        {
            return ToHumanReadable(b.effectivePath);
        }
    }

    private static string ToHumanReadable(string controlPath)
    {
        if (string.IsNullOrEmpty(controlPath)) return null;
        return InputControlPath.ToHumanReadableString(
            controlPath,
            InputControlPath.HumanReadableStringOptions.OmitDevice |
            InputControlPath.HumanReadableStringOptions.UseShortNames
        );
    }

    /// <summary>필터(Keyboard/Gamepad)에 맞는 첫 바인딩 인덱스 탐색</summary>
    private int FindBindingIndexByFilter(DF filter)
    {
        var actions = rebindUI != null ? rebindUI.actions : null;
        if (actions == null) return -1;

        var action = actions.FindAction(actionPath, throwIfNotFound: false);
        if (action == null) return -1;

        for (int i = 0; i < action.bindings.Count; i++)
        {
            var b = action.bindings[i];
            if (b.isPartOfComposite) continue;
            if (IsMatchGroupForFilter(b.groups, filter))
                return i;
        }
        return -1;
    }

    private static bool IsMatchGroupForFilter(string groups, DF filter)
    {
        if (string.IsNullOrEmpty(groups)) return false;

        var tokens = groups.Split(new[] { ';', ',', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in tokens)
        {
            var g = raw.Replace(" ", "").Replace("&", "").ToLowerInvariant();
            switch (filter)
            {
                case DF.Keyboard:
                    if (g.Contains("keyboard")) return true;
                    break;
                case DF.Gamepad:
                    if (g.Contains("gamepad")) return true;
                    break;
            }
        }
        return false;
    }
}
