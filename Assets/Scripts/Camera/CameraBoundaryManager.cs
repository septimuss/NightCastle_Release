using Cinemachine;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.SceneManagement;


// 셀의 각 변에 대한 타입 정의
public enum SideType
{
    Wall,       // 벽 (이동 불가)
    Open,       // 열린 공간 (이동 가능)
    Door,       // 문 (이동 가능, 방 연결)
    Device,      // 장치로 제어되는 벽
    DayTime,        // 시간으로 제어되는 벽 (낮에 열림)
    NightTime,        // 시간으로 제어되는 벽 (밤에 열림)
    Breakable     // 파괴 가능한 벽
}
public enum CellType
{
    Normal,
    Chapel,
    EmptyChapel,
    Boss,
    Device,
    Hospital,
    [Obsolete("Deprecated. Remapped to None at runtime.")]
    DayTime,
    [Obsolete("Deprecated. Remapped to None at runtime.")]
    NightTime,
    None
}
[System.Serializable]
public class GridData
{
    public CellType cellType = CellType.Normal;
    public Vector2Int gridPosition; // boundary 내부에서의 해당 그리드 좌표
    public SideType northSide = SideType.Wall;
    public SideType southSide = SideType.Wall;
    public SideType eastSide = SideType.Wall;
    public SideType westSide = SideType.Wall;
}
public class CameraBoundaryManager : MonoBehaviour
{
    [SerializeField] private GameObject vrCameraObj;
    [SerializeField] public int roomId;
    [SerializeField] public bool autoGenerateMap = true; // 맵 자동 생성 여부 설정
    [SerializeField] public GridData[] grid;
    private CinemachineVirtualCamera vrCamera;
    private CinemachineImpulseListener listener;

    private void Awake()
    {
        vrCamera = vrCameraObj.GetComponent<CinemachineVirtualCamera>();
        listener = vrCamera.GetComponent<CinemachineImpulseListener>();
        SanitizeGridCellTypes();
    }
    private void SanitizeGridCellTypes()
    {
        if (grid == null) return;
        for (int i = 0; i < grid.Length; i++)
            grid[i].cellType = CellTypeCompat.Sanitize(grid[i].cellType);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("RoomTrigger"))
        {
            // autoGenerateMap이 true인 경우만 처리
            if (RoomManager.Instance != null && autoGenerateMap)
            {
                RoomManager.Instance.RegisterBoundary(this);
                MapManager.Instance.UpdateMapData(this);
            }
            var player = GameObject.FindGameObjectWithTag("PlayerBody");
            vrCamera.Follow = player.transform;
            vrCameraObj.SetActive(true);
            vrCamera.Priority = 10;
            VRCameraShakeManager.Instance.impulseListener = listener;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("RoomTrigger"))
        {
            if (RoomManager.Instance != null && autoGenerateMap)
            {
                vrCamera.Priority = 0;
                RoomManager.Instance.UnregisterBoundary(this);
            }
            else
            {
                vrCamera.Priority = 0;
            }
        }
    }
    public float DistanceToPlayer()
    {
        var player = GameObject.FindGameObjectWithTag("PlayerBody");
        if (player == null) return float.MaxValue;

        return Vector2.Distance(transform.position, player.transform.position);
    }
    // 이 Boundary의 그리드 정보를 반환하는 헬퍼 메서드
    public Vector2Int GetGridDimensions()
    {
        var boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null) return Vector2Int.zero;

        return new Vector2Int(
            Mathf.RoundToInt(boxCollider.size.x / 20f),
            Mathf.RoundToInt(boxCollider.size.y / 11f)
        );
    }
#if UNITY_EDITOR
    // 디버그용 - 인스펙터에서 그리드 크기 표시
    void OnValidate()
    {
        var dimensions = GetGridDimensions();
        if (dimensions != Vector2Int.zero)
        {
            name = $"Room{roomId}_{dimensions.x}x{dimensions.y}";
        }
        // 기존 OnValidate 로직 뒤에 추가하여
        // 인스펙터에서 잘못 설정된 값도 즉시 None으로 정리
        SanitizeGridCellTypes();
    }
    // 디버그용 - Room의 그리드 정보 확인
#endif
    void OnDrawGizmos()
    {
        var boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null || grid == null) return;

        Vector2 roomCenter = transform.position + (Vector3)boxCollider.offset;
        Vector2 roomLeftBottom = new Vector2(
            roomCenter.x - boxCollider.size.x / 2f,
            roomCenter.y - boxCollider.size.y / 2f
        );

        // 왼쪽 하단 기준점 표시
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(roomLeftBottom, 0.5f);

        // 각 Grid 셀 표시
        foreach (var gridData in grid)
        {
            Vector2 cellWorldPos = roomLeftBottom + new Vector2(
                gridData.gridPosition.x * 20f + 10f,  // 셀 중앙
                gridData.gridPosition.y * 11f + 5.5f   // 셀 중앙
            );

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(cellWorldPos, new Vector3(20f, 11f, 0f));

            // Grid 좌표 텍스트 표시
#if UNITY_EDITOR
            UnityEditor.Handles.Label(cellWorldPos, gridData.gridPosition.ToString());
#endif
        }
    }
    private void OnDestroy()
    {
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.UnregisterBoundary(this);
        }
    }
}
