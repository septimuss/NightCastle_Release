# AGY 작업 지시서: 레베카(전송) 별도 상점 씬 전환 및 Transmission 맵 복귀 개편

- **대상 저장소**: `septimuss/NightCastle_Release` (Unity)
- **목표**: 기존 상점(`Inn`, `Smith`, `Laboratory`)과 동일하게 `Chapel` 씬의 레베카(NPC)와 상호작용 시 별도 씬(`Rebecca.unity`)을 로드해 배경·캐릭터·좌측 메뉴를 처리하도록 구조를 통일한다.
- **핵심 변경 사항**:
  1. `Chapel` 씬 레베카 오브젝트를 `InteractionManager + SceneMoveController` 기반으로 전환.
  2. 별도 씬 `Rebecca.unity` 및 씬 전용 `TransmissionManager` 구조로 개편 (`ShopNpcController` 연동).
  3. `MapUI`가 플레이어 오브젝트(`PlayerBody`) 없이도 `MapManager` + `DataBase.chapelSceneName`의 실제 예배당 좌표 데이터로 현재 위치 마커를 표시하도록 수정.
  4. Transmission 맵 화면에서 취소 시 인게임 이탈이 아닌 레베카 메뉴로 복귀하도록 수정하고, 워프 확정 시 별도 씬 진입으로 정지됐던 시간·UI·스태미나·입력을 정상 복원.

## 1. 사전 코드 검토 결과 (예배당 좌표 사용 가능 여부 및 핵심 리스크)

### 예배당 좌표 데이터 사용 가능 여부
- **사용 가능함.** `MapManager`는 `DontDestroyOnLoad` 싱글톤이며 모든 탐색 구역의 `MapData` (`roomId`, 월드 그리드 `gridDataList`, `CellType.EmptyChapel`)를 메모리에 유지한다. `DataBase.Instance.chapelSceneName`(예: `"EmptyChapel1001"`) 역시 씬 전환과 무관하게 유지된다.
- `ChapelSelectionUI.CreateChapelButtons()`는 이미 `MapManager.Instance.GetAllMapData()`, `DataBase.Instance.clearedWaves`, `DataBase.Instance.chapelSceneName`만 참조하므로 별도 씬에서도 워프 대상 예배당 버튼 생성은 그대로 동작한다.

### 별도 씬 전환 시 기존 코드에서 발생하는 5가지 문제와 해결 방향

