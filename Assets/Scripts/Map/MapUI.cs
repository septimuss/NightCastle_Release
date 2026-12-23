using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapUI : MonoBehaviour
{
    #region Singleton
    private static MapUI instance;

    public static bool HasInstance => instance != null;

    public static MapUI Instance
    {
        get
        {
            if (instance == null)
            {
                MapUI mapUI = FindFirstObjectByType<MapUI>();
                if (mapUI != null)
                {
                    instance = mapUI;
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

    private static MapUI Create()
    {
        return Instantiate(Resources.Load<MapUI>("Prefabs/UI/MapUI"));
    }
    [Header("Chapel Selection")]
    public ChapelSelectionUI chapelSelectionUI; // Inspector에서 연결
    [Header("UI Components")]
    public GameObject mapUIPanel;
    public RectTransform mapContainer;
    public Image playerMarker;
    [SerializeField] private CanvasGroup mapControl;
    [SerializeField] private CanvasGroup chapelControl;
    [Header("Cell Visuals")]
    public Color[] cellColors;  // CellType별 색상
    public Sprite[] cellIcons;  // CellType별 아이콘
    public Sprite[] sideSprites; // SideType별 스프라이트

    [Header("Map Settings")]
    public float cellSize = 50f;
    public float refreshInterval = 0.2f;
    [SerializeField] private GameObject mapCellPrefab;
    public string mapPrefabName = "MapPrefab"; // 기존 인스펙터 직렬화 호환용 (자체 풀링 전환으로 미사용)

    [Header("World Grid Settings")]
    private const float GRID_CELL_WIDTH = 20f;   // 단일 그리드 셀의 너비
    private const float GRID_CELL_HEIGHT = 11f;  // 단일 그리드 셀의 높이
    [Header("Map Zoom")]
    [SerializeField] private float defaultZoom = 1f; // 0.5f~2f 범위 권장
    [Header("Labels")]
    [SerializeField] private TMP_Text mapTitle;
    [SerializeField] private TMP_Text navigationLabel;
    [SerializeField] private TMP_Text zoomLabel;
    [SerializeField] private TMP_Text closeLabel;
    [SerializeField] private TMP_Text currentChapel;
    [SerializeField] private TMP_Text abandonedChapel;
    [SerializeField] private TMP_Text bossRoom;
    [SerializeField] private TMP_Text deviceRoom;
    [SerializeField] private TMP_Text healingRoom;
    [SerializeField] private TMP_Text deviceDoor;
    [SerializeField] private TMP_Text breakableDoor;
    [SerializeField] private TMP_Text sunGate;
    [SerializeField] private TMP_Text moonGate;

    [Header("Optional Dynamic Glyph References")]
    [SerializeField] private TMP_Text navigationIconText;
    [SerializeField] private TMP_Text zoomIconText;
    [SerializeField] private TMP_Text closeIconText;
    [SerializeField] private TMP_Text chapelNavigateText;
    [SerializeField] private TMP_Text chapelConfirmText;
    [SerializeField] private TMP_Text chapelCloseText;

    private readonly List<InputGlyphLabel> mapControlLabels = new List<InputGlyphLabel>();
    private readonly List<InputGlyphLabel> chapelControlLabels = new List<InputGlyphLabel>();
    private bool glyphLabelsInitialized;

    private Dictionary<Vector2Int, GameObject> mapCells = new Dictionary<Vector2Int, GameObject>();
    private readonly Stack<GameObject> mapCellPool = new Stack<GameObject>();
    private Coroutine refreshCoroutine;
    private Coroutine fadeCoroutine;
    private Transform playerTransform;
    private CameraBoundaryManager currentBoundary;
    private CanvasGroup mapCanvasGroup; // CanvasGroup 추가
    public bool isMapVisible = false;

    private void Awake()
    {
        if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
        // CanvasGroup 컴포넌트 가져오기 또는 추가
        TryGetComponent(out mapCanvasGroup);
        EnsureGlyphLabels();

    }
    private void Start()
    {
        // 초기 상태를 비활성화로 설정
        mapCanvasGroup.alpha = 0f;
        mapCanvasGroup.interactable = false;
        mapCanvasGroup.blocksRaycasts = false;
        mapUIPanel.SetActive(false);
        isMapVisible = false;
    }

    private void Update()
    {
        if(DataBase.Instance.playerController != null)
        {
            playerTransform = DataBase.Instance.playerController.transform;
        }
    }
    private void LabelTextSetting()
    {
        string map = Parser.Instance.FindStringByEnum("MAP_MAP_INFO");
        string chapel = Parser.Instance.FindStringByEnum("MAP_CHAPEL");
        string hidden = Parser.Instance.FindStringByEnum("MAP_CHAPEL_HIDDEN");
        string boss = Parser.Instance.FindStringByEnum("MAP_BOSS_ROOM");
        string device = Parser.Instance.FindStringByEnum("MAP_DEVICE_ROOM");
        string healing = Parser.Instance.FindStringByEnum("MAP_HEALING_ROOM");
        string devi = Parser.Instance.FindStringByEnum("MAP_DEVICE_DOOR");
        string breakable = Parser.Instance.FindStringByEnum("MAP_BREAKABLE_DOOR");
        string sungate = Parser.Instance.FindStringByEnum("MAP_SUN_GATE");
        string moongate = Parser.Instance.FindStringByEnum("MAP_MOON_GATE");
        mapTitle.text = map;
        currentChapel.text = chapel;
        abandonedChapel.text = hidden;
        bossRoom.text = boss;
        deviceRoom.text = device;
        healingRoom.text = healing;
        deviceDoor.text = devi;
        breakableDoor.text = breakable;
        sunGate.text = sungate;
        moonGate.text = moongate;

        RefreshAllControlLabels();
    }

    private void EnsureGlyphLabels()
    {
        if (glyphLabelsInitialized)
        {
            return;
        }

        mapControlLabels.Clear();
        chapelControlLabels.Clear();

        if (mapControl != null)
        {
            Transform mapRoot = mapControl.transform;
            if (navigationIconText == null)
            {
                navigationIconText = FindChildTmp(mapRoot, "Navigate/Icon") ?? FindSiblingTmp(navigationLabel, "Icon");
            }
            if (zoomIconText == null)
            {
                zoomIconText = FindChildTmp(mapRoot, "ZoomIn/Icon") ?? FindSiblingTmp(zoomLabel, "Icon");
            }
            if (closeIconText == null)
            {
                closeIconText = FindChildTmp(mapRoot, "CloseMap/Icon") ?? FindSiblingTmp(closeLabel, "Icon");
            }

            RegisterControlLabel(
                mapControlLabels,
                navigationIconText,
                InputGlyphLabel.GlyphEntry.ForAction("Map/Navigate"));

            RegisterControlLabel(
                mapControlLabels,
                navigationLabel,
                navigationIconText != null
                    ? InputGlyphLabel.GlyphEntry.ForTextOnly("MAP_NAVIGATION", "Navigation")
                    : InputGlyphLabel.GlyphEntry.ForAction("Map/Navigate", "MAP_NAVIGATION", "Navigation"));

            RegisterControlLabel(
                mapControlLabels,
                zoomIconText,
                InputGlyphLabel.GlyphEntry.ForActions(new[] { "Map/ZoomIn", "Map/ZoomOut" }, " / "));

            RegisterControlLabel(
                mapControlLabels,
                zoomLabel,
                zoomIconText != null
                    ? InputGlyphLabel.GlyphEntry.ForTextOnly("MAP_ZOOM", "Zoom In / Zoom Out")
                    : InputGlyphLabel.GlyphEntry.ForActions(new[] { "Map/ZoomIn", "Map/ZoomOut" }, " / ", "MAP_ZOOM", "Zoom In / Zoom Out"));

            RegisterControlLabel(
                mapControlLabels,
                closeIconText,
                InputGlyphLabel.GlyphEntry.ForAction("Map/Cancle"));

            RegisterControlLabel(
                mapControlLabels,
                closeLabel,
                closeIconText != null
                    ? InputGlyphLabel.GlyphEntry.ForTextOnly("MAP_CLOSE", "Close")
                    : InputGlyphLabel.GlyphEntry.ForAction("Map/Cancle", "MAP_CLOSE", "Close"));
        }

        if (chapelControl != null)
        {
            Transform chapelRoot = chapelControl.transform;
            if (chapelNavigateText == null)
            {
                chapelNavigateText = FindChildTmp(chapelRoot, "Navigate/Text") ?? FindChildTmp(chapelRoot, "Navigate");
            }
            if (chapelCloseText == null)
            {
                chapelCloseText = FindChildTmp(chapelRoot, "CloseMenu/Text") ?? FindChildTmp(chapelRoot, "CloseMenu");
            }
            if (chapelConfirmText == null)
            {
                chapelConfirmText = FindChildTmp(chapelRoot, "Confirm/Text")
                    ?? FindChildTmp(chapelRoot, "Confirm")
                    ?? CreateRuntimeChapelConfirmText(chapelRoot);
            }

            RegisterControlLabel(
                chapelControlLabels,
                chapelNavigateText,
                InputGlyphLabel.GlyphEntry.ForAction("ChapelSelection/Navigate", "MAP_NAVIGATION", "Navigation"));

            RegisterControlLabel(
                chapelControlLabels,
                chapelConfirmText,
                InputGlyphLabel.GlyphEntry.ForAction("ChapelSelection/Confirm", "KEY_CONFIRM", "Confirm"));

            RegisterControlLabel(
                chapelControlLabels,
                chapelCloseText,
                InputGlyphLabel.GlyphEntry.ForAction("ChapelSelection/Cancle", "KEY_CANCEL", "Cancel"));
        }

        glyphLabelsInitialized = true;
    }

    private static TMP_Text FindChildTmp(Transform root, string relativePath)
    {
        if (root == null || string.IsNullOrEmpty(relativePath))
        {
            return null;
        }

        Transform found = root.Find(relativePath);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private static TMP_Text FindSiblingTmp(TMP_Text reference, string siblingName)
    {
        if (reference == null || reference.transform.parent == null || string.IsNullOrEmpty(siblingName))
        {
            return null;
        }

        Transform found = reference.transform.parent.Find(siblingName);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private static TMP_Text CreateRuntimeChapelConfirmText(Transform chapelRoot)
    {
        if (chapelRoot == null)
        {
            return null;
        }

        Transform template = chapelRoot.Find("CloseMenu") ?? chapelRoot.Find("Navigate");
        if (template == null)
        {
            return null;
        }

        GameObject confirmObj = Instantiate(template.gameObject, chapelRoot, false);
        confirmObj.name = "Confirm";

        if (confirmObj.TryGetComponent(out RectTransform confirmRect))
        {
            confirmRect.anchorMin = new Vector2(0.5f, 1f);
            confirmRect.anchorMax = new Vector2(0.5f, 1f);
            confirmRect.pivot = new Vector2(0.5f, 1f);
            confirmRect.anchoredPosition = Vector2.zero;
        }

        TMP_Text tmp = confirmObj.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            if (tmp.TryGetComponent(out RectTransform textRect))
            {
                textRect.anchorMin = new Vector2(0.5f, 0.5f);
                textRect.anchorMax = new Vector2(0.5f, 0.5f);
                textRect.pivot = new Vector2(0.5f, 0.5f);
                textRect.anchoredPosition = Vector2.zero;
            }
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        }

        return tmp;
    }

    private static void RegisterControlLabel(List<InputGlyphLabel> targetList, TMP_Text targetText, InputGlyphLabel.GlyphEntry entry)
    {
        if (targetText == null)
        {
            return;
        }

        InputGlyphLabel label = InputGlyphLabel.AttachOrGet(targetText);
        label.SetEntry(entry, refreshNow: false);
        if (!targetList.Contains(label))
        {
            targetList.Add(label);
        }
    }

    public void RefreshMapControlLabels()
    {
        EnsureGlyphLabels();
        for (int i = 0; i < mapControlLabels.Count; i++)
        {
            if (mapControlLabels[i] != null)
            {
                mapControlLabels[i].Refresh();
            }
        }
    }

    public void RefreshChapelControlLabels()
    {
        EnsureGlyphLabels();
        for (int i = 0; i < chapelControlLabels.Count; i++)
        {
            if (chapelControlLabels[i] != null)
            {
                chapelControlLabels[i].Refresh();
            }
        }
    }

    public void RefreshAllControlLabels()
    {
        RefreshMapControlLabels();
        RefreshChapelControlLabels();
    }

    public void ShowChapelSelectionMode()
    {
        if (chapelSelectionUI != null)
        {
            chapelSelectionUI.ShowChapelSelection();
        }
    }
    // MapUI.cs
    /// <summary>
    /// 전체 맵(= mapContainer)의 중심이 뷰(부모 RectTransform) 중앙에 오도록 정렬.
    /// 줌 배율은 유지하고, anchoredPosition만 보정.
    /// </summary>
    public void CenterOnWholeMap()
    {
        if (mapContainer == null) return;
        RectTransform parent = mapContainer.parent as RectTransform;
        if (parent == null) return;

        // mapContainer의 "현재 중심"을 부모 로컬좌표로 환산
        Vector3 containerCenterWorld = mapContainer.TransformPoint(mapContainer.rect.center);
        Vector3 containerCenterLocalInParent = parent.InverseTransformPoint(containerCenterWorld);

        // 부모 Rect의 중앙(로컬좌표)
        Vector2 parentCenterLocal = parent.rect.center;

        // 중심을 맞추도록 anchoredPosition만 보정
        Vector2 deltaLocal = parentCenterLocal - (Vector2)containerCenterLocalInParent;
        mapContainer.anchoredPosition += deltaLocal;
    }

    private void CenterMapOnPlayer()
    {
        if (playerMarker == null || mapContainer == null) return;

        // 플레이어 마커 위치의 반대 값을 맵 컨테이너 위치로 설정하여 화면 중앙에 오도록 함
        mapContainer.anchoredPosition = -playerMarker.rectTransform.anchoredPosition;
    }
    public void ShowMapControl()
    {
        mapControl.alpha = 1f;
        chapelControl.alpha = 0f;
        RefreshMapControlLabels();
    }
    public void ShowChapelControl()
    {
        mapControl.alpha = 0f;
        chapelControl.alpha = 1f;
        RefreshChapelControlLabels();
    }

    private static bool IsChapelContextScene()
    {
        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return activeScene == "Chapel" || activeScene == "Rebecca";
    }

    public void CloseMapFromChapelSelection()
    {
        isMapVisible = false;
        if (refreshCoroutine != null)
        {
            StopCoroutine(refreshCoroutine);
            refreshCoroutine = null;
        }
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        ShowMapControl();
        if (gameObject.activeInHierarchy)
        {
            fadeCoroutine = StartCoroutine(FadeOut());
        }
        else
        {
            if (mapCanvasGroup != null)
            {
                mapCanvasGroup.interactable = false;
                mapCanvasGroup.blocksRaycasts = false;
                mapCanvasGroup.alpha = 0f;
            }
            if (mapUIPanel != null)
            {
                mapUIPanel.SetActive(false);
            }
        }
    }

    public void ToggleMap()
    {
        // 맵을 닫을 때 ChapelSelectionUI가 활성화되어 있으면 취소 경로로 위임
        if (isMapVisible && chapelSelectionUI != null && chapelSelectionUI.IsChapelSelectionActive)
        {
            chapelSelectionUI.HideChapelSelection(returnToMenu: true);
            return;
        }

        isMapVisible = !isMapVisible;

        if (isMapVisible)
        {
            LabelTextSetting();
            mapUIPanel.SetActive(true);
            if (chapelSelectionUI == null || !chapelSelectionUI.IsChapelSelectionActive)
            {
                ShowMapControl();
            }
            else
            {
                ShowChapelControl();
            }
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeIn());
            RefreshMap();
            // 맵이 표시된 직후 플레이어 위치 갱신하고 맵 중앙에 배치
            UpdatePlayerPosition();
            CenterMapOnPlayer();
            if (refreshCoroutine == null)
            {
                refreshCoroutine = StartCoroutine(RefreshRoutine());
            }
            DataBase.Instance.PauseGame(true);
            InputManager.Instance.SwitchActionMap("Map");
        }
        else
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeOut());
            if (refreshCoroutine != null)
            {
                StopCoroutine(refreshCoroutine);
                refreshCoroutine = null;
            }
            DataBase.Instance.PauseGame(false);
            InputManager.Instance.SwitchActionMap("Player");
        }
    }
    IEnumerator FadeIn()
    {
        mapCanvasGroup.alpha = 1f;
        mapCanvasGroup.interactable = true;
        mapCanvasGroup.blocksRaycasts = true;
        yield return null;
        fadeCoroutine = null;
    }

    IEnumerator FadeOut()
    {
        mapCanvasGroup.interactable = false;
        mapCanvasGroup.blocksRaycasts = false;
        mapCanvasGroup.alpha = 0f;
        yield return null;
        fadeCoroutine = null;
        mapUIPanel.SetActive(false);
    }

    IEnumerator RefreshRoutine()
    {
        while (isMapVisible)
        {
            yield return new WaitForSeconds(refreshInterval);
            UpdatePlayerPosition();
        }
    }

    private GameObject EnsureMapCellPrefab()
    {
        if (mapCellPrefab == null)
        {
            mapCellPrefab = Resources.Load<GameObject>("Prefabs/UI/MapPrefab");
        }
        if (mapCellPrefab == null)
        {
            Debug.LogError("[MapUI] MapPrefab을 찾을 수 없습니다: Resources/Prefabs/UI/MapPrefab");
        }
        return mapCellPrefab;
    }

    private GameObject GetOrCreateMapCell()
    {
        while (mapCellPool.Count > 0)
        {
            var cell = mapCellPool.Pop();
            if (cell != null)
            {
                cell.transform.SetParent(mapContainer, false);
                cell.SetActive(true);
                return cell;
            }
        }

        var prefab = EnsureMapCellPrefab();
        if (prefab == null) return null;

        return Instantiate(prefab, mapContainer, false);
    }

    private void ReleaseAllMapCells()
    {
        foreach (var cell in mapCells.Values)
        {
            if (cell != null)
            {
                cell.SetActive(false);
                mapCellPool.Push(cell);
            }
        }
        mapCells.Clear();
    }

    public void RefreshMap()
    {
        var allMapData = MapManager.Instance.GetAllMapData();
        if (allMapData == null || allMapData.Count == 0) return;

        // 기존 셀 정리 (자체 풀로 반환)
        ReleaseAllMapCells();
        // Chapel 선택 버튼들도 함께 정리
        ClearChapelSelectionButtons();
        // 모든 Room의 셀 생성
        foreach (var mapData in allMapData)
        {
            foreach (var gridData in mapData.gridDataList)
            {
                CreateMapCell(gridData);
            }
        }

        UpdatePlayerPosition();
        // 맵 갱신 후 플레이어를 중앙에 배치
        CenterMapOnPlayer();
    }

    void CreateMapCell(SavedGridData gridData)
    {
        // MapUI 자체 풀에서 MapPrefab 가져오기
        var cellObject = GetOrCreateMapCell();
        if (cellObject == null) return;

        // UI 컨테이너에 부모 설정
        cellObject.transform.SetParent(mapContainer, false);

        var mapCell = cellObject.GetComponent<MapCell>();
        if (mapCell == null) return;

        // MapUI가 비활성 상태에서 새로 Instantiate된 경우 Awake 전이므로 컴포넌트 참조 보정
        if (mapCell.rectTransform == null)
        {
            mapCell.TryGetComponent(out mapCell.rectTransform);
        }
        if (mapCell.cellImage == null)
        {
            mapCell.TryGetComponent(out mapCell.cellImage);
        }

        // 셀 초기화
        mapCell.ResetCell();

        // 위치 설정 - SavedGridData에 저장된 실제 월드 좌표 사용
        mapCell.rectTransform.anchoredPosition = new Vector2(
            gridData.position.x * cellSize,
            gridData.position.y * cellSize
        );

        // 크기 설정
        mapCell.rectTransform.sizeDelta = new Vector2(cellSize, cellSize);

        // 셀 타입 결정: EmptyChapel이 현재 Chapel인지 확인
        CellType displayCellType = gridData.cellType;
        if (gridData.cellType == CellType.EmptyChapel && !string.IsNullOrEmpty(DataBase.Instance.chapelSceneName))
        {
            // chapelSceneName에서 roomId 추출
            string chapelRoomId = ExtractRoomIdFromChapelName(DataBase.Instance.chapelSceneName);

            // 현재 gridData가 속한 room의 id 확인
            var mapData = MapManager.Instance.GetAllMapData()
                .Find(data => data.gridDataList.Contains(gridData));

            if (mapData != null && chapelRoomId == mapData.roomId.ToString())
            {
                displayCellType = CellType.Chapel;
            }
        }

         // 색상 설정 (폐기 타입 → 대체 타입 보정)
        var safeColorIndex = CellTypeCompat.ToSafeIndex(gridData.cellType, cellColors.Length, 0);
        mapCell.cellImage.color = cellColors[safeColorIndex];

        // 사이드 설정
        SetupCellSides(mapCell, gridData);

        // 아이콘 설정
        SetupCellIcon(mapCell, gridData);

        if (mapCells.TryGetValue(gridData.position, out var existingCell) && existingCell != null && existingCell != cellObject)
        {
            existingCell.SetActive(false);
            mapCellPool.Push(existingCell);
        }
        mapCells[gridData.position] = cellObject;
    }

    // 헬퍼 메서드: chapelSceneName에서 roomId 추출
    string ExtractRoomIdFromChapelName(string chapelSceneName)
    {
        if (string.IsNullOrEmpty(chapelSceneName)) return "";

        // "EmptyChapel1" -> "1" 추출
        if (chapelSceneName.StartsWith("EmptyChapel"))
        {
            return chapelSceneName.Substring("EmptyChapel".Length);
        }

        return "";
    }

    void SetupCellSides(MapCell mapCell, SavedGridData gridData)
    {
        // 북쪽
        mapCell.northSide.gameObject.SetActive(true);
        mapCell.northSide.sprite = sideSprites[(int)gridData.northSide];

        // 동쪽
        mapCell.eastSide.gameObject.SetActive(true);
        mapCell.eastSide.sprite = sideSprites[(int)gridData.eastSide];

        // 남쪽
        mapCell.southSide.gameObject.SetActive(true);
        mapCell.southSide.sprite = sideSprites[(int)gridData.southSide];

        // 서쪽
        mapCell.westSide.gameObject.SetActive(true);
        mapCell.westSide.sprite = sideSprites[(int)gridData.westSide];
    }

    void SetupCellIcon(MapCell mapCell, SavedGridData gridData)
    {
        // 현재 표시할 셀 타입 결정 (폐기 타입 보정)
        CellType displayCellType = CellTypeCompat.Sanitize(gridData.cellType);

        if (gridData.cellType == CellType.EmptyChapel && !string.IsNullOrEmpty(DataBase.Instance.chapelSceneName))
        {
            string chapelRoomId = ExtractRoomIdFromChapelName(DataBase.Instance.chapelSceneName);
            var mapData = MapManager.Instance.GetAllMapData()
                .Find(data => data.gridDataList.Contains(gridData));

            if (mapData != null && chapelRoomId == mapData.roomId.ToString())
            {
                displayCellType = CellTypeCompat.Sanitize(CellType.Chapel);
            }
        }
        // 아이콘 인덱싱도 안전하게
        int safeIconIndex = CellTypeCompat.ToSafeIndex(displayCellType, cellIcons.Length, -1);
        if (safeIconIndex >= 0 && cellIcons[safeIconIndex] != null)
        {
            mapCell.icon.gameObject.SetActive(true);
            mapCell.icon.sprite = cellIcons[safeIconIndex];
        }
    }

    void UpdatePlayerPosition()
    {
        if (IsChapelContextScene() && DataBase.Instance != null && !string.IsNullOrEmpty(DataBase.Instance.chapelSceneName))
        {
            string chapelRoomId = ExtractRoomIdFromChapelName(DataBase.Instance.chapelSceneName);
            var mapDataList = MapManager.Instance != null ? MapManager.Instance.GetAllMapData() : null;
            var chapelMapData = mapDataList?.Find(data => data.roomId.ToString() == chapelRoomId);

            if (chapelMapData != null && chapelMapData.gridDataList != null && chapelMapData.gridDataList.Count > 0 && playerMarker != null)
            {
                Vector2 centerGrid = Vector2.zero;
                int count = 0;
                foreach (var grid in chapelMapData.gridDataList)
                {
                    if (grid.cellType == CellType.EmptyChapel)
                    {
                        centerGrid += new Vector2(grid.position.x, grid.position.y);
                        count++;
                    }
                }
                if (count == 0)
                {
                    foreach (var grid in chapelMapData.gridDataList)
                    {
                        centerGrid += new Vector2(grid.position.x, grid.position.y);
                        count++;
                    }
                }
                centerGrid /= count;

                playerMarker.rectTransform.anchoredPosition = new Vector2(
                    centerGrid.x * cellSize,
                    centerGrid.y * cellSize
                );
                playerMarker.transform.SetAsLastSibling();
                return;
            }
        }

        if (playerTransform == null)
        {
            playerTransform = GameObject.FindGameObjectWithTag("PlayerBody")?.transform;
            if (playerTransform == null) return;
        }

        // RoomManager의 currentRoom 사용
        if (RoomManager.Instance == null) return;

        int currentRoomId = RoomManager.Instance.currentRoom;

        // 현재 룸에 해당하는 Boundary 찾기
        CameraBoundaryManager currentRoomBoundary = null;
        var boundaries = FindObjectsByType<CameraBoundaryManager>(FindObjectsSortMode.None);

        foreach (var boundary in boundaries)
        {
            if (boundary.roomId == currentRoomId && boundary.autoGenerateMap)
            {
                currentRoomBoundary = boundary;
                break;
            }
        }

        // 현재 룸의 Boundary를 찾았고, 이전과 다른 경우에만 맵 업데이트
        if (currentRoomBoundary != null && currentRoomBoundary != currentBoundary)
        {
            currentBoundary = currentRoomBoundary;
            MapManager.Instance.UpdateMapData(currentBoundary);
        }

        // 플레이어 마커 위치 업데이트
        if (currentBoundary != null)
        {
            Vector2Int roomLeftBottomGrid = CalculateRoomLeftBottomGridPosition(currentBoundary);

            var boxCollider = currentBoundary.GetComponent<BoxCollider2D>();
            Vector2 roomCenter = currentBoundary.transform.position + (Vector3)boxCollider.offset;
            Vector2 roomLeftBottom = new Vector2(
                roomCenter.x - boxCollider.size.x / 2f,
                roomCenter.y - boxCollider.size.y / 2f
            );

            Vector3 relativePos = playerTransform.position - (Vector3)roomLeftBottom;
            Vector2Int playerRelativeGrid = new Vector2Int(
                Mathf.FloorToInt(relativePos.x / GRID_CELL_WIDTH),
                Mathf.FloorToInt(relativePos.y / GRID_CELL_HEIGHT)
            );

            Vector2Int playerGridPos = roomLeftBottomGrid + playerRelativeGrid;

            playerMarker.rectTransform.anchoredPosition = new Vector2(
                playerGridPos.x * cellSize,
                playerGridPos.y * cellSize
            );
            playerMarker.transform.SetAsLastSibling();
        }
    }
    public void CenterOnPlayer()
    {
        if (playerMarker == null || mapContainer == null) return;

        RectTransform parent = mapContainer.parent as RectTransform;
        if (parent == null) return;

        // 1) 플레이어 마커의 "현재 위치"를 부모 로컬좌표로 구함
        Vector3 markerWorld = playerMarker.rectTransform.TransformPoint(playerMarker.rectTransform.rect.center);
        Vector3 markerLocalInParent = parent.InverseTransformPoint(markerWorld);

        // 2) 부모 Rect 중앙(로컬좌표)
        Vector2 parentCenterLocal = parent.rect.center;

        // 3) 마커가 화면 중앙에 오도록 mapContainer의 anchoredPosition만 보정
        Vector2 deltaLocal = parentCenterLocal - (Vector2)markerLocalInParent;
        mapContainer.anchoredPosition += deltaLocal;
    }

    // Room의 왼쪽 하단 Grid 좌표를 계산하는 메서드
    Vector2Int CalculateRoomLeftBottomGridPosition(CameraBoundaryManager boundary)
    {
        var boxCollider = boundary.GetComponent<BoxCollider2D>();
        if (boxCollider == null) return Vector2Int.zero;

        // Room의 중심 위치
        Vector2 roomCenter = boundary.transform.position + (Vector3)boxCollider.offset;

        // Room의 왼쪽 하단 코너 위치
        Vector2 roomLeftBottom = new Vector2(
            roomCenter.x - boxCollider.size.x / 2f,
            roomCenter.y - boxCollider.size.y / 2f
        );

        // Room의 왼쪽 하단 그리드 좌표
        return new Vector2Int(
            Mathf.FloorToInt(roomLeftBottom.x / GRID_CELL_WIDTH),
            Mathf.FloorToInt(roomLeftBottom.y / GRID_CELL_HEIGHT)
        );
    }
    // Chapel 선택 버튼들을 정리하는 메서드 추가
    private void ClearChapelSelectionButtons()
    {
        // mapContainer의 자식 중 ChapelSelectionButton 찾아서 제거
        var chapelButtons = mapContainer.GetComponentsInChildren<ChapelSelectionButton>();
        foreach (var button in chapelButtons)
        {
            if (button != null)
            {
                Destroy(button.gameObject);
            }
        }
    }

    // 맵 이동 및 줌 기능
    public void PanMap(Vector2 delta)
    {
        mapContainer.anchoredPosition += delta;
    }

    // MapUI.cs
    public void ZoomMap(float delta)
    {
        if (mapContainer == null || playerMarker == null) return;

        RectTransform parent = mapContainer.parent as RectTransform;
        if (parent == null) return;

        // (A) 줌 전: 마커의 부모-로컬 좌표 기록
        Vector3 beforeWorld = playerMarker.rectTransform.TransformPoint(playerMarker.rectTransform.rect.center);
        Vector3 beforeLocalInParent = parent.InverseTransformPoint(beforeWorld);

        // (B) 스케일 변경
        float current = mapContainer.localScale.x;
        float newScale = Mathf.Clamp(current + delta, 0.5f, 2f);
        if (Mathf.Approximately(current, newScale)) return;
        mapContainer.localScale = Vector3.one * newScale;

        // (C) 줌 후: 마커 위치가 변했을 것이므로, 바뀐 좌표를 다시 계산
        Vector3 afterWorld = playerMarker.rectTransform.TransformPoint(playerMarker.rectTransform.rect.center);
        Vector3 afterLocalInParent = parent.InverseTransformPoint(afterWorld);

        // (D) 마커가 화면에서 움직이지 않도록 앵커를 역으로 보정
        Vector2 keepMarkerFixedDelta = (Vector2)(beforeLocalInParent - afterLocalInParent);
        mapContainer.anchoredPosition += keepMarkerFixedDelta;
    }
    // MapUI.cs
    /// <summary>
    /// 맵을 기본 줌 배율로 초기화.
    /// centerOnPlayer=true면 플레이어를 화면 중앙에 놓고 스케일만 초기화.
    /// false면 플레이어 마커의 화면 위치를 유지한 채 스케일만 돌려놓음.
    /// </summary>
    public void ResetZoomToDefault(bool centerOnPlayer = true)
    {
        if (mapContainer == null) return;

        float target = Mathf.Clamp(defaultZoom, 0.5f, 2f);
        float current = mapContainer.localScale.x;

        // 변경 필요 없으면 선택 동작만
        if (Mathf.Approximately(current, target))
        {
            if (centerOnPlayer) CenterMapOnPlayer();
            return;
        }

        RectTransform parent = mapContainer.parent as RectTransform;

        if (!centerOnPlayer && playerMarker != null && parent != null)
        {
            // (1) 줌 전 마커의 부모-로컬 좌표 보관
            Vector3 beforeWorld = playerMarker.rectTransform.TransformPoint(playerMarker.rectTransform.rect.center);
            Vector3 beforeLocalInParent = parent.InverseTransformPoint(beforeWorld);

            // (2) 스케일 변경
            mapContainer.localScale = Vector3.one * target;

            // (3) 줌 후 좌표 계산
            Vector3 afterWorld = playerMarker.rectTransform.TransformPoint(playerMarker.rectTransform.rect.center);
            Vector3 afterLocalInParent = parent.InverseTransformPoint(afterWorld);

            // (4) 마커 화면 고정 보정
            Vector2 keepMarkerFixedDelta = (Vector2)(beforeLocalInParent - afterLocalInParent);
            mapContainer.anchoredPosition += keepMarkerFixedDelta;
        }
        else
        {
            // 센터 기준으로 깔끔 초기화
            mapContainer.localScale = Vector3.one * target;
            CenterMapOnPlayer();  // 기존 내부 헬퍼 활용
        }
    }
    public void CenterOnMapAnchoredPosition(Vector2 anchoredPosInMap)
    {
        if (mapContainer == null) return;

        // 부모 RectTransform
        RectTransform parent = mapContainer.parent as RectTransform;
        if (parent == null) return;

        // (1) "맵 로컬(anchored) 좌표" -> 월드 좌표 -> 부모 로컬 좌표로 환산
        Vector3 targetWorld = mapContainer.TransformPoint(new Vector3(anchoredPosInMap.x, anchoredPosInMap.y, 0f));
        Vector3 targetLocalInParent = parent.InverseTransformPoint(targetWorld);

        // (2) 부모 중앙(로컬)과의 차이를 맵 컨테이너 위치에 더해 중앙 정렬
        Vector2 parentCenterLocal = parent.rect.center;
        Vector2 deltaLocal = parentCenterLocal - (Vector2)targetLocalInParent;

        mapContainer.anchoredPosition += deltaLocal;
    }

    void OnDestroy()
    {
        mapCells.Clear();
        mapCellPool.Clear();
    }
}