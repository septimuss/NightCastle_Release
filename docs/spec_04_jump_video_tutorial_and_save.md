# SPEC 04: 점프 구간 시범 영상 및 세이브 데이터 연동

- **선행 의존**: `SPEC_01_TUTORIAL_CORE_AND_INPUT_GATE.md`
- **목표**: 점프 구간 출발 발판 앞 트리거 진입 시 게임을 일시정지하고 무음 시범 영상을 1회 재생한 뒤, 종료 후 새 확인 입력으로 복귀하는 시스템과 세이브 슬롯별 시청 기록 저장을 구현한다.
- **리소스 범위**: 최종 점프 영상(`VideoClip`, 3~5초 무음 MP4/H.264)은 사용자가 추후 Inspector에 연결한다. 코드에서는 클립이 비어 있거나 오류가 나도 안전하게 복구되도록 구현한다.
- **제외 범위**: 코요테 타이머, 점프 판정/물리 변경, `JumpTutorial` 전용 클래스, 도착 트리거, 착지 성공 검사, 실시간 가이드, 재도전 안내, 별도 실습 완료 기록은 **절대 구현하지 않는다**.

---

## 1. 파일 구성

### 신규 생성 (`Assets/Scripts/Tutorial/`)
1. `Assets/Scripts/Tutorial/TutorialTrigger.cs`
2. `Assets/Scripts/Tutorial/TutorialVideoUI.cs`

### 기존 수정
1. `Assets/Scripts/UI/InGameUIManager.cs` — `TutorialVideoUI` 참조 필드/프로퍼티 추가
2. `Assets/Scripts/Manager/InputManager.cs` — `OnConfirm` 최상단에 `TutorialVideoUI` 확인 입력 위임 추가 (영상 활성 중 다른 입력 차단)
3. `Assets/Scripts/Data/SaveData.cs` — `public List<string> saveShownTutorialIds;` 추가
4. `Assets/Scripts/Manager/DataBase.cs` — `shownTutorialIds` 런타임 상태, 조회/기록 API, `ResetGameData` / `CreateSaveData` / `ApplySaveData` 연동

---

## 2. 상세 구현 명세

### 2.1 `SaveData.cs` & `DataBase.cs` (시청 기록 영속화)
- **`SaveData.cs`**:
  - `public List<string> saveShownTutorialIds;` 필드 추가 (기존 `save...` 네이밍 컨벤션 준수).
- **`DataBase.cs`**:
  - 런타임 컬렉션: `public HashSet<string> shownTutorialIds = new HashSet<string>();`
  - 헬퍼 메서드 2개 추가:
    - `public bool HasShownTutorial(string tutorialId) => !string.IsNullOrEmpty(tutorialId) && shownTutorialIds != null && shownTutorialIds.Contains(tutorialId);`
    - `public void MarkTutorialShown(string tutorialId)` — `string.IsNullOrEmpty(tutorialId)` 무시, `shownTutorialIds.Add(tutorialId);`
  - **`ResetGameData()`**: `shownTutorialIds.Clear();` 추가 (새 게임 / 다른 슬롯 독립성 보장).
  - **`CreateSaveData()`**: `savedata.saveShownTutorialIds = new List<string>(shownTutorialIds);` 추가.
  - **`ApplySaveData(SaveData savedata)`**:
    ```csharp
    shownTutorialIds = savedata.saveShownTutorialIds != null
        ? new HashSet<string>(savedata.saveShownTutorialIds)
        : new HashSet<string>();
    ```
    (구버전 세이브 JSON에 필드가 없거나 `null`이어도 예외 없이 빈 집합으로 처리.)
  - **주의**: 영상 시청 직후 `SaveToJson()`을 강제 호출하지 않는다. (플레이어가 저장하기 전에 종료하면 다음 로드 시 다시 볼 수 있는 것이 정상 사양이다.)

### 2.2 `TutorialVideoUI.cs`
- **Inspector 노출 필드**:
  - `[SerializeField] private GameObject rootPanel;` (암전 배경 + 영상 프레임 컨테이너)
  - `[SerializeField] private Image dimBackground;` (반투명 검은 배경, `raycastTarget = true`로 뒤쪽 클릭 차단)
  - `[SerializeField] private RawImage videoRawImage;`
  - `[SerializeField] private AspectRatioFitter aspectRatioFitter;` (`AspectMode.FitInParent`로 원본 비율 유지)
  - `[SerializeField] private VideoPlayer videoPlayer;`
  - `[SerializeField] private TMP_Text confirmPromptText;` (영상 종료 후에만 표시할 간단한 확인 키 안내, 예: `[Confirm]` — 영상 재생 중에는 숨김. 영상 위 기술 설명/타이밍 표시는 절대 넣지 않음)
  - `[SerializeField] private float prepareTimeoutSeconds = 5f;`
