# SPEC 01: 튜토리얼 공통 코어, 입력 게이트 및 오버레이 UI

- **선행 의존**: 없음
- **목표**: 바이블 실습(SPEC 02)과 점프 시범 영상(SPEC 04)이 공통으로 사용하는 튜토리얼 매니저, 입력 게이트, 키 바인딩 포맷터, 4분할 딤드 강조 오버레이 UI를 구축한다.
- **리소스 범위**: 아트 리소스 없이 단색 `Image`와 `TMP_Text`로 즉시 동작·검증 가능해야 하며, 최종 스프라이트는 `[SerializeField]`로 교체 가능하게 노출한다.

---

## 1. 파일 구성

### 신규 생성 (`Assets/Scripts/Tutorial/`)
1. `Assets/Scripts/Tutorial/TutorialTypes.cs`
2. `Assets/Scripts/Tutorial/TutorialInputGate.cs`
3. `Assets/Scripts/Tutorial/TutorialBindingFormatter.cs`
4. `Assets/Scripts/Tutorial/TutorialOverlayUI.cs`
5. `Assets/Scripts/Tutorial/TutorialManager.cs`

### 기존 수정
1. `Assets/Scripts/Manager/InputManager.cs` — `TutorialInputGate` 검사 훅 추가, 마지막 입력 장치(Keyboard vs Gamepad) 추적
2. `Assets/Scripts/UI/InGameUIManager.cs` — `TutorialOverlayUI` 참조 프로퍼티/필드 추가

---

## 2. 상세 구현 명세

### 2.1 `TutorialTypes.cs`
- `public enum TutorialSessionType { None, BiblePractice, VideoDemo }`
- `public enum BibleTutorialStep`
  - `None = 0`
  - `OpenMenu = 1`
  - `OpenBibleSubMenu = 2`
  - `SelectHolyRay = 3`
  - `EquipDirection = 4`
  - `ExitSubMenu = 5`
  - `CloseMenu = 6`
  - `HoldCast = 7`
  - `CastDirection = 8`
  - `Completed = 9`
- `public enum TutorialAllowedInput` (`[Flags]` 비트 플래그)
  - `None = 0`
  - `OpenMenu = 1 << 0`
  - `UiNavigate = 1 << 1`
  - `UiConfirm = 1 << 2`
  - `UiCancel = 1 << 3`
  - `BibleCastHold = 1 << 4`
  - `BibleDirectionUp = 1 << 5`
  - `BibleDirectionRight = 1 << 6`
  - `BibleDirectionDown = 1 << 7`
  - `BibleDirectionLeft = 1 << 8`
  - `AllBibleDirections = BibleDirectionUp | BibleDirectionRight | BibleDirectionDown | BibleDirectionLeft`
- `public enum TutorialDeviceKind { Keyboard, Gamepad }`
- `public enum TutorialArrowDirection { Up, Down, Left, Right }`

### 2.2 `TutorialInputGate.cs`
- 정적 또는 `TutorialManager` 소속 컴포넌트로 입력 허용 규칙을 단일 진입점에서 관리한다.
- **핵심 상태**:
  - `public bool IsActive { get; private set; }`
  - `public TutorialAllowedInput AllowedInputs { get; private set; }`
  - `public int AllowedSubMenuIndex { get; private set; } = -1;` (`-1`이면 제한 없음, 바이블 실습 Step 2에서는 `2`만 허용)
  - `public int AllowedBibleItemId { get; private set; } = -1;` (Step 3에서는 `25`만 허용)
  - `public bool BlockBibleUnequip { get; private set; }` (장착 후 재클릭 해제 차단)
  - `public bool AllowBibleEquipSlotClick { get; private set; }` (Step 4에서만 `true`)
- **공개 메서드**:
  - `public void SetGate(TutorialAllowedInput allowed, int allowedSubMenuIndex = -1, int allowedBibleItemId = -1, bool blockBibleUnequip = false, bool allowBibleEquipSlotClick = false)`
  - `public void ClearGate()` — `IsActive = false`, 모든 제한 해제
  - `public bool IsAllowed(TutorialAllowedInput input)` — `!IsActive || (AllowedInputs & input) != 0`
  - `public bool CanEnterSubMenu(int menuIndex)`
  - `public bool CanClickBibleSlot(int itemId, bool isAlreadyEquipped)`
  - `public bool CanClickBibleEquipSlot()`
  - `public bool CanOutSubMenu()`
  - `public bool CanCloseMenu()`

