# SPEC 02: 첫 예배당 바이블 실습 8단계 구현 및 기존 시스템 연동

- **선행 의존**: `SPEC_01_TUTORIAL_CORE_AND_INPUT_GATE.md`
- **목표**: 첫 예배당(`FirstChapelVisit`)에서 레베카의 마지막 대화 직후, 최초 저장 팝업 전에 플레이어가 직접 **신성한 광선(ID 25, `holyray`)**을 메뉴에서 장착하고 영창·발동하는 8단계 실습을 구현한다.

---

## 1. 파일 구성

### 신규 생성 (`Assets/Scripts/Tutorial/`)
1. `Assets/Scripts/Tutorial/BibleTutorialController.cs`

### 기존 수정
1. `Assets/Scripts/Event/FirstChapelVisit.cs` — `LastTalk` 콜백 변경, `TXT_TUTO_MENU` 제거, 안전한 오브젝트 비활성화, `SaveIntro` 복귀
2. `Assets/Scripts/UI/Menu.cs` — 읽기 전용 UI RectTransform 접근자 추가, `EnterSubMenu`/`OutSubMenu`/`CloseMenu`/`OpenMenu` 게이트 검사 및 이벤트 발행
3. `Assets/Scripts/UI/BibleSlot.cs` — `BibleSlotClick` 게이트 검사 및 클릭 완료 이벤트 발행
4. `Assets/Scripts/UI/BibleEquipSlot.cs` — `BibleEquipSlotClick` 게이트 검사 및 장착 완료 이벤트 발행
5. `Assets/Scripts/Player/PlayerController.cs` — `CastingBarSwitch` 튜토리얼 SP 예외 처리, `MagicCast` 성공 이벤트 발행
6. `Assets/Scripts/Player/Behaviour/BehaviourEnochBible.cs` — 바이블 발동 애니메이션 진입/종료 알림 훅 추가
7. `Assets/Scripts/Player/Behaviour/BehaviourEnochCasting.cs` — 영창 종료/취소 상태 알림 훅(필요 시)

---

## 2. 이벤트 흐름 연결 (`FirstChapelVisit.cs`)

현재 `FirstChapelVisit.cs`의 아이템 지급 순서(`EventStart` → `GiveBible` → `GiveStone` → `LastTalk`)와 저장 흐름(`SaveIntro` → `OnSaveYes` / `OnPopupClose` → `EventEnd`)을 유지하면서 아래 항목을 수정한다.

1. **`Start()` 수정**:
   - 기존 `TXT_TUTO_MENU` 문자열 로드 및 `InGameUIManager.Instance.tutorialCanvas`/`tutorialText` 세팅 코드(41~43행)를 **제거**한다.
   - `npcController.NPCAnimatorSetBool("pray", true);`는 유지한다.
2. **`LastTalk()` 수정**:
   - `DialogUI.Instance.DialogDataGenerete(groupidB, true, StartBibleTutorial);`로 콜백을 `SaveIntro`에서 `StartBibleTutorial`로 변경한다.
   - 중복 실행 가드 `private bool bibleTutorialStarted;`를 추가해 대화 정상 종료와 `OnSkipDialogId` 스킵 모두에서 **정확히 1회만** 시작되도록 보장한다.
3. **`StartBibleTutorial()` 신규 추가**:
   - 필수 참조(`DataBase.Instance`, `InputManager.Instance`, `Inventory.Instance`, `Menu`, `PlayerController`, 지급된 `bible` ID 25)를 검증한다.
   - **참조 누락 시 안전 폴백**: 경고를 로그로 남기고 입력 게이트/오버레이를 해제한 뒤 즉시 `EnterSaveFlow()`를 호출해 게임 진행이 막히지 않게 한다.
   - `BibleTutorialController`를 시작하며 완료 콜백으로 `OnBibleTutorialCompleted`를 전달한다.
4. **`OnBibleTutorialCompleted()` 신규 추가**:
   - 중복 호출 가드 `private bool saveIntroStarted;`를 둔다.
   - `FirstChapelVisit` 오브젝트가 이미 파괴되었거나 비활성화된 경우(씬 이탈)에는 `SaveIntro()`를 호출하지 않고 즉시 반환한다.
   - 저장 팝업에 필요한 상태(`DataBase.Instance.PauseGame(true)`, `InputManager.Instance.SwitchActionMap("UI")`)를 복구한 뒤 `SaveIntro()`를 1회 호출한다.