| 구분 | 문제 원인 (기존 코드) | 해결 방향 |
| :--- | :--- | :--- |
| **1. 맵 현재 위치 마커 누락** | `MapUI.UpdatePlayerPosition()`이 시작부에서 `PlayerBody`를 찾지 못하면 즉시 `return`함. 또한 `SceneManager.GetActiveScene().name == "Chapel"`만 체크해 레베카 씬에서 예배당 중심 좌표 분기를 타지 못함. | `UpdatePlayerPosition()` 최상단에서 `Chapel` 또는 `Rebecca` 씬 여부를 먼저 판별해 `DataBase.Instance.chapelSceneName` 기반 예배당 셀 평균 좌표로 `playerMarker`를 배치 후 즉시 `return`. |
| **2. 맵 취소 시 인게임 강제 복귀 및 입력 꼬임** | `ChapelSelectionUI.HideChapelSelection()`이 무조건 `transmissionManager.LeaveToGame()`을 호출함. 또한 내부에서 `MapUI.ToggleMap()`을 호출해 `InputManager.SwitchActionMap("Player")`로 강제 전환됨. | 취소(`returnToMenu: true`)와 워프 확정(`returnToMenu: false`) 경로를 분리. 맵 닫기 전용 메서드로 `Player` 액션맵 강제 전환을 방지하고, 취소 시 `TransmissionManager.ReturnFromMap()`으로 `"UI"` 액션맵 및 메뉴 포커스 복원. |
| **3. 워프 완료 후 시간·UI·조작 먹통** | `SceneMoveController.NotGameSceneMove()`가 `WorldTime.TimeStop()`, `InGameUIManager.UISetActive(false)`를 수행하지만, `ChapelMoveController.OnSceneLoadComplete()`에는 복원 코드가 없음. 또한 `ChapelMoveController`가 `Chapel.unity` 레베카 오브젝트에 붙어 있어 별도 씬에서 참조가 끊길 수 있음. | `ChapelMoveController`를 `DontDestroyOnLoad`인 `MapUI`/`ChapelSelectionUI` 측에 배치하고, `OnSceneLoadComplete()`에서 `WorldTime.StartWorldTime()`, `InGameUIManager.UISetActive(true)`, `staminaManager.SwitchStaminaRegen(true)`, `PauseGame(false)`, `InputManager` 액션맵 복원 추가. |
| **4. 난이도 변경 버튼 미노출** | `TransmissionManager.CanChangeDifficulty()`가 `SceneManager.GetActiveScene().name == "Chapel"`을 검사함. | `"Rebecca"` 씬 이름 검사로 변경. |
| **5. `Chapel` 내 레베카 대기 모션** | 기존 `TransmissionManager.EvaluateFirstTimeDialog()`가 `Chapel` 씬 레베카 `Animator`의 `pray`/`talk` 상태를 제어함. | 신규 대사 존재 여부를 표시하던 `pray`/`talk` 애니메이션 연출은 경량 컴포넌트(`RebeccaChapelVisual.cs`)로 분리해 `Chapel.unity` 레베카에 유지. |

## 2. 변경 대상 파일 목록

### 신규 생성
1. `Assets/Scenes/Rebecca.unity` — 레베카 전용 상점 씬 (`Inn.unity` 또는 `Laboratory.unity` 기반 복제 구성)
2. `Assets/Scripts/Npc/RebeccaChapelVisual.cs` — `Chapel.unity`에 배치된 레베카 스프라이트의 `pray`/`talk` 대기 애니메이션 유지용 경량 스크립트 (선택이 아닌 권장: 기존 신규 대사 알림 연출 보존)

### 기존 수정
1. `Assets/Scripts/Level/SceneMoveController.cs` — `SceneMoveType`에 `Rebecca` 추가
2. `Assets/Scripts/Manager/Parser.cs` — `rebeccaPos` 복귀 좌표 필드 추가
3. `Assets/Scripts/Map/MapUI.cs` — `UpdatePlayerPosition()` 예배당/레베카 씬 우선 분기, 예배당 중심 좌표 안전 계산, `ChapelSelection`용 맵 닫기 메서드 추가
4. `Assets/Scripts/UI/ChapelSelectionUI.cs` — 취소/확정 경로 분리, 취소 시 레베카 메뉴 복귀, `ChapelMoveController` 참조 자동 확보
5. `Assets/Scripts/Level/ChapelMoveController.cs` — 워프 완료 시 인게임 상태(시간·UI·스태미나·입력·일시정지) 복원
6. `Assets/Scripts/Npc/TransmissionManager.cs` — 별도 씬 매니저 구조로 리팩터링 (`ShopNpcController` 연동, `ReturnFromMap()`, `LeaveToChapel()`, `CanChangeDifficulty()` 수정)
7. `Assets/Scenes/Chapel.unity` — 레베카 오브젝트에서 인게임 `TransmissionManager`/`ChapelMoveController`/인게임 메뉴 UI 제거, `InteractionManager` + `SceneMoveController` 적용
8. `Assets/Resources/Prefabs/UI/MapUI.prefab` — `ChapelSelectionUI`와 `ChapelMoveController` 연결 확인 및 보정
9. `ProjectSettings/EditorBuildSettings.asset` — `Assets/Scenes/Rebecca.unity` 빌드 목록 등록

## 3. 상세 구현 명세

