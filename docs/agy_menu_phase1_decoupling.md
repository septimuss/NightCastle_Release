# AGY 작업 지시서 — Night Castle Menu UI 리메이크 Phase 1: 외부 결합 해제 및 인터페이스 분리

## 작업 목표

`Assets/Resources/Prefabs/UI/Menu.prefab`을 Phase 2에서 완전히 새로 교체(풀 리메이크)할 수 있도록, **기존 메뉴 UI의 동작과 화면을 100% 유지한 상태에서 외부 시스템과의 강한 결합을 먼저 해제**한다.

- **핵심 원칙**: 이번 Phase에서는 UI 레이아웃 변경, 무기 단축 슬롯 추가, 바이블 10개 확장 등 신규 기능을 구현하지 않는다. 순수 구조 분리와 회귀 0건 보장에 집중한다.
- **완료 산출물**: 코드/프리팹 리팩토링 + 다음 단계(Phase 2) 인계용 작업 로그 `docs/logs/menu_phase1_decoupling_log.md` 생성.

---

## 0. 사전 조사 (수정 전 필수 확인)

실제 수정 전에 아래 항목을 저장소에서 재확인하고 변경 영향 범위를 확정한다.

1. `Assets/Resources/Prefabs/UI/Menu.prefab`의 `Canvas` 설정(`RenderMode`, `SortingOrder`, `CanvasScaler` 해상도 `1920x1080`) 및 `PopupBox` / `SelectPopupBox` 자식 계층 확인
2. `Assets/Scripts/` 전체에서 아래 심볼 참조 전수 검색:
   - `PopupUI`
   - `Inventory.Instance`
   - `FindFirstObjectByType<Menu>` / `FindFirstObjectByType<Inventory>`
   - `BibleSlot` / `BibleEquipSlot` / `WeaponSlot` / `ItemSlot` / `BodySlot` / `StoneSlot`
   - `GameStateManager.Instance.inventory`
3. `Assets/Scripts/UI/KeySettingManager.cs` 파일 인코딩 확인 (현재 CP949/EUC-KR 바이트 포함 — 수정 시 한글 주석/문자열이 깨지지 않도록 UTF-8 변환 전 원본 백업 확인)

---

## 1. `PopupUI` 독립 프리팹 분리 (`Menu.prefab`에서 완전 분리)

### 1-1. 배경
현재 `PopupUI` 컴포넌트와 `PopupBox`, `SelectPopupBox`가 `Menu.prefab`에 합쳐져 있으며 `EventController`, `WaveManager`, `InnManager`, `SmithManager`, `LaboratoryManager`, `SaveSlotUI`, `TitleMenu`, `OptionManager`, `KeySettingManager` 등 13개 이상의 스크립트가 `PopupUI.Instance`를 호출한다. `Singleton<PopupUI>`는 씬에 없으면 빈 `GameObject`를 생성하기 때문에 `Menu.prefab` 로드에 암묵적으로 의존하고 있다.

### 1-2. 프리팹 분리 작업
1. `Assets/Resources/Prefabs/UI/PopupUI.prefab` 신규 생성:
   - 루트 `GameObject` 이름: `PopupUI`
   - `Canvas`: `Screen Space - Overlay`, **`Sorting Order = 10`** (`Menu`의 `2` 및 `Title`/`SaveSlotUI` 등 모든 UI보다 최상단 보장)
   - `CanvasScaler`: `Scale With Screen Size`, `1920x1080` (기존 `Menu.prefab`과 동일 설정)
   - `GraphicRaycaster` 부착
   - `PopupUI.cs` 부착
   - 기존 `Menu.prefab`의 `PopupBox`, `SelectPopupBox` 자식 오브젝트 전체를 그대로 이동하고 `PopupUI` 인스펙터 필드(`messagePopup`, `selectPopup`, `messageUIText`, `selectUIText`, `closeButton`, `yesButton`, `noButton`) 연결
