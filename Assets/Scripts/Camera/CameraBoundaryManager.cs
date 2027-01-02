using Cinemachine;
using System;
using System.Collections.Generic;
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

    // Scene objects register themselves. Do not search the hierarchy or all active cameras per load.
    private static readonly HashSet<CameraBoundaryManager> enabledRooms = new HashSet<CameraBoundaryManager>();
    internal static IEnumerable<CameraBoundaryManager> EnabledRooms => enabledRooms;
    private void OnEnable() => enabledRooms.Add(this);

    private Collider2D area;
    private RoomManager owner;
    private PlayerController tracked;
    private readonly HashSet<Collider2D> contacts = new HashSet<Collider2D>();

    internal CinemachineVirtualCamera View => vrCamera;
    internal Vector2 Center => area && area.enabled ? (Vector2)area.bounds.center : (Vector2)transform.position;

    private void Awake()
    {
        // Room.prefab merges its box into a polygon. The source box no longer owns a physics shape.
        var box = GetComponent<BoxCollider2D>();
        area = box && box.composite ? box.composite : box;
        if (vrCameraObj) vrCamera = vrCameraObj.GetComponent<CinemachineVirtualCamera>();
        if (vrCamera) listener = vrCamera.GetComponent<CinemachineImpulseListener>();
        else Debug.LogWarning($"[Room] Missing virtual camera: {gameObject.scene.name}/{name}", this);
        SanitizeGridCellTypes();
    }

    private void SanitizeGridCellTypes()
    {
        if (grid == null) return;
        for (int i = 0; i < grid.Length; i++)
            grid[i].cellType = CellTypeCompat.Sanitize(grid[i].cellType);
    }

    // Use only the new player's own colliders. Do not guess from another scene's tag.
    internal bool Seed(PlayerController player, Collider2D[] probes, RoomManager manager)
    {
        if (!isActiveAndEnabled || !area || !area.enabled || !area.gameObject.activeInHierarchy)
            return false;
        bool hit = false;
        foreach (var probe in probes)
        {
            if (!probe || !probe.enabled || !probe.gameObject.activeInHierarchy ||
                !probe.CompareTag("RoomTrigger") ||
                Physics2D.GetIgnoreLayerCollision(area.gameObject.layer, probe.gameObject.layer) ||
                Physics2D.GetIgnoreCollision(area, probe)) continue;
            var result = area.Distance(probe);
            if (!result.isValid || !result.isOverlapped) continue;
            Attach(player, probe, manager);
            hit = true;
        }
        return hit;
    }

    private void Attach(PlayerController player, Collider2D probe, RoomManager manager)
    {
        if (!manager || !player || player.gameObject.scene != gameObject.scene) return;
        if (tracked != player || owner != manager) Release();
        tracked = player;
        owner = manager;
        contacts.Add(probe);
        owner.Track(this, player);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isActiveAndEnabled || !collision.CompareTag("RoomTrigger")) return;
        var player = collision.GetComponentInParent<PlayerController>();
        if (player) Attach(player, collision, RoomManager.Instance);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (contacts.Remove(collision) && contacts.Count == 0) Release();
    }

    private void OnDisable()
    {
        enabledRooms.Remove(this);
        Release();
    }

    private void Release()
    {
        contacts.Clear();
        var previous = owner;
        tracked = null;
        owner = null;
        if (previous) previous.UnregisterBoundary(this);
    }

    internal bool HasContact(PlayerController pc)
    {
        if (!pc || tracked != pc || !isActiveAndEnabled || (area && !area.enabled)) return false;
        contacts.RemoveWhere(CullContact);
        return contacts.Count > 0;
    }

    private static readonly Predicate<Collider2D> CullContact = InvalidContact;
    private static bool InvalidContact(Collider2D c) => !c || !c.enabled || !c.gameObject.activeInHierarchy;

    internal bool Contains(Vector2 point) => area && area.enabled && area.OverlapPoint(point);

    internal void Bind(Transform target, bool cut)
    {
        if (!vrCamera || !target || vrCamera.Priority >= 10000) return;
        vrCamera.Follow = target;
        if (cut) vrCamera.PreviousStateIsValid = false;
        if (!vrCameraObj.activeSelf) vrCameraObj.SetActive(true);
        vrCamera.Priority = 10;
        vrCamera.MoveToTopOfPrioritySubqueue();
        var shake = VRCameraShakeManager.Instance;
        if (shake) shake.impulseListener = listener;
    }

    internal void Lower()
    {
        // Preserve higher priority scripted cameras (e.g. the opening cutscene).
        if (vrCamera && vrCamera.Priority == 10) vrCamera.Priority = 0;
    }

    public float DistanceToPlayer()
    {
        return tracked ? Vector2.Distance(Center, tracked.transform.position) : float.MaxValue;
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
}
