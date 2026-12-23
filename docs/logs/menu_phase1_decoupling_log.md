# Menu UI 리메이크 Phase 1 작업 로그 (결합 해제)

- 작업 일시: 2026-12-23
- 대상 브랜치/커밋: `main` (`ee44365`)
- 작업 결과 요약: **성공** (컴파일 오류 0건, 신규/수정 스크립트 경고 0건, 정적 결합 해제 및 프리팹 YAML 무결성 검증 완료)

---

## 1. 생성 / 수정 / 삭제 파일 목록

### 신규 생성
- `Assets/Resources/Prefabs/UI/PopupUI.prefab` (및 `.meta`, GUID: `839ceb9394164aa9b595994a790e42f3`)
- `Assets/Scripts/UI/Menu/IMenuController.cs`
- `Assets/Scripts/UI/Menu/IBibleTutorialMenuBridge.cs`
- `Assets/Scripts/UI/Menu/MenuService.cs`
- `docs/logs/menu_phase1_decoupling_log.md`

### 수정
- `Assets/Resources/Prefabs/UI/Menu.prefab`
  - 루트에서 `PopupUI` 컴포넌트 및 `PopupBox`/`SelectPopupBox` 자식 트리(총 49 오브젝트) 완전 제거
  - `TextBox` 오브젝트의 미사용 `MenuButtonSlot` 컴포넌트(`fileID: 3527229360425552173`) 제거
- `Assets/Scripts/UI/PopupUI.cs`
- `Assets/Scripts/Manager/GameStateManager.cs`
- `Assets/Scripts/UI/Menu.cs`
- `Assets/Scripts/Manager/InputManager.cs`
- `Assets/Scripts/UI/OptionManager.cs`
- `Assets/Scripts/UI/KeySettingManager.cs` *(CP949 → UTF-8 무손실 변환 포함)*
- `Assets/Scripts/Tutorial/TutorialTrigger.cs`
- `Assets/Scripts/Event/FirstChapelVisit.cs`
- `Assets/Scripts/Tutorial/BibleTutorialController.cs`
- `Assets/Scripts/UI/SystemMenu.cs`
- `Assets/Scripts/UI/BodySlot.cs` *(`[System.Obsolete]` 표기)*
- `Assets/Scripts/UI/StoneSlot.cs` *(`[System.Obsolete]` 표기)*

### 삭제
- 없음

---

## 2. PopupUI 분리 결과

- **신규 프리팹 경로**: `Assets/Resources/Prefabs/UI/PopupUI.prefab`
  - 루트 오브젝트: `PopupUI` (`Layer = 5 (UI)`, `Tag = Canvas`)
  - `Canvas`: `RenderMode = Screen Space - Overlay (0)`, **`SortingOrder = 10`**, `PixelPerfect = true`, `VertexColorAlwaysGammaSpace = true`, `AdditionalShaderChannelsFlag = 25`
  - `CanvasScaler`: `Scale With Screen Size (1)`, `ReferenceResolution = 1920x1080`, `ReferencePixelsPerUnit = 16`, `ScreenMatchMode = MatchWidthOrHeight (0)`, `MatchWidthOrHeight = 0`
  - `GraphicRaycaster`: 기존 `Menu.prefab`과 동일 설정 유지
  - `PopupUI` 직렬화 필드 7종(`messagePopup`, `selectPopup`, `messageUIText`, `selectUIText`, `closeButton`, `yesButton`, `noButton`) 모두 non-null 및 내부 참조 무결성 확인 (YAML 오브젝트 54개, 중복/댕글링 `fileID` 0건)
- **`PopupUI.cs` 싱글톤/초기화 방식**:
  - `Singleton<PopupUI>` 상속 제거 → `MonoBehaviour` 기반 자체 프리팹 로드 싱글톤 전환 (`Resources.Load<PopupUI>("Prefabs/UI/PopupUI")`)
  - `isApplicationQuit` 앱 종료 가드 + `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` 정적 상태 리셋
  - `Awake()`에서 중복 인스턴스 자동 파괴(`Destroy(gameObject)`) 및 `DontDestroyOnLoad(gameObject)` 적용
  - 공개 API 추가: `public static bool HasInstance`, `public bool IsAnyPopupActive`
  - 기존 Fluent API(`SetCanvas`, `PopupType`, `SetMessage`, `OnYes`, `OnNo`, `OnClose`, `Show`, `ResetPopup`) 시그니처 100% 유지
- **외부 팝업 호출부 회귀 여부**:
  - `GameStateManager.Awake()`에 `_ = PopupUI.Instance;` 프리워밍 추가
  - `SaveSlotUI.cs`의 `PopupUI.Instance.transform.SetAsLastSibling()`은 독립 루트 트랜스폼에서도 예외 없이 정상 동작하며, `Title`/`Inn`/`Smith`/`Laboratory`/`Rebecca` 씬(`SortingOrder = 0`), `DialogUI`(`1`), `Menu`(`2`)보다 높은 `SortingOrder = 10`으로 최상단 노출 보장
  - `Menu.OutSubMenu()`와 `TutorialTrigger.IsBlockedByOtherStateOrUI()`는 `PopupUI.HasInstance && PopupUI.Instance.IsAnyPopupActive`로 비생성 안전 조회 적용

