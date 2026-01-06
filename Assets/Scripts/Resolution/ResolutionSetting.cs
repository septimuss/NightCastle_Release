using System.Collections;
using UnityEngine;

public class ResolutionSetting : MonoBehaviour
{
    [Header("Base (Game) Resolution")]
    [SerializeField] private int baseWidth = 1920;
    [SerializeField] private int baseHeight = 1080;

    [Header("Camera (optional)")]
    [SerializeField] private Camera targetCamera;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void OnEnable()
    {
        ResolutionManager.Applied += HandleApplied;
    }

    private void OnDisable()
    {
        ResolutionManager.Applied -= HandleApplied;
    }

    private void Start()
    {
        // 씬 진입 시도 한 번 갱신
        StartCoroutine(UpdateLetterboxNextFrames());
    }

    private void HandleApplied()
    {
        // 해상도/모드 변경 직후는 Screen.width/height 반영이 늦을 수 있어 2프레임 대기
        StartCoroutine(UpdateLetterboxNextFrames());
    }

    private IEnumerator UpdateLetterboxNextFrames()
    {
        yield return null;
        yield return null;
        UpdateLetterbox();
    }

    public void UpdateLetterbox()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null)
            return;

        int deviceWidth = Screen.width;
        int deviceHeight = Screen.height;

        float targetAspect = (float)baseWidth / baseHeight;
        float currentAspect = (float)deviceWidth / deviceHeight;

        if (Mathf.Approximately(currentAspect, targetAspect))
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            return;
        }

        // 현재 화면이 더 "홀쭉"하면 위아래 레터박스
        if (currentAspect < targetAspect)
        {
            float newHeight = currentAspect / targetAspect;
            cam.rect = new Rect(0f, (1f - newHeight) / 2f, 1f, newHeight);
        }
        // 현재 화면이 더 "넓"으면 좌우 레터박스
        else
        {
            float newWidth = targetAspect / currentAspect;
            cam.rect = new Rect((1f - newWidth) / 2f, 0f, newWidth, 1f);
        }
    }
}