### 3.1 `Assets/Scripts/Level/SceneMoveController.cs`
- `enum SceneMoveType`의 **맨 마지막**에 `Rebecca`를 추가한다.
  - **주의**: Unity는 enum을 정수 인덱스로 직렬화하므로 기존 항목(`ToEmptyChapel = 0` ~ `Smith = 6`) 순서를 절대 변경하지 말고 `Rebecca = 7`로 끝에 추가한다.
- `SceneMoveDataGenerate()`의 `default:` 분기에서 `notGameSceneMove = true;` → `NotGameSceneMove()` → `LoadingSceneController.Instance.LoadScene(direction.ToString())`로 자동 연결되므로, 씬 파일명은 반드시 `Rebecca.unity`로 일치시킨다.

### 3.2 `Assets/Scripts/Manager/Parser.cs`
- 기존 상점 복귀 좌표(`innPos`, `labsPos`, `smithPos`) 아래에 레베카 복귀 좌표를 추가한다.
  ```csharp
  // chapel 내의 레베카 앞 복귀 좌표
  [System.NonSerialized]
  public Vector2 rebeccaPos = new Vector2(-4f, 3.1f);
  ```
- 작업 시 `Chapel.unity` 내 레베카 오브젝트의 실제 월드 X 좌표를 확인하고, 기존 `loadPos(-4f, 3.1f)`와 다를 경우 플레이어가 레베카 바로 앞(상호작용 트리거와 겹쳐 즉시 재진입하지 않는 안전한 위치 또는 기존 `innPos`/`labsPos`/`smithPos`와 동일한 Y=`3.1f` 기준)에 스폰되도록 X 값을 확정한다.

### 3.3 `Assets/Scripts/Map/MapUI.cs`
1. **상수/헬퍼 추가**:
   ```csharp
   private static bool IsChapelContextScene()
   {
       string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
       return activeScene == "Chapel" || activeScene == "Rebecca";
   }
   ```
2. **`UpdatePlayerPosition()` 순서 및 좌표 계산 개선**:
   - **최상단**(`playerTransform == null` 및 `RoomManager.Instance == null` 검사보다 **먼저**)에서 `IsChapelContextScene()`과 `!string.IsNullOrEmpty(DataBase.Instance.chapelSceneName)`를 검사한다.
   - `DataBase.Instance.chapelSceneName`에서 `ExtractRoomIdFromChapelName()`으로 `chapelRoomId`를 추출하고 `MapManager.Instance.GetAllMapData()`에서 해당 `roomId`의 `MapData`를 찾는다.
   - 기존 `gridDataList[0].position + gridDataList[1].position`은 셀이 1개일 때 `ArgumentOutOfRangeException` 위험이 있으므로, `EmptyChapel` 셀(없으면 `gridDataList` 전체)의 평균 좌표를 계산해 `playerMarker`를 배치한다.
     ```csharp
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
     ```
   - 이 분기에서 `return`된 이후에만 기존 `playerTransform == null` 및 `RoomManager.Instance == null` 검사를 수행한다.
3. **ChapelSelection 전용 맵 닫기 메서드 추가 (`CloseMapFromChapelSelection()`)**:
   - 기존 `ToggleMap()`의 닫기 분기는 무조건 `DataBase.Instance.PauseGame(false)`와 `InputManager.Instance.SwitchActionMap("Player")`를 실행한다.
   - `MapUI`에 `public void CloseMapFromChapelSelection()`을 추가해 `isMapVisible = false`, `StartCoroutine(FadeOut())`, `refreshCoroutine` 정지, `ShowMapControl()`만 수행하고 **액션맵 전환과 게임 일시정지 해제는 호출자(`ChapelSelectionUI` / `TransmissionManager`)가 제어**하도록 한다.
   - `ToggleMap()`의 `else` 분기에서 `chapelSelectionUI != null && chapelSelectionUI.IsChapelSelectionActive`일 때는 `chapelSelectionUI.HideChapelSelection(returnToMenu: true)`를 호출하고 즉시 `return`하도록 유지한다.
