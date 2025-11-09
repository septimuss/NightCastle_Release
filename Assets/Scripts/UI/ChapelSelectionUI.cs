using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class ChapelSelectionUI : MonoBehaviour
{
    [Header("UI Components")]
    public GameObject chapelSelectionPanel;
    public GameObject chapelButtonPrefab;
    public GameObject chapelControlInfo;

    [Header("Chapel Move Controller")]
    public ChapelMoveController chapelMoveController;

    private List<ChapelSelectionButton> chapelButtons = new List<ChapelSelectionButton>();
    private int currentSelectedIndex = 0;
    private bool isChapelSelectionActive = false;

    public bool IsChapelSelectionActive => isChapelSelectionActive;

    private void Start()
    {
        chapelSelectionPanel.SetActive(false);
    }

    // ChapelSelectionUI.cs
    public void ShowChapelSelection()
    {
        if (MapUI.Instance == null) return;

        // 1) 먼저 맵 UI 표시 (줌 변경 X)
        if (!MapUI.Instance.isMapVisible)
        {
            MapUI.Instance.ZoomMap(-1f);
            MapUI.Instance.ToggleMap();
            MapUI.Instance.ShowChapelControl();
        }

        // 2) 전체 맵 중앙 정렬 (플레이어 위치 기준 정렬 대신)
        MapUI.Instance.CenterOnWholeMap();

        // 3) Chapel 선택 UI 활성화
        chapelSelectionPanel.SetActive(true);
        isChapelSelectionActive = true;

        // 4) 기존 버튼 정리 및 생성
        ClearChapelButtons();
        CreateChapelButtons();

        // 5) 첫 버튼 선택
        if (chapelButtons.Count > 0)
        {
            currentSelectedIndex = 0;
            UpdateButtonSelection();
        }

        // 6) 입력 모드 전환
        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("ChapelSelection");
    }


    public void HideChapelSelection()
    {
        isChapelSelectionActive = false;
        chapelSelectionPanel.SetActive(false);

        // 맵 UI도 닫기
        if (MapUI.Instance.isMapVisible)
        {
            MapUI.Instance.ToggleMap();
        }
        DataBase.Instance.PauseGame(false);
        // 입력 모드 복원
        InputManager.Instance.SwitchActionMap("Player");
    }
    private void CreateChapelButtons()
    {
        var allMapData = MapManager.Instance.GetAllMapData();
        var processedRooms = new HashSet<int>(); // 이미 처리된 roomId 추적

        foreach (var mapData in allMapData)
        {
            if (processedRooms.Contains(mapData.roomId)) continue;

            // EmptyChapel 그리드들 찾기
            var emptyChapelGrids = mapData.gridDataList
                .Where(g => g.cellType == CellType.EmptyChapel)
                .ToList();

            if (emptyChapelGrids.Count == 0)
                continue;

            // clearedWaves를 기준으로 필터링
            // 키 = "EmptyChapel{roomId}"
            string waveKey = BuildChapelWaveKey(mapData.roomId);

            // 값이 존재하고 true일 때만 버튼 생성
            bool isCleared = DataBase.Instance.clearedWaves != null
                             && DataBase.Instance.clearedWaves.TryGetValue(waveKey, out bool v)
                             && v;
            bool isCurrent = string.Equals(DataBase.Instance.chapelSceneName, waveKey); // 현재 샤펠인지
            if (!isCleared || isCurrent)
                continue;

            // room의 중심 좌표 계산
            Vector2 centerPosition = Vector2.zero;
            foreach (var grid in emptyChapelGrids)
            {
                centerPosition += new Vector2(grid.position.x, grid.position.y);
            }
            centerPosition /= emptyChapelGrids.Count;

            CreateChapelButton(centerPosition, mapData.roomId);
            processedRooms.Add(mapData.roomId);
            EnsurePlayerMarkerIsAtBottom();
        }
    }

    private void EnsurePlayerMarkerIsAtBottom()
    {
        // 우선 MapUI에 직접 참조가 있다면 사용
        Transform marker = null;
        if (MapUI.Instance != null)
        {
            // 가장 일반적인 케이스: MapUI가 직접 참조 보유
            var pi = MapUI.Instance.GetType().GetField("playerMarker",
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance);
            if (pi != null)
            {
                var val = pi.GetValue(MapUI.Instance) as GameObject;
                if (val != null) marker = val.transform;
            }

            // 참조가 없다면 이름으로 탐색
            if (marker == null && MapUI.Instance.mapContainer != null)
            {
                foreach (Transform child in MapUI.Instance.mapContainer)
                {
                    if (child.name.IndexOf("playerMarker", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        marker = child;
                        break;
                    }
                }
            }
            if (marker != null) marker.SetAsLastSibling();
        }
    }
    private void CreateChapelButton(Vector2 centerPosition, int roomId)
    {
        var buttonObj = Instantiate(chapelButtonPrefab, MapUI.Instance.mapContainer);
        var chapelButton = buttonObj.GetComponent<ChapelSelectionButton>();

        if (chapelButton != null)
        {
            // 버튼 이름도 동일한 규칙 유지 ("EmptyChapel{roomId}")
            string chapelName = BuildChapelWaveKey(roomId);
            chapelButton.Initialize(chapelName, centerPosition, MapUI.Instance.cellSize, roomId);
            chapelButtons.Add(chapelButton);
        }
    }

    private void ClearChapelButtons()
    {
        foreach (var button in chapelButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }
        chapelButtons.Clear();
        currentSelectedIndex = 0; // 인덱스도 초기화
    }

    public void NavigateUp()
    {
        if (chapelButtons.Count == 0) return;

        var currentButton = chapelButtons[currentSelectedIndex];
        var candidates = chapelButtons.Where(b => b.GridPosition.y > currentButton.GridPosition.y).ToList();

        if (candidates.Count > 0)
        {
            var nearest = candidates.OrderBy(b => Vector2.Distance(b.GridPosition, currentButton.GridPosition)).First();
            currentSelectedIndex = chapelButtons.IndexOf(nearest);
            UpdateButtonSelection();
        }
    }

    public void NavigateDown()
    {
        if (chapelButtons.Count == 0) return;

        var currentButton = chapelButtons[currentSelectedIndex];
        var candidates = chapelButtons.Where(b => b.GridPosition.y < currentButton.GridPosition.y).ToList();

        if (candidates.Count > 0)
        {
            var nearest = candidates.OrderBy(b => Vector2.Distance(b.GridPosition, currentButton.GridPosition)).First();
            currentSelectedIndex = chapelButtons.IndexOf(nearest);
            UpdateButtonSelection();
        }
    }

    public void NavigateLeft()
    {
        if (chapelButtons.Count == 0) return;

        var currentButton = chapelButtons[currentSelectedIndex];
        var candidates = chapelButtons.Where(b => b.GridPosition.x < currentButton.GridPosition.x).ToList();

        if (candidates.Count > 0)
        {
            var nearest = candidates.OrderBy(b => Vector2.Distance(b.GridPosition, currentButton.GridPosition)).First();
            currentSelectedIndex = chapelButtons.IndexOf(nearest);
            UpdateButtonSelection();
        }
    }

    public void NavigateRight()
    {
        if (chapelButtons.Count == 0) return;

        var currentButton = chapelButtons[currentSelectedIndex];
        var candidates = chapelButtons.Where(b => b.GridPosition.x > currentButton.GridPosition.x).ToList();

        if (candidates.Count > 0)
        {
            var nearest = candidates.OrderBy(b => Vector2.Distance(b.GridPosition, currentButton.GridPosition)).First();
            currentSelectedIndex = chapelButtons.IndexOf(nearest);
            UpdateButtonSelection();
        }
    }

    public void ConfirmSelection()
    {
        if (chapelButtons.Count == 0 || currentSelectedIndex >= chapelButtons.Count) return;

        var selectedButton = chapelButtons[currentSelectedIndex];
        Debug.Log($"선택된 Chapel: {selectedButton.ChapelName}, RoomId: {selectedButton.RoomId}"); // 디버그 로그 추가
        HideChapelSelection();
        chapelMoveController.SetTargetChapelName(selectedButton.ChapelName);
        chapelMoveController.MoveToEmptyChapel();
    }

    private void UpdateButtonSelection()
    {
        for (int i = 0; i < chapelButtons.Count; i++)
        {
            chapelButtons[i].SetSelected(i == currentSelectedIndex);
        }
        // === 추가: 선택된 버튼을 화면 중앙에 오도록 맵 재정렬 ===
        if (MapUI.Instance != null && chapelButtons.Count > 0)
        {
            var selected = chapelButtons[currentSelectedIndex];
            var rt = selected.GetComponent<RectTransform>();
            if (rt != null)
            {
                // 버튼의 맵 로컬(anchored) 좌표 기준으로 중앙 정렬
                MapUI.Instance.CenterOnMapAnchoredPosition(rt.anchoredPosition);
            }
        }
    }

    // 키 생성 헬퍼: CellType.EmptyChapel + roomId => "EmptyChapel{roomId}"
    private static string BuildChapelWaveKey(int roomId)
    {
        return $"{CellType.EmptyChapel}{roomId}";
    }
}