- **VideoPlayer 필수 설정 (코드에서 강제 보정)**:
  - `videoPlayer.playOnAwake = false;`
  - `videoPlayer.isLooping = false;`
  - `videoPlayer.audioOutputMode = VideoAudioOutputMode.None;` (완전 무음)
  - `videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;` (`Time.timeScale == 0`에서도 정상 재생)
  - `videoPlayer.renderMode = VideoRenderMode.RenderTexture;`
- **RenderTexture 동적 관리**:
  - 영상 `prepareCompleted` 시 `videoPlayer.width` × `videoPlayer.height`(0이면 1280×720 폴백)로 `RenderTexture`를 생성해 `videoPlayer.targetTexture` 및 `videoRawImage.texture`에 할당하고 `aspectRatioFitter.aspectRatio = (float)w / h`를 갱신한다.
  - 종료/파괴 시 기존 `RenderTexture`를 `Release()` 및 `Destroy()`해 메모리 누수를 방지한다.
- **재생 상태 머신 (`Play(string tutorialId, VideoClip clip, Action<bool> onClosed)`)**:
  - 상태: `Idle` → `Preparing` → `Playing` → `WaitingConfirm` → `Idle`
  - **사전 검증**: `clip == null`이면 경고 로그 후 즉시 `onClosed?.Invoke(false)` 호출(화면·입력·일시정지 변경 없음, 시청 기록 남기지 않음).
  - **진입 처리**:
    - `TutorialManager.Instance.TryBeginSession(TutorialSessionType.VideoDemo)` 확인 (실패 시 중단).
    - 이전 상태 스냅샷 저장:
      - `previousTimeScale = Time.timeScale;`
      - `previousActionMapName = InputManager.Instance.playerInput?.currentActionMap?.name;`
    - `DataBase.Instance.PauseGame(true);`
    - `InputManager.Instance.SwitchActionMap("UI");`
    - `TutorialManager.Instance.InputGate.SetGate(TutorialAllowedInput.UiConfirm);`
    - `rootPanel.SetActive(true);`, `confirmPromptText` 숨김.
    - `prepareCompleted`, `loopPointReached`, `errorReceived` 이벤트 구독 후 `videoPlayer.Prepare()` 실행 + `prepareTimeoutSeconds` 타임아웃 코루틴 시작 (`Time.unscaledDeltaTime` 기준).
  - **준비 완료 (`OnPrepareCompleted`)**:
    - 타임아웃 코루틴 중지, RenderTexture/비율 세팅, `state = Playing`, `videoPlayer.Play()`.
  - **재생 완료 (`OnLoopPointReached`)**:
    - 마지막 프레임을 유지한 채 `videoPlayer.Pause()` (절대 `Stop()`으로 화면을 비우지 않음).
    - `state = WaitingConfirm`, `confirmReadyUnscaledFrame = Time.frameCount;` 기록.
    - `confirmPromptText` 표시 (SPEC 03 포맷터로 현재 장치의 Confirm 키 표시).
  - **확인 입력 처리 (`TryHandleConfirmInput()`)**:
    - `state != WaitingConfirm`이면 무시(재생 중 미리 누른 키 차단).
    - `Time.frameCount <= confirmReadyUnscaledFrame`이면 무시(같은 프레임 잔류 입력 차단).
    - 조건 통과 시:
      - `DataBase.Instance.MarkTutorialShown(currentTutorialId);`
      - `CloseAndRestore(completedSuccessfully: true);`
  - **오류 / 타임아웃 / 씬 이탈 처리 (`HandleErrorOrAbort`)**:
    - `errorReceived` 발생, 준비 시간 초과, 또는 `TutorialManager.OnSessionAborted`(씬 전환) 시:
      - 시청 기록을 **남기지 않고** `CloseAndRestore(completedSuccessfully: false)` 호출.
  - **복구 (`CloseAndRestore(bool completedSuccessfully)`)**:
    - `videoPlayer` 이벤트 구독 해제, `Stop()`, `targetTexture = null`, RenderTexture 해제, `rootPanel.SetActive(false)`.
    - `TutorialManager.Instance.InputGate.ClearGate();`
    - `TutorialManager.Instance.EndSession(TutorialSessionType.VideoDemo);`
    - `Time.timeScale = previousTimeScale;` (`previousTimeScale > 0f`면 `DataBase.Instance.PauseGame(false)`로 복구).
    - `previousActionMapName`이 유효하면 `InputManager.Instance.SwitchActionMap(previousActionMapName)`로 복구.
    - `onClosed?.Invoke(completedSuccessfully)`.
- **프리팹 미연결 시 런타임 폴백**:
  - `InGameUIManager.tutorialVideoUI`가 비어 있으면 런타임에 임시 Canvas(`sortingOrder = 510`), 반투명 배경, `RawImage`, `AspectRatioFitter`, `VideoPlayer`를 자동 생성할 수 있게 구성한다.

### 2.3 `TutorialTrigger.cs`
- `[RequireComponent(typeof(BoxCollider2D))]`
- **Inspector 노출 필드**:
  - `[SerializeField] private string tutorialId = "jump_demo_01";`
  - `[SerializeField] private VideoClip videoClip;`
  - `[SerializeField] private string playerTag = "Player";`