4. **맵 열기 시 액션맵 경합 방지**:
   - `ShowChapelSelection()`에서 `ToggleMap()`을 호출해 맵을 열 때 `ToggleMap()`이 먼저 `"Map"` 액션맵으로 바꾸고 직후 `ShowChapelSelection()`이 `"ChapelSelection"`으로 덮어쓰는 기존 순서는 유지되나, `RefreshMap()` 직후 호출되는 `UpdatePlayerPosition()`이 위 2번 수정 덕분에 레베카 씬에서도 정상 좌표를 찍고 `CenterMapOnPlayer()` / `CenterOnWholeMap()`이 정상 동작하게 된다.

### 3.4 `Assets/Scripts/UI/ChapelSelectionUI.cs`
1. **`ChapelMoveController` 참조 보장**:
   - `Awake()` 또는 `ConfirmSelection()`에서 `chapelMoveController == null`이면 `GetComponent<ChapelMoveController>() ?? GetComponentInParent<ChapelMoveController>() ?? gameObject.AddComponent<ChapelMoveController>()`로 자동 확보한다.
   - (`MapUI.prefab` 인스펙터에서도 `ChapelSelectionUI` 오브젝트에 `ChapelMoveController`를 직접 부착·연결해 `DontDestroyOnLoad` 수명을 보장한다.)
2. **`HideChapelSelection(bool returnToMenu = true)` 시그니처 확장**:
   - 기본 인자 `bool returnToMenu = true`로 두어 `InputManager.OnChapelCancel()`의 기존 `chapelSelectionUI.HideChapelSelection()` 호출과 100% 호환되게 한다.
   - 내부 동작:
     1. `isChapelSelectionActive = false;`
     2. `chapelSelectionPanel.SetActive(false);`
     3. `ClearChapelButtons();`
     4. `if (MapUI.Instance != null && MapUI.Instance.isMapVisible) MapUI.Instance.CloseMapFromChapelSelection();`
     5. `if (!returnToMenu) return;` (워프 확정 경로: 여기서 종료하고 `ChapelMoveController`가 씬 전환 및 복원을 담당)
     6. 취소(`returnToMenu == true`) 경로:
        ```csharp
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
        ```
3. **`ConfirmSelection()` 수정**:
   - `HideChapelSelection(returnToMenu: false);`를 호출한 뒤 `chapelMoveController.SetTargetChapelName(selectedButton.ChapelName);`과 `chapelMoveController.MoveToEmptyChapel();`을 실행한다.

### 3.5 `Assets/Scripts/Level/ChapelMoveController.cs`
- `OnSceneLoadComplete()`에서 워프 완료 후 인게임 상태를 상점 퇴장(`InnManager`/`SmithManager`/`LaboratoryManager`)과 동일하게 복원한다.
  ```csharp
  private void OnSceneLoadComplete()
  {
      DataBase.Instance.LoadFromDataBase();
      DataBase.Instance.CreatePlayerCharacter(Parser.Instance.loadPos);
      WorldTime.WorldTime.Instance.StartWorldTime();
      InGameUIManager.Instance.UISetActive(true);
      DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
      DataBase.Instance.PauseGame(false);
      InputManager.Instance.SwitchActionMap("Player");
      if (MapManager.Instance != null)
      {
          MapManager.Instance.UpdateCurrentChapelInMap();
      }
  }
  ```
- 참고: `ChapelMoveSequence()` 내 `DataBase.Instance.SaveToDataBase()`는 별도 씬(`Rebecca`)에서는 `playerController == null`이지만 `SaveToDataBase()` 내부에 `if (playerController != null)` 및 `if (statsManager != null)` 가드가 이미 있고, `SceneMoveController.NotGameSceneMove()` 진입 시점에 이미 `SaveToDataBase()`가 호출되어 있으므로 안전하다.

