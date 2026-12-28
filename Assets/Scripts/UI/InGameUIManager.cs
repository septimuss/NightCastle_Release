using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 레터박스 게임오브잭트를 끄면 안됨. setactive로 껐다켰다하는게 아니라 사이즈를 조정하는 것.
public class InGameUIManager : MonoBehaviour
{
    #region Singleton
    private static InGameUIManager instance;

    public static bool HasInstance => instance != null;

    public static InGameUIManager Instance
    {
        get
        {
            if (instance == null)
            {
                InGameUIManager ingameUIManager = FindFirstObjectByType<InGameUIManager>();
                if (ingameUIManager != null)
                {
                    instance = ingameUIManager;
                }
                else
                {
                    instance = Create();
                }
            }
            return instance;
        }
    }

    #endregion

    private static InGameUIManager Create()
    {
        return Instantiate(Resources.Load<InGameUIManager>("Prefabs/UI/InGameUI"));
    }

    private bool mIsEnable;

    public bool IsEnable
    {
        get
        {
            return mIsEnable;
        }
    }

    [Header("위쪽 레터박스 트렌스폼")]
    [SerializeField] private RectTransform mTopBoxTransform;
    [Header("아래쪽 레터박스 트랜스폼")]
    [SerializeField] private RectTransform mBottomBoxTransform;

    [Header("레터박스 활성화 시 설정할 높이(Scale With Screen Size 800*600 기준)")]
    [SerializeField] [Range(0f, 500f)] private float mBoxHeight = 200f; //활성화 시 사용할 박스의 높이

    [Header("레터박스를 토글할 때 활성화/비활성화 할 UI요소들")]
    [SerializeField] private CanvasGroup[] mToggleObjects;

    [Header("튜토리얼 텍스트")]
    [SerializeField] public TutorialTextManager tutorialTextManager;
    [SerializeField] public CanvasGroup tutorialCanvas;
    [SerializeField] public TextMeshProUGUI tutorialText;

    [Header("튜토리얼 오버레이")]
    [SerializeField] private TutorialOverlayUI tutorialOverlayUI;

    [Header("튜토리얼 영상")]
    [SerializeField] private TutorialVideoUI tutorialVideoUI;

    public TutorialOverlayUI TutorialOverlayUI => tutorialOverlayUI;
    public TutorialVideoUI TutorialVideoUI => tutorialVideoUI;
    public bool IsTutorialVideoActive => tutorialVideoUI != null && tutorialVideoUI.IsActive;

    [Header("보스 HP게이지")]
    [SerializeField] public BossHpBar bossUI;

    [Header("웨이브 타이머")]
    [SerializeField] public WaveTimerNeedleUI waveUI;

    [Header("Item 획득창")]
    [SerializeField] public ItemDisplay ItemUI;

    [Header("날자 변경창")]
    [SerializeField] public DayDisplayManager dayDisplay;

    [Header("Status Icons")]
    [SerializeField] private Image reviveIcon; // 부활 아이콘
    [SerializeField] private Image regeneIcon; // 회복 아이콘
    [SerializeField] private Image exileIcon; // 엑자일 아이콘

    private Vector2 mEnableBoxSize; //활성화 시 사용할 박스의 크기
    private Coroutine mToggleCoroutine; //토글에 사용할 코루틴

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
        //초기 사이즈는 0으로 설정
        mBottomBoxTransform.sizeDelta = mTopBoxTransform.sizeDelta = Vector2.zero;

