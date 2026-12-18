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

    private void Awake()
    {
        EnsureChapelMoveController();
    }

    private void Start()
    {
        if (chapelSelectionPanel != null)
        {
            chapelSelectionPanel.SetActive(false);
        }
    }

    private ChapelMoveController EnsureChapelMoveController()
    {
        if (chapelMoveController == null)
        {
            chapelMoveController = GetComponent<ChapelMoveController>()
                ?? GetComponentInParent<ChapelMoveController>()
                ?? gameObject.AddComponent<ChapelMoveController>();
        }
        return chapelMoveController;
    }

    public void ShowChapelSelection()
    {
        if (MapUI.Instance == null) return;

        if (!MapUI.Instance.isMapVisible)
        {
            MapUI.Instance.ZoomMap(-1f);
            MapUI.Instance.ToggleMap();
        }

        MapUI.Instance.ShowChapelControl();

        MapUI.Instance.CenterOnWholeMap();

        chapelSelectionPanel.SetActive(true);
        isChapelSelectionActive = true;

        ClearChapelButtons();
        CreateChapelButtons();

        if (chapelButtons.Count > 0)
        {
            currentSelectedIndex = 0;
            UpdateButtonSelection();
        }

        DataBase.Instance.PauseGame(true);
        InputManager.Instance.SwitchActionMap("ChapelSelection");
    }

    public void HideChapelSelection(bool returnToMenu = true)
    {
        isChapelSelectionActive = false;
        if (chapelSelectionPanel != null)
        {
            chapelSelectionPanel.SetActive(false);
        }
        ClearChapelButtons();

        if (MapUI.Instance != null && MapUI.Instance.isMapVisible)
        {
            MapUI.Instance.CloseMapFromChapelSelection();
        }

        if (!returnToMenu)
        {
            return;
        }

        var transmissionManager = FindFirstObjectByType<TransmissionManager>();
        if (transmissionManager != null)
        {
            transmissionManager.ReturnFromMap();
        }
        else
        {
            DataBase.Instance.PauseGame(false);
            InputManager.Instance.SwitchActionMap("Player");
        }
    }

    private void CreateChapelButtons()
    {
        var allMapData = MapManager.Instance.GetAllMapData();
        var processedRooms = new HashSet<int>();

        foreach (var mapData in allMapData)
        {
            if (processedRooms.Contains(mapData.roomId)) continue;

            var emptyChapelGrids = mapData.gridDataList
                .Where(g => g.cellType == CellType.EmptyChapel)
                .ToList();

            if (emptyChapelGrids.Count == 0)
                continue;

            string waveKey = BuildChapelWaveKey(mapData.roomId);

            bool isCleared = DataBase.Instance.clearedWaves != null
                             && DataBase.Instance.clearedWaves.TryGetValue(waveKey, out bool v)
                             && v;
            bool isCurrent = string.Equals(DataBase.Instance.chapelSceneName, waveKey);
            if (!isCleared || isCurrent)
                continue;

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
        Transform marker = null;
        if (MapUI.Instance != null)
        {
            var pi = MapUI.Instance.GetType().GetField("playerMarker",
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance);
            if (pi != null)
            {
                var val = pi.GetValue(MapUI.Instance) as GameObject;
                if (val != null) marker = val.transform;
            }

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
        currentSelectedIndex = 0;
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
        string targetChapelName = selectedButton.ChapelName;
        Debug.Log($"Selected Chapel: {targetChapelName}, RoomId: {selectedButton.RoomId}");

        var moveController = EnsureChapelMoveController();
        HideChapelSelection(returnToMenu: false);
        moveController.SetTargetChapelName(targetChapelName);
        moveController.MoveToEmptyChapel();
    }

    private void UpdateButtonSelection()
    {
        for (int i = 0; i < chapelButtons.Count; i++)
        {
            chapelButtons[i].SetSelected(i == currentSelectedIndex);
        }

        if (MapUI.Instance != null && chapelButtons.Count > 0)
        {
            var selected = chapelButtons[currentSelectedIndex];
            var rt = selected.GetComponent<RectTransform>();
            if (rt != null)
            {
                MapUI.Instance.CenterOnMapAnchoredPosition(rt.anchoredPosition);
            }
        }
    }

    private static string BuildChapelWaveKey(int roomId)
    {
        return $"{CellType.EmptyChapel}{roomId}";
    }
}