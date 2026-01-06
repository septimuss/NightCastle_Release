using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapManager : Singleton<MapManager>
{
    private Dictionary<int, MapData> roomMapData = new Dictionary<int, MapData>();  // roomId를 키로 사용
    private string mapFilePath = "/mapdata.json";
    private const string PLAYERPREFS_MAP_KEY = "MapData_Runtime";

    void Start()
    {
        // PlayerPrefs에서 맵 데이터 로드
        LoadFromPlayerPrefs();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        // 종료 시 PlayerPrefs에 저장
        SaveToPlayerPrefs();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 씬 로드 시 PlayerPrefs에서 데이터 다시 로드
        LoadFromPlayerPrefs();
        StartCoroutine(InitializePlayerPosition());
    }

    System.Collections.IEnumerator InitializePlayerPosition()
    {
        yield return new WaitForSeconds(0.5f);  // 플레이어 생성 대기
        CheckCurrentGrid();
    }

    void CheckCurrentGrid()
    {
        // RoomManager의 현재 방 정보를 사용
        if (RoomManager.Instance == null) return;

        int currentRoomId = RoomManager.Instance.currentRoom;
        if (currentRoomId == 0) return; // 0은 유효하지 않은 방 ID라고 가정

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
        // autoGenerateMap이 false면 맵 데이터 생성하지 않음
        if (!boundary.autoGenerateMap) return;

        int roomId = boundary.roomId;

        if (!roomMapData.ContainsKey(roomId))
        {
            roomMapData[roomId] = new MapData { roomId = roomId };
        }

        var mapData = roomMapData[roomId];

        // Room의 왼쪽 하단 Grid 좌표 계산
        Vector2Int roomLeftBottomGrid = CalculateRoomLeftBottomGridPosition(boundary);

        // 기존 데이터 업데이트 또는 새로 추가
        foreach (var grid in boundary.grid)
        {
            // 실제 월드 Grid 좌표 = Room 왼쪽 하단 Grid 좌표 + 상대 좌표
            Vector2Int worldGridPos = roomLeftBottomGrid + grid.gridPosition;

            var existingGrid = mapData.gridDataList.Find(g => g.position == worldGridPos);
            if (existingGrid != null)
            {
                mapData.gridDataList.Remove(existingGrid);
            }

            // SavedGridData로 변환할 때 실제 월드 좌표 저장
            var savedGrid = new SavedGridData(grid);
            savedGrid.position = worldGridPos;
            savedGrid.cellType = CellTypeCompat.Sanitize(savedGrid.cellType); // 추가
            mapData.gridDataList.Add(savedGrid);
        }
        // PlayerPrefs에 즉시 저장
        SaveToPlayerPrefs();
        // MapUI 업데이트
        if (MapUI.Instance != null)
        {
            MapUI.Instance.RefreshMap();
        }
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
            Mathf.FloorToInt(roomLeftBottom.x / 20f),
            Mathf.FloorToInt(roomLeftBottom.y / 11f)
        );
    }
    // 모든 Room의 맵 데이터를 반환
    public List<MapData> GetAllMapData()
    {
        return new List<MapData>(roomMapData.Values);
    }
    // MapManager.cs에 추가할 코드

    // 현재 성당 정보를 맵과 연동하는 메서드
    public void UpdateCurrentChapelInMap()
    {
        // 현재 설정된 성당 정보를 기반으로 맵 UI 갱신
        if (MapUI.Instance != null)
        {
            MapUI.Instance.RefreshMap();
            Debug.Log($"맵에서 현재 성당 정보를 갱신했습니다: {DataBase.Instance.chapelSceneName}");
        }
    }

    // 특정 성당의 맵 위치 정보를 가져오는 메서드
    public Vector2Int GetChapelMapPosition(string chapelSceneName)
    {
        // chapelSceneName에서 roomId 추출
        string roomIdStr = ExtractRoomIdFromChapelName(chapelSceneName);

        if (int.TryParse(roomIdStr, out int roomId))
        {
            // 해당 room의 맵 데이터 찾기
            if (roomMapData.ContainsKey(roomId))
            {
                var mapData = roomMapData[roomId];
                if (mapData.gridDataList.Count > 0)
                {
                    // 첫 번째 그리드의 위치 반환 (성당은 보통 하나의 그리드)
                    return mapData.gridDataList[0].position;
                }
            }
        }

        return Vector2Int.zero;
    }

    // chapelSceneName에서 roomId 추출 (MapUI의 메서드와 동일)
    private string ExtractRoomIdFromChapelName(string chapelSceneName)
    {
        if (string.IsNullOrEmpty(chapelSceneName)) return "";

        // "EmptyChapel1001" -> "1001" 추출
        if (chapelSceneName.StartsWith("EmptyChapel"))
        {
            return chapelSceneName.Substring("EmptyChapel".Length);
        }

        return "";
    }

    // 성당 전송 후 맵 상태 동기화
    public void SyncMapAfterChapelTransmission()
    {
        // 현재 성당 정보를 맵에 반영
        UpdateCurrentChapelInMap();

        // 맵 데이터 저장
        SaveMapData();
    }
    private void MigrateCellTypesInMemory(Dictionary<int, MapData> dict)
    {
        if (dict == null) return;
        foreach (var kv in dict)
        {
            var map = kv.Value;
            if (map?.gridDataList == null) continue;
            foreach (var g in map.gridDataList)
            {
                g.cellType = CellTypeCompat.Sanitize(g.cellType);
            }
        }
    }
    // PlayerPrefs에 저장
    void SaveToPlayerPrefs()
    {
        try
        {
            // 저장 직전 보정(옵션)
            MigrateCellTypesInMemory(roomMapData);
            var allMapData = new List<MapData>(roomMapData.Values);
            string json = JsonUtility.ToJson(new Serialization<MapData>(allMapData), true);
            PlayerPrefs.SetString(PLAYERPREFS_MAP_KEY, json);
            PlayerPrefs.Save();
        }
        catch (System.Exception e)
        {
            Debug.LogError("PlayerPrefs 맵 데이터 저장 실패: " + e.Message);
        }
    }
    // PlayerPrefs에서 로드
    void LoadFromPlayerPrefs()
    {
        try
        {
            if (PlayerPrefs.HasKey(PLAYERPREFS_MAP_KEY))
            {
                string json = PlayerPrefs.GetString(PLAYERPREFS_MAP_KEY);
                var data = JsonUtility.FromJson<Serialization<MapData>>(json);

                roomMapData.Clear();
                foreach (var mapData in data.target)
                {
                    roomMapData[mapData.roomId] = mapData;
                }
                //로드 직후 보정
                MigrateCellTypesInMemory(roomMapData);
                // (선택) JSON 정화
                SaveToPlayerPrefs();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("PlayerPrefs 맵 데이터 로드 실패: " + e.Message);
        }
    }
    public void SaveMapData()
    {
        try
        {
            // 먼저 PlayerPrefs의 최신 데이터를 로드
            LoadFromPlayerPrefs();
            // 파일 저장 직전 보정(옵션)
            MigrateCellTypesInMemory(roomMapData);
            var allMapData = new List<MapData>(roomMapData.Values);
            string json = JsonUtility.ToJson(new Serialization<MapData>(allMapData), true);
            System.IO.File.WriteAllText(Application.persistentDataPath + mapFilePath, json);
        }
        catch (System.Exception e)
        {
            Debug.LogError("맵 데이터 저장 실패: " + e.Message);
        }
    }

    public void LoadMapData()
    {
        try
        {
            string path = Application.persistentDataPath + mapFilePath;
            if (System.IO.File.Exists(path))
            {
                string json = System.IO.File.ReadAllText(path);
                var data = JsonUtility.FromJson<Serialization<MapData>>(json);

                roomMapData.Clear();
                foreach (var mapData in data.target)
                {
                    roomMapData[mapData.roomId] = mapData;
                }
                // 파일 로드 직후 보정
                MigrateCellTypesInMemory(roomMapData);
                // 정화 저장(파일/PP 둘 다)
                SaveToPlayerPrefs();
                SaveMapData();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("맵 데이터 로드 실패: " + e.Message);
        }
    }
    // 맵 데이터 초기화 (새 게임 시작 시 호출)
    public void ClearMapData()
    {
        roomMapData.Clear();
        PlayerPrefs.DeleteKey(PLAYERPREFS_MAP_KEY);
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