2. `Assets/Resources/Prefabs/UI/Menu.prefab` 정리:
   - 루트에서 `PopupUI` 컴포넌트 제거
   - 자식 `PopupBox`, `SelectPopupBox` 오브젝트 및 부모 `m_Children` 참조 제거

### 1-3. `Assets/Scripts/UI/PopupUI.cs` 수정
- `Singleton<PopupUI>` 상속을 제거하고 `MonoBehaviour` 기반 **자체 프리팹 로드 싱글톤**으로 전환한다 (`Inventory.cs`와 동일한 패턴 + 앱 종료 가드).
- 추가/유지할 공개 API:
  - `public static bool HasInstance => instance != null;` (비생성 조회용)
  - `public static PopupUI Instance` — `isApplicationQuit` 시 `null` 반환, 씬 검색 후 없으면 `Instantiate(Resources.Load<PopupUI>("Prefabs/UI/PopupUI"))`로 생성하고 `DontDestroyOnLoad(gameObject)` 적용
  - `public bool IsAnyPopupActive => (messagePopup != null && messagePopup.activeInHierarchy) || (selectPopup != null && selectPopup.activeInHierarchy);`
  - 기존 Fluent API(`SetCanvas`, `PopupType`, `SetMessage`, `OnYes`, `OnNo`, `OnClose`, `Show`, `ResetPopup`) 시그니처는 **100% 그대로 유지**
- `Awake()`에서 중복 인스턴스 방지(`if (instance != null && instance != this) { Destroy(gameObject); return; }`) 처리.

### 1-4. `GameStateManager.cs` 및 `SaveSlotUI.cs` 확인
- `Assets/Scripts/Manager/GameStateManager.cs`: `Awake()`에서 `PopupUI.Instance`가 누락 없이 초기화되도록 프리워밍 1줄 추가(또는 lazy 로드 시 동작 검증).
- `Assets/Scripts/UI/SaveSlotUI.cs`: `PopupUI.Instance.transform.SetAsLastSibling()` 호출은 독립 루트에서도 예외가 발생하지 않는지 확인하고, `Canvas.sortingOrder = 10`으로 덮어쓰기 팝업이 항상 최상단에 노출되는지 검증.

---

## 2. 메뉴 추상화 인터페이스 및 서비스 레지스트리 도입

Phase 2에서 `Menu.cs` / `Inventory.cs`를 새 구현체로 갈아끼워도 외부 스크립트를 다시 수정하지 않도록 인터페이스 계층을 만든다.

### 2-1. 신규 파일 생성 (`Assets/Scripts/UI/Menu/`)
1. `Assets/Scripts/UI/Menu/IMenuController.cs`
   ```csharp
   using System;

   public interface IMenuController
   {
       bool IsMenuOpen { get; }
       bool IsInSubMenu { get; }
       bool IsInSystemSubMenu { get; set; }
       bool IsAnyMenuActive { get; }

       event Action OnMenuOpened;
       event Action<int> OnSubMenuEntered;
       event Action OnSubMenuExited;
       event Action OnMenuClosed;

       void OpenMenu();
       void CloseMenu();
       void ExitSubMenu();
       void RefreshLocalization();
       void ClearDetailPanel();
   }
   ```
2. `Assets/Scripts/UI/Menu/IBibleTutorialMenuBridge.cs`
   ```csharp
   using System;
   using System.Collections.Generic;
   using UnityEngine;

   public interface IBibleTutorialMenuBridge
   {
       int SelectedBibleItemIdForEquip { get; }

       event Action<int> OnBibleSlotSelectedForEquip;
       event Action<int, int> OnBibleEquipped;

       RectTransform GetMenuTabButtonRect(int tabIndex);
       GameObject GetMenuTabButton(int tabIndex);
       RectTransform GetBibleSlotRect(int bibleItemId);
       GameObject GetBibleSlotObject(int bibleItemId);
       void CollectBibleEquipSlotRects(List<RectTransform> buffer);
       GameObject GetDefaultBibleEquipSlotObject();
       void RefreshBibleEquipSlots();
   }
   ```