### 3.6 `Assets/Scripts/Npc/TransmissionManager.cs`
기존 `InnManager`, `SmithManager`, `LaboratoryManager`와 동일한 별도 상점 씬 매니저 패턴으로 리팩터링한다.

1. **제거할 인게임 전용 의존성**:
   - `InteractionManager` 참조 및 `OnInteractionTriggered` 구독/해제, `triggercollider.enabled` 제어 제거.
   - `Animator` (`pray`, `talk`) 참조 제거 (이 역할은 `RebeccaChapelVisual.cs`로 이관).
   - `rebbecaStand` 토글 제거 (별도 씬에서는 배경 + `ShopNpcController`가 상시 표시됨).
   - `using UnityEditor;` 불필요 시 제거 (빌드 오류 예방).
2. **추가할 상점 씬 공용 필드**:
   - `[SerializeField] private TMP_Text top;` (상단 타이틀 텍스트, 키가 아직 없으면 `NAME_REBECCA` 사용하거나 별도 키 `TXT_REBECCA_TOP` 추가 시 교체 가능하게 처리)
   - `[SerializeField] private ShopNpcController shopNpcController;` (모든 호출은 `shopNpcController?.SetTalking(...)`, `shopNpcController?.SetSmiling(...)`, `shopNpcController?.ResetExpression()`처럼 null-safe 처리)
   - `[SerializeField] private float waitDuration = 0.5f;` (Inn/Smith/Lab과 동일한 대화 시작 대기 시간)
3. **진입 시퀀스 (`Start()`)**:
   - `DataBase.Instance.staminaManager.SwitchStaminaRegen(false);`
   - `DataBase.Instance.PauseGame(false);` (상점 씬은 `WorldTime.TimeStop()` 상태이며 `Time.timeScale = 1f` 유지)
   - `menuBox.SetActive(false);`
   - `canvas.interactable = false;`
   - `EvaluateFirstTimeDialog();` 실행
   - 분기 로직 (기존 우선순위·1회성 기록 로직 100% 유지):
     - `pendingDialogId != 0`:
       - `EnsureInteractionRecorded(pendingDialogId);`
       - `isTransmissionActive == true` → `StartCoroutine(WaitForDialog(waitDuration, pendingDialogId, ShowTransmissionMenu));`
       - `isTransmissionActive == false` → `StartCoroutine(WaitForDialog(waitDuration, pendingDialogId, LeaveToChapel));`
     - `pendingDialogId == 0`:
       - `isTransmissionActive == true`:
         - `IsRecorded(transmissionOpendDialogId)`이면 → `ShowTransmissionMenu();`
         - 미기록이면 → `EnsureInteractionRecorded(transmissionOpendDialogId);` + `StartCoroutine(WaitForDialog(waitDuration, transmissionOpendDialogId, ShowTransmissionMenu));`
       - `isTransmissionActive == false`:
         - `StartCoroutine(WaitForDialog(waitDuration, normalDialogId, LeaveToChapel));`
4. **`WaitForDialog()` 수정**:
   - `yield return new WaitForSecondsRealtime(wait);`
   - `if (dialogId > 0) shopNpcController?.SetTalking(true);`
   - `NPCDialogManager.ShowUIDialog(dialogId, false, action, dialogContextKey);` (`pauseGame`을 다른 상점과 동일하게 `false`로 전달)
5. **`ShowTransmissionMenu()` 수정**:
   - `SetupButtonTexts();`
   - `if (difficultyButton != null) difficultyButton.gameObject.SetActive(CanChangeDifficulty());`
   - `ConfigureMenuNavigation();`
   - `canvas.interactable = true;`
   - `menuBox.SetActive(true);`
   - `transmissionButton.Select();`
   - `shopNpcController?.ResetExpression();`
