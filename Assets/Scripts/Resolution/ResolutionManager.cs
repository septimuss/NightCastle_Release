using System;
using UnityEngine;

[DefaultExecutionOrder(-100)] // 다른 스크립트(Start)보다 먼저 적용되도록
public class ResolutionManager : MonoBehaviour
{
    public static ResolutionManager Instance { get; private set; }

    public static event Action Applied; // 해상도/모드 적용 완료 알림

    private const string KeyWidth = "OPT_RES_W";
    private const string KeyHeight = "OPT_RES_H";
    private const string KeyFullscreen = "OPT_FULLSCREEN"; // 0 = Windowed, 1 = Fullscreen

    [Serializable]
    public struct Preset
    {
        public int width;
        public int height;
        public string label;
    }

    [Header("Resolution Presets (Dropdown will show ONLY these)")]
    [SerializeField]
    private Preset[] presets = new Preset[]
    {
        new Preset { width = 1280, height = 720,  label = "1280 x 720"  },
        new Preset { width = 1600, height = 900,  label = "1600 x 900"  },
        new Preset { width = 1920, height = 1080, label = "1920 x 1080" },
    };

    public Preset[] Presets => presets;

    public int LastAppliedWidth { get; private set; }
    public int LastAppliedHeight { get; private set; }
    public bool LastAppliedFullscreen { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadAndApply();
    }

    public void LoadAndApply()
    {
        int defaultW = 1920;
        int defaultH = 1080;

        int w = PlayerPrefs.GetInt(KeyWidth, defaultW);
        int h = PlayerPrefs.GetInt(KeyHeight, defaultH);
        bool fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1; // 기본: 전체화면(보더리스)

        Apply(w, h, fullscreen, save: false);
    }

    public void ApplyPreset(int presetIndex)
    {
        if (presets == null || presets.Length == 0)
            return;

        presetIndex = Mathf.Clamp(presetIndex, 0, presets.Length - 1);
        var p = presets[presetIndex];

        Apply(p.width, p.height, LastAppliedFullscreen, save: true);
    }

    public void ApplyFullscreen(bool fullscreen)
    {
        // 현재 저장된 해상도를 유지하면서 모드만 변경
        int w = PlayerPrefs.GetInt(KeyWidth, LastAppliedWidth != 0 ? LastAppliedWidth : 1920);
        int h = PlayerPrefs.GetInt(KeyHeight, LastAppliedHeight != 0 ? LastAppliedHeight : 1080);

        Apply(w, h, fullscreen, save: true);
    }

    public void Apply(int width, int height, bool fullscreen, bool save)
    {
        // fullscreen은 "FullScreenWindow(보더리스)"로 처리 (유저 요구사항: 전체화면 or 윈도우)
        FullScreenMode mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        LastAppliedWidth = width;
        LastAppliedHeight = height;
        LastAppliedFullscreen = fullscreen;

        // 즉시 적용
        Screen.SetResolution(width, height, mode);

        if (save)
        {
            PlayerPrefs.SetInt(KeyWidth, width);
            PlayerPrefs.SetInt(KeyHeight, height);
            PlayerPrefs.SetInt(KeyFullscreen, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        Applied?.Invoke();
    }

    public int FindPresetIndex(int width, int height)
    {
        if (presets == null || presets.Length == 0)
            return 0;

        // 정확히 일치하는 프리셋 찾기
        for (int i = 0; i < presets.Length; i++)
        {
            if (presets[i].width == width && presets[i].height == height)
                return i;
        }

        // 없으면 가장 가까운 프리셋 선택 (면적 기준)
        int best = 0;
        long bestDiff = long.MaxValue;
        long targetArea = (long)width * height;

        for (int i = 0; i < presets.Length; i++)
        {
            long area = (long)presets[i].width * presets[i].height;
            long diff = Math.Abs(area - targetArea);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = i;
            }
        }

        return best;
    }
}