- **중복 및 오류 반복 방지 상태**:
  - `private bool hasAttemptedThisOverlap;` (같은 진입 동안 오류/누락으로 닫혔을 때 매 프레임 재트리거 방지 → `OnTriggerExit2D`에서 `false`로 리셋)
  - `private bool isPlayingFromThisTrigger;`
- **`OnTriggerEnter2D(Collider2D other)` 검사 순서**:
  1. `!other.CompareTag(playerTag)`이면 무시.
  2. `hasAttemptedThisOverlap || isPlayingFromThisTrigger`이면 무시.
  3. `string.IsNullOrEmpty(tutorialId)` 또는 `DataBase.Instance.HasShownTutorial(tutorialId)`이면 무시.
  4. **다른 이벤트/UI 실행 중 차단**:
     - `DataBase.Instance.isPlayerDead`
     - `TutorialManager.Instance.IsAnyTutorialActive`
     - `DialogUI.Instance != null && DialogUI.Instance.gameObject.activeSelf`
     - `PopupUI.Instance != null && (PopupUI.Instance.messagePopup.activeInHierarchy || PopupUI.Instance.selectPopup.activeInHierarchy)`
     - `Inventory.Instance != null && Inventory.Instance.menu != null && (Inventory.Instance.menu.inMenu || Inventory.Instance.menu.inSubMenu)`
     - 위 중 하나라도 참이면 실행하지 않는다.
  5. 조건 통과 시 `hasAttemptedThisOverlap = true; isPlayingFromThisTrigger = true;` 설정 후 `InGameUIManager.Instance.GetOrCreateTutorialVideoUI().Play(tutorialId, videoClip, OnVideoClosed)` 호출.
- **`OnVideoClosed(bool success)`**:
  - `isPlayingFromThisTrigger = false;`
  - `success == true`이면 트리거 콜라이더를 비활성화(`enabled = false`)해 같은 씬 체류 중 불필요한 재검사를 줄인다.
  - `success == false`(오류/클립 누락)이면 콜라이더는 유지하되 `hasAttemptedThisOverlap == true`로 같은 진입에서 무한 재시도를 막는다.
- **`OnTriggerExit2D(Collider2D other)`**:
  - `other.CompareTag(playerTag)`이면 `hasAttemptedThisOverlap = false;`

### 2.4 `InputManager.cs` 연동
- `OnConfirm(InputAction.CallbackContext context)` 최상단에 추가:
  ```csharp
  if (context.performed && InGameUIManager.Instance != null && InGameUIManager.Instance.IsTutorialVideoActive)
  {
      InGameUIManager.Instance.TryConfirmTutorialVideo();
      return;
  }
  ```
- 영상 UI가 활성화된 동안(`TutorialSessionType.VideoDemo`)에는 `OnCancle`, `OnSkip`, `OnSkipDialogId`, `OnOpenMenu` 등 다른 입력이 모두 게이트로 차단된다.

---

## 3. Inspector 연결 가이드 (Unity 에디터 작업)

1. 점프 구간 출발 발판 앞 안전한 지점에 빈 `GameObject` 생성 → `BoxCollider2D`(`Is Trigger = true`) + `TutorialTrigger` 추가.
2. `TutorialTrigger` Inspector에서 `tutorialId` 지정(예: `jump_demo_01`) 및 사용자가 준비한 무음 MP4 `VideoClip` 연결.
3. (선택) `InGameUIManager` 프리팹에 `TutorialVideoUI` 프리팹을 연결해 레이아웃/배경 알파값을 커스터마이징.

---

## 4. 완료 검증 체크리스트

- [ ] 트리거 진입 시 게임이 즉시 일시정지되고 무음 영상이 원본 비율로 1회만 재생된다.
- [ ] 영상 재생 중 확인 키를 눌러도 닫히지 않으며, 재생 종료 후 마지막 프레임이 유지된 상태에서 새로 누른 확인 입력으로만 닫힌다.
- [ ] 창이 닫힌 직후 이전 입력 맵(`Player`)과 `Time.timeScale = 1`이 복구되어 즉시 점프 조작이 가능하다.
- [ ] 같은 트리거에 재진입해도 다시 재생되지 않는다.
- [ ] 저장 후 로드하면 시청 기록이 유지되고, 새 게임 및 다른 저장 슬롯은 독립적으로 다시 시청된다.
- [ ] `saveShownTutorialIds` 필드가 없는 구버전 세이브 파일을 불러와도 예외 없이 정상 로드된다.
- [ ] `videoClip == null`, 준비 타임아웃, 재생 오류, 또는 재생 중 씬 전환 시 암전/입력 잠금/일시정지가 남지 않고 시청 기록도 저장되지 않는다.
- [ ] 기존 점프 물리 및 `TutorialTextManager` 날짜별 안내에 변화가 없다.