6. **`CanChangeDifficulty()` 수정**:
   ```csharp
   private bool CanChangeDifficulty()
   {
       return DataBase.Instance.transmissionActive &&
           SceneManager.GetActiveScene().name == "Rebecca";
   }
   ```
7. **`OnTransmissionButtonClicked()` 및 `ReturnFromMap()` 추가**:
   - `OnTransmissionButtonClicked()`:
     - `canvas.interactable = false;`
     - `menuBox.SetActive(false);`
     - `MapUI.Instance.ShowChapelSelectionMode();`
   - `public void ReturnFromMap()`:
     - `DataBase.Instance.PauseGame(false);`
     - `InputManager.Instance.SwitchActionMap("UI");`
     - `ShowTransmissionMenu();`
     - `transmissionButton.Select();`
8. **`OnLeaveButtonClicked()` 및 `LeaveToChapel()` / `OnLeaveComplete()` 구현**:
   - `OnLeaveButtonClicked()`:
     - `canvas.interactable = false;`
     - `menuBox.SetActive(false);`
     - `shopNpcController?.SetSmiling(true);`
     - `if (byeDialogId > 0) StartCoroutine(WaitForDialog(waitDuration, byeDialogId, LeaveToChapel)); else LeaveToChapel();`
   - `public void LeaveToChapel()` (기존 `LeaveToGame()` 대체):
     - `shopNpcController?.SetTalking(false);`
     - `LoadingSceneController.Instance.LoadScene("Chapel", OnLeaveComplete);`
   - `private void OnLeaveComplete()`:
     ```csharp
     Vector2 playerPos = Parser.Instance.rebeccaPos;
     DataBase.Instance.CreatePlayerCharacter(playerPos);
     DataBase.Instance.LoadFromDataBase();
     WorldTime.WorldTime.Instance.StartWorldTime();
     InGameUIManager.Instance.UISetActive(true);
     DataBase.Instance.staminaManager.SwitchStaminaRegen(true);
     DataBase.Instance.PauseGame(false);
     InputManager.Instance.LoadCurrentActionMap();
     ```

### 3.7 `Assets/Scripts/Npc/RebeccaChapelVisual.cs` (권장 신규 스크립트)
- `Chapel.unity`의 레베카 오브젝트에서 `TransmissionManager`를 제거해도, 새로운 이벤트 대사(보스 처치, 상점 오픈 등)가 있을 때 레베카가 기도를 멈추고 플레이어를 부르는(`pray = false`, `talk` 트리거) 기존 필드 연출을 유지하기 위한 경량 컴포넌트.
- `OnEnable()`에서 `TransmissionManager`와 동일한 조건 목록(`nightBossMeet`, `IsShopOpened("inn"|"smith"|"lab")`, `IsBossDefeated("Saber"|"Assassin"|"Angel"|"Eligos"|"NightBoss")`)과 해당 Dialog ID(2100, 2200, 2300, 2400, 2500, 2600, 2700, 2800, 2900)를 `DataBase.Instance.interactions`와 대조해 미출력 대사가 있으면 `animator.SetBool("pray", false); animator.SetTrigger("talk");`, 없으면 `animator.SetBool("pray", true);`를 설정한다.
- (선택) 조건 목록과 ID가 중복되지 않도록 `TransmissionManager`와 공용 정적 헬퍼 또는 ScriptableObject/상수 테이블로 공유해도 무방하다.

## 4. Unity 씬·프리팹·빌드 설정 작업

