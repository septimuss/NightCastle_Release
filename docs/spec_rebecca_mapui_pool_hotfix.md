# AGY 추가 수정 지시서: `MapUI` 자체 셀 풀링 전환 및 `ObjectPoolManager` 씬 전환 방어 보강

- **대상 저장소**: `septimuss/NightCastle_Release` (Unity)
- **증상**: 기존 세이브 데이터 로딩 후 `Chapel` → `Rebecca` 씬으로 이동해 `[전송]`을 누르면 `MapUI.CreateMapCell()` → `ObjectPoolManager.GetGo("MapPrefab")` → `ObjectPoolManager.OnTakeFromPool()`(86행)에서 `MissingReferenceException` 발생.
- **원인**: `DontDestroyOnLoad` 싱글톤인 `MapUI`가 씬 종속적인 `ObjectPoolManager`에 의존하고 있으며, 씬 언로드 시 파괴된 `ObjectPoolManager.instance`와 풀 내부의 `MapPrefab`이 정리되지 않은 채 재조회됨.
- **목표**:
  1. `MapUI`가 `ObjectPoolManager` 없이 자체 풀(`DontDestroyOnLoad` 수명 일치)로 `MapPrefab` 셀을 생성·재사용하도록 변경.
  2. `ObjectPoolManager`에 파괴 시 싱글톤 정리 및 죽은 풀 오브젝트 방어 로직을 추가해 타 시스템에서의 동일 오류 재발 방지.

## 1. 수정 대상 파일

1. `Assets/Scripts/Map/MapUI.cs`
2. `Assets/Scripts/Manager/ObjectPoolManager.cs`

## 2. 상세 구현 명세

### 2.1 `Assets/Scripts/Map/MapUI.cs` — 자체 맵 셀 풀링으로 전환

1. **프리팹 참조 및 자체 풀 필드 추가**:
   - `[Header("Map Settings")]` 영역에 `[SerializeField] private GameObject mapCellPrefab;` 추가.
   - 인스펙터 미연결 시에도 동작하도록 `Resources.Load<GameObject>("Prefabs/UI/MapPrefab")` 폴백 로더 헬퍼를 둔다.
   - 자체 풀 스택 추가:
     ```csharp
     private readonly Stack<GameObject> mapCellPool = new Stack<GameObject>();
     ```
   - `public string mapPrefabName = "MapPrefab";` 필드는 기존 인스펙터 직렬화 호환을 위해 삭제하지 않고 유지(또는 미사용 주석 처리)한다.

2. **셀 대여/반환 헬퍼 메서드 추가**:
   - `private GameObject GetOrCreateMapCell()`:
     - `mapCellPool`에서 `Pop()`하며 파괴된 오브젝트(`cell == null`)는 건너뛴다.
     - 사용 가능한 셀이 있으면 `cell.transform.SetParent(mapContainer, false); cell.SetActive(true);` 후 반환한다.
     - 풀이 비어 있으면 `EnsureMapCellPrefab()`으로 프리팹을 확보해 `Instantiate(mapCellPrefab, mapContainer, false)`로 생성해 반환한다.
   - `private void ReleaseAllMapCells()`:
     - `mapCells.Values`를 순회하며 `cell != null`이면 `cell.SetActive(false);` 처리 후 `mapCellPool.Push(cell);`한다.
     - `mapCells.Clear();`를 호출한다.
   - `private GameObject EnsureMapCellPrefab()`:
     - `if (mapCellPrefab == null) mapCellPrefab = Resources.Load<GameObject>("Prefabs/UI/MapPrefab");`
     - 여전히 `null`이면 `Debug.LogError("[MapUI] MapPrefab을 찾을 수 없습니다: Resources/Prefabs/UI/MapPrefab");` 출력 후 `null` 반환.

3. **`RefreshMap()` 수정**:
   - 기존 `ObjectPoolManager`/`PoolAble.ReleaseObject()` 호출 루프를 `ReleaseAllMapCells();`로 교체한다.

4. **`CreateMapCell(SavedGridData gridData)` 수정**:
   - 기존 `var cellObject = ObjectPoolManager.instance.GetGo(mapPrefabName, Vector3.zero);`를 `var cellObject = GetOrCreateMapCell();`로 교체한다.
   - `cellObject == null` 가드 유지, `mapCell.ResetCell()` 및 위치/크기/사이드/아이콘 세팅 로직은 기존과 동일하게 유지한다.