5. **`EventEnd()` 수정 및 `FadeDuration()` 제거**:
   - `InGameUIManager.Instance.ToggleTutorialText(true);`와 `StartCoroutine(FadeDuration(2f, 8f));` 호출을 **제거**하고, 사용되지 않는 `FadeDuration` 및 `TutorialPopup` 메서드를 정리한다.
   - 기존 유지 항목: `npcController.NPCAnimatorSetBool("pray", true);`, `dayDisplay.CheckDayChange();`, `dayDisplay.DayDisplay();`, `InputManager.Instance.SwitchActionMap("Player");`, `DataBase.Instance.PauseGame(false);`.
   - `EventEnd()` 마지막 줄에 `gameObject.SetActive(false);`를 배치해 기존 `FadeDuration` 종료 시점의 비활성화를 안전하게 대체한다.

---

## 3. 8단계 바이블 실습 상태 머신 (`BibleTutorialController.cs`)

- **대상 바이블 고정**: `private const int TargetBibleId = 25;` (신성한 광선 / `holyray`, 1레벨 비용 `30 SP`).
- **슬롯 방향 매핑**: `0 = ↑(위)`, `1 = →(오른쪽)`, `2 = ↓(아래)`, `3 = ←(왼쪽)`.

### 3.1 시작 시 상태 보존 & 종료 시 원복
실습 시작 직전(`Begin(...)`)에 다음 상태를 스냅샷으로 저장한다:
- `wasWorldTimeRunning = WorldTime.WorldTime.Instance != null && WorldTime.WorldTime.Instance.TimeCheck();`
- `savedSp = DataBase.Instance.playerStats.currentSp;`
- 월드 시계가 돌고 있었다면 `WorldTime.WorldTime.Instance.TimeStop();`으로 멈춘다. (원래 멈춰 있었다면 종료 시에도 절대 임의로 `StartWorldTime()`을 호출하지 않는다.)
- **대화 종료 직후 상태 전환**: `DialogUI`가 `PauseGame(true)` + `"UI"` 맵으로 끝냈으므로, Step 1 시작 시 `DataBase.Instance.PauseGame(false)` + `InputManager.Instance.SwitchActionMap("Player")`로 전환한다. (Step 1 게이트가 이동/공격/점프/대시/맵/상호작용을 모두 차단하므로 캐릭터는 제자리에 고정된다.)

실습 종료 또는 강제 중단(`Finish` / `Abort`) 시:
- `TutorialInputGate.ClearGate()`
- `TutorialOverlayUI.Hide()`
- `PlayerController`의 튜토리얼 SP 우회 플래그 해제 및 `playerStats.currentSp` / `statsManager.stats.currentSp`를 `savedSp`로 원복
- `if (wasWorldTimeRunning) WorldTime.WorldTime.Instance?.StartWorldTime();`
- 모든 이벤트 구독 해제 및 `TutorialManager.Instance.EndSession(TutorialSessionType.BiblePractice)`

### 3.2 단계별 허용 입력, 강조 대상, 완료 조건

| 단계 | `BibleTutorialStep` | 허용 입력 (`TutorialInputGate`) | 강조 대상 (`TutorialOverlayUI`) | 완료 판정 조건 |
|---|---|---|---|---|
| 1 | `OpenMenu` | `OpenMenu`만 허용 | 강조 구멍 없음 (`ShowMessageOnly`), 메뉴 키 표시 | `Menu.OnMenuOpened` 수신 (`menu.inMenu == true`) |
| 2 | `OpenBibleSubMenu` | `UiNavigate \| UiConfirm`, `allowedSubMenuIndex = 2` (`UiCancel` 차단) | `menu.GetMenuButtonRect(2)` | `Menu.OnSubMenuEntered(2)` 수신 |
| 3 | `SelectHolyRay` | `UiNavigate \| UiConfirm`, `allowedBibleItemId = 25`, `blockBibleUnequip = true` (`UiCancel` 차단) | `Inventory.Instance.bibleSlots` 중 `bibleSlotIndex == 25`인 슬롯의 `RectTransform` | `BibleSlot.OnBibleSlotSelectedForEquip(25)` 수신 (`Inventory.Instance.selectedBibleSlot` 설정 확인) |
| 4 | `EquipDirection` | `UiNavigate \| UiConfirm`, `allowBibleEquipSlotClick = true`, `blockBibleUnequip = true` (`UiCancel` 차단) | 4개 `bibleEquipSlots`를 모두 감싸는 바운딩 영역 `RectTransform` | `BibleEquipSlot.OnBibleEquipped(slotIndex, 25)` 수신 + `DataBase.Instance.equippedBible[slotIndex].itemId == 25` 및 `currentMagic[slotIndex].magicId == 25` 검증. `equippedSlotIndex = slotIndex` 기록. |
| 5 | `ExitSubMenu` | `UiCancel`만 허용 (`CanOutSubMenu = true`, `CanCloseMenu = false`, `blockBibleUnequip = true`) | 강조 구멍 없음, 취소 키 표시 | `Menu.OnSubMenuExited` 수신 (`!menu.inSubMenu && menu.inMenu`) |
| 6 | `CloseMenu` | `UiCancel`만 허용 (`CanCloseMenu = true`) | 강조 구멍 없음, 취소 키 표시 | `Menu.OnMenuClosed` 수신 (`!menu.inMenu` 및 `Player` ActionMap 복귀 확인) |
| 7 | `HoldCast` | `BibleCastHold`만 허용 | `PlayerController` / `castingBar` 월드 위치 강조 (`ShowForWorldTarget`) | `pc.castFinished == true`가 될 때 Step 8로 전환 |
| 8 | `CastDirection` | `BibleCastHold` + `equippedSlotIndex`에 해당하는 단일 방향 플래그만 허용 | `PlayerController` / `castingBar` 강조 + 실제 장착 방향 표시 | `PlayerController.OnMagicCastSucceeded(25)` 수신 시 `Completed`로 전환 |