3. `Assets/Scripts/UI/Menu/MenuService.cs`
   - 정적 레지스트리 클래스:
     - `public static IMenuController Current { get; private set; }`
     - `public static IBibleTutorialMenuBridge BibleTutorialBridge { get; private set; }`
     - `public static bool HasActiveMenu => Current != null && Current.IsAnyMenuActive;`
     - `public static void Register(IMenuController controller, IBibleTutorialMenuBridge bibleBridge = null)`
     - `public static void Unregister(IMenuController controller)`
   - 주의: `MenuService`는 `Resources.Load`를 강제 호출하지 않는다(비생성 조회 시 튜토리얼 트리거 등에서 불필요한 프리팹 스폰 방지).

### 2-2. 기존 `Menu.cs`에 어댑터 구현
- `Menu : MonoBehaviour, IMenuController, IBibleTutorialMenuBridge`
- `Awake()`에서 `MenuService.Register(this, this)` 호출, `OnDestroy()`에서 `MenuService.Unregister(this)` 호출.
- `IMenuController` 멤버를 기존 필드/메서드에 매핑:
  - `IsMenuOpen => inMenu;`
  - `IsInSubMenu => inSubMenu;`
  - `IsInSystemSubMenu { get => inSystemMenu; set => inSystemMenu = value; }`
  - `IsAnyMenuActive => inMenu || inSubMenu;`
  - `ExitSubMenu() => OutSubMenu();`
  - `RefreshLocalization() => StringParsing();`
  - `ClearDetailPanel() => Inventory.Instance?.TextBoxReset();`
- `IBibleTutorialMenuBridge` 멤버를 기존 `Menu` / `Inventory` / `BibleSlot` / `BibleEquipSlot`에 매핑:
  - `BibleSlot.OnBibleSlotSelectedForEquip`, `BibleEquipSlot.OnBibleEquipped` 정적 이벤트를 브리지 이벤트로 포워딩(`OnEnable`/`OnDisable`에서 구독/해제).
  - `SelectedBibleItemIdForEquip`: `Inventory.Instance?.selectedBibleSlot != null ? Inventory.Instance.selectedBibleSlot.bibleSlotIndex : 0`
  - `GetBibleSlotRect(id)`, `GetBibleSlotObject(id)`, `CollectBibleEquipSlotRects(buffer)`, `GetDefaultBibleEquipSlotObject()`, `RefreshBibleEquipSlots()` 구현.

---

## 3. 외부 호출부 6곳 결합 해제

아래 6개 파일에서 `Menu` / `Inventory` / `BibleSlot` / `BibleEquipSlot` 구체 타입 직접 참조를 `MenuService` + 인터페이스로 전환한다.