5. **`OnDestroy()` 수정**:
   - 기존 `poolable.ReleaseObject()` 호출을 제거하고 `mapCells.Clear(); mapCellPool.Clear();`로 정리한다 (`MapUI`가 파괴될 때 `mapContainer` 하위 셀도 함께 파괴되므로 별도 `ObjectPoolManager` 반환 불필요).

### 2.2 `Assets/Scripts/Manager/ObjectPoolManager.cs` — 파괴 참조 및 죽은 풀 오브젝트 방어

1. **`Awake()` 중복 인스턴스 조기 리턴 추가**:
   ```csharp
   private void Awake()
   {
       if (instance == null)
       {
           instance = this;
       }
       else if (instance != this)
       {
           Destroy(gameObject);
           return;
       }

       Init();
   }
   ```
   - 기존 코드에는 `else Destroy(gameObject);` 뒤 `return;`이 없어 중복 오브젝트에서도 `Init()`이 실행되는 버그가 있었음.

2. **`OnDestroy()` 정리 추가**:
   ```csharp
   private void OnDestroy()
   {
       if (instance == this)
       {
           instance = null;
       }
       objectPoolDic.Clear();
       goDic.Clear();
       IsReady = false;
   }
   ```

3. **`OnTakeFromPool()` / `OnReturnedToPool()` / `OnDestroyPoolObject()` null 가드 추가**:
   - `OnTakeFromPool(GameObject poolGo)`: `if (poolGo == null) return;` 추가.
   - `OnReturnedToPool(GameObject poolGo)`: `if (poolGo == null) return;` 추가 및 `goDic.TryGetValue(key, out var prefab)` 안전 조회로 변경.
   - `OnDestroyPoolObject(GameObject poolGo)`: `if (poolGo != null) Destroy(poolGo);`로 변경.

4. **`GetGo(string goName, Vector2 pos, Quaternion? rot)` 죽은 오브젝트 방어**:
   - 시작부에서 `if (this == null || !goDic.ContainsKey(goName))` 검사.
   - `objectPoolDic[goName].Get()`으로 꺼낸 오브젝트가 `null`(Unity Destroyed 상태)인 경우를 대비해 최대 재시도 루프(또는 유효한 오브젝트가 나올 때까지 소비 후 없으면 `CreatePooledItem()` 생성 및 `OnTakeFromPool()` 적용)를 추가한다.
   ```csharp
   public GameObject GetGo(string goName, Vector2 pos, Quaternion? rot)
   {
       if (this == null || !goDic.ContainsKey(goName))
       {
           Debug.LogFormat("{0} 이 이름이 오브젝트 풀에 없습니다.", goName);
           return null;
       }

       objectName = goName;
       objectPos = pos;
       objectRot = rot ?? goDic[goName].transform.rotation;

       var pool = objectPoolDic[goName];
       GameObject result = pool.Get();

       // 씬 언로드 등으로 이미 파괴된 풀 엔트리가 섞여 있으면 폐기하고 유효한 인스턴스 확보
       int guard = 0;
       while (result == null && guard < 128)
       {
           guard++;
           result = pool.Get();
       }

       if (result == null)
       {
           result = CreatePooledItem();
           OnTakeFromPool(result);
       }

       return result;
   }
   ```

## 3. 검증 체크리스트

1. **세이브 로드 후 즉시 전송 화면 진입**: 타이틀에서 기존 세이브 데이터를 로드 → `Chapel`에서 레베카와 대화해 `Rebecca` 씬 진입 → `[전송]` 클릭 시 `MissingReferenceException` 없이 맵 셀과 현재 예배당 마커가 정상 렌더링되는지 확인.
2. **전송 맵 반복 열기/닫기**: `Rebecca` 씬에서 `[전송] → 취소 → [전송] → 취소`를 여러 번 반복해도 `mapContainer` 하위 셀 개수가 누적 증가하지 않고(풀 재사용) 정상 표시되는지 확인.
3. **워프 후 인게임 맵 토글**: 다른 예배당으로 워프한 뒤 `Chapel` 및 일반 스테이지에서 일반 맵 열기/닫기(`ToggleMap`)가 정상 동작하는지 확인.
4. **일반 전투 풀링 회귀 확인**: 스테이지 이동 후 투사체/이펙트/적 스폰 등 기존 `ObjectPoolManager.GetGo()` 사용처에서 오류가 없는지 확인.