        //박스 높이 저장
        mEnableBoxSize = new Vector2(0f, mBoxHeight);
    }

    public void UISetActive (bool _enable)
    {
        foreach (CanvasGroup canvasGroup in mToggleObjects) { canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, _enable ? 1f : 0f, 1f); }
    }

    /// <summary>
    /// 레터박스와 UI요소를 토글한다.
    /// </summary>
    /// <param name="isEnable">레터박스를 활성화 할것인가?</param>
    /// <param name="toggle"> 인게임 UI 표시 여부. true = 표시 / false = 비표시 </param>
    /// <param name="delayTime">레터박스 토글을 시작할 딜레이 시간</param>
    /// <param name="duration">레터박스 토글에 걸리는 소요시간</param>
    public void ToggleBox(bool isEnable, bool toggle, float delayTime = 0f, float duration = 1.0f)
    {
        if (mToggleCoroutine != null) { StopCoroutine(mToggleCoroutine); }
        mToggleCoroutine = StartCoroutine(ToggleLetteringBox(isEnable, toggle, delayTime, duration));
    }

    /// <summary>
    /// 레터박스와 UI요소를 토글한다.
    /// </summary>
    private IEnumerator ToggleLetteringBox(bool isEnable, bool toggle, float delayTime, float duration)
    {
        //딜레이가 있다면 대기
        if (delayTime > 0f) { yield return new WaitForSeconds(delayTime); }

        //캔버스 그룹 토글
        UISetActive(toggle);

        float process = 0f; //프로세스 생성
        Vector2 currentSize = mTopBoxTransform.sizeDelta; //현재 사이즈 가져오기

        if (isEnable) { mIsEnable = true; } //활성화 상태 등록

        while (process < 1.0f)
        {
            //duration을 적용하여 process 증가
            process += Time.unscaledDeltaTime / duration;

            //레터박스 크기 설정
            mTopBoxTransform.sizeDelta = mBottomBoxTransform.sizeDelta = Vector2.Lerp(currentSize, isEnable ? mEnableBoxSize : Vector2.zero, process);
            yield return null;
        }

        if (!isEnable) { mIsEnable = false; } //비활성화 상태 등록
    }
    public void ShowReviveIcon(bool show)
    {
        if (reviveIcon != null)
        {
            reviveIcon.gameObject.SetActive(show);
        }
    }
    private Image graceIcon;
    public void ShowGrace(bool show, Sprite sprite)
    {
        if (show && !graceIcon && exileIcon && sprite)
        {
            graceIcon = Instantiate(exileIcon, exileIcon.transform.parent);
            graceIcon.name = "Grace";
            graceIcon.raycastTarget = false;
            graceIcon.sprite = sprite;
            graceIcon.overrideSprite = sprite;
            if (!graceIcon.transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>())
            {
                Vector2 d = regeneIcon ? exileIcon.rectTransform.anchoredPosition - regeneIcon.rectTransform.anchoredPosition : Vector2.zero;
                graceIcon.rectTransform.anchoredPosition += d.sqrMagnitude > .1f ? d : Vector2.right * (graceIcon.rectTransform.rect.width + 2);
            }
        }
        if (graceIcon) graceIcon.gameObject.SetActive(show);
    }

    public void ShowRegeneIcon(bool show)
    {
        if (regeneIcon != null)
        {
            regeneIcon.gameObject.SetActive(show);
        }
    }
    public void ShowExileIcon(bool show)
    {
        if (exileIcon != null)
        {
            exileIcon.gameObject.SetActive(show);
        }
    }
    public void SetTutorialTextByKey(string localizationKey, string fallbackTemplate = null)
    {
        if (tutorialText == null)
        {
            return;
        }

        InputGlyphText.AttachOrGet(tutorialText).SetLocalizationKey(localizationKey, fallbackTemplate);
    }

    public void SetTutorialTextTemplate(string rawTemplate)
    {
        if (tutorialText == null)
        {
            return;
        }

        InputGlyphText.AttachOrGet(tutorialText).SetTemplate(rawTemplate);
    }

    public void RefreshTutorialText()
    {
        if (tutorialText != null && tutorialText.TryGetComponent(out InputGlyphText glyphText))
        {
            glyphText.Refresh();
        }
    }

    public void ToggleTutorialText(bool show)
    {
        if (tutorialCanvas != null)
        {
            if (!show && tutorialText != null)
            {
                if (tutorialText.TryGetComponent(out InputGlyphText glyphText))
                {
                    glyphText.Clear();
                }
                else
                {
                    tutorialText.text = "";
                }
            }
            tutorialCanvas.gameObject.SetActive(show);
        }
    }
    public void ShowTutorialText(float duration, float pauseDuration)
    {
        StartCoroutine(FadeTutorialText(duration, pauseDuration));
    }
    private IEnumerator FadeTutorialText(float _duration, float _pauseDuration)
    {
        ToggleTutorialText(true);
        float process = 0f;
        while (process < 1.0f)
        {
            process += Time.deltaTime / _duration;
            tutorialCanvas.alpha = Mathf.Lerp(0.0f, 1.0f, process);
            yield return null;
        }
        yield return new WaitForSeconds(_pauseDuration);

        process = 0f;
        while (process < 1.0f)
        {
            process += Time.deltaTime / _duration;
            tutorialCanvas.alpha = Mathf.Lerp(1.0f, 0.0f, process);
            yield return null;
        }
        ToggleTutorialText(false);
    }

    public TutorialOverlayUI GetOrCreateTutorialOverlayUI()
    {
        if (tutorialOverlayUI == null)
        {
            tutorialOverlayUI = GetComponentInChildren<TutorialOverlayUI>(true);
        }

        if (tutorialOverlayUI == null)
        {
            var overlayObject = new GameObject("TutorialOverlayUI_Runtime", typeof(RectTransform));
            overlayObject.transform.SetParent(transform, false);
            tutorialOverlayUI = overlayObject.AddComponent<TutorialOverlayUI>();
        }

        tutorialOverlayUI.EnsureInitialized();
        return tutorialOverlayUI;
    }

    public TutorialVideoUI GetOrCreateTutorialVideoUI()
    {
        if (tutorialVideoUI == null)
        {
            tutorialVideoUI = GetComponentInChildren<TutorialVideoUI>(true);
        }

        if (tutorialVideoUI == null)
        {
            var videoObject = new GameObject("TutorialVideoUI_Runtime", typeof(RectTransform));
            videoObject.transform.SetParent(transform, false);
            tutorialVideoUI = videoObject.AddComponent<TutorialVideoUI>();
        }

        tutorialVideoUI.EnsureInitialized();
        return tutorialVideoUI;
    }

    public bool TryConfirmTutorialVideo()
    {
        return tutorialVideoUI != null && tutorialVideoUI.TryHandleConfirmInput();
    }
}