### 2.3 `InputManager.cs` 수정 사항
기존 `Player` / `UI` ActionMap 구조는 그대로 유지하고, 각 콜백 메서드 상단에 `TutorialInputGate` 검사를 추가한다.
- **중요 규칙**: 버튼 해제(`context.canceled` 또는 `!context.performed`의 해제 분기)는 게이트가 켜져 있어도 **항상 통과**시켜 키 눌림 고착(`sitdown`, `jumpPress`, `cast`, `inputmove` 등)을 방지한다.
- **게이트 차단 대상 (`IsActive == true`일 때)**:
  - `OnMove`: `context.canceled`가 아니면 `pc.inputmove = 0f; return;`
  - `OnJump`: `context.performed` 차단 (`else`의 `jumpPress = false`는 유지)
  - `OnAttack`: `context.performed` 차단 (`context.canceled`는 유지)
  - `OnDash`: `context.performed` 차단 (`else`의 `ResetTrigger("dash")`는 유지)
  - `OnToggleMap`, `OnNavigateMap`, `OnMapZoomIn`, `OnMapZoomOut`, `OnMapCenter`: 전부 차단
  - `OnOpenMenu`: `!gate.IsAllowed(TutorialAllowedInput.OpenMenu)`이면 `return`
  - `OnMagicUse`: `context.performed`일 때 `!gate.IsAllowed(TutorialAllowedInput.BibleCastHold)`이면 `return` (`else`의 `animator.SetBool("cast", false)`는 항상 허용)
  - `OnUp`:
    - `context.canceled`는 항상 허용 (`upPressed = false; DataBase.Instance.inputInteraction = false;`)
    - `context.performed`일 때: `gate.IsActive`이면 `gate.IsAllowed(TutorialAllowedInput.BibleDirectionUp) && pc.castFinished && pc.castable[0]`일 때만 마법 트리거 실행. **NPC 상호작용(`DataBase.Instance.inputInteraction = true`)은 절대 실행하지 않음.**
  - `OnDown`:
    - `context.canceled`는 항상 허용 (`downPressed = false; animator.SetBool("sitdown", false);`)
    - `context.performed`일 때: `gate.IsActive`이면 `gate.IsAllowed(TutorialAllowedInput.BibleDirectionDown) && pc.castFinished && pc.castable[2]`일 때만 마법 트리거 실행. **앉기(`animator.SetBool("sitdown", true)`)는 절대 실행하지 않음.**
  - `OnRight`: `context.performed`일 때 `gate.IsActive`이면 `gate.IsAllowed(TutorialAllowedInput.BibleDirectionRight)`일 때만 통과.
  - `OnLeft`: `context.performed`일 때 `gate.IsActive`이면 `gate.IsAllowed(TutorialAllowedInput.BibleDirectionLeft)`일 때만 통과.
  - `OnCancle`: `context.performed`일 때 `gate.IsActive`이면 `!gate.IsAllowed(TutorialAllowedInput.UiCancel)`이면 `return`. (허용 시에도 `menu.inSubMenu`이면 `gate.CanOutSubMenu()`, `menu.inMenu`이면 `gate.CanCloseMenu()` 추가 확인)
- **마지막 입력 장치 추적**:
  - `public TutorialDeviceKind LastUsedDevice { get; private set; } = TutorialDeviceKind.Keyboard;`
  - `public event Action<TutorialDeviceKind> OnDeviceChanged;`
  - `InputSystem.onActionChange` 또는 `playerInput.onControlsChanged` / 콜백의 `context.control?.device`를 확인해 `Gamepad`이면 `TutorialDeviceKind.Gamepad`, `Keyboard`/`Mouse`이면 `TutorialDeviceKind.Keyboard`로 갱신하고 변경 시 `OnDeviceChanged`를 발행한다.

### 2.4 `TutorialBindingFormatter.cs`
- 현재 `InputManager.Instance.playerInput.actions`에서 실제 바인딩된 키 표시 문자열을 안전하게 반환하는 유틸리티 클래스.
- **다중 액션명 폴백 지원** (저장소 내 `ActionMaps.inputactions`와 `ControlSetting.inputactions` 차이 대응):
  - 메뉴 열기: `["Player/Menu", "Player/OpenMenu"]`
  - 바이블 영창: `["Player/Bible", "Player/UseMagic"]`
  - 취소: `["UI/Cancle", "UI/Cancel"]`
  - 확인: `["UI/Confirm", "UI/Submit"]`
  - 방향키:
    - 0(위): `["Player/Interaction", "Player/Up"]`
    - 1(오른쪽): `["Player/Right"]`
    - 2(아래): `["Player/Down"]`
    - 3(왼쪽): `["Player/Left"]`
- `GetDisplayString(string[] candidateActionPaths, TutorialDeviceKind device, string fallbackLabel)`:
  - `actions.FindAction(path, throwIfNotFound: false)`로 첫 번째 존재하는 액션을 찾는다.
  - `device`에 해당하는 바인딩 그룹/경로(`<Gamepad>` vs `<Keyboard>`)를 우선 탐색해 `action.GetBindingDisplayString(bindingIndex, InputBinding.DisplayStringOptions.DontIncludeInteractions)`를 반환한다.
  - 리바인딩 오버라이드(`effectivePath`)가 자동으로 반영된다. 찾지 못하면 `fallbackLabel`을 반환한다.