### 3.3 핵심 엣지 케이스 처리 (필수)

1. **Step 8 영창 취소 vs 정상 발동 전이 구분 (가장 중요)**:
   - `BehaviourEnochBible.OnStateEnter`에서 `PlayerController.NotifyBibleAnimationEntered(magicId)`를 호출한다.
   - `BibleTutorialController`는 이 알림을 받으면 `isExecutingBibleCast = true`로 표시한다.
   - Step 8의 `Update()`에서:
     - `isExecutingBibleCast == false`인데 `!pc.castFinished`가 되면(플레이어가 영창 버튼을 도중에 떼어 취소한 경우) → **Step 7(`HoldCast`)로 복귀**한다.
     - `isExecutingBibleCast == true`이면 `castFinished`가 `false`로 내려가도 롤백하지 않고 `PlayerController.OnMagicCastSucceeded(25)`를 기다린다.
     - 방어 타임아웃: `isExecutingBibleCast == true` 상태가 `3.0f`(unscaled) 이상 지속되는데 `MagicCast(25)`가 오지 않으면 안전하게 `isExecutingBibleCast = false`로 풀고 Step 7로 복귀한다.
2. **SP ≤ 30 구간 보완 (전역 공식 불변)**:
   - `PlayerController.cs`에 `[HideInInspector] public bool tutorialIgnoreSpCost;` 플래그를 추가한다.
   - `PlayerController.CastingBarSwitch(bool _switch)` 807행 조건을 다음과 같이 확장한다:
     ```csharp
     bool enoughSp = tutorialIgnoreSpCost || (DataBase.Instance.currentMagic[i].cost < statsManager.stats.currentSp);
     if (enoughSp)
     ```
   - `BibleTutorialController`는 Step 7 진입 시 `pc.tutorialIgnoreSpCost = true;`를 켜고, 종료/중단 시 반드시 `pc.tutorialIgnoreSpCost = false;`로 끈다.
   - 이 방식은 초기 `maxSp`가 30 이하인 스탯 구성에서도 100% 동작하며, 비튜토리얼 플레이의 전역 비용 공식(`<`)을 전혀 건드리지 않는다.
   - `MagicCast(25)` 실행 시 `DataBase.Instance.CalculateCurrentSp(-magic.cost)`로 차감된 SP는 실습 종료 직전 `savedSp`로 정확히 원복한다(`DataBase.Instance.playerStats.currentSp = savedSp; statsManager.stats.currentSp = savedSp;`).
3. **EventSystem 직접 호출 방어**:
   - `Menu.EnterSubMenu(int _menuIndex)`: 게이트 활성 중 `!gate.CanEnterSubMenu(_menuIndex)`이면 즉시 `return`.
   - `Menu.OutSubMenu()`: 게이트 활성 중 `!gate.CanOutSubMenu()`이면 즉시 `return`.
   - `Menu.CloseMenu()`: 게이트 활성 중 `!gate.CanCloseMenu()`이면 즉시 `return`.
   - `BibleSlot.BibleSlotClick()`:
     - 이미 장착된 바이블인지 확인하는 분기에서 `gate.IsActive && gate.BlockBibleUnequip`이면 해제하지 않고 즉시 `return`.
     - 미장착 클릭 시 `gate.IsActive && !gate.CanClickBibleSlot(bibleSlotIndex, false)`이면 즉시 `return`.
   - `BibleEquipSlot.BibleEquipSlotClick()`:
     - `gate.IsActive && !gate.CanClickBibleEquipSlot()`이면 즉시 `return`.
