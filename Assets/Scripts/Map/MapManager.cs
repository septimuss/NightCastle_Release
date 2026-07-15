using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapManager : Singleton<MapManager>
{
    private Dictionary<int, MapData> roomMapData = new Dictionary<int, MapData>();
    private const string PlayerPrefsMapKey = "MapData_Runtime";
    private const string PlayerPrefsSlotKey = "MapData_Runtime_Slot";

    void Start()
    {
        RestoreRuntimeCacheForActiveSlot();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SaveToPlayerPrefs();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // roomMapData가 현재 플레이의 권위 상태다. 매 씬마다 PlayerPrefs로 덮어쓰지 않는다.
        if (roomMapData.Count == 0) RestoreRuntimeCacheForActiveSlot();
        StartCoroutine(InitializePlayerPosition());
    }

    System.Collections.IEnumerator InitializePlayerPosition()
    {
        yield return new WaitForSeconds(0.5f);
        CheckCurrentGrid();
    }

    void CheckCurrentGrid()
    {
        if (RoomManager.Instance == null) return;

        int currentRoomId = RoomManager.Instance.currentRoom;
        if (currentRoomId == 0) return;

        var boundaries = FindObjectsByType<CameraBoundaryManager>(FindObjectsSortMode.None);
        foreach (var boundary in boundaries)
        {
            if (boundary.roomId == currentRoomId && boundary.autoGenerateMap)
            {
                UpdateMapData(boundary);
                break;
            }
        }
    }

    public void UpdateMapData(CameraBoundaryManager boundary)
    {
        if (!boundary.autoGenerateMap) return;

        int roomId = boundary.roomId;
        if (!roomMapData.ContainsKey(roomId))
        {
            roomMapData[roomId] = new MapData { roomId = roomId };
        }

        var mapData = roomMapData[roomId];
        Vector2Int roomLeftBottomGrid = CalculateRoomLeftBottomGridPosition(boundary);

        foreach (var grid in boundary.grid)
        {
            Vector2Int worldGridPos = roomLeftBottomGrid + grid.gridPosition;
            var existingGrid = mapData.gridDataList.Find(g => g.position == worldGridPos);
            if (existingGrid != null) mapData.gridDataList.Remove(existingGrid);

            var savedGrid = new SavedGridData(grid);
            savedGrid.position = worldGridPos;
            savedGrid.cellType = CellTypeCompat.Sanitize(savedGrid.cellType);
            mapData.gridDataList.Add(savedGrid);
        }

        SaveToPlayerPrefs();
        if (MapUI.Instance != null) MapUI.Instance.RefreshMap();
    }

    Vector2Int CalculateRoomLeftBottomGridPosition(CameraBoundaryManager boundary)
    {
        var boxCollider = boundary.GetComponent<BoxCollider2D>();
        if (boxCollider == null) return Vector2Int.zero;

        Vector2 roomCenter = boundary.transform.position + (Vector3)boxCollider.offset;
        Vector2 roomLeftBottom = new Vector2(
            roomCenter.x - boxCollider.size.x / 2f,
            roomCenter.y - boxCollider.size.y / 2f
        );

        return new Vector2Int(
            Mathf.FloorToInt(roomLeftBottom.x / 20f),
            Mathf.FloorToInt(roomLeftBottom.y / 11f)
        );
    }

    public List<MapData> GetAllMapData()
    {
        return new List<MapData>(roomMapData.Values);
    }

    public void UpdateCurrentChapelInMap()
    {
        if (MapUI.Instance != null)
        {
            MapUI.Instance.RefreshMap();
            Debug.Log($"맵에서 현재 성당 정보를 갱신했습니다: {DataBase.Instance.chapelSceneName}");
        }
    }

    public Vector2Int GetChapelMapPosition(string chapelSceneName)
    {
        string roomIdStr = ExtractRoomIdFromChapelName(chapelSceneName);
        if (int.TryParse(roomIdStr, out int roomId) && roomMapData.ContainsKey(roomId))
        {
            var mapData = roomMapData[roomId];
            if (mapData.gridDataList.Count > 0) return mapData.gridDataList[0].position;
        }

        return Vector2Int.zero;
    }

    private string ExtractRoomIdFromChapelName(string chapelSceneName)
    {
        if (string.IsNullOrEmpty(chapelSceneName)) return "";
        return chapelSceneName.StartsWith("EmptyChapel")
            ? chapelSceneName.Substring("EmptyChapel".Length)
            : "";
    }

    public void SyncMapAfterChapelTransmission()
    {
        UpdateCurrentChapelInMap();
        SaveMapData();
    }

    private void MigrateCellTypesInMemory(Dictionary<int, MapData> dict)
    {
        if (dict == null) return;
        foreach (var kv in dict)
        {
            var map = kv.Value;
            if (map?.gridDataList == null) continue;
            foreach (var grid in map.gridDataList)
            {
                grid.cellType = CellTypeCompat.Sanitize(grid.cellType);
            }
        }
    }

    private void SaveToPlayerPrefs()
    {
        try
        {
            MigrateCellTypesInMemory(roomMapData);
            string json = SerializeCurrentMap();
            PlayerPrefs.SetString(PlayerPrefsMapKey, json);
            PlayerPrefs.SetInt(PlayerPrefsSlotKey, SaveSlotManager.ActiveSlot);
            PlayerPrefs.Save();
        }
        catch (Exception exception)
        {
            Debug.LogError("PlayerPrefs 맵 데이터 저장 실패: " + exception.Message);
        }
    }

    private void RestoreRuntimeCacheForActiveSlot()
    {
        try
        {
            if (!PlayerPrefs.HasKey(PlayerPrefsMapKey) ||
                PlayerPrefs.GetInt(PlayerPrefsSlotKey, 0) != SaveSlotManager.ActiveSlot)
            {
                ClearRuntimeCache();
                return;
            }

            string json = PlayerPrefs.GetString(PlayerPrefsMapKey);
            var data = JsonUtility.FromJson<Serialization<MapData>>(json);
            ReplaceRoomMapData(data?.target);
            MigrateCellTypesInMemory(roomMapData);
        }
        catch (Exception exception)
        {
            Debug.LogError("PlayerPrefs 맵 데이터 로드 실패: " + exception.Message);
            roomMapData.Clear();
            ClearRuntimeCache();
        }
    }

    public void SaveMapData()
    {
        if (!TrySaveMapData(SaveSlotManager.ActiveSlot, out string error))
        {
            Debug.LogError("맵 데이터 저장 실패: " + error);
        }
    }

    public bool TrySaveMapData(int slot, out string error)
    {
        if (!TryPrepareMapSave(slot, out PendingSaveFile pending, out error)) return false;
        if (!SaveFileTransaction.TryCommit(new[] { pending }, out error)) return false;

        if (slot == SaveSlotManager.ActiveSlot) SaveToPlayerPrefs();
        return true;
    }

    public bool TryPrepareMapSave(int slot, out PendingSaveFile pending, out string error)
    {
        pending = default;
        error = null;
        if (!SaveSlotManager.IsValidSlot(slot))
        {
            error = $"유효하지 않은 세이브 슬롯입니다: {slot}";
            return false;
        }

        try
        {
            // 대상 슬롯의 과거 맵은 읽지 않는다. 현재 roomMapData만 저장한다.
            MigrateCellTypesInMemory(roomMapData);
            string json = SerializeCurrentMap();
            return SaveFileTransaction.TryPrepareText(
                SaveSlotManager.GetMapDataPath(slot),
                json,
                Encoding.UTF8,
                out pending,
                out error);
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    public void LoadMapData()
    {
        if (!TryLoadMapData(SaveSlotManager.ActiveSlot, out string error))
        {
            Debug.LogError("맵 데이터 로드 실패: " + error);
        }
    }

    public bool TryLoadMapData(int slot, out string error)
    {
        error = null;
        roomMapData.Clear();
        ClearRuntimeCache();

        try
        {
            string path = SaveSlotManager.GetMapDataPath(slot);
            SaveFileTransaction.Recover(path);
            if (!File.Exists(path)) return true;

            string json = File.ReadAllText(path, Encoding.UTF8);
            var data = JsonUtility.FromJson<Serialization<MapData>>(json);
            if (data == null || data.target == null)
                throw new InvalidDataException("맵 데이터를 해석할 수 없습니다.");

            ReplaceRoomMapData(data.target);
            MigrateCellTypesInMemory(roomMapData);
            SaveToPlayerPrefs();
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            roomMapData.Clear();
            ClearRuntimeCache();
            return false;
        }
    }

    public void RefreshRuntimeCache()
    {
        SaveToPlayerPrefs();
    }

    public void ClearMapData()
    {
        roomMapData.Clear();
        ClearRuntimeCache();
    }

    private void ReplaceRoomMapData(List<MapData> maps)
    {
        roomMapData.Clear();
        if (maps == null) return;
        foreach (var mapData in maps)
        {
            if (mapData != null) roomMapData[mapData.roomId] = mapData;
        }
    }

    private string SerializeCurrentMap()
    {
        var allMapData = new List<MapData>(roomMapData.Values);
        return JsonUtility.ToJson(new Serialization<MapData>(allMapData), true);
    }

    private void ClearRuntimeCache()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsMapKey);
        PlayerPrefs.DeleteKey(PlayerPrefsSlotKey);
        PlayerPrefs.Save();
    }
}

[Serializable]
public class Serialization<T>
{
    public List<T> target;

    public Serialization(List<T> target)
    {
        this.target = target;
    }
}
