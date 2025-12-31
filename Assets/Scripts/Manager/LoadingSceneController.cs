using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Asset.Scripts.Manager;

public class LoadingSceneController : MonoBehaviour
{
    #region Singleton

    private static LoadingSceneController instance;
    public static LoadingSceneController Instance
    {
        get
        {
            if (instance == null)
            {
                LoadingSceneController sceneController = FindFirstObjectByType<LoadingSceneController>();
                if (sceneController != null)
                {
                    instance = sceneController;
                }
                else
                {
                    // 인스턴스가 없다면 생성
                    instance = Create();
                }
            }

            return instance;
        }
    }

    #endregion

    private static LoadingSceneController Create()
    {
        // 리소스에서 로드
        return Instantiate(Resources.Load<LoadingSceneController>("Prefabs/UI/Loading"));
    }

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    [SerializeField] private CanvasGroup mCanvasGroup;

    private string mLoadSceneName;

#nullable enable
    Action? mOnSceneLoadAction;

    public void LoadScene(string sceneName, Action? action = null)
    {
        StopAllCoroutines();
        Time.timeScale = 0f;
        gameObject.SetActive(true);
        SceneManager.sceneLoaded += OnSceneLoaded;
        mOnSceneLoadAction = action;

        mLoadSceneName = sceneName;

        StartCoroutine(CoLoadSceneProcess());
    }

    private IEnumerator CoLoadSceneProcess()
    {
        //mProgressBar.fillAmount = 0.0f;

        //코루틴 안에서 yield return으로 코루틴을 실행하면.. 해당 코루틴이 끝날때까지 대기한다
        yield return StartCoroutine(FadeSceneLoad(true));

        //로컬 로딩
        AsyncOperation op = SceneManager.LoadSceneAsync(mLoadSceneName);

        op.allowSceneActivation = false;

        float process = 0.0f;

        //씬 로드가 끝나지 않은 상태라면?
        while (!op.isDone)
        {
            yield return null;
            process += Time.unscaledDeltaTime;
            //mProgressBar.fillAmount = Mathf.Lerp(0.9f, 1.0f, process);

            if (process > 1.0f)
            {
                Time.timeScale = 1f;
                op.allowSceneActivation = true;
                yield break;
            }
        }
    }
    private void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
    {
        if (arg0.name == mLoadSceneName)
        {
            GameStateManager.Instance.StateCheck(arg0.name);
            StartCoroutine(FadeSceneLoad(false));
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
    private IEnumerator FadeSceneLoad(bool isFadeIn)
    {
        float process = 0f;
        float duration = 2.0f;
        if (!isFadeIn)
        {
            StartCoroutine(CoLateStart());
        }
        while (process < duration)
        {
            process += Time.unscaledDeltaTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = isFadeIn ? Mathf.Lerp(0.0f, 1.0f, t) : Mathf.Lerp(1.0f, 0.0f, t);
            yield return null;
        }

        // 페이드 완료 후 정확한 알파값 설정
        mCanvasGroup.alpha = isFadeIn ? 1.0f : 0.0f;
    }
    private IEnumerator CoLateStart()
    {
        // 1) 씬 로드 직후 초기화(Awake/OnEnable/Start) 흐름에 한 박자 양보
        yield return null;

        // 2) 타일맵/컴포지트/트랜스폼 변경이 있다면 물리에 반영
        Physics2D.SyncTransforms();

        // 3) 핵심: 최소 1번 물리 스텝을 보장
        yield return new WaitForFixedUpdate();

        // 4) 한번 더 동기화(안전)
        Physics2D.SyncTransforms();

        // 예약된 함수 실행(플레이어 생성)
        mOnSceneLoadAction?.Invoke();

        yield return new WaitForEndOfFrame();
    }
    public void FadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeIn(fadeOutTime, nextEvent));
    }

    public void FadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        StartCoroutine(CoFadeOut(fadeOutTime, nextEvent));
    }

    // 투명 -> 불투명
    IEnumerator CoFadeIn(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(0.0f, 1.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }

    // 불투명 -> 투명
    IEnumerator CoFadeOut(float fadeOutTime, Action? nextEvent = null)
    {
        float process = 0f;
        float duration = 1.0f;
        // Fade In
        while (process < duration)
        {
            process += Time.unscaledDeltaTime / fadeOutTime;
            float t = process / duration; // 0~1로 정규화
            mCanvasGroup.alpha = Mathf.Lerp(1.0f, 0.0f, t);
            yield return null;
        }
        if (nextEvent != null) nextEvent();
    }
}