4. **선택적 건너뛰기 헬퍼 (`SkipBibleTutorial()`, Inspector 옵션)**:
   - `[SerializeField] private bool allowSkipForDebug = false;` (기본 비활성, 필요 시 호출 가능).
   - 호출 시: ID 25가 이미 장착되어 있으면 해당 슬롯을 유지하고, 미장착이면 첫 번째 빈 슬롯(0→1→2→3 순, 모두 차 있으면 0번)에 `DataBase.Instance.EquipBible`로 장착한 뒤 열려 있는 메뉴를 닫고 `OnBibleTutorialCompleted`로 합류한다.

---

## 4. 기존 스크립트 최소 수정 명세

### `Menu.cs`
- 이벤트 추가:
  - `public event Action OnMenuOpened;`
  - `public event Action<int> OnSubMenuEntered;`
  - `public event Action OnSubMenuExited;`
  - `public event Action OnMenuClosed;`
- 접근자 추가:
  - `public RectTransform GetMenuButtonRect(int index)` — 범위/null 체크 후 `menuButtons[index].GetComponent<RectTransform>()` 반환.
- 기존 메서드(`OpenMenu`, `EnterSubMenu`, `OutSubMenu`, `CloseMenu`)에 게이트 검사 및 완료 시 이벤트 발행 추가.

### `BibleSlot.cs` & `BibleEquipSlot.cs`
- `BibleSlot`: `public static event Action<int> OnBibleSlotSelectedForEquip;` (장착 슬롯 선택 단계로 넘어갈 때 `bibleSlotIndex` 발행)
- `BibleEquipSlot`: `public static event Action<int, int> OnBibleEquipped;` (`EquipBible` 성공 직후 `(slotIndex, equippedItemId)` 발행)

### `PlayerController.cs` & `BehaviourEnochBible.cs`
- `PlayerController`:
  - `[HideInInspector] public bool tutorialIgnoreSpCost;`
  - `public event Action<int> OnBibleAnimationEntered;`
  - `public event Action<int> OnMagicCastSucceeded;`
  - `public void NotifyBibleAnimationEntered(int magicId) => OnBibleAnimationEntered?.Invoke(magicId);`
  - `MagicCast(int _id)`에서 `magicsDict.TryGetValue` 블록 끝(`CalculateCurrentSp` 직후)에 `OnMagicCastSucceeded?.Invoke(_id);` 호출.
- `BehaviourEnochBible.OnStateEnter`:
  - `entry.controller.NotifyBibleAnimationEntered(magicId);` 1줄 추가.

---

## 5. 완료 검증 체크리스트

- [ ] 레베카 마지막 대화 정상 종료와 `OnSkipDialogId` 스킵 모두에서 바이블 실습이 1회만 시작된다.
- [ ] Step 1~6 진행 중 허용되지 않은 메뉴 버튼, 다른 바이블, 장착 해제, 의도치 않은 창 닫기가 모두 차단된다.
- [ ] Step 4에서 0(↑), 1(→), 2(↓), 3(←) 어느 슬롯에 장착해도 Step 8에서 해당 방향키만 발동 허용되고 안내 문구와 일치한다.
- [ ] Step 7~8에서 이동, 점프, 공격, 대시, 앉기, NPC 상호작용, 맵 열기가 모두 차단된다.
- [ ] Step 8에서 영창 키를 떼면 Step 7로 돌아가며, 방향키를 눌러 신성한 광선이 발동될 때는 애니메이션 종료(`MagicCast(25)`)까지 정상 완료된다.
- [ ] 실습 시작 전 SP가 30 이하(예: 10 또는 30)여도 실습을 완료할 수 있고, 종료 후 원래 SP와 월드 시계 상태가 그대로 유지된다.
- [ ] 실습 완료 후 저장 팝업이 뜨고, 예(저장)/아니오(미저장) 모두 정상적으로 모험을 시작하며, 세이브 로드 시 장착이 유지되고 실습 및 `TXT_TUTO_MENU`가 재실행되지 않는다.
