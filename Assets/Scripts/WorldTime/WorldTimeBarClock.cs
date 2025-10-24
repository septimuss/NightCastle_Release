using System;
using UnityEngine;
using UnityEngine.UI;

namespace WorldTime
{
    /// <summary>
    /// 가로 바 형태의 '월드 시간 타임라인'.
    /// - left(아침) → right(밤) 방향으로 진행
    /// - 옵션1: fillBar(Image.type=Filled)로 진행도 채우기
    /// - 옵션2: needle(바늘) RectTransform을 바 위에서 좌→우로 이동
    /// </summary>
    public class WorldTimeBarClock : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("진행도를 채울 바 이미지 (선택). Image.type=Filled, Fill Method=Horizontal, Origin=Left")]
        [SerializeField] private Image fillBar;

        [Tooltip("좌→우로 이동할 바늘(핸들) RectTransform (선택)")]
        [SerializeField] private RectTransform needle;

        [Tooltip("바의 기준 RectTransform (needle 위치 계산 기준). 보통 fillBar의 RectTransform 또는 별도 Track")]
        [SerializeField] private RectTransform trackRect;

        [Header("Config")]
        [Tooltip("하루 분 단위 길이 (기본 24h=1440분)")]
        [SerializeField] private int minutesInDay = 1440;

        [Tooltip("바 양 끝 여백(픽셀)")]
        [SerializeField] private float leftPadding = 0f;
        [SerializeField] private float rightPadding = 0f;

        [Tooltip("바늘 이동을 부드럽게 할지 여부")]
        [SerializeField] private bool smoothNeedle = true;

        [Tooltip("부드럽게 이동 시 감쇠 시간(초)")]
        [SerializeField] private float needleSmoothTime = 0.12f;

        // 내부 상태
        private bool subscribed;
        private float currentT01;            // 0~1 진행도 캐시 (부드러운 이동용)
        private float needleVel;             // SmoothDamp 속도 항목

        private void Awake()
        {
            // trackRect가 비었다면 fillBar의 RectTransform을 기본으로 사용
            if (trackRect == null && fillBar != null)
                trackRect = fillBar.rectTransform;

            // 시작 시점의 위치 초기화
            currentT01 = 0f;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (!subscribed && WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged += OnWorldTimeChanged;
                subscribed = true;
            }
        }

        private void Unsubscribe()
        {
            if (subscribed && WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged -= OnWorldTimeChanged;
            }
            subscribed = false;
        }

        private void OnWorldTimeChanged(object sender, TimeSpan newTime)
        {
            if (minutesInDay <= 0) return;
            float t01 = Normalize(newTime);
            UpdateUI(t01);
        }

        // 0~1 정규화: 하루 경과 비율
        private float Normalize(TimeSpan time)
        {
            float minutes = (float)time.TotalMinutes;
            float t01 = Mathf.Repeat(minutes, minutesInDay) / minutesInDay;

            // 요구사항: 왼쪽=아침, 오른쪽=밤
            // 보통 0시는 '새벽'이므로 바로 왼쪽에서 시작 → t01 그대로 사용
            // 만약 "왼쪽=06:00"로 기준을 옮기고 싶다면 아래처럼 오프셋:
            float offsetHours = 6f; // 06:00을 0으로
            t01 = Mathf.Repeat(t01 - offsetHours/24f, 1f);
            return t01;
        }

        private void UpdateUI(float targetT01)
        {
            // 채움 바 방식
            if (fillBar != null)
            {
                if (fillBar.type != Image.Type.Filled)
                {
                    fillBar.type = Image.Type.Filled;
                    fillBar.fillMethod = Image.FillMethod.Horizontal;
                    fillBar.fillOrigin = (int)Image.OriginHorizontal.Left;
                }
                fillBar.fillAmount = targetT01;
            }

            // 바늘 이동 방식
            if (needle != null && trackRect != null)
            {
                if (smoothNeedle)
                    currentT01 = Mathf.SmoothDamp(currentT01, targetT01, ref needleVel, needleSmoothTime);
                else
                    currentT01 = targetT01;

                PlaceNeedle(currentT01);
            }
        }

        // 레이아웃 변경 시에도 올바른 위치 유지
        private void OnRectTransformDimensionsChange()
        {
            if (needle != null && trackRect != null)
                PlaceNeedle(currentT01);
        }

        private void ForcePlaceNeedle()
        {
            if (needle != null && trackRect != null)
            {
                PlaceNeedle(currentT01);
            }
        }

        private void PlaceNeedle(float t01)
        {
            // trackRect의 로컬 좌표계 기준으로 X를 계산
            // rect.width는 pivot과 상관없이 실제 너비(픽셀)
            float width = trackRect.rect.width - leftPadding - rightPadding;
            if (width < 0f) width = 0f;

            // 로컬 원점(트랙 중앙)을 기준으로 왼쪽 가장자리 X는 -rect.width * 0.5
            float leftX = -trackRect.rect.width * 0.5f + leftPadding;
            float x = leftX + width * Mathf.Clamp01(t01);

            // 바늘을 트랙의 로컬 좌표로 맞춤
            // needle이 trackRect의 자식이 아니라면, 앵커/부모 구조에 맞춰 SetParent(…, worldPositionStays=false) 권장
            Vector2 anchored = needle.anchoredPosition;
            anchored.x = x;
            needle.anchoredPosition = anchored;
        }
    }
}
