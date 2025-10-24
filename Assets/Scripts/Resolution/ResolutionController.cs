using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResolutionController : MonoBehaviour
{
    public TMP_Dropdown Dropdown;
    private List<ResolutionData> _options = new();

    private void Start()
    {
        // 해상도를 가져옵니다.
        Resolution[] resolutions = Screen.resolutions;
        foreach (Resolution resolution in resolutions)
        {
            if (ResolutionUtility.CheckMinimumResolution(resolution.width))
                _options.Add(new ResolutionData(resolution.width, resolution.height, resolution.refreshRateRatio));
        }

        // 유니티가 초기에 드롭다운에 제공하는 List 값을 제거합니다.
        Dropdown.ClearOptions();

        // 드롭다운에 해상도를 추가합니다.
        Dropdown.AddOptions(_options.ConvertAll(option => option.ToString()));

        // 드롭다운을 선택하면 해상도를 변경합니다.
        Dropdown.onValueChanged.AddListener(ChangeResolution);
    }

    private void ChangeResolution(int index)
    {
        // FullScreenMode.ExclusiveFullScreen은 해상도에 맞춰 모니터의 해상도를 강제로 변경합니다. (Windows Only)
        ResolutionData resolutionData = _options[index];
        Screen.SetResolution(resolutionData.Width, resolutionData.Height, FullScreenMode.ExclusiveFullScreen,
            resolutionData.RefreshRateRatio);
    }
}