| 대상 파일 | 기존 직접 참조 | 변경 후 |
| :--- | :--- | :--- |
| `Assets/Scripts/Manager/InputManager.cs` | `private Menu menu;`, `FindFirstObjectByType<Menu>()`, `menu.OpenMenu()`, `menu.OutSubMenu()`, `menu.CloseMenu()`, `menu.inMenu`, `menu.inSubMenu` | `MenuService.Current` 경유 (`IsMenuOpen`, `IsInSubMenu`, `OpenMenu()`, `ExitSubMenu()`, `CloseMenu()`). 폴백으로 `MenuService.Current == null`일 때만 `Inventory.Instance` 확인하지 않고 null-safe 처리 |
| `Assets/Scripts/UI/OptionManager.cs` | `Inventory.Instance.menu.StringParsing()`, `Inventory.Instance.menu.inSystemMenu = false` | `if (MenuService.Current != null) { MenuService.Current.RefreshLocalization(); MenuService.Current.IsInSystemSubMenu = false; }` |
| `Assets/Scripts/UI/KeySettingManager.cs` | `Inventory.Instance.menu.inSystemMenu = false` | `if (MenuService.Current != null) { MenuService.Current.IsInSystemSubMenu = false; }` |
| `Assets/Scripts/Tutorial/TutorialTrigger.cs` | `FindFirstObjectByType<PopupUI>()`, `FindFirstObjectByType<Inventory>()` | `PopupUI.HasInstance && PopupUI.Instance.IsAnyPopupActive`, `MenuService.HasActiveMenu` |
| `Assets/Scripts/Event/FirstChapelVisit.cs` | `Inventory.Instance`, `FindFirstObjectByType<Menu>()` | `MenuService.Current` + `MenuService.BibleTutorialBridge`를 `BibleTutorialController.Begin(...)`에 전달 (최초 진입 시 `MenuService.Current == null`이면 기존과 동일하게 안전 폴백) |
| `Assets/Scripts/Tutorial/BibleTutorialController.cs` | `Menu`, `Inventory.Instance`, `BibleSlot`, `BibleEquipSlot` 직접 참조 및 정적 이벤트 구독 | `IMenuController` + `IBibleTutorialMenuBridge`만 참조하도록 전면 교체 (`Begin(IMenuController, IBibleTutorialMenuBridge, PlayerController, Action)`). `BibleSlot`/`BibleEquipSlot` 구체 클래스 참조 0건 달성 |

---

## 4. `System` 서브메뉴 완전 독립화 (Phase 2 그대로 이식 준비)

`System` 탭(`Keyboard`, `Gamepad`, `Config`)은 이미 자체 완결성이 높으므로 Phase 2에서 새로 만들지 않고 그대로 이식할 예정이다. 이번 Phase에서 `SystemMenu.cs`의 `Menu`/`Inventory` 결합만 끊어둔다.

- `Assets/Scripts/UI/SystemMenu.cs`:
  - `[SerializeField] private Menu menu;` 직접 참조 제거 → `private IMenuController MenuCtrl => MenuService.Current;` 사용
  - `OnEnable()`의 `Inventory.Instance.TextBoxReset()` → `MenuCtrl?.ClearDetailPanel()`
  - `OnSystemOpen()`의 `menu == null || !menu.inSubMenu` → `MenuCtrl == null || !MenuCtrl.IsInSubMenu`
  - `OnConfig()` / `OnKeyboardConfig()` / `OnGamepadConfig()`의 `menu.inSystemMenu = true` → `if (MenuCtrl != null) MenuCtrl.IsInSystemSubMenu = true;`
  - `OnReturnToTitle()`의 `menu.returnTitlePopup` → `Parser.Instance.FindStringByEnum("TXT_QUITGAME_QUESTION")` 직접 조회
  - `OnSelectYes()`의 `menu.CloseMenu()` → `MenuCtrl?.CloseMenu()`

---

## 5. 레거시 잔재 정리 및 검증

1. `Menu.prefab` 내부 `TextBox` 오브젝트에 붙어 있는 `MenuButtonSlot.cs`가 실제로 아무 이벤트도 받지 않는 잔재인지 확인하고, 미사용이면 컴포넌트 제거.
2. `Assets/Scripts/UI/BodySlot.cs`, `Assets/Scripts/UI/StoneSlot.cs`의 전체 프로젝트 참조(씬/프리팹/스크립트) 검색:
   - 참조가 0건이면 임의 삭제 대신 `[System.Obsolete("Legacy unused slot - candidate for removal in Menu Phase 2")]`만 표기하고 로그에 보고한다.
3. `Assets/Scripts/Manager/GameStateManager.cs`의 `[HideInInspector] public Inventory inventory;` 필드가 다른 스크립트에서 참조되는지 검색하고 결과를 로그에 기록한다.

---

## 6. 빌드·정적 검증 및 플레이테스트 체크리스트

작업 완료 전 반드시 아래 항목을 검증한다.