### 2.5 `TutorialOverlayUI.cs`
- **시각 구조 (4분할 딤드 마스크 + 프레임 + 화살표 + 안내 박스)**:
  - 전체 화면을 덮는 단일 Image 대신 **상/하/좌/우 4개의 반투명 검은 `Image`**(`dimTop`, `dimBottom`, `dimLeft`, `dimRight`)를 배치해 강조 대상 `RectTransform` 영역만 구멍이 뚫리도록 매 프레임(`LateUpdate`) 계산한다.
  - 모든 장식용 `Image`(딤드 4개, 테두리 프레임 `highlightFrame`, 화살표 `arrowImage`, 안내창 배경 `messageBoxBg`)는 **`raycastTarget = false`**로 강제 설정해 UI 클릭/EventSystem 입력을 절대 가로채지 않는다.
  - `[SerializeField] private Sprite frameSpriteOverride;` (추후 `tutorial_frame` 24×24 9-Slice 연결용, `null`이면 단색/테두리 임시 표시)
  - `[SerializeField] private Sprite arrowSpriteOverride;` (추후 `tutorial_arrow` 12×12 연결용, `null`이면 임시 삼각형/사각형 표시)
  - `[SerializeField] private Sprite messageBgSpriteOverride;` (추후 안내창 배경 연결용)
  - `[SerializeField] private float arrowBobAmplitude = 8f;`, `arrowBobSpeed = 5f;` — **반드시 `Time.unscaledTime` 사용** (`Time.timeScale == 0`에서도 애니메이션 유지).
- **좌표 변환 및 추적 모드**:
  - `ShowForRectTarget(RectTransform target, string message, Vector2 padding, TutorialArrowDirection arrowDir)` — 대상 `RectTransform.GetWorldCorners()`를 오버레이 Canvas 로컬 좌표(`RectTransformUtility.ScreenPointToLocalPointInRectangle`)로 변환해 4분할 딤드, 프레임, 화살표를 배치한다.
  - `ShowForWorldTarget(Transform worldTarget, Vector2 screenBoxSize, Vector2 screenOffset, string message, TutorialArrowDirection arrowDir)` — Step 7~8에서 에녹/영창 게이지처럼 월드 공간 오브젝트를 강조할 때 `Camera.main.WorldToScreenPoint` → Canvas 로컬 좌표로 변환해 추적한다.
  - `ShowMessageOnly(string message)` — 강조 구멍 없이 안내창만 표시(Step 1 등).
  - `UpdateMessage(string message)` — 위치 유지한 채 텍스트만 갱신(키 리바인딩/장치 전환 시).
  - `Hide()` — 오버레이 비활성화 및 추적 대상 해제.
- **안내창 자동 회피 배치**:
  - 강조 대상이 화면 하단에 있으면 안내창을 상단에, 상단에 있으면 하단에 배치해 강조 대상과 겹치지 않게 한다.
- **프리팹 미연결 시 런타임 자동 구성(Fallback)**:
  - `InGameUIManager`에 `tutorialOverlayUI`가 할당되지 않았거나 자식 참조가 비어 있을 경우, 코드에서 임시 `Canvas`(높은 `sortingOrder`, 예: `500`)와 기본 `Image`/`TextMeshProUGUI`를 생성해 리소스 없이도 즉시 테스트할 수 있게 한다.

### 2.6 `TutorialManager.cs`
- `DontDestroyOnLoad` 싱글톤(`InputManager`, `InGameUIManager` 패턴 준수).
- **책임**:
  - 현재 활성 세션 관리: `public TutorialSessionType CurrentSession { get; private set; }`
  - `public bool IsAnyTutorialActive => CurrentSession != TutorialSessionType.None;`
  - `public TutorialInputGate InputGate { get; }`
  - 세션 시작/종료 API: `TryBeginSession(TutorialSessionType type)`, `EndSession(TutorialSessionType type)`
  - 씬 이탈 안전 정리: `SceneManager.activeSceneChanged` 구독 → 씬이 바뀌면 활성 튜토리얼 강제 중단(`ForceAbortActiveTutorial()`), `InputGate.ClearGate()`, `OverlayUI.Hide()`, `OnSessionAborted` 이벤트 발행.

---

## 3. Inspector 연결 및 검증 체크리스트

### Inspector 연결 항목 (Unity 에디터)
- `InGameUIManager` 프리팹: `TutorialOverlayUI` 필드(선택 — 미연결 시 런타임 플레이스홀더 자동 생성).
- `TutorialOverlayUI` 추후 교체용 슬롯: `frameSpriteOverride`, `arrowSpriteOverride`, `messageBgSpriteOverride`.

### 완료 검증
- [ ] 컴파일 에러 및 경고 없이 빌드된다.
- [ ] `TutorialInputGate.IsActive == false`일 때 기존 모든 키보드/게임패드 조작(이동, 점프, 공격, 대시, 메뉴, 맵, 상호작용, 대화)에 변화가 없다.
- [ ] `TutorialInputGate`를 테스트로 활성화했을 때 허용되지 않은 입력이 차단되고, 눌려 있던 버튼의 해제(`canceled`)는 정상 동작해 캐릭터가 멈추거나 앉은 상태로 굳지 않는다.
- [ ] `Time.timeScale = 0f` 상태에서 `TutorialOverlayUI`의 화살표 바운싱이 정상 동작하고, 강조 영역 내부 버튼 클릭/네비게이션이 막히지 않는다.
- [ ] 씬 전환 시 `TutorialManager`가 게이트와 오버레이를 자동으로 정리한다.