---

## 3. 확정된 인터페이스 시그니처 (Phase 2 구현 계약)

### `IMenuController` (`Assets/Scripts/UI/Menu/IMenuController.cs`)
```csharp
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

### `IBibleTutorialMenuBridge` (`Assets/Scripts/UI/Menu/IBibleTutorialMenuBridge.cs`)
```csharp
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

### `MenuService` (`Assets/Scripts/UI/Menu/MenuService.cs`)
```csharp
public static class MenuService
{
    public static IMenuController Current { get; private set; }
    public static IBibleTutorialMenuBridge BibleTutorialBridge { get; private set; }
    public static bool HasActiveMenu => Current != null && Current.IsAnyMenuActive;

    public static void Register(IMenuController controller, IBibleTutorialMenuBridge bibleBridge = null);
    public static void Unregister(IMenuController controller);
}
```

---

## 4. 정적 결합 해제 검증 결과 (grep 요약)

- **컴파일 검증**: `dotnet build Assembly-CSharp.csproj --no-restore` — **오류 0건**, 신규/수정 파일 경고 **0건**
- **`Assets/Scripts/Tutorial/` 내 구체 `Menu`/`Inventory`/`BibleSlot`/`BibleEquipSlot` 타입 참조**: **0건** *(문자열 `"Player/Menu"` / `"Menu"` 5건은 InputAction 경로 및 폴백 레이블 문자열)*
- **`SystemMenu.cs` / `OptionManager.cs` / `KeySettingManager.cs` 내 구체 `Menu`/`Inventory` 참조**: **0건** *(`OptionManager.cs:364` 주석 1건 제외)*
- **`InputManager.cs` 내 구체 `Menu` 참조**: **0건**
- **`FirstChapelVisit.cs` 내 구체 `Menu`/`Inventory` 참조**: **0건**
- **`Menu.prefab` 내 `PopupUI`/`PopupBox`/`SelectPopupBox`/`TextBox.MenuButtonSlot` 잔존**: **0건** (YAML 오브젝트 1,202개, 중복/댕글링 `fileID` 0건)
- **`GameStateManager.inventory` 외부 참조 여부**: **0건** (`GameStateManager.cs` 내부 선언 및 `Awake()` 프리워밍 `inventory = Inventory.Instance;`만 존재)
- **`BodySlot.cs` / `StoneSlot.cs` 참조 여부**: 씬/프리팹/에셋 GUID 참조 **0건**, 외부 스크립트 참조 **0건** → `[System.Obsolete("Legacy unused slot - candidate for removal in Menu Phase 2")]` 표기 완료

---

## 5. 발견된 이슈 및 Phase 2 인계 사항

1. **`KeySettingManager.cs` 인코딩 정규화**:
   - 기존 파일이 CP949(EUC-KR) 인코딩이었으나 한글 주석/문자열 손실 없이 UTF-8(BOM 없음)로 변환 완료.
2. **신규 C# 스크립트 `.meta` 파일 생성**:
   - `Assets/Scripts/UI/Menu/` 폴더와 신규 `.cs` 3종(`IMenuController.cs`, `IBibleTutorialMenuBridge.cs`, `MenuService.cs`)은 Unity 에디터 리프레시 시 `.meta` 파일이 자동 생성되므로 커밋 전 에디터 1회 오픈 필요.
3. **`GameStateManager.cs` 프리워밍 경로 (Phase 2 교체 포인트)**:
   - 현재 `GameStateManager.Awake()`가 `inventory = Inventory.Instance;`를 호출하여 `Resources/Prefabs/UI/Menu.prefab`을 최초 1회 스폰한다. Phase 2에서 새 메뉴 프리팹/컨트롤러로 교체할 때 이 진입점(`GameStateManager.Awake()`)에서 새 메뉴를 프리워밍하고 `MenuService.Register(...)`만 호출하면 외부 6개 시스템 + `SystemMenu`는 수정 없이 동작한다.
4. **레거시 `Menu.prefab` 내부 잔존 결합 (Phase 2 폐기 대상)**:
   - `Menu.cs`, `Inventory.cs`, `ItemSlot.cs`, `WeaponSlot.cs`, `BibleSlot.cs`, `BibleEquipSlot.cs`, `MenuButtonSlot.cs` 내부 상호 참조는 기존 UI 동작 100% 유지를 위해 의도적으로 보존했으며, `SystemMenu` 컴포넌트의 구 직렬화 필드 `menu:`는 Unity가 자동 무시한다.
   - `BodySlot.cs` / `StoneSlot.cs`는 프로젝트 전체 미사용이 확정되어 Phase 2 정리 시 안전하게 삭제 가능.
5. **에디터 플레이테스트 확인 권장 항목**:
   - 타이틀 씬 팝업(옵션/키설정/세이브 덮어쓰기) 최상단 노출 및 포커스 복원
   - 인게임 `Menu` ↔ 서브메뉴(`Equip`/`Inventory`/`Bible`/`System`) 진입·취소·닫기
   - 인게임 `System` → `Game Config` 언어 변경 즉시 반영 및 `Return Title` 팝업
   - 첫 채플 진입 바이블 튜토리얼 전체 시퀀스 완주