### 정적 검증 (필수)
- [ ] 컴파일 에러 0건 (Unity 콘솔 / `dotnet` 또는 C# 구문 검증)
- [ ] `Assets/Scripts/Tutorial/` 하위에 `Inventory`, `BibleSlot`, `BibleEquipSlot`, 구체 `Menu` 타입 참조가 **0건**임을 `grep`으로 확인
- [ ] `Assets/Scripts/UI/SystemMenu.cs`, `OptionManager.cs`, `KeySettingManager.cs`에 `Inventory.Instance` 및 구체 `Menu` 참조가 **0건**임을 `grep`으로 확인
- [ ] `Assets/Scripts/Manager/InputManager.cs`에 구체 `Menu` 참조가 **0건**임을 `grep`으로 확인
- [ ] `Assets/Resources/Prefabs/UI/Menu.prefab`에 `PopupUI`, `PopupBox`, `SelectPopupBox`가 **0건**임을 확인
- [ ] `Assets/Resources/Prefabs/UI/PopupUI.prefab`의 모든 직렬화 참조(`messagePopup`, `selectPopup`, 버튼/텍스트)가 non-null임을 YAML에서 확인

### 런타임 회귀 확인 항목 (에디터 플레이테스트)
- [ ] 타이틀 씬 → 옵션 변경/저장 팝업, 키 설정 저장 팝업, 세이브 슬롯 덮어쓰기 팝업 정상 노출 및 포커스 복원
- [ ] 인게임 메뉴 열기(`Menu` 키) → `Equip` / `Inventory` / `Bible` / `System` 진입 및 취소(`Cancel` 키) → 메뉴 닫기 정상 동작
- [ ] 인게임 `System` → `Game Config` 언어 변경 후 메뉴 텍스트 즉시 갱신 + `Return Title` 팝업 정상 동작
- [ ] 첫 채플 진입 바이블 튜토리얼 전체 시퀀스(메뉴 열기 → 바이블 탭 → 홀리레이 선택 → 방향 슬롯 장착 → 서브메뉴/메뉴 닫기 → 캐스팅) 정상 완주

---

## 7. 필수 작업 로그 작성 (Phase 2 인계용)

작업이 끝나면 **`docs/logs/menu_phase1_decoupling_log.md`** 파일을 생성하고 아래 형식으로 결과를 빠짐없이 기록한다. Phase 2 지시서는 이 로그를 기준으로 작성한다.

```markdown
# Menu UI 리메이크 Phase 1 작업 로그 (결합 해제)

- 작업 일시: YYYY-MM-DD
- 대상 브랜치/커밋:
- 작업 결과 요약: (성공 / 부분 완료 / 보류)

## 1. 생성 / 수정 / 삭제 파일 목록
- 신규 생성:
- 수정:
- 삭제:

## 2. PopupUI 분리 결과
- `PopupUI.prefab` 경로 및 Canvas 설정 (`RenderMode`, `SortingOrder`, `ReferenceResolution`)
- `PopupUI.cs` 싱글톤/초기화 방식 요약
- 외부 팝업 호출부 회귀 이슈 여부

## 3. 확정된 인터페이스 시그니처 (Phase 2 구현 계약)
- `IMenuController` 최종 시그니처
- `IBibleTutorialMenuBridge` 최종 시그니처
- `MenuService` 최종 시그니처

## 4. 정적 결합 해제 검증 결과 (grep 요약)
- `Tutorial/` 내 구체 `Menu`/`Inventory`/`BibleSlot`/`BibleEquipSlot` 참조 건수:
- `SystemMenu`/`OptionManager`/`KeySettingManager` 내 구체 `Menu`/`Inventory` 참조 건수:
- `InputManager` 내 구체 `Menu` 참조 건수:
- `GameStateManager.inventory` 외부 참조 여부:
- `BodySlot.cs` / `StoneSlot.cs` 참조 여부:

## 5. 발견된 이슈 및 Phase 2 인계 사항
- (예: 인코딩 이슈, 프리팹 YAML 주의점, `Menu.prefab`의 남아 있는 의존성 등)
```