### 4.1 신규 씬 `Assets/Scenes/Rebecca.unity` 구성
1. `Assets/Scenes/Laboratory.unity` 또는 `Assets/Scenes/Inn.unity`를 복제해 `Assets/Scenes/Rebecca.unity`로 저장한다.
2. 기존 상점 매니저(`LaboratoryManager` 또는 `InnManager`)를 제거하고 `TransmissionManager`를 부착한다.
3. **레이아웃 구조 (기존 상점 3종과 통일)**:
   - **우측 캐릭터**: `Character` 오브젝트에 `ShopNpcController` 배치 (320×180 픽셀 퍼펙트 Stretch-All 구조). 레베카 전용 320×180 배경/캐릭터/오버레이 스프라이트가 준비되기 전이라면 기존 `Assets/Resources/Images/Cutscene/rebecca_stand_re.png`(또는 `rebecca_stand.png`)를 임시 스탠딩 이미지로 연결하고, `ShopNpcController`의 오버레이 슬롯은 비워 둔다(null-safe 동작).
   - **좌측 메뉴 (`menuBox`)**: 버튼 4개 배치 및 `TransmissionManager` 연결
     - `transmissionButton` (`OnClick` → `TransmissionManager.OnTransmissionButtonClicked`)
     - `talkButton` (`OnClick` → `TransmissionManager.OnTalkButtonClicked`)
     - `difficultyButton` (`OnClick` → `TransmissionManager.OnDifficultyButtonClicked`, `Awake`에서 리스너 자동 연결되므로 Inspector 중복 연결 주의!)
     - `leaveButton` (`OnClick` → `TransmissionManager.OnLeaveButtonClicked`)
4. **Dialog ID 인스펙터 값 이관 (`Chapel.unity` 기존 값 그대로 유지)**:

| 필드명 | 값 | 비고 |
| :--- | :---: | :--- |
| `dialogContextKey` | `"Rebecca"` | 기존 값 유지 |
| `waitDuration` | `0.5` | `Inn`/`Smith`/`Lab` 기준 통일 |
| `nightBossMeetDialogId` | `2100` | 최초 1회 |
| `transmissionOpendDialogId` | `2020` | 전송 최초 안내 |
| `innOpendDialogId` | `2200` | 여관 오픈 |
| `smithOpendDialogId` | `2300` | 대장간 오픈 |
| `labOpendDialogId` | `2400` | 연구소 오픈 |
| `saberOpendDialogId` | `2500` | 세이버 처치 |
| `assassinOpendDialogId` | `2600` | 어쌔신 처치 |
| `angelOpendDialogId` | `2700` | 엔젤 처치 |
| `eligosOpendDialogId` | `2800` | 엘리고스 처치 |
| `nightbossOpendDialogId` | `2900` | 나이트보스 처치 |
| `normalDialogId` | `2000` | `transmissionActive == false` 일반 대사 |
| `talkDialogId` | `2020` | 메뉴 [대화] 버튼 |
| `byeDialogId` | `0` | 0이면 대사 없이 즉시 `Chapel` 복귀 |

### 4.2 `Assets/Scenes/Chapel.unity` 수정
1. 레베카 오브젝트(`Sprite` 및 하위 인게임 UI)에서 아래 항목을 정리한다:
   - `TransmissionManager` 컴포넌트 제거
   - `ChapelMoveController` 컴포넌트 제거
   - 기존 인게임 레베카 전용 `Canvas` / `menuBox` / `rebbecaStand` 오브젝트 제거
2. 레베카 오브젝트에 다른 상점(`gate`)과 동일하게 컴포넌트를 구성한다:
   - `InteractionManager` 유지 (`id = 0`, `instantType = false`, `loop = false` 또는 `true`, `disappear = false`, `pauseGame = true`)
   - `SceneMoveController` 추가 → `direction = SceneMoveType.Rebecca`, `interactionManager` 연결
   - `RebeccaChapelVisual` 추가 (기도/대화 대기 애니메이션 유지)

