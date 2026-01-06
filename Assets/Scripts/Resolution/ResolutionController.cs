using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResolutionController : MonoBehaviour
{
    [Header("Dropdowns (TMP)")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown screenModeDropdown; // 0: Windowed, 1: Fullscreen

    private bool _initializing;

    private void Start()
    {
        if (ResolutionManager.Instance == null)
        {
            Debug.LogError("[ResolutionController] ResolutionManager가 씬에 없습니다. (ResolutionManager 오브젝트를 추가하세요)");
            return;
        }

        _initializing = true;

        SetupResolutionDropdown();
        SetupScreenModeDropdown();
        SyncDropdownValuesFromCurrent();

        // 리스너 등록(초기 값 세팅 이후)
        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        screenModeDropdown.onValueChanged.AddListener(OnScreenModeChanged);

        _initializing = false;
    }

    private void SetupResolutionDropdown()
    {
        var mgr = ResolutionManager.Instance;

        var options = new List<TMP_Dropdown.OptionData>(mgr.Presets.Length);
        for (int i = 0; i < mgr.Presets.Length; i++)
        {
            string label = string.IsNullOrWhiteSpace(mgr.Presets[i].label)
                ? $"{mgr.Presets[i].width} x {mgr.Presets[i].height}"
                : mgr.Presets[i].label;

            options.Add(new TMP_Dropdown.OptionData(label));
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    private void SetupScreenModeDropdown()
    {
        screenModeDropdown.ClearOptions();
        screenModeDropdown.AddOptions(new List<string>
        {
            "Windowed",
            "Fullscreen"
        });
    }

    private void SyncDropdownValuesFromCurrent()
    {
        var mgr = ResolutionManager.Instance;

        int presetIndex = mgr.FindPresetIndex(mgr.LastAppliedWidth, mgr.LastAppliedHeight);
        resolutionDropdown.value = presetIndex;
        resolutionDropdown.RefreshShownValue();

        screenModeDropdown.value = mgr.LastAppliedFullscreen ? 1 : 0;
        screenModeDropdown.RefreshShownValue();
    }

    private void OnResolutionChanged(int index)
    {
        if (_initializing) return;
        ResolutionManager.Instance.ApplyPreset(index);
    }

    private void OnScreenModeChanged(int index)
    {
        if (_initializing) return;

        bool fullscreen = (index == 1);
        ResolutionManager.Instance.ApplyFullscreen(fullscreen);
    }
}
