using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChapelSelectionButton : MonoBehaviour
{
    [Header("UI Components")]
    public Image buttonImage;

    [Header("Visual Settings")]
    public Color normalColor = Color.white;
    public Color selectedColor = Color.yellow;
    public float pulseSpeed = 2f;

    private string chapelName;
    private Vector2 gridPosition; // Vector2Int에서 Vector2로 변경
    private int roomId; // roomId 추가 저장
    private bool isSelected = false;
    private RectTransform rectTransform;
    private float _pulsePhase; // 누적 위상
    public string ChapelName => chapelName;
    public Vector2 GridPosition => gridPosition; // Vector2로 변경
    public int RoomId => roomId; // roomId 접근자 추가

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void Initialize(string name, Vector2 position, float cellSize, int id)
    {
        chapelName = name;
        gridPosition = position;
        roomId = id; // roomId 저장

        // 중심 좌표에 버튼 배치
        rectTransform.anchoredPosition = new Vector2(
            position.x * cellSize,
            position.y * cellSize
        );

        // 버튼 크기를 셀 크기보다 약간 크게 (2개 셀을 덮을 수 있도록)
        //rectTransform.sizeDelta = new Vector2(cellSize * 1.5f, cellSize * 1.5f);

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (buttonImage != null)
        {
            buttonImage.color = selected ? selectedColor : normalColor;
        }

        // 선택된 버튼은 앞으로 가져오기
        if (selected)
        {
            transform.SetAsLastSibling();
        }
    }

    private void Update()
    {
        // 선택된 버튼에 펄스 효과
        if (isSelected && buttonImage != null)
        {
            _pulsePhase += Time.unscaledDeltaTime * pulseSpeed; // ← 핵심
            float alpha01 = (Mathf.Sin(_pulsePhase) + 1f) * 0.5f;

            var color = selectedColor;
            color.a = 0.7f + alpha01 * 0.3f;
            buttonImage.color = color;
        }
    }
}