### 4.3 `Assets/Resources/Prefabs/UI/MapUI.prefab` & `EditorBuildSettings.asset`
1. `MapUI.prefab` 내부의 `ChapelSelectionUI` 오브젝트에 `ChapelMoveController`가 부착·연결되어 있는지 확인하고, 미연결 시 부착 후 `ChapelSelectionUI.chapelMoveController` 필드에 연결한다.
2. `ProjectSettings/EditorBuildSettings.asset`에 `Assets/Scenes/Rebecca.unity`를 활성화(`enabled: 1`) 상태로 추가한다. (기존 `Inn`/`Smith`/`Laboratory` 인근 배치 권장)

## 5. 검증 체크리스트 (QA 시나리오)

1. **진입/퇴장 기본 흐름**: `Chapel`에서 레베카와 상호작용 시 `Rebecca` 씬이 로드되고, `[나가기]` 선택 시 `Chapel` 씬의 `Parser.Instance.rebeccaPos` 위치에 플레이어가 정상 스폰되며 `WorldTime`·인게임 HUD·스태미나 재생·`Player` 조작이 모두 정상 복원되는지 확인.
2. **전송 미해금 상태(`transmissionActive == false`)**: 레베카와 상호작용해 `Rebecca` 씬 진입 시 `normalDialogId(2000)`(또는 미출력 최초 달성 대사) 출력 후 메뉴 없이 자동으로 `Chapel` 씬으로 복귀하는지 확인.
3. **최초 달성 대사 우선순위**: 보스 처치/상점 해금 직후 `Chapel`에서 레베카가 `talk` 대기 모션을 취하고, `Rebecca` 씬 진입 시 해당 대사가 1회만 출력된 뒤 `interactions`에 기록되어 재진입 시 중복 출력되지 않는지 확인.
4. **전송 맵 현재 위치 마커**: `Rebecca` 씬에서 `[전송]` 클릭 시 `MapUI`가 열리고, `PlayerBody`가 없는 씬임에도 현재 활성 예배당(`DataBase.Instance.chapelSceneName`)의 실제 맵 그리드 중앙에 `playerMarker`가 정확히 표시되는지 확인 (`NullReferenceException` / `ArgumentOutOfRangeException` 없음).
5. **전송 맵 취소 → 레베카 메뉴 복귀**: 전송 맵 화면에서 취소 키(`ChapelSelection/Cancle`) 입력 시 맵이 닫히고 `Chapel`로 나가지 않고 **레베카 메인 메뉴로 복귀**하며, `"UI"` 액션맵 및 `transmissionButton` 포커스가 살아 있어 방향키/확인/취소가 정상 동작하는지 확인.
6. **전송 맵 취소 반복 테스트**: `[전송] → 취소 → [전송] → 취소`를 3회 이상 반복해도 맵 셀·예배당 버튼 중복 생성이나 입력 잠김이 없는지 확인.
7. **워프 확정 흐름**: 전송 맵에서 다른 해금된 예배당을 선택·확정 시 `DataBase.Instance.chapelSceneName`이 대상 예배당으로 갱신되고 `Chapel` 씬이 로드되며, `WorldTime`·인게임 HUD·스태미나·`Player` 조작이 정상 복원되고 맵에서도 현재 예배당 아이콘이 갱신되는지 확인.
8. **해금된 타 예배당이 0개인 경우**: 현재 예배당 외 워프 가능한 예배당이 없을 때 `[전송]` 진입 후 취소 키로 안전하게 레베카 메뉴로 복귀하는지 확인.
9. **난이도 변경 버튼**: `Rebecca` 씬에서 `transmissionActive == true`일 때 `difficultyButton`이 정상 표시되고, 클릭 시 `DifficultySelectionUI`가 열리며 확정/취소 후 레베카 메뉴로 돌아와 `difficultyButton`에 포커스가 복원되는지 확인 (`Awake` + Inspector 중복 리스너로 2회 호출되지 않는지 포함).
10. **대화 버튼**: `[대화]` 선택 시 `talkDialogId(2020)` 출력 후 `ShopNpcController` 입 모양이 정지하고 레베카 메인 메뉴로 정상 복귀하는지 확인.
