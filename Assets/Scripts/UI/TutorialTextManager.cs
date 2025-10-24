using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TutorialTextManager : MonoBehaviour
{
    [Serializable]
    public class TutorialEntry
    {
        [Tooltip("해당 튜토리얼이 출력될 일자 (DAY)")]
        public int day;

        [Tooltip("해당 튜토리얼이 출력될 '시'(0~23). 분은 무시됨")]
        [Range(0, 23)] public int hour;

        [Tooltip("Parser 문자열 ID (예: TXT_TUTO_DAY1)")]
        public string stringId;

        [Header("연출")]
        [Tooltip("페이드 인/아웃 시간"), Min(0f)]
        public float fadeDuration = 2f;

        [Tooltip("완전 표시 상태로 유지 시간(초)"), Min(0f)]
        public float holdSeconds = 8f;

        // 당일-해당 시각에 이미 출력했는지 여부(세션 내)
        [NonSerialized] public bool shownThisRun = false;
    }

    [Header("튜토리얼 트리거 목록 (Inspector에서 설정)")]
    [SerializeField]
    private List<TutorialEntry> entries = new List<TutorialEntry>
    {
        // 예시: WorldTime의 기존 로직을 시간단위로 치환
        // DAY 1, 18:00 (기존 1080분)
        new TutorialEntry { day = 1, hour = 18, stringId = "TXT_TUTO_DAY1", fadeDuration = 2f, holdSeconds = 8f },

        // DAY 2~5, 07:00 (기존 422분 ≈ 7시 2분 → 분 단위 무시)
        new TutorialEntry { day = 2, hour = 7, stringId = "TXT_TUTO_DAY2", fadeDuration = 2f, holdSeconds = 8f },
        new TutorialEntry { day = 3, hour = 7, stringId = "TXT_TUTO_DAY3", fadeDuration = 2f, holdSeconds = 8f },
        new TutorialEntry { day = 4, hour = 7, stringId = "TXT_TUTO_DAY4", fadeDuration = 2f, holdSeconds = 8f },
        new TutorialEntry { day = 5, hour = 7, stringId = "TXT_TUTO_DAY5", fadeDuration = 2f, holdSeconds = 8f },
    };

    // “처음 로딩/여관 시작 등” 시간 점프 보완:
    // 당일-해당 시각의 튜토리얼이 ‘한 번이라도’ 표시되었는지 추적(세션 기준)
    private readonly HashSet<string> shownKeys = new HashSet<string>();

    private void OnEnable()
    {
        var wt = WorldTime.WorldTime.Instance; // 싱글톤
        if (wt != null)
        {
            wt.WorldTimeHourChanged += OnWorldTimeHourChanged; // 시(hour) 단위만 구독
            // 시간 점프 보완: 현재 시각에 해당하는 튜토리얼이 있었다면 즉시 1회 보장
            EvaluateAndShowIfNeeded();
        }
    }

    private void OnDisable()
    {
        var wt = WorldTime.WorldTime.Instance;
        if (wt != null)
        {
            wt.WorldTimeHourChanged -= OnWorldTimeHourChanged;
        }
    }

    private void OnWorldTimeHourChanged(object sender, TimeSpan current)
    {
        // 분은 무시, 시 변경 시에만 검사
        EvaluateAndShowIfNeeded();
    }

    private void EvaluateAndShowIfNeeded()
    {
        var wt = WorldTime.WorldTime.Instance;
        if (wt == null) return;

        int day = wt.currentTime.days;
        int hour = wt.currentTime.timeSpan.Hours;

        // 해당 day-hour에 매칭되는 엔트리 전부 검사
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.day != day || e.hour != hour) continue;

            string key = MakeKey(e.day, e.hour, e.stringId);

            // “한번이라도 표시되었는지” 보완장치: 세션 내 1회만
            if (shownKeys.Contains(key) || e.shownThisRun) continue;

            // 실제 출력
            TryShowTutorial(e);

            // 표시 완료 기록
            e.shownThisRun = true;
            shownKeys.Add(key);
        }
    }

    private static string MakeKey(int day, int hour, string id) => $"{day}:{hour}:{id}";

    private void TryShowTutorial(TutorialEntry e)
    {
        // InGameUIManager에 뿌려주는 기존 UI 흐름 재사용
        if (InGameUIManager.Instance != null && InGameUIManager.Instance.tutorialText != null)
        {
            string text = Parser.Instance.FindStringByEnum(e.stringId);
            InGameUIManager.Instance.tutorialText.text = text;
            InGameUIManager.Instance.ShowTutorialText(e.fadeDuration, e.holdSeconds);
        }
        else
        {
            Debug.LogWarning($"[TutorialTextManager] InGameUIManager 또는 tutorialText가 준비되지 않았습니다. (id={e.stringId})");
        }
    }

    // 필요 시 외부에서 당일/세션 기록 초기화
    public void ResetShownFlagsForNewRun()
    {
        shownKeys.Clear();
        for (int i = 0; i < entries.Count; i++) entries[i].shownThisRun = false;
    